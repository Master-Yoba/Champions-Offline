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

Intel macOS self-tests allow five minutes per navigation, including the reload. Other platforms allow 150 seconds each. The process deadline covers both loads plus one minute. Only an explicit Intel timeout before the first render gets one fresh launch. Crashes, gameplay failures and recovery failures stop the test immediately. Run `python3 experiments/wasm/test_desktop.py` to check the retry policy.

The shell serves embedded files only on 127.0.0.1 port 43871. Keep this port free and run one instance at a time. The fixed origin preserves WebView storage between launches. Use Offline settings to import desktop saves and install the separate card ZIP. The self-test does not access the normal profile. These packages are for testing and do not replace the native releases.

## W7 · Browser and installable PWA

The browser edition runs both .NET runtimes on the player's device. A static server distributes the same files to every device. The native LAN Host remains available for centralized saves and profiles. The browser edition has separate storage on each device, browser profile and origin.

### Build and play

Use the repository's pinned Node and .NET SDK, Python 3 and Bash. From the repository root run

```sh
npm ci --ignore-scripts
npm ci --prefix experiments/wasm --ignore-scripts
experiments/wasm/build-web.sh
node experiments/wasm/serve-web.mjs
```

Open http://127.0.0.1:8080/ and select **Offline** in the lower left. Keep the first session online until **Offline files ready** appears. Use **Install app** when offered, or your browser's install or add-to-home-screen command. The first download includes the interface, both runtimes and gameplay content. Install card images separately using **Get ZIP** and **Install or repair card art**. This optional download is much larger than the app.

### LAN and static hosting

For client-side games over LAN, use a dedicated HTTPS origin. Give the server a certificate trusted by each client for the hostname they will visit. For example, on a server with its own certificate and key outside the web directory, run

```sh
WEB_HOST=0.0.0.0 WEB_PORT=8443 WEB_CERT=/path/to/cert.pem WEB_KEY=/path/to/key.pem node experiments/wasm/serve-web.mjs
```

Use the server's hostname from each device. The default helper binds only to loopback. Plain HTTP over LAN lacks the secure context required for offline installation and backup controls. Keep the same scheme, hostname and port to keep access to saves. Use a different origin from the native LAN Host so neither application's service worker policy affects the other.

Deploy the contents of `.local/champions-web.zip` or `.local/wasm-web/` at the root of a dedicated origin. The client uses absolute paths. Include the entire `_framework` directory, serve `.wasm` as `application/wasm`, and serve JavaScript with its proper MIME type. Route browser navigation to index.html for deep links. Allow sw.js to revalidate. Replace the build atomically or publish sw.js last. Do not mix in separately downloaded artwork, account files or keys.

The manual **Browser and PWA** workflow builds the ZIP, tests it and uploads it with a SHA-256 file. Publishing is off by default. To deploy using GitHub Pages, first configure Actions as the Pages source and a dedicated HTTPS custom domain at the site root. Only dispatch on main with **Publish** selected when ready to deploy publicly. Ordinary GitHub project subpaths are unsupported.

### Updates and save recovery

The browser downloads and verifies new builds in the background. **Update ready** means the next build is waiting for all tabs and installed windows to close. Reopen to use it. If files are missing, reconnect and select **Check for updates and repair**. A failed install leaves the active release intact. App updates leave the art cache and IndexedDB profiles alone.

Under **Offline**, check storage usage and request persistent storage. Browsers can deny the request or clear data. Use **Portable profile backup** to download one profile at a time before changing origins, clearing storage or moving devices. Backups are unencrypted. Store them privately. They include the saved games, decks, campaigns and Endeavor progress in the profile, excluding artwork and browser preferences. Restore the JSON file into a new profile name. The importer checks integrity and loads the snapshot in a separate worker before saving it. Keep the original file until you have checked the restored games. There is no automatic cloud sync.

### Verify the web build

```sh
npx playwright install --with-deps chromium firefox webkit
node experiments/wasm/board-smoke.mjs --web
node experiments/wasm/board-smoke.mjs --web --firefox
node experiments/wasm/board-smoke.mjs --web --webkit
```

Every browser test starts a temporary local server, plays a game, verifies profiles and Endeavor, stops the server and opens the saved game offline. Chromium also checks installation eligibility, backup integrity, cache repair and switching versions between sessions.

## W8 · iPhone and iPad

Download `champions-offline-ios-unsigned.ipa` and the matching SHA-256 file from a release or the **release-ios-unsigned** artifact of the **iOS sideload IPA** workflow. Extract the workflow ZIP first. The IPA targets arm64 devices running iOS or iPadOS 17 or later. It is unsigned and needs signing at installation. Import the IPA into a sideloading tool such as AltStore Classic, SideStore or Sideloadly, and follow the tool's signing and refresh instructions. No Apple account or signing certificate is used by this build workflow.

The game runs locally. Save the original assets-v1 ZIP in Files, open **Offline** in the game and choose **Install or repair card art**. This optional ZIP stays separate from the IPA. Profiles, games, Endeavor progress and cached images live in the app's local storage. Keep the same signing identity and bundle identifier when updating. Deleting the app can remove all local data.

### Building

A manual workflow run produces the IPA artifact. Version tags also include the IPA and checksum in the regular GitHub release. The board builds on Linux. Xcode builds the device and simulator binaries separately on a macOS runner. To reproduce on a Mac with Xcode, an iPhone and iPad simulator runtime, Node, Python 3 and the pinned .NET SDK, run from the repository root

```sh
npm ci --prefix experiments/wasm --ignore-scripts
experiments/wasm/build-board.sh
python3 experiments/wasm/apple/build.py
python3 experiments/wasm/apple/simulate.py
```

The generated project and IPA live in `experiments/wasm/dist/apple/`. Use `--stage-only` on Linux to inspect the generated project. The device archive can be checked on any platform with `python3 experiments/wasm/apple/build.py --verify path/to/app.ipa`.

The simulator runner uses dedicated CI devices and terminates the app between checks. It exercises Blazor startup, game creation, the opening hand, Endeavor and installing a small ZIP containing the application icon. It verifies the game revision, journey and cached fixture after relaunch. The smoke harness is compiled only for the simulator. Real-device signing, full-size ZIP imports, touch ergonomics and memory limits require separate device testing.
