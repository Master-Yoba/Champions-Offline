# Marvel Champions local — Linux x64

Start from this directory:

```sh
./play.sh
```

The server runs on Linux x64 only. Open the printed LAN address in a browser on any device on your network. The default port is 4173 and the default bind is all IPv4 interfaces, as requested for LAN play. For this machine only: `./play.sh --bind 127.0.0.1`. To change ports: `./play.sh --port 4174`. Stop with Ctrl-C. The package includes its .NET runtime; no Node, SDK, restore, build, or downloads run at launch. A compatible Linux x64 system with standard .NET native dependencies is required; this archive is validated on the recorded Linux environment, not every distribution.

Choose **Build one**, a hero deck, a supported scenario and difficulty, then **Start this
scenario**. The complete catalog, deck import options and known differences are listed
in `docs/supported-content.md`.

Every accepted action saves automatically. Return to the home screen and select **Resume** using the same browser profile and hostname. **Undo** restores the previous accepted command, up to 32 steps; it is unavailable after the game finishes. See `docs/operations.md` for saves, backups and recovery.

Saves default to `${XDG_STATE_HOME:-$HOME/.local/state}/marvel-champions-local`. Use `./play.sh --data-dir /absolute/path` or `MC_DATA_DIR` to choose another directory. To keep saves from the development preview, pass its existing `.local/saves` directory explicitly. Stop the old host before opening the same save directory. The package directory contains no personal saves.

To back up or reset: stop the host, copy the save directory, then move it aside if you want a fresh start. Preserve the browser profile for ownership. **Forget** archives a game; it does not erase its files. Unsupported save versions fail explicitly. Install upgrades into a new directory and point them at the same saves only if their documented checkpoint schema is compatible.

For a reproducible issue, retain the console error, package-manifest.json release identity, seed (if specified with `--engine-seed`), action sequence, and screenshot. Keep the save private: it includes hidden decks and the browser ownership token. Run `sha256sum -c <archive>.sha256` beside the download to verify archive bytes; package-manifest.json inventories installed files.

This local package preserves the Marvel Simulator client and Marvel Champions card assets with their existing attributions. `package-manifest.json` records `clientMode`: `frozen` uses the original application assemblies; `rebuilt` automatically uses the recovered source build in `.local/rebuilt-client/`. Both retain the pinned browser runtime and static assets. The bundled .NET license and third-party notices are in `runtime/`. No connection to the original game service is required during play. Offline acceptance and platform limits are described in `docs/operations.md`.
