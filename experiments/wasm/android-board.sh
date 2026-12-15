#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
test -s ../../.local/wasm-board/art.json || { echo "Run build-board.sh first" >&2; exit 1; }
mkdir -p dist/mobile
cp package.json dist/mobile/
cat > dist/mobile/capacitor.config.json <<'JSON'
{
  "appId": "org.championsoffline.board",
  "appName": "Champions Offline",
  "webDir": "www",
  "server": { "androidScheme": "https" },
  "android": { "adjustMarginsForEdgeToEdge": "auto" }
}
JSON
node -e "const fs=require('node:fs'); fs.rmSync('dist/mobile/www',{recursive:true,force:true}); fs.cpSync('../../.local/wasm-board','dist/mobile/www',{recursive:true})"
cd dist/mobile
if [[ -d android ]]; then
  ../../node_modules/.bin/cap sync android
else
  ../../node_modules/.bin/cap add android
fi
cd android
if [[ ${1:-} == --stage-only ]]; then exit 0; fi
./gradlew --no-daemon assembleDebug
unzip -Z1 app/build/outputs/apk/debug/app-debug.apk > apk-files.txt
for asset in _framework/blazor.webassembly.js runtime/Board.wasm board-worker.js art.json; do
  grep -Fx "assets/public/$asset" apk-files.txt
done
