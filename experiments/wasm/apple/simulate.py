"""Run the same arm64 simulator app on both iPhone and iPad and force a cold restart."""
import json
from pathlib import Path
import subprocess
import time
from build import IDENTIFIER, OUT

APP = OUT / 'derived/Build/Products/Release-iphonesimulator/App.app'
REPORTS = OUT / 'reports'


def sim(*args, check=True):
    return subprocess.run(['xcrun', 'simctl', *args], check=check, stdout=subprocess.PIPE,
                          text=True, timeout=240).stdout.strip()


def find_devices():
    runtimes = json.loads(sim('list', 'devices', 'available', '-j'))['devices']
    versions = [key for key in runtimes if '.iOS-' in key]
    for key in sorted(versions, key=lambda k: tuple(map(int, k.split('.iOS-')[1].split('-'))), reverse=True):
        candidates = runtimes[key]
        selected = {}
        for family in ['iPhone', 'iPad']:
            device = next((item for item in candidates if item['name'].startswith(family)), None)
            if device:
                selected[family] = device
        if len(selected) == 2:
            print(key, selected['iPhone']['name'], selected['iPad']['name'], flush=True)
            return selected
    raise SystemExit('Install an iOS simulator runtime with both iPhone and iPad devices.')


def exercise(family, device):
    udid = device['udid']
    try:
        sim('bootstatus', udid, '-b')
        sim('install', udid, APP)
        container = Path(sim('get_app_container', udid, IDENTIFIER, 'data'))
        report = container / 'Documents/board-test.txt'
        for expected in ['created', 'restored']:
            report.unlink(missing_ok=True)
            sim('launch', udid, IDENTIFIER, '--self-test')
            deadline = time.monotonic() + 180
            previous = ''
            while time.monotonic() < deadline:
                value = report.read_text() if report.exists() else 'starting'
                if value != previous:
                    print(family, value, flush=True)
                    previous = value
                if value == expected:
                    break
                if not value.startswith('running ') and value != 'starting':
                    raise RuntimeError(value)
                time.sleep(1)
            else:
                raise TimeoutError(f'{family} expected {expected}, last status {previous}')
            sim('terminate', udid, IDENTIFIER)
    except Exception:
        REPORTS.mkdir(exist_ok=True)
        sim('io', udid, 'screenshot', REPORTS / (family + '.png'), check=False)
        log = sim('spawn', udid, 'log', 'show', '--last', '4m', '--predicate', 'process == "App"', check=False)
        (REPORTS / (family + '.log')).write_text(log)
        print(log[-2500:])
        raise
    finally:
        sim('shutdown', udid, check=False)


if __name__ == '__main__':
    for family, device in find_devices().items():
        exercise(family, device)
