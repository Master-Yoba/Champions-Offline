#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
node scripts/prepare-host-client.mjs
./scripts/dotnet.sh restore src/Host/Host.csproj --locked-mode --nologo
./scripts/dotnet.sh build src/Host/Host.csproj --configuration Debug --no-restore --nologo --maxcpucount:1
