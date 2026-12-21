#!/usr/bin/env python3
"""Cross-platform self-contained release packager for Marvel Champions: Offline Edition."""
import argparse
import hashlib
import json
import os
import shutil
import subprocess
import tarfile
import time
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def digest(path: Path) -> str:
    return hashlib.file_digest(path.open('rb'), 'sha256').hexdigest()


def dotnet_cmd() -> str:
    if os.name != 'nt' and (ROOT / '.cache/dotnet/dotnet').exists():
        return str(ROOT / 'scripts/dotnet.sh')
    return 'dotnet'


def run(args, **kwargs):
    subprocess.run(args, cwd=ROOT, check=True, **kwargs)


def build_macos_dmg(stage: Path, out_dir: Path, name: str, version: str) -> Path:
    """Wrap the staged release into a macOS .app bundle inside a drag-to-Applications .dmg."""
    app_name = 'Marvel Champions Offline Edition.app'
    dmg_stage = ROOT / f'.local/dmg-stage-{name}'
    if dmg_stage.exists():
        shutil.rmtree(dmg_stage)
    macos_dir = dmg_stage / app_name / 'Contents' / 'MacOS'
    resources_dir = dmg_stage / app_name / 'Contents' / 'Resources'
    macos_dir.parent.mkdir(parents=True, exist_ok=True)
    resources_dir.mkdir(parents=True, exist_ok=True)
    shutil.copytree(stage, macos_dir)

    icon_entry = ''
    icon_src = ROOT / 'src/Launcher/Assets/app-icon-1024.png'
    if icon_src.is_file() and shutil.which('sips') and shutil.which('iconutil'):
        iconset = ROOT / f'.local/iconset-{name}.iconset'
        if iconset.exists():
            shutil.rmtree(iconset)
        iconset.mkdir(parents=True)
        for px, fname in [
            (16, 'icon_16x16.png'), (32, 'icon_16x16@2x.png'),
            (32, 'icon_32x32.png'), (64, 'icon_32x32@2x.png'),
            (128, 'icon_128x128.png'), (256, 'icon_128x128@2x.png'),
            (256, 'icon_256x256.png'), (512, 'icon_256x256@2x.png'),
            (512, 'icon_512x512.png'), (1024, 'icon_512x512@2x.png'),
        ]:
            subprocess.run(['sips', '-z', str(px), str(px), str(icon_src), '--out', str(iconset / fname)],
                           check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        subprocess.run(['iconutil', '-c', 'icns', str(iconset), '-o', str(resources_dir / 'AppIcon.icns')], check=True)
        shutil.rmtree(iconset)
        icon_entry = '    <key>CFBundleIconFile</key>\n    <string>AppIcon</string>\n'

    plist = f'''<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>Marvel Champions: Offline Edition</string>
    <key>CFBundleDisplayName</key>
    <string>Marvel Champions: Offline Edition</string>
    <key>CFBundleIdentifier</key>
    <string>com.champions-offline.launcher</string>
    <key>CFBundleVersion</key>
    <string>{version.lstrip('v') or '0.1.0'}</string>
    <key>CFBundleShortVersionString</key>
    <string>{version.lstrip('v') or '0.1.0'}</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleExecutable</key>
    <string>ChampionsOffline</string>
{icon_entry}    <key>NSHighResolutionCapable</key>
    <true/>
    <key>LSMinimumSystemVersion</key>
    <string>12.0</string>
</dict>
</plist>
'''
    (dmg_stage / app_name / 'Contents' / 'Info.plist').write_text(plist)
    os.symlink('/Applications', dmg_stage / 'Applications')

    dmg_path = out_dir / f'{name}.dmg'
    if dmg_path.exists():
        dmg_path.unlink()
    subprocess.run([
        'hdiutil', 'create',
        '-volname', f'Champions Offline {version}',
        '-srcfolder', str(dmg_stage),
        '-ov', '-format', 'UDZO',
        str(dmg_path),
    ], check=True)
    shutil.rmtree(dmg_stage)
    return dmg_path


def write_zip(source_dir: Path, archive_path: Path, arc_prefix: str):
    with zipfile.ZipFile(archive_path, 'w', compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zf:
        for p in sorted(source_dir.rglob('*')):
            if p.is_file():
                zf.write(p, f'{arc_prefix}/{p.relative_to(source_dir).as_posix()}')


def package_assets_only(out_dir: Path, version: str, include_future_art: bool = False):
    out_dir.mkdir(parents=True, exist_ok=True)
    archive = out_dir / f'champions-offline-card-assets-{version}.zip'
    assets_root = ROOT / 'assets/mvp'
    if not (assets_root / 'asset-map.json').exists():
        raise SystemExit('assets/mvp/asset-map.json not found')
    added = set()
    with zipfile.ZipFile(archive, 'w', compression=zipfile.ZIP_STORED) as zf:
        for p in sorted(assets_root.rglob('*')):
            if p.is_file():
                rel = p.relative_to(assets_root).as_posix()
                if rel == 'asset-map.json':
                    continue
                arc = f'assets/mvp/{rel}'
                zf.write(p, arc)
                added.add(arc)
        if include_future_art:
            live_art = ROOT / '.cache/live-art'
            if not live_art.exists():
                raise SystemExit('.cache/live-art not found')
            future_count = 0
            for p in sorted(live_art.iterdir()):
                if not p.is_file() or p.suffix.lower() not in ('.webp', '.jpg', '.png'):
                    continue
                prefix = p.stem[:2]
                if not (prefix.isdigit() and int(prefix) > 32):
                    continue
                arc = f'assets/mvp/cards/{p.name.lower()}'
                if arc in added:
                    continue
                zf.write(p, arc)
                added.add(arc)
                future_count += 1
            print(f'Included {future_count} pre-fetched future card assets (packs 33-64)')
    sha = digest(archive)
    archive.with_suffix(archive.suffix + '.sha256').write_text(f'{sha}  {archive.name}\n')
    print(f'Card assets archive: {archive} ({len(added)} files, {archive.stat().st_size:,} bytes, sha256={sha})')


def publish_runtime(rid: str, host_dir: Path, launcher_dir: Path, include_launcher: bool):
    dotnet = dotnet_cmd()
    run([
        dotnet, 'publish', 'src/Host/Host.csproj',
        '-c', 'Release',
        '-r', rid,
        '--self-contained', 'true',
        '--source', 'https://api.nuget.org/v3/index.json',
        '-p:RestoreLockedMode=false',
        '-p:RestoreForceEvaluate=true',
        '-p:PublishSingleFile=false',
        '--nologo',
        '-o', str(host_dir),
    ])

    if include_launcher and (ROOT / 'src/Launcher/Launcher.csproj').exists():
        launcher_stage = ROOT / f'.local/launcher-stage-{rid}'
        if launcher_stage.exists():
            shutil.rmtree(launcher_stage)
        launcher_stage.mkdir(parents=True)
        run([
            dotnet, 'publish', 'src/Launcher/Launcher.csproj',
            '-c', 'Release',
            '-r', rid,
            '--self-contained', 'true',
            '-p:PublishSingleFile=true',
            '-p:IncludeNativeLibrariesForSelfExtract=true',
            '--nologo',
            '-o', str(launcher_stage),
        ])
        launcher_bin = 'ChampionsOffline.exe' if rid == 'win-x64' else 'ChampionsOffline'
        shutil.copy2(launcher_stage / launcher_bin, launcher_dir / launcher_bin)
        if rid != 'win-x64':
            (launcher_dir / launcher_bin).chmod(0o755)
        shutil.rmtree(launcher_stage)


def publish_universal(stage: Path):
    # Publish both self-contained runtimes, keeping a single shared content tree.
    for arch, rid in [('arm64', 'osx-arm64'), ('x86_64', 'osx-x64')]:
        (stage / arch).mkdir()
        publish_runtime(rid, stage / 'app' / arch, stage / arch, True)

    # Keep both existing entry points stable for Finder, the GUI and play.sh.
    bootstrap = stage / 'ChampionsOffline'
    run(['xcrun', 'clang', '-arch', 'arm64', '-arch', 'x86_64',
         '-mmacosx-version-min=12.0', '-Os', '-Wall', '-Wextra', '-Werror',
         'tools/Package/macos-bootstrap.c', '-o', str(bootstrap)])
    run(['codesign', '--force', '--sign', '-', str(bootstrap)])
    shutil.copy2(bootstrap, stage / 'app' / 'Host')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--rid', choices=['linux-x64', 'win-x64', 'osx-arm64', 'osx-x64', 'macos-universal'], default='linux-x64')
    parser.add_argument('--version', default='dev')
    parser.add_argument('--out-dir', default='.local/releases')
    parser.add_argument('--with-art', action='store_true', help='Bundle assets/mvp/cards/ inside the OS release archive')
    parser.add_argument('--assets-only', action='store_true', help='Only build the standalone card-assets zip')
    parser.add_argument('--include-future-art', action='store_true', help='With --assets-only, also bundle pre-fetched future packs from .cache/live-art')
    parser.add_argument('--frozen-client', action='store_true', help='Ship frozen client assemblies instead of rebuilding src/Client/')
    parser.add_argument('--no-launcher', action='store_true', help='Skip building the Avalonia GUI launcher')
    args = parser.parse_args()

    out_dir = (ROOT / args.out_dir).resolve()
    if args.assets_only:
        package_assets_only(out_dir, args.version, include_future_art=args.include_future_art)
        return

    if args.rid == 'macos-universal':
        if args.no_launcher:
            parser.error('The universal app requires the GUI launcher')
        if not all(shutil.which(tool) for tool in ('hdiutil', 'xcrun', 'codesign')):
            parser.error('Building a universal DMG requires macOS and Xcode command line tools')

    rebuilt = not args.frozen_client
    run(['node', 'scripts/prepare-host-client.mjs'])
    if rebuilt:
        run(['python3', 'scripts/build-client.py'])
    verify_cmd = ['python3', 'scripts/verify-project.py']
    if not args.with_art:
        verify_cmd.append('--no-art')
    run(verify_cmd)

    stage = ROOT / f'.local/release-stage-{args.rid}'
    if stage.exists():
        shutil.rmtree(stage)
    stage.mkdir(parents=True)

    if args.rid == 'macos-universal':
        publish_universal(stage)
    else:
        publish_runtime(args.rid, stage / 'app', stage, not args.no_launcher)

    current = json.loads((ROOT / 'vendor/client/current.json').read_text())
    snapshot_id = current['snapshotId']
    copy_paths = [
        'vendor/client/current.json',
        f'vendor/client/{snapshot_id}',
        'assets/mvp/asset-map.json',
        'content/mvp-manifest.json',
        'content/coverage.csv',
        'content/supported.json',
        'content/identities.json',
        'content/scenarios.json',
        'content/decks.json',
        'content/campaigns.json',
        'content/card-corrections.json',
        'content/cards',
        'content/i18n',
        'client-patches/bootstrap.mjs',
        'client-patches/board-demo.js',
        'client-patches/continuity.js',
        'client-patches/i18n.js',
        '.local/host-client',
        'docs/operations.md',
        'docs/supported-content.md',
    ]
    if args.with_art:
        copy_paths.append('assets/mvp/cards')
    if rebuilt:
        copy_paths.append('.local/rebuilt-client')
    for extra in ('LICENSE', 'NOTICE'):
        if (ROOT / extra).exists():
            copy_paths.append(extra)

    for rel in copy_paths:
        src = ROOT / rel
        dst = stage / rel
        dst.parent.mkdir(parents=True, exist_ok=True)
        if src.is_dir():
            shutil.copytree(src, dst, dirs_exist_ok=True)
        else:
            shutil.copy2(src, dst)

    if args.rid == 'win-x64':
        shutil.copy2(ROOT / 'tools/Package/play.bat', stage / 'play.bat')
    else:
        launcher = stage / 'play.sh'
        shutil.copy2(ROOT / 'tools/Package/play-offline.sh', launcher)
        launcher.chmod(0o755)
    shutil.copy2(ROOT / 'tools/Package/README.md', stage / 'README.md')

    manifest = {
        'schemaVersion': 1,
        'platform': args.rid,
        'version': args.version,
        'snapshotId': snapshot_id,
        'clientMode': 'rebuilt' if rebuilt else 'frozen',
        'includesArt': args.with_art,
        'builtAtUtc': time.strftime('%Y-%m-%dT%H:%M:%SZ', time.gmtime()),
        'files': [],
    }
    for p in sorted(stage.rglob('*')):
        if p.is_file():
            manifest['files'].append({
                'path': p.relative_to(stage).as_posix(),
                'bytes': p.stat().st_size,
                'sha256': digest(p),
            })
    (stage / 'package-manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')

    out_dir.mkdir(parents=True, exist_ok=True)
    name = f'champions-offline-{args.version}-{args.rid}'
    if args.rid == 'win-x64':
        archive = out_dir / f'{name}.zip'
        write_zip(stage, archive, name)
    elif args.rid == 'macos-universal' or (args.rid.startswith('osx-') and shutil.which('hdiutil')):
        archive = build_macos_dmg(stage, out_dir, name, args.version)
    else:
        archive = out_dir / f'{name}.tar.gz'
        with tarfile.open(archive, 'w:gz') as tar:
            tar.add(stage, arcname=name)
    sha = digest(archive)
    archive.with_suffix(archive.suffix + '.sha256').write_text(f'{sha}  {archive.name}\n')
    shutil.rmtree(stage)
    print(f'Built {archive} ({archive.stat().st_size:,} bytes, sha256={sha})')


if __name__ == '__main__':
    main()
