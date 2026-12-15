# Marvel Champions: Offline Edition

A local, offline way to play *Marvel Champions: The Card Game* solo or multi-handed (2–4 heroes at one screen) in your browser. A C# rules engine runs locally on your machine with automatic saves, 32-step undo, local profiles, deck builder, game history, Classic and Arena table layouts, and villain-phase playback.

**Playable content:** 37 heroes from Core through Mutant Genesis (2,238 supported cards), 33 scenarios (Standard & Expert I/II), 58 modular sets, and 5 full campaigns (The Rise of Red Skull, The Galaxy's Most Wanted, The Mad Titan's Shadow, Sinister Motives, and Mutant Genesis). See [docs/supported-content.md](docs/supported-content.md).

## Play Offline (Prebuilt Releases)

Ready-to-play self-contained builds for **Windows (x64)**, **Linux (x64)**, and **macOS (Apple Silicon & Intel)** are published under [GitHub Releases](https://github.com/Master-Yoba/Champions-Offline/releases) — no .NET SDK or Node required:

1. Download the release for your OS (`win-x64.zip`, `linux-x64.tar.gz`, or `macos-universal.dmg` for Apple Silicon and Intel Macs).
2. Launch **Marvel Champions: Offline Edition** (`ChampionsOffline.exe` on Windows, `./ChampionsOffline` on Linux, or drag `Marvel Champions Offline Edition.app` to Applications on macOS) — click **Download Card Assets** (or manually download `champions-offline-card-assets-v1.zip` from [assets-v1](https://github.com/Master-Yoba/Champions-Offline/releases/tag/assets-v1) and use **Import Assets Zip...**), optionally enable **Allow LAN access**, and click **Start Game**.
   - On macOS (unsigned app), clear quarantine once after copying to Applications:
     ```sh
     xattr -cr "/Applications/Marvel Champions Offline Edition.app"
     ```
   - CLI launchers (`play.bat` / `./play.sh`) are also included.

Pass `--bind 0.0.0.0` to play from another device on your LAN, or `--data-dir <path>` to choose the save directory.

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
