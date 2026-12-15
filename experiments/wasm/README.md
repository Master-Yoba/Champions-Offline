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
