#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
node scripts/prepare-host-client.mjs
python3 scripts/build-client.py
project=experiments/wasm/Board/Board.csproj
./scripts/dotnet.sh restore "$project" --source https://api.nuget.org/v3/index.json --locked-mode -m:1
./scripts/dotnet.sh publish "$project" -c Release --no-restore -m:1
node experiments/wasm/stage-board.mjs "$@"
