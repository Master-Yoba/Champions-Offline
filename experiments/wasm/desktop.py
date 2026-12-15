"""Build or test the experimental desktop packages. Run build-board.sh first."""
import argparse
import hashlib
import pathlib
import platform
import shutil
import subprocess
import tempfile
import time
import urllib.parse
import zipfile

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[1]
OUT = HERE / 'dist' / 'desktop'
TARGET = HERE / 'src-tauri' / 'target'
SYSTEM = platform.system()
BINARY = 'champions-desktop'
ARTIFACT = {
    'Darwin': 'champions-desktop-universal.dmg',
    'Windows': 'champions-desktop-win-x64.zip',
    'Linux': 'champions-desktop-linux-amd64.deb',
}[SYSTEM]


def run(*args, cwd=HERE):
    subprocess.run(args, cwd=cwd, check=True)


def build():
    if not (ROOT / '.local/wasm-board/runtime/Board.wasm').is_file():
        raise SystemExit('Run experiments/wasm/build-board.sh first')
    cli = ['node', 'node_modules/@tauri-apps/cli/tauri.js']
    run(*cli, 'icon', ROOT / 'src/Launcher/Assets/app-icon-1024.png', '--output', 'src-tauri/icons')
    options = {
        'Darwin': ['--target', 'universal-apple-darwin', '--bundles', 'app'],
        'Windows': ['--no-bundle'],
        'Linux': ['--bundles', 'deb'],
    }[SYSTEM]
    run(*cli, 'build', '--ci', *options, '--', '--locked')
    OUT.mkdir(parents=True, exist_ok=True)
    package = OUT / ARTIFACT
    if SYSTEM == 'Darwin':
        app = TARGET / 'universal-apple-darwin/release/bundle/macos/Champions Offline.app'
        run('codesign', '--force', '--deep', '--sign', '-', app)
        with tempfile.TemporaryDirectory() as tmp:
            image = pathlib.Path(tmp) / 'volume'
            image.mkdir()
            run('ditto', app, image / app.name)
            (image / 'Applications').symlink_to('/Applications')
            # hdiutil's automatic volume estimate can underallocate for the
            # large universal binary. Reserve filesystem space before compression.
            mib = 1024 * 1024
            payload = sum(p.stat().st_size for p in app.rglob('*') if p.is_file())
            size = (payload + mib - 1) // mib + 128
            print(f'DMG volume {size} MiB, runner free {shutil.disk_usage(tmp).free // mib} MiB', flush=True)
            run('hdiutil', 'create', '-ov', '-volname', 'Champions Offline', '-fs', 'HFS+',
                '-size', f'{size}m', '-srcfolder', image, '-format', 'UDZO', package)
    elif SYSTEM == 'Windows':
        with zipfile.ZipFile(package, 'w', compression=zipfile.ZIP_DEFLATED) as archive:
            archive.write(TARGET / 'release' / (BINARY + '.exe'), BINARY + '.exe')
    else:
        packages = list((TARGET / 'release/bundle/deb').glob('*_amd64.deb'))
        if len(packages) != 1:
            raise SystemExit(f'Expected one Debian package, got {packages}')
        shutil.copyfile(packages[0], package)
    checksum = hashlib.sha256(package.read_bytes()).hexdigest()
    (OUT / (ARTIFACT + '.sha256')).write_text(f'{checksum}  {ARTIFACT}\n', encoding='ascii')


def smoke(binary, work):
    result = work / 'desktop-smoke.txt'
    intel = SYSTEM == 'Darwin' and platform.machine() == 'x86_64'
    # Two independent page loads plus WebView launch and shutdown overhead.
    deadline = 2 * (300 if intel else 150) + 60
    attempts = 2 if intel else 1
    for attempt in range(1, attempts + 1):
        result.unlink(missing_ok=True)
        started = time.monotonic()
        print(f'{platform.machine()} desktop smoke {attempt}/{attempts}, limit {deadline}s', flush=True)
        proc = subprocess.run([binary, '--self-test'], cwd=work, timeout=deadline)
        report = urllib.parse.unquote(result.read_text()) if result.exists() else 'No WebView report'
        print(f'{report} after {time.monotonic() - started:.1f}s', flush=True)
        if (attempt < attempts and proc.returncode == 1
                and report in ('timeout: initial starting', 'timeout: initial Blazor render')):
            print('::warning::Intel WebView startup timed out. Retrying once on a fresh origin.', flush=True)
            continue
        proc.check_returncode()
        if report != 'passed':
            raise SystemExit('Desktop self-test failed')
        return


def test(arch):
    if arch and arch != platform.machine():
        raise SystemExit(f'Expected {arch}, running on {platform.machine()}')
    package = OUT / ARTIFACT
    checksum = (OUT / (ARTIFACT + '.sha256')).read_text().split()[0]
    if hashlib.sha256(package.read_bytes()).hexdigest() != checksum:
        raise SystemExit('Package checksum mismatch')
    with tempfile.TemporaryDirectory() as tmp:
        work = pathlib.Path(tmp)
        if SYSTEM == 'Darwin':
            mount = work / 'mount'
            run('hdiutil', 'attach', '-readonly', '-nobrowse', '-mountpoint', mount, package)
            try:
                app = work / 'Champions Offline.app'
                run('ditto', mount / app.name, app)
            finally:
                run('hdiutil', 'detach', mount)
            binary = app / 'Contents/MacOS' / BINARY
            run('lipo', binary, '-verify_arch', 'arm64', 'x86_64')
            run('codesign', '--verify', '--deep', '--strict', app)
            smoke(binary, work)
        elif SYSTEM == 'Windows':
            with zipfile.ZipFile(package) as archive:
                archive.extract(BINARY + '.exe', work)
            smoke(work / (BINARY + '.exe'), work)
        else:
            run('dpkg-deb', '-x', package, work)
            smoke(work / 'usr/bin' / BINARY, work)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--test-only', action='store_true')
    parser.add_argument('--expect-arch')
    args = parser.parse_args()
    if not args.test_only:
        build()
    test(args.expect_arch)
