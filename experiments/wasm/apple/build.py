"""Stage the Capacitor project and produce separate iOS device and simulator apps."""
import argparse
import base64
import hashlib
import io
import json
from pathlib import Path
import plistlib
import re
import shutil
import subprocess
import tempfile
import zipfile

HERE = Path(__file__).resolve().parent
LAB = HERE.parent
ROOT = LAB.parents[1]
OUT = LAB / 'dist/apple'
PROJECT = OUT / 'ios/App'
BOARD = ROOT / '.local/wasm-board'
IDENTIFIER = 'org.championsoffline.ios'
IPA = OUT / 'champions-offline-ios-unsigned.ipa'


def run(*args):
    subprocess.run(args, cwd=OUT, check=True)


def test_script():
    icon = (BOARD / 'icon-192.png').read_bytes()
    archive = io.BytesIO()
    with zipfile.ZipFile(archive, 'w') as bundle:
        bundle.writestr('fixture.png', icon)
    return ((HERE / 'smoke.js').read_text()
            .replace('ICON_BYTES', str(len(icon)))
            .replace('ICON_HASH', hashlib.sha256(icon).hexdigest())
            .replace('ICON_ZIP', base64.b64encode(archive.getvalue()).decode()))


def stage():
    if json.loads((BOARD / 'art.json').read_text())['bundled']:
        raise SystemExit('Build the board without --with-art before packaging iOS.')
    OUT.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(LAB / 'package.json', OUT / 'package.json')
    config = dict(appId=IDENTIFIER, appName='Champions Offline', webDir='www',
                  server=dict(url='http://127.0.0.1:43872'))
    (OUT / 'capacitor.config.json').write_text(json.dumps(config))
    if (OUT / 'www').exists():
        shutil.rmtree(OUT / 'www')
    shutil.copytree(BOARD, OUT / 'www')
    cap = LAB / 'node_modules/.bin/cap'
    if PROJECT.exists():
        run(cap, 'sync', 'ios')
    else:
        run(cap, 'add', 'ios', '--packagemanager', 'SPM')
    app = PROJECT / 'App'
    plist = app / 'Info.plist'
    info = plistlib.loads(plist.read_bytes())
    info.pop('UIMainStoryboardFile', None)
    info['UIRequiredDeviceCapabilities'] = ['arm64']
    info['NSAppTransportSecurity'] = {'NSAllowsLocalNetworking': True}
    plist.write_bytes(plistlib.dumps(info))
    script = base64.b64encode(test_script().encode()).decode()
    source = (HERE / 'AppDelegate.swift').read_text().replace('SIMULATOR_SCRIPT', script)
    (app / 'AppDelegate.swift').write_text(source)
    icon = ROOT / 'src/Launcher/Assets/app-icon-1024.png'
    images = app / 'Assets.xcassets'
    shutil.copyfile(icon, images / 'AppIcon.appiconset/AppIcon-512@2x.png')
    for splash in (images / 'Splash.imageset').glob('*.png'):
        shutil.copyfile(icon, splash)


def build(simulator, version, number):
    sdk = 'iphonesimulator' if simulator else 'iphoneos'
    platform = 'iOS Simulator' if simulator else 'iOS'
    args = ['xcodebuild', '-quiet', '-project', 'ios/App/App.xcodeproj', '-scheme', 'App',
            '-configuration', 'Release', '-sdk', sdk, '-destination', 'generic/platform=' + platform,
            '-derivedDataPath', 'derived', 'IPHONEOS_DEPLOYMENT_TARGET=17.0',
            'MARKETING_VERSION=' + version, 'CURRENT_PROJECT_VERSION=' + number]
    if simulator:
        args += ['ONLY_ACTIVE_ARCH=NO', 'ARCHS=arm64']
    else:
        args += ['CODE_SIGNING_ALLOWED=NO', 'CODE_SIGNING_REQUIRED=NO', 'CODE_SIGN_IDENTITY=']
    run(*args, 'build')
    app = OUT / 'derived/Build/Products' / ('Release-' + sdk) / 'App.app'
    info = plistlib.loads((app / 'Info.plist').read_bytes())
    if (info['CFBundleIdentifier'] != IDENTIFIER or info['DTPlatformName'] != sdk
            or sorted(info['UIDeviceFamily']) != [1, 2]):
        raise SystemExit(f'Unexpected target or device families for {sdk}')
    run('lipo', app / info['CFBundleExecutable'], '-verify_arch', 'arm64')
    if not simulator:
        with tempfile.TemporaryDirectory() as tmp:
            payload = Path(tmp) / 'Payload'
            payload.mkdir()
            run('ditto', app, payload / app.name)
            run('ditto', '-c', '-k', '--norsrc', '--keepParent', payload, IPA)
        verify(IPA)
        digest = hashlib.sha256(IPA.read_bytes()).hexdigest()
        IPA.with_suffix('.ipa.sha256').write_text(f'{digest}  {IPA.name}\n')


def verify(path):
    with zipfile.ZipFile(path) as archive:
        root = 'Payload/App.app/'
        names = set(archive.namelist())
        info = plistlib.loads(archive.read(root + 'Info.plist'))
        executable = root + info['CFBundleExecutable']
        if (archive.testzip() or info['DTPlatformName'] != 'iphoneos'
                or info['CFBundleIdentifier'] != IDENTIFIER or sorted(info['UIDeviceFamily']) != [1, 2]
                or not archive.getinfo(executable).external_attr >> 16 & 0o111
                or root + 'embedded.mobileprovision' in names or root + '_CodeSignature/CodeResources' in names):
            raise SystemExit('Invalid unsigned device IPA')
        for asset in ['index.html', '_framework/blazor.webassembly.js', 'runtime/Board.wasm',
                      'board-worker.js', 'art.json', 'offline.js', 'bridge.js']:
            if not archive.getinfo(root + 'public/' + asset).file_size:
                raise SystemExit('Missing ' + asset)
        if json.loads(archive.read(root + 'public/art.json'))['bundled']:
            raise SystemExit('Unexpected bundled art')
        print('Verified iPhone and iPad device IPA', info['CFBundleShortVersionString'])


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--stage-only', action='store_true')
    parser.add_argument('--verify', type=Path)
    parser.add_argument('--version', default='0.1.0')
    parser.add_argument('--number', default='1')
    args = parser.parse_args()
    if args.verify:
        verify(args.verify)
    else:
        if not re.fullmatch(r'\d+\.\d+\.\d+', args.version) or not args.number.isdigit():
            parser.error('Expected a numeric major.minor.patch version and integer build number')
        stage()
        if not args.stage_only:
            build(False, args.version, args.number)
            build(True, args.version, args.number)
