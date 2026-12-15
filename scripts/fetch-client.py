#!/usr/bin/env python3
"""Capture public static assets only. No gameplay endpoints or browser sessions.

The boot file and all unhashed resources are rechecked before publication. Vendor
bytes are never patched. A failed capture remains in .staging for diagnostics.
"""
import argparse
import base64
import hashlib
import json
import re
import shutil
from datetime import datetime, timezone
from pathlib import Path
from urllib.parse import urljoin, urlsplit, unquote
from urllib.request import Request, urlopen
from urllib.error import HTTPError

ROOT = Path(__file__).resolve().parents[1]
ORIGIN = ''
EXT = r'(?:css|js|json|webmanifest|woff2?|ttf|otf|png|jpe?g|svg|webp|ico|mp3|wav|ogg|wasm|dll|pdb)'

def digest(data):
    return hashlib.sha256(data).hexdigest()

def get(url):
    with urlopen(Request(url, headers={'User-Agent': 'MarvelLocalSnapshot/1.0', 'Accept-Encoding': 'identity'}), timeout=60) as r:
        data = r.read()
        if 'text/html' in r.headers.get('Content-Type', '') and not urlsplit(url).path.endswith(('.html', '/')):
            raise ValueError(f'HTML fallback for asset: {url}')
        return data, r.headers.get('Content-Type', '')

def references(data, url):
    if not urlsplit(url).path.endswith(('.html', '.css', '.js', '.webmanifest')):
        return []
    text = data.decode('utf-8')
    refs = re.findall(r'''["']([^"'<>\s]+\.''' + EXT + r'''(?:\?[^"'<>\s]*)?)["']''', text)
    refs += re.findall(r'url\(\s*["\']?([^\s)"\']+)', text)
    return [urljoin(ORIGIN if ref.startswith('_framework/') else url, ref) for ref in refs if not ref.startswith(('data:', '#')) and '${' not in ref]

def verify(folder):
    manifest = json.loads((folder / 'snapshot.json').read_text())
    paths = [r['path'] for r in manifest['resources']]
    if len(paths) != len(set(paths)):
        raise ValueError('Duplicate resource paths')
    for row in manifest['resources']:
        if Path(row['path']).is_absolute() or '..' in Path(row['path']).parts:
            raise ValueError('Unsafe resource path')
        data = (folder / row['path']).read_bytes()
        if digest(data) != row['sha256'] or len(data) != row['bytes']:
            raise ValueError(f'Corrupt asset: {row["path"]}')
        if row.get('integrity') and 'sha256-' + base64.b64encode(hashlib.sha256(data).digest()).decode() != row['integrity']:
            raise ValueError(f'Boot integrity mismatch: {row["path"]}')
    boot_bytes = (folder / '_framework/blazor.boot.json').read_bytes()
    if digest(boot_bytes) != manifest['bootSha256']:
        raise ValueError('Pinned boot manifest mismatch')
    boot = json.loads(boot_bytes)
    resources = {r['path']: r for r in manifest['resources']}
    def required(group, prefix='_framework/'):
        for name, value in group.items():
            if isinstance(value, dict):
                required(value, prefix + name + '/' if name.endswith(('-US', '-GB')) else prefix)
            elif isinstance(value, str) and value.startswith('sha256-'):
                if resources.get(prefix + name, {}).get('integrity') != value:
                    raise ValueError(f'Missing boot resource: {prefix + name}')
    for key, value in boot['resources'].items():
        if key not in ['fingerprinting', 'hash'] and isinstance(value, dict):
            required(value)
    print(f'Verified {len(manifest["resources"])} resources in {folder}')

def capture(resume=False):
    boot_url = ORIGIN + '_framework/blazor.boot.json'
    boot_bytes, _ = get(boot_url)
    boot = json.loads(boot_bytes)
    stage = ROOT / 'vendor/client/.staging'
    if stage.exists() and not resume:
        raise SystemExit('A staging capture exists. Inspect and move it aside before retrying.')
    stage.mkdir(parents=True, exist_ok=True)
    previous_boot = stage / '_framework/blazor.boot.json'
    if previous_boot.exists() and previous_boot.read_bytes() != boot_bytes:
        raise ValueError('Staged deployment differs; move staging aside and start fresh')
    queue = [(ORIGIN + p, None) for p in ['index.html', '_framework/blazor.boot.json', '_framework/blazor.webassembly.js', '_framework/dotnet.js', 'manifest.webmanifest', 'service-worker.js', 'offline.html', 'data/vt-challenges.json']]
    def walk(group, prefix='_framework/'):
        for name, value in group.items():
            if isinstance(value, dict):
                walk(value, prefix + name + '/' if name.endswith(('-US', '-GB')) else prefix)
            elif isinstance(value, str) and value.startswith('sha256-'):
                queue.append((urljoin(ORIGIN, prefix + name), value))
    for group, value in boot['resources'].items():
        if group not in ['fingerprinting', 'hash'] and isinstance(value, dict):
            walk(value)
    for config in boot.get('config', boot.get('appsettings', [])):
        queue.append((urljoin(ORIGIN, config), None))
    rows, seen, excluded, unresolved = [], set(), set(), []
    while queue:
        url, integrity = queue.pop(0)
        url = url.split('#')[0]
        if url in seen:
            continue
        parts = urlsplit(url)
        if parts.scheme not in ('https', 'http') or '/api/' in parts.path:
            continue
        if parts.netloc != urlsplit(ORIGIN).netloc:
            excluded.add(url)
            continue
        path = unquote(parts.path).lstrip('/')
        if '..' in Path(path).parts:
            raise ValueError(path)
        target = stage / path
        # Only boot-hashed bytes can be safely reused after an interrupted fetch.
        if resume and integrity and target.exists():
            data, mime = target.read_bytes(), 'application/octet-stream'
        else:
            try:
                data, mime = get(url)
            except HTTPError as error:
                if error.code != 404 or integrity or path in ['index.html', '_framework/blazor.boot.json', '_framework/blazor.webassembly.js', '_framework/dotnet.js']:
                    raise RuntimeError(f'Fetch failed: {url}') from error
                unresolved.append(dict(url=url, reason='404 from statically extracted reference; verify browser demand'))
                seen.add(url)
                continue
        if integrity and 'sha256-' + base64.b64encode(hashlib.sha256(data).digest()).decode() != integrity:
            raise ValueError(f'Deployment drift / integrity mismatch: {url}')
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(data)
        seen.add(url)
        rows.append(dict(url=url, path=path, bytes=len(data), sha256=digest(data), integrity=integrity, contentType=mime))
        queue.extend((ref, None) for ref in references(data, url))
        if len(rows) % 25 == 0:
            print(f'Captured {len(rows)} assets', flush=True)
    for row in rows:
        if not row['integrity'] and digest(get(row['url'])[0]) != row['sha256']:
            raise ValueError(f'Deployment drift: {row["url"]}')
    if get(boot_url)[0] != boot_bytes:
        raise ValueError('Boot manifest changed during capture')
    snapshot_id = 'client-' + digest(json.dumps([(r['path'], r['sha256']) for r in rows], sort_keys=True).encode())[:16]
    manifest = dict(schemaVersion=1, snapshotId=snapshot_id, origin=ORIGIN, capturedAtUtc=datetime.now(timezone.utc).isoformat(), bootSha256=digest(boot_bytes), resources=rows, externalReferences=sorted(excluded), unresolvedReferences=unresolved)
    (stage / 'snapshot.json').write_text(json.dumps(manifest, indent=2) + '\n')
    verify(stage)
    dest = stage.parent / snapshot_id
    if dest.exists():
        raise ValueError(f'Snapshot already exists: {dest}; never overwrite it')
    stage.rename(dest)
    (dest.parent / 'current.json').write_text(json.dumps({'snapshotId': snapshot_id}, indent=2) + '\n')
    print(dest)

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify', type=Path)
    parser.add_argument('--resume', action='store_true', help='Reuse boot-hashed staged files; re-fetch and recheck all other resources')
    args = parser.parse_args()
    verify(args.verify) if args.verify else capture(args.resume)
