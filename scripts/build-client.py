#!/usr/bin/env python3
"""Compile recovered application sources against the pinned browser runtime, offline."""
import base64
import hashlib
import json
import os
import shutil
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SNAPSHOT = 'client-ab4d4c34a009b9b3'


def dotnet_cmd():
    if os.name != 'nt' and (ROOT / '.cache/dotnet/dotnet').exists():
        return str(ROOT / 'scripts/dotnet.sh')
    return 'dotnet'


def sha(data):
    return hashlib.sha256(data).hexdigest()


def sri(data):
    return 'sha256-' + base64.b64encode(hashlib.sha256(data).digest()).decode()


def main():
    current = json.loads((ROOT / 'vendor/client/current.json').read_text())
    if current['snapshotId'] != SNAPSHOT:
        raise SystemExit('Recovered sources require snapshot ' + SNAPSHOT)
    frozen = ROOT / 'vendor/client' / SNAPSHOT
    snapshot_bytes = (frozen / 'snapshot.json').read_bytes()
    for row in json.loads(snapshot_bytes)['resources']:
        if sha((frozen / row['path']).read_bytes()) != row['sha256']:
            raise SystemExit('Pinned client hash mismatch: ' + row['path'])
    project = 'src/Client/Client/Client.csproj'
    dotnet = dotnet_cmd()
    subprocess.run([dotnet, 'restore', project, '--locked-mode', '--nologo'], cwd=ROOT, check=True)
    subprocess.run([dotnet, 'build', project, '-c', 'Release', '--no-restore',
                    '--nologo', '--maxcpucount:1'], cwd=ROOT, check=True)
    destination = ROOT / '.local/rebuilt-client'
    stage = ROOT / '.local/rebuilt-client-staging'
    if stage.exists():
        shutil.rmtree(stage)
    (stage / '_framework').mkdir(parents=True)
    boot = json.loads((frozen / '_framework/blazor.boot.json').read_bytes())
    resources = boot['resources']
    replacements = []
    for assembly in ('Shared', 'Client'):
        for extension, section in (('dll', 'assembly'), ('pdb', 'pdb')):
            name = f'MarvelChampions.Web.{assembly}.{extension}'
            data = (ROOT / 'src/Client' / assembly / 'bin/Release/net9.0' / name).read_bytes()
            old = next(k for k, v in resources['fingerprinting'].items() if v == name)
            new = name[:-len(extension)-1] + '.' + sha(data)[:12] + '.' + extension
            del resources['fingerprinting'][old]
            del resources[section][old]
            resources['fingerprinting'][new] = name
            resources[section][new] = sri(data)
            relative = '_framework/' + new
            (stage / relative).write_bytes(data)
            replacements.append({'path': relative, 'replaces': '_framework/' + old, 'sha256': sha(data)})
    del resources['hash']
    resources['hash'] = sri(json.dumps(resources, sort_keys=True, separators=(',', ':')).encode())
    data = (json.dumps(boot, indent=2) + '\n').encode()
    (stage / '_framework/blazor.boot.json').write_bytes(data)
    replacements.append({'path': '_framework/blazor.boot.json', 'replaces': '_framework/blazor.boot.json', 'sha256': sha(data)})
    sources = {}
    for p in sorted((ROOT / 'src/Client').rglob('*')):
        if p.is_file() and not {'bin', 'obj'} & set(p.relative_to(ROOT / 'src/Client').parts):
            sources[p.relative_to(ROOT).as_posix()] = sha(p.read_bytes())
    for relative in ('scripts/build-client.py', 'scripts/dotnet.sh', 'global.json', 'Directory.Build.props', 'NuGet.Config'):
        sources[relative] = sha((ROOT / relative).read_bytes())
    manifest = {'schemaVersion': 1, 'snapshotId': SNAPSHOT, 'snapshotManifestSha256': sha(snapshot_bytes),
                'sdkVersion': json.loads((ROOT / 'global.json').read_text())['sdk']['version'],
                'sources': sources, 'resources': replacements}
    (stage / 'build.json').write_text(json.dumps(manifest, indent=2) + '\n')
    if destination.exists():
        shutil.rmtree(destination)
    stage.rename(destination)
    print('Rebuilt Client + Shared: .local/rebuilt-client (frozen runtime and static assets retained)')


if __name__ == '__main__':
    main()
