#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
test -s dist/native.json || { echo "Run build.sh first" >&2; exit 1; }
if [[ ! -d android ]]; then
    node_modules/.bin/cap add android
else
    node_modules/.bin/cap sync android
fi
cd android
./gradlew --no-daemon assembleDebug
