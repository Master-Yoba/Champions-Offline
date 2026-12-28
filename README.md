# Marvel Champions: Offline Edition

<div align="center">

[![Latest release](https://img.shields.io/github/v/release/Master-Yoba/Champions-Offline?style=flat-square&label=release)](https://github.com/Master-Yoba/Champions-Offline/releases/latest)
[![CI](https://img.shields.io/github/actions/workflow/status/Master-Yoba/Champions-Offline/ci.yml?branch=main&style=flat-square&label=CI)](https://github.com/Master-Yoba/Champions-Offline/actions/workflows/ci.yml)
[![Total downloads](https://img.shields.io/github/downloads/Master-Yoba/Champions-Offline/total?style=flat-square)](https://github.com/Master-Yoba/Champions-Offline/releases)
[![GitHub stars](https://img.shields.io/github/stars/Master-Yoba/Champions-Offline?style=flat-square)](https://github.com/Master-Yoba/Champions-Offline/stargazers)

[![Windows](https://img.shields.io/badge/Windows-0078D6?style=flat-square&logo=windows&logoColor=white)](#choose-a-download)
[![macOS](https://img.shields.io/badge/macOS-000000?style=flat-square&logo=apple&logoColor=white)](#choose-a-download)
[![Linux](https://img.shields.io/badge/Linux-FCC624?style=flat-square&logo=linux&logoColor=black)](#choose-a-download)
[![Android](https://img.shields.io/badge/Android-3DDC84?style=flat-square&logo=android&logoColor=white)](#choose-a-download)
[![iOS + iPadOS](https://img.shields.io/badge/iOS%20%2B%20iPadOS-484f58?style=flat-square&logo=apple&logoColor=white)](#choose-a-download)
[![Web / PWA](https://img.shields.io/badge/Web%20%2F%20PWA-6741b5?style=flat-square)](#choose-a-download)

</div>

A local, offline way to play *Marvel Champions: The Card Game* solo or multi-handed (2–4 heroes at one screen, with optional computer-controlled bot teammates) in your browser. A C# rules engine runs locally on your machine with automatic saves, 32-step undo, local profiles, deck builder, Endeavor mode, game history, Classic and Arena table layouts, villain-phase playback, and Russian UI/card-text localization.

**Playable content** includes 63 heroes from Core through cooperative Civil War (4,002 supported cards), 57 scenarios (Standard I/II/III and Expert I/II), 122 regular modular sets, and 9 full campaigns (The Rise of Red Skull, The Galaxy's Most Wanted, The Mad Titan's Shadow, Sinister Motives, Mutant Genesis, MojoMania, NeXt Evolution, Age of Apocalypse, and Agents of S.H.I.E.L.D.). See [docs/supported-content.md](docs/supported-content.md).

## Choose a download

Get the app from the [latest release](https://github.com/Master-Yoba/Champions-Offline/releases/latest). Each download has a matching SHA-256 file. Card images are a separate [one-time ZIP download](https://github.com/Master-Yoba/Champions-Offline/releases/tag/assets-v2).

**Choose the desktop launcher for LAN play.** It runs the game on one computer and opens the board in a browser. Other devices can connect to that computer and use its profiles. Choose a **standalone build** to keep the game and saves on each device. Standalone builds use WebAssembly and are experimental.

| Platform | Desktop launcher with LAN hosting | Standalone offline app |
| --- | --- | --- |
| Windows x64 | `champions-offline-v…-win-x64.zip` | `champions-desktop-win-x64.zip` (WebView2) |
| Linux x64 | `champions-offline-v…-linux-x64.tar.gz` | `champions-desktop-linux-amd64.deb` (WebKitGTK) |
| macOS, Intel and Apple Silicon | `champions-offline-v…-macos-universal.dmg` | `champions-desktop-universal.dmg` (macOS 13+) |
| Android | Connect in a browser | `champions-offline-android-debug.apk` |
| iPhone and iPad | Connect in a browser | `champions-offline-ios-unsigned.ipa` (iOS or iPadOS 17+) |
| Browser | Open the launcher's address | `champions-web.zip` (self-hosted PWA) |

### Desktop launcher

1. Extract the archive and run `ChampionsOffline.exe` on Windows or `./ChampionsOffline` on Linux. On macOS, drag `Marvel Champions Offline Edition.app` to Applications. The Mac app is unnotarized.
2. Select **Download Card Assets** or use **Import Assets Zip...** with the card ZIP.
3. For other devices on your trusted network, enable **Allow LAN access**. Click **Start Game** and keep the host running while you play.

The command-line launchers (`play.bat` and `./play.sh`) accept `--bind 0.0.0.0` for LAN access and `--data-dir <path>` for custom save storage.

### Standalone apps and browser

- **Desktop** — Extract the Windows ZIP, install the Debian package, or copy the app from the universal DMG.
- **Android** — Install the debug APK. Signing keys can change between builds and prevent in-place updates. Uninstalling clears local saves.
- **iPhone and iPad** — Sign the IPA with your own Apple account using a sideloading tool. Keep the same signing identity and bundle ID for updates.
- **Browser** — Extract the web ZIP and serve its contents at the root of a dedicated HTTPS origin. For local testing, run `python3 -m http.server 8080 --bind 127.0.0.1` in the extracted site and open `http://127.0.0.1:8080/`. Keep the same origin to retain saves.

In each app, select **Offline → Install or repair card art** and choose the downloaded ZIP without extracting it. On iOS, save the ZIP to Files first. Profiles stay on each device and do not sync with the LAN host. Use **Portable profile backup** before changing installations or clearing storage. Keep backups private. They exclude artwork.

See the [standalone build and hosting guide](experiments/wasm/README.md) for platform requirements, tests and offline storage details. Mobile builds have passed emulator or simulator tests. Full-size art imports and memory use on physical devices still need verification.

## Build from Source / Self-Host

Requires .NET 10 SDK (see `global.json`), Node 24, and Python 3:

```sh
npm ci
python3 scripts/fetch-assets.py --url <card-assets-zip-url>   # or --archive /path/to/card-assets.zip
python3 scripts/build-client.py
node scripts/prepare-host-client.mjs
dotnet run --project src/Host/Host.csproj -c Release -- --root . --play --rebuilt-client --port 4174
```

## Attribution & Licensing

- **Original engine, host, adapter, scripts, and tests:** GNU AGPL-3.0 (see [LICENSE](LICENSE) and [NOTICE](NOTICE)).
- **Browser client (`src/Client/`, `vendor/client/`):** Recovered from the Marvel Simulator browser client; **not** covered by AGPL-3.0 (no license granted; see [src/Client/NOTICE](src/Client/NOTICE)).
- **Game & cards:** © Marvel and Fantasy Flight Games. Unofficial fan project.
