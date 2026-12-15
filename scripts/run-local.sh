#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
for arg in "$@"; do
  if [[ "$arg" == --fixtures || "$arg" == --board-demo || "$arg" == --engine ]]; then
    export ASPNETCORE_ENVIRONMENT="${ASPNETCORE_ENVIRONMENT:-Development}"
  fi
done
./scripts/build-host.sh
exec ./scripts/dotnet.sh src/Host/bin/Debug/net10.0/Host.dll --root "$PWD" --port "${PORT:-4173}" "$@"
