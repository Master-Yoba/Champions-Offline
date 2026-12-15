# Champions Engine Lab

A standalone feasibility build for running the existing .NET 10 rules engine in a browser worker and in a Capacitor Android WebView. The worker loads the complete engine catalog from embedded resources, owns game state, and commits each accepted checkpoint to IndexedDB before updating the display. The app runs without the desktop Host, network services or a card-art download.

This is a test interface for one seeded solo game. It uses the engine fuzzer's candidates, including suggested targets and payments. Some decisions only offer a representative selection. It has one local save slot, independent of desktop profiles. It does not include the Blazor board, account APIs, campaigns, deck builder, Endeavor or multiplayer. The APK uses a debug signing key and a separate application ID.

## Reproduce

From the repository root with the pinned SDK and Node version installed, run

```sh
npm ci --ignore-scripts
npm ci --prefix experiments/wasm --ignore-scripts
experiments/wasm/build.sh
npx playwright install chromium
node experiments/wasm/smoke.mjs
```

The first build needs NuGet access for the browser runtime. The other projects retain their offline restore configuration. To play manually, run `python3 -m http.server 8080 --bind 127.0.0.1 --directory experiments/wasm/dist` and open `http://127.0.0.1:8080`. Keep the same origin to resume.

For Android, install JDK 21, the Android SDK platform 36 and build tools 36.0.0. Run `experiments/wasm/android.sh` after the browser build. Capacitor generates the native project in the ignored android folder. Install the resulting `experiments/wasm/android/app/build/outputs/apk/debug/app-debug.apk` on a test device. Open **Champions Engine Lab** and choose **Check native parity** for the embedded verification.

## Validation

The manually dispatched **WASM engine lab** workflow builds the browser assets and debug APK. It runs the same smoke test in Chromium and a clean Android emulator with airplane mode enabled. The Android test requires a single connected emulator with a fresh install and runs via `node experiments/wasm/smoke.mjs --android`. It force-stops the lab app during the test.

- Keep the opening hand, change form, attack, close, reopen and verify the exact checkpoint. Resolve the remainder of the round through the first player action window of round two.
- Compare the catalog fingerprint, sorted supported IDs, five checkpoint hashes, and the results of two seeded games with the native runner. The existing fuzzer checks checkpoint round trips and invalid commands during those games.
- Inspect `reports/` for the responsive layout and measurements. Times are milliseconds. Command times include projection and checkpoint generation. Total latency also includes IndexedDB commit and worker messaging, before paint. Managed bytes report GC allocations still in the heap and WASM bytes report linear memory capacity. These are separate measures, neither measures device RSS.

Keep the worker's .NET import before the message listener. The SDK distinguishes independent workers from runtime-owned workers during module initialization.

## W2–W5 · Offline Blazor board

The separate board build runs the rebuilt Blazor client on the main thread and the .NET 10 compatibility adapter and rules engine in a module worker. The bridge handles same-origin API requests and the board's JSON SignalR join, leave, state and ping messages in memory. The desktop Host and launcher are unchanged.

From the repository root with the pinned SDK, Python, Node, root npm dependencies and Playwright Chromium installed, run

```sh
experiments/wasm/build-board.sh
node experiments/wasm/board-smoke.mjs
python3 -m http.server 8080 --bind 127.0.0.1 --directory .local/wasm-board
```

Open http://127.0.0.1:8080/?ui=v2 and use **Build one** with a preconstructed deck. Pass `--with-art` to the build to copy an existing local card collection into the static folder. Without it, card images can be missing. Each build replaces the staging folder.

The Chromium test serves static files from disk, rejects escaped API and socket traffic, plays through the mulligan and form change, then checks that an independently issued Undo reaches the board.

### Profiles and recovery

Open **Offline** in the lower left to add or switch local profiles. Each profile has its own games, decks, campaigns and Endeavor progress. These are local slots without passwords. The worker commits the desktop store files to IndexedDB before notifying the board. A second tab with an older revision must reload before writing. Use **Import a desktop game** to copy an individual desktop game JSON into the active profile. It checks the save checksum and game identity and rejects duplicates and discarded games. You can also select an earlier .json.bak file. To test a resumable save, set `BOARD_SAVE` to its path when running the Chromium smoke test. Use **Import Endeavor progress** with the desktop endeavor.json file and select the journey to copy into an empty slot. Import pending mission saves separately. Desktop account credentials are never copied. Removing app data or clearing site storage removes local saves.

### Card images

Use **Get ZIP** in Offline settings to download the original card-assets ZIP from the assets-v1 release. Select the downloaded ZIP under **Install or repair card art**. The app reads the uncompressed archive incrementally and checks the pinned SHA-256 for each image. Verified images are shared across profiles. After interruption or storage eviction, use **Verify images** and select the ZIP again to repair. Keep space free for saves. The optional build flag `--with-art` bundles verified local images instead. Test the installer with `BOARD_ART_ZIP=/path/to/archive.zip node experiments/wasm/board-smoke.mjs`.

### Android

Use the **Android offline board** workflow or run the following with JDK 21, Android SDK 36 and Node from the repository root.

```sh
npm ci --ignore-scripts
npm ci --prefix experiments/wasm --ignore-scripts
experiments/wasm/build-board.sh
experiments/wasm/android-board.sh
adb install -r experiments/wasm/dist/mobile/android/app/build/outputs/apk/debug/app-debug.apk
```

The debug APK uses `org.championsoffline.board` and ships without card art by default. It runs separately from the W1 probe. The generated project is disposable. Rebuilds of the W1 lab replace the dist folder. Debug signing keys may vary between CI runs. Use a fresh emulator for `node experiments/wasm/board-smoke.mjs --android`. The test creates a game, starts Endeavor, force-stops the process and verifies profile recovery. The desktop alternative `--phone` exercises the touch layout.

## W6 · Experimental Tauri desktop packages

The **Tauri offline board** workflow builds the board once and embeds the same files in a Windows x64 portable ZIP, a Linux amd64 Debian package and a universal macOS DMG. The desktop app uses WebView2 on Windows, WebKitGTK on Linux and WKWebView on macOS. It does not require the desktop .NET runtime. The native launcher and its release workflow remain available.

For a local build, install the platform's Tauri 2 prerequisites and stable Rust. On macOS run `rustup target add aarch64-apple-darwin x86_64-apple-darwin`. From the repository root run

```sh
npm ci --prefix experiments/wasm --ignore-scripts
experiments/wasm/build-board.sh
python3 experiments/wasm/desktop.py
```

On Windows use Git Bash for the board build or transfer the staged .local/wasm-board directory from Linux. Use a graphical session or Xvfb on Linux. Packages and SHA-256 files are written to experiments/wasm/dist/desktop. Run `node experiments/wasm/board-smoke.mjs --webkit` with the root npm dependencies and Playwright WebKit installed for the full gameplay and migration check. Each package is extracted or mounted and the executable runs with `--self-test` on a temporary origin. This checks Blazor rendering, worker startup, game creation and a reload from IndexedDB. CI also checks both Mach-O architectures and runs the same DMG on Intel. The macOS app is ad hoc signed and has no Apple notarization. Windows builds require the WebView2 runtime.

The shell serves embedded files only on 127.0.0.1 port 43871. Keep this port free and run one instance at a time. The fixed origin preserves WebView storage between launches. Use Offline settings to import desktop saves and install the separate card ZIP. The self-test does not access the normal profile. These packages are for testing and do not replace the native releases.
