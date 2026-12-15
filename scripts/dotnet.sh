#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
export DOTNET_CLI_HOME="$PWD/.cache/dotnet-cli"
export NUGET_PACKAGES="$PWD/.cache/nuget-packages"
if [[ -x "$PWD/.cache/dotnet/dotnet" ]]; then
  export DOTNET_ROOT="$PWD/.cache/dotnet"
  exec "$DOTNET_ROOT/dotnet" "$@"
elif command -v dotnet >/dev/null; then
  exec dotnet "$@"
else
  echo 'Pinned .NET SDK missing. Run: python3 scripts/install-dotnet.py' >&2
  exit 1
fi
