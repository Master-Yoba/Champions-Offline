#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
probe=experiments/wasm
dotnet=./scripts/dotnet.sh
"$dotnet" restore "$probe/Browser/Browser.csproj" --source https://api.nuget.org/v3/index.json --locked-mode -m:1
"$dotnet" publish "$probe/Browser/Browser.csproj" -c Release --no-restore -m:1
"$dotnet" restore "$probe/Native/Native.csproj" --locked-mode -m:1
"$dotnet" build "$probe/Native/Native.csproj" -c Release --no-restore -m:1
node "$probe/stage.mjs"
"$dotnet" "$probe/Native/bin/Release/net10.0/Native.dll" . > "$probe/dist/native.json"
