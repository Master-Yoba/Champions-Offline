#!/usr/bin/env python3
"""Download or extract the card-assets zip into assets/mvp/ and verify every file hash."""
import argparse
import hashlib
import json
import sys
import urllib.request
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def verify_art() -> int:
    art_map = ROOT / 'assets/mvp/asset-map.json'
    if not art_map.exists():
        raise SystemExit('assets/mvp/asset-map.json not found')
    rows = json.loads(art_map.read_text())['resources']
    for row in rows:
        p = ROOT / row['path']
        if not p.exists():
            raise SystemExit(f'Missing art file: {row["path"]}')
        data = p.read_bytes()
        if len(data) != row['bytes'] or hashlib.sha256(data).hexdigest() != row['sha256']:
            raise SystemExit(f'Hash mismatch: {row["path"]}')
    return len(rows)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--url', help='Direct URL to champions-offline-card-assets-*.zip on GitHub Releases')
    parser.add_argument('--archive', help='Path to a locally downloaded card-assets zip')
    parser.add_argument('--verify-only', action='store_true', help='Only verify already extracted art')
    args = parser.parse_args()

    if args.verify_only:
        count = verify_art()
        print(f'Verified {count} card art assets.')
        return

    if not args.url and not args.archive:
        parser.error('Provide --url <release-asset-url> or --archive <local.zip>')

    if args.archive:
        zip_path = Path(args.archive).resolve()
    else:
        tmp_dir = ROOT / '.local'
        tmp_dir.mkdir(parents=True, exist_ok=True)
        zip_path = tmp_dir / 'card-assets.zip'
        print(f'Downloading {args.url} -> {zip_path} ...', flush=True)
        urllib.request.urlretrieve(args.url, zip_path)

    with zipfile.ZipFile(zip_path, 'r') as zf:
        for member in zf.namelist():
            if not member.startswith('assets/mvp/') or '..' in Path(member).parts:
                raise SystemExit(f'Refusing unsafe zip member: {member}')
        existing_map = (ROOT / 'assets/mvp/asset-map.json').exists()
        for info in zf.infolist():
            if info.is_dir():
                continue
            if existing_map and info.filename == 'assets/mvp/asset-map.json':
                continue
            zf.extract(info, ROOT)

    count = verify_art()
    print(f'Extracted and verified {count} card art assets into assets/mvp/.')


if __name__ == '__main__':
    main()
