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
# Keep the generated Capacitor project disposable and version the packaged app.
python3 - <<'VERSION'
from pathlib import Path
import re
gradle = Path('app/build.gradle')
text = gradle.read_text()
for field, value in [('versionCode', '6'), ('versionName', '"0.3.3"')]:
    text, count = re.subn(r'(?m)^([ \t]*' + field + r')[ \t]+.*$', r'\g<1> ' + value, text)
    if count != 1:
        raise SystemExit('Unexpected Android template for ' + field)
gradle.write_text(text)
VERSION
if [[ ${1:-} == --stage-only ]]; then exit 0; fi
./gradlew --no-daemon assembleDebug
unzip -Z1 app/build/outputs/apk/debug/app-debug.apk > apk-files.txt
for asset in _framework/blazor.webassembly.js runtime/Board.wasm board-worker.js art.json; do
  grep -Fx "assets/public/$asset" apk-files.txt
done
