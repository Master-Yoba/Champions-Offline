#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
experiments/wasm/build-board.sh
node experiments/wasm/node_modules/@tauri-apps/cli/tauri.js icon src/Launcher/Assets/app-icon-1024.png --output .local/web-icons -p 192 -p 512
node experiments/wasm/stage-web.mjs
python3 -m zipfile -c .local/champions-web.zip .local/wasm-web/*
