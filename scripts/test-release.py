#!/usr/bin/env python3
"""Cross-platform packaged release smoke test (Linux, Windows, macOS .dmg)."""
import argparse
import json
import os
import platform
import shutil
import subprocess
import tarfile
import tempfile
import time
import urllib.request
import zipfile
from pathlib import Path


def extract_release(archive: Path, tmp: Path) -> Path:
    if archive.suffix == '.zip':
        with zipfile.ZipFile(archive, 'r') as zf:
            zf.extractall(tmp)
        entries = [p for p in tmp.iterdir() if p.is_dir()]
        if len(entries) != 1:
            raise SystemExit(f'Expected 1 root dir in zip, found {len(entries)}')
        return entries[0]

    if archive.name.endswith('.tar.gz'):
        with tarfile.open(archive, 'r:gz') as tf:
            tf.extractall(tmp)
        entries = [p for p in tmp.iterdir() if p.is_dir()]
        if len(entries) != 1:
            raise SystemExit(f'Expected 1 root dir in tar.gz, found {len(entries)}')
        return entries[0]

    if archive.suffix == '.dmg':
        mount_dir = tmp / 'dmg-mount'
        mount_dir.mkdir(parents=True, exist_ok=True)
        subprocess.run(
            ['hdiutil', 'attach', str(archive), '-nobrowse', '-readonly', '-mountpoint', str(mount_dir)],
            check=True,
        )
        try:
            app_dir = mount_dir / 'Marvel Champions Offline Edition.app'
            if not app_dir.is_dir():
                raise SystemExit('Missing Marvel Champions Offline Edition.app in .dmg')
            if not (mount_dir / 'Applications').is_symlink():
                raise SystemExit('Missing Applications symlink in .dmg')
            if not (app_dir / 'Contents/Info.plist').is_file():
                raise SystemExit('Missing Info.plist in .app bundle')
            if not (app_dir / 'Contents/Resources/AppIcon.icns').is_file():
                raise SystemExit('Missing Contents/Resources/AppIcon.icns in .app bundle')
            copied = tmp / 'Marvel Champions Offline Edition.app'
            shutil.copytree(app_dir, copied)
            return copied / 'Contents/MacOS'
        finally:
            subprocess.run(['hdiutil', 'detach', str(mount_dir), '-force'], check=False)

    raise SystemExit(f'Unsupported archive format: {archive}')


def verify_universal(pkg_root: Path, expected_arch: str):
    native = platform.machine()
    if native not in ('arm64', 'x86_64') or (expected_arch and expected_arch != native):
        raise SystemExit(f'Expected native {expected_arch or "macOS"} runner, got {native}')
    for entry in (pkg_root / 'ChampionsOffline', pkg_root / 'app/Host'):
        subprocess.run(['lipo', str(entry), '-verify_arch', 'arm64', 'x86_64'], check=True)
        for arch in ('arm64', 'x86_64'):
            binary = entry.parent / arch / entry.name
            if not os.access(binary, os.X_OK):
                raise SystemExit(f'Missing executable: {binary}')
            subprocess.run(['lipo', str(binary), '-verify_arch', arch], check=True)
            # Prevent an accidental fallback to the other runtime during the native test.
            if arch != native:
                binary.unlink()
    print(f'Universal launcher and Host verified, running native {native} smoke test')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('archive', help='Path to built release archive (.tar.gz, .zip, or .dmg)')
    parser.add_argument('--rid', required=True, choices=['linux-x64', 'win-x64', 'osx-arm64', 'osx-x64', 'macos-universal'])
    parser.add_argument('--expect-arch', choices=['arm64', 'x86_64'])
    args = parser.parse_args()
    if args.rid == 'macos-universal' and not args.archive.endswith('.dmg'):
        parser.error('Expected a universal .dmg')

    archive = Path(args.archive).resolve()
    if not archive.exists():
        raise SystemExit(f'Archive not found: {archive}')

    with tempfile.TemporaryDirectory(prefix='champions-offline-smoke-') as tmp_str:
        tmp = Path(tmp_str)
        pkg_root = extract_release(archive, tmp)
        print(f'Extracted release root: {pkg_root}')

        launcher_name = 'ChampionsOffline.exe' if args.rid == 'win-x64' else 'ChampionsOffline'
        host_name = 'Host.exe' if args.rid == 'win-x64' else 'Host'
        launcher = pkg_root / launcher_name
        host = pkg_root / 'app' / host_name

        for req in [launcher, host, pkg_root / 'assets/mvp/asset-map.json', pkg_root / '.local/host-client/prepared.json', pkg_root / '.local/rebuilt-client/build.json']:
            if not req.is_file():
                raise SystemExit(f'Missing required packaged file: {req}')

        if args.rid == 'macos-universal':
            verify_universal(pkg_root, args.expect_arch)

        # Skip native execution when cross-compiling (e.g. osx-x64 on arm64 macOS without Rosetta)
        is_cross = (args.rid == 'osx-x64' and platform.machine() == 'arm64')
        if is_cross:
            print('Cross-compiled target (osx-x64 on arm64): verified .dmg/.app bundle layout and required files.')
            return

        # 1. Run the packaged launcher's built-in self-test (asset-map.json preservation + archive safety)
        subprocess.run([str(launcher), '--self-test'], check=True)

        # 2. Boot the packaged Host with --rebuilt-client and verify /__local/status, /?ui=v2, and blazor.boot.json
        port = 4189
        save_dir = tmp / 'saves'
        save_dir.mkdir(parents=True, exist_ok=True)
        env = {
            **os.environ,
            'ASPNETCORE_ENVIRONMENT': 'Production',
            'MC_ALLOW_MISSING_ART': '1',
            'DOTNET_CLI_TELEMETRY_OPTOUT': '1',
            'DOTNET_EnableDiagnostics': '0',
        }
        # Stream Host diagnostics to the job log even if startup times out.
        proc = subprocess.Popen(
            [
                str(host),
                '--root', str(pkg_root),
                '--play',
                '--port', str(port),
                '--bind', '127.0.0.1',
                '--data-dir', str(save_dir),
                '--rebuilt-client',
            ],
            cwd=pkg_root,
            env=env,
        )
        try:
            status_url = f'http://127.0.0.1:{port}/__local/status'
            status_data = None
            # A cold start on hosted Intel Macs can take longer than 15 seconds.
            started = time.monotonic()
            startup_limit = 180 if args.expect_arch == 'x86_64' else 90
            while time.monotonic() - started < startup_limit:
                if proc.poll() is not None:
                    raise SystemExit(f'Host exited prematurely (code {proc.returncode})')
                try:
                    with urllib.request.urlopen(status_url, timeout=2) as resp:
                        if resp.status == 200:
                            status_data = json.loads(resp.read().decode())
                            break
                except Exception:
                    time.sleep(0.25)
            if status_data is None:
                raise SystemExit(f'Host /__local/status not ready after {startup_limit}s')

            print(f'Host /__local/status OK after {time.monotonic() - started:.1f}s:', json.dumps(status_data))

            with urllib.request.urlopen(f'http://127.0.0.1:{port}/?ui=v2', timeout=5) as resp:
                html = resp.read().decode('utf-8', errors='replace')
                if resp.status != 200 or 'Offline Edition' not in html:
                    raise SystemExit('Expected 200 with "Offline Edition" branding on /?ui=v2')

            with urllib.request.urlopen(f'http://127.0.0.1:{port}/_framework/blazor.boot.json', timeout=5) as resp:
                boot = json.loads(resp.read().decode())
                if resp.status != 200 or 'resources' not in boot:
                    raise SystemExit('Expected valid blazor.boot.json')

            print(f'Packaged release smoke test PASSED for {args.rid}!')
        finally:
            proc.terminate()
            try:
                proc.wait(timeout=5)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait()


if __name__ == '__main__':
    main()
