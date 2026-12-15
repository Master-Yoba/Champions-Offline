#!/usr/bin/env bash
set -euo pipefail
package_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
if [[ "${1:-}" == --help ]]; then
  echo 'Usage: ./play.sh [--port 4173] [--bind 0.0.0.0] [--data-dir PATH] [--engine-seed NUMBER]'
  echo 'Default: LAN access on port 4173. Use --bind 127.0.0.1 for this machine only.'
  echo 'Saves: $MC_DATA_DIR or ${XDG_STATE_HOME:-$HOME/.local/state}/marvel-champions-local'
  echo 'Imported decks: the decks/ folder inside the save directory.'
  echo 'Internet: only MarvelCDB deck import by ID/URL; --no-marvelcdb turns it off.'
  exit 0
fi
for arg in "$@"; do
  case "$arg" in --fixtures|--board-demo|--engine|--play|--root|--sandbox) echo "Unsupported packaged option: $arg" >&2; exit 2;; esac
done
export DOTNET_ROOT="$package_root/runtime"
export DOTNET_MULTILEVEL_LOOKUP=0
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_EnableDiagnostics=0
export ASPNETCORE_ENVIRONMENT=Production
save_directory="${MC_DATA_DIR:-${XDG_STATE_HOME:-$HOME/.local/state}/marvel-champions-local}"
client_args=()
if [[ -f "$package_root/.local/rebuilt-client/build.json" ]]; then client_args+=(--rebuilt-client); fi
echo "Marvel Champions local — stop with Ctrl-C"
exec "$DOTNET_ROOT/dotnet" "$package_root/app/Host.dll" --root "$package_root" --play --port "${PORT:-4173}" --bind "${MC_BIND:-0.0.0.0}" --data-dir "$save_directory" "${client_args[@]}" "$@"
