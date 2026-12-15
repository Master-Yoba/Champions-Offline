#!/usr/bin/env bash
set -euo pipefail
package_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
if [[ "${1:-}" == --help ]]; then
  echo 'Usage: ./play.sh [--port 4174] [--bind 127.0.0.1] [--data-dir PATH] [--no-marvelcdb]'
  echo 'Default: local-only on http://127.0.0.1:4174/?ui=v2. Use --bind 0.0.0.0 for LAN access.'
  echo 'Saves: $MC_DATA_DIR or ${XDG_STATE_HOME:-$HOME/.local/state}/champions-offline'
  exit 0
fi
for arg in "$@"; do
  case "$arg" in --fixtures|--board-demo|--engine|--play|--root|--sandbox) echo "Unsupported packaged option: $arg" >&2; exit 2;; esac
done
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_EnableDiagnostics=0
export ASPNETCORE_ENVIRONMENT=Production
port="${PORT:-4174}"
bind="${MC_BIND:-127.0.0.1}"
save_directory="${MC_DATA_DIR:-${XDG_STATE_HOME:-$HOME/.local/state}/champions-offline}"
client_args=()
if [[ -f "$package_root/.local/rebuilt-client/build.json" ]]; then client_args+=(--rebuilt-client); fi
echo "Marvel Champions: Offline Edition — http://127.0.0.1:${port}/?ui=v2 (stop with Ctrl-C)"
exec "$package_root/app/Host" --root "$package_root" --play --port "$port" --bind "$bind" --data-dir "$save_directory" "${client_args[@]}" "$@"
