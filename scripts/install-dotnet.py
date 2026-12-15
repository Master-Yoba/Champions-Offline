#!/usr/bin/env python3
"""Install the repository-pinned SDK into .cache/dotnet; verify Microsoft's SHA-512.

A newer pin installs beside the SDKs already there. Files are moved in with atomic renames,
so hosts still running on the previous runtime keep working until they restart.
"""
import hashlib,json,os,platform,tarfile,tempfile
from pathlib import Path
from urllib.request import urlopen
ROOT=Path(__file__).resolve().parents[1]
version=json.loads((ROOT/'global.json').read_text())['sdk']['version']
os_name={'Linux':'linux','Darwin':'osx'}.get(platform.system())
arch={'x86_64':'x64','aarch64':'arm64','arm64':'arm64'}.get(platform.machine())
if not os_name or not arch: raise SystemExit('Use an official .NET installation for this platform')
rid=f'{os_name}-{arch}'
cache=ROOT/'.cache';cache.mkdir(exist_ok=True)
destination=cache/'dotnet'
if (destination/'sdk'/version).exists(): raise SystemExit(f'SDK {version} is already installed in {destination}')
metadata_url=f'https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/{".".join(version.split(".")[:2])}/releases.json'
with urlopen(metadata_url,timeout=60) as response: metadata=json.load(response)
sdk=next(s for release in metadata['releases'] for s in release.get('sdks',[release['sdk']]) if s['version']==version)
entry=next(f for f in sdk['files'] if f['rid']==rid and f['name'].endswith('.tar.gz'))
archive=cache/f'dotnet-sdk-{version}-{rid}.tar.gz'
if not archive.exists():
 print(f'Downloading SDK {version} ({rid})',flush=True)
 with urlopen(entry['url'],timeout=120) as response, archive.open('wb') as output:
  while chunk:=response.read(1024*1024): output.write(chunk)
if hashlib.file_digest(archive.open('rb'),'sha512').hexdigest().lower()!=entry['hash'].lower():
 raise SystemExit(f'SDK hash mismatch. Remove {archive} before retrying.')
destination.mkdir(exist_ok=True)
with tempfile.TemporaryDirectory(dir=cache) as staging:
 with tarfile.open(archive) as package: package.extractall(staging,filter='data')
 for source in sorted(Path(staging).rglob('*')):
  if source.is_dir(): continue
  target=destination/source.relative_to(staging);target.parent.mkdir(parents=True,exist_ok=True)
  os.replace(source,target)
(destination/'installation.json').write_text(json.dumps({'sdkVersion':version,'runtimeVersion':sdk['runtime-version'],'rid':rid,'url':entry['url'],'sha512':entry['hash'],'metadataUrl':metadata_url},indent=2)+'\n')
print(f'Installed verified SDK {version} (runtime {sdk["runtime-version"]}) to {destination}')
