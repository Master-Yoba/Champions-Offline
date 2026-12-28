# Operations

Building, running, testing, packaging and updating content. For how the pieces fit together, see [architecture](architecture.md).

## Development setup

- **Git LFS**, before cloning: `sudo apt install git-lfs && git lfs install` (once per user). Images (`*.png`, `*.jpg`, and the card art's `*.webp`), video (`*.webm`) and the frozen client's binaries (`*.dll`, `*.wasm`, `*.pdb`, `*.dat`) are stored in LFS (see `.gitattributes`), so the history holds small pointers and a clone downloads only the files it checks out. Without LFS a checkout contains pointer text instead of art and client files, and `npm run verify` fails with a hash mismatch; `git lfs pull` fixes an existing checkout. New files of these types go to LFS automatically when added.
- **Node 24.21.0** (LTS, pinned in `.nvmrc`): `nvm install && nvm use` in each project shell. After changing the pinned version, rerun `tools/Playtest/install-service.sh`: the service runs the node binary it was installed with.
- **.NET SDK 10.0.112** (runtime 10.0.12): `python3 scripts/install-dotnet.py` installs it into `.cache/` once, and again after the pin in `global.json` changes (beside the old SDK); `./scripts/dotnet.sh` uses it. The package carries the runtime of the installed SDK. NuGet restores are locked and use local sources only.
- **Python 3.14** (standard library only) for content and packaging scripts.
- `npm ci`, then `PLAYWRIGHT_BROWSERS_PATH=.cache/ms-playwright npx playwright install chromium` for the browser tests. Linux needs Chromium's system libraries ([tooling setup](../tools/Observe/README.md)).

Installing these may download; building, testing and running afterwards use local files only.

## Running

| Command | Mode |
| --- | --- |
| `npm run engine -- --engine-seed 2` | Development game on port 4173, LAN-visible (`--bind 0.0.0.0`). Builds the host first; saves in `.local/saves/`. Omit the seed for a fresh shuffle. |
| `PORT=4174 ./scripts/run-local.sh --engine --bind 0.0.0.0 --data-dir /abs/path` | The same with an explicit port and save directory |
| `./play.sh` (in an extracted package) | Production mode: no build, no downloads, bundled .NET runtime |

`play.sh` options: `--port N` (default 4173), `--bind ADDRESS` (default `0.0.0.0`; use `127.0.0.1` for this machine only), `--data-dir /abs/path` or `MC_DATA_DIR` (default `${XDG_STATE_HOME:-$HOME/.local/state}/marvel-champions-local`), `--engine-seed N`. Open `http://<server-LAN-IP>:<port>/?ui=v2` from the gaming computer. Stop with Ctrl-C.

### Arena table (opt-in)

In a game, open **Settings → Table → Arena**. Classic is the default. The browser
remembers your choice across reloads and local profile changes. At widths of 1,200 CSS
pixels or more, open **More → Settings → Table → Classic** to switch back. At smaller
widths the table uses the compact layout and the regular Settings button.

Run `npm run smoke:arena` for the solo, targeting and two-player checks. It writes
screenshots and reports to `.local/evidence/arena/`. The regular browser gate starts
with a fresh browser on Classic.

### Villain phase playback

In a game, open **Settings → Villain phase pace**. In the wide Arena layout, open
**More → Settings** first. Choose Slow, Normal, Fast or Instant. Tap the board or
playback panel to skip the animation. After playback, the original prompt still
needs your answer. With motion switched off or the system requesting reduced
motion, the client displays the result immediately. Reloading a saved game starts
at the current decision.

Run `npm run smoke:playback` to check Classic and Arena playback and a separate
reduced-motion game. Reports and screenshots go under `.local/evidence/i14-*`.

### Recovered client build (opt-in)

The host serves the frozen client by default. `src/Client/` holds C# sources recovered from the snapshot's two
application assemblies (`MarvelChampions.Web.Client` and `.Shared`), which compile offline against the snapshot's own
browser runtime (D040). Details in the [client source README](../src/Client/README.md).

| Command | What it does |
| --- | --- |
| `npm run build:client` | Compiles both assemblies into `.local/rebuilt-client/`: the DLLs and PDBs, a Blazor boot manifest with their new fingerprints and integrity hashes, and `build.json` (source hashes, SDK, base snapshot). Takes a few seconds |
| `npm run engine -- --rebuilt-client --engine-seed 2` | Development game served with the rebuilt assemblies; `/__local/status` reports `rebuiltClient: true` |
| `npm run test:client` | Builds the client and host, then checks that the rebuilt bytes and boot integrity are served, the old fingerprints are gone, the frozen mode still serves the original manifest, and the host refuses a modified rebuilt DLL |
| `npm run compare:client` | Compares the frozen and rebuilt assemblies: metadata, every method's IL with tokens resolved, and the compilers recorded in the PDBs. Writes `.local/evidence/client-build/metadata-compare.json`; a report, not a pass or fail check ([I10](history/progress/i10.md) reads it) |
| `npm run package -- --rebuilt-client` | Runtime package with the overlay; its `play.sh` selects it, and `package-manifest.json` records `clientMode` |
| `npm run package:client-source` | `.local/releases/marvel-champions-client-source.tar.gz` with its checksum and file manifest: the sources, build scripts and pinned snapshot, without the SDK. A standalone client build kit, not a playable release |

The host verifies the base snapshot, `build.json` and every overlay file by hash before it starts. The browser smokes
run against the rebuilt client with `MC_REBUILT_CLIENT=1` (for example `MC_REBUILT_CLIENT=1 npm run smoke:game`).
The sources only build against `client-ab4d4c34a009b9b3`; `build-client.py` refuses any other pinned snapshot, so a
client upgrade needs a new recovery (`scripts/decompile-client.sh` writes to `.local/decompiled/` and never touches
`src/Client/`). The gate and offline acceptance still use the frozen client.

### Playtest server

For manual play, a server that always runs the latest commit of the checked-out branch:

```sh
nvm use && tools/Playtest/install-service.sh        # systemd user service mc-playtest, port 4180
journalctl --user -u mc-playtest -f                 # log: builds, swaps, host output
cat .local/playtest/status.json                     # URL and the commit being served
systemctl --user stop mc-playtest                   # or disable --now to remove it from startup
```

`tools/Playtest/server.mjs` can also run in the foreground (`--port`, `--ref`, `--bind`, `--interval` seconds). It checks the ref every 10 s and builds each new commit in the idle one of two git worktrees (`.local/playtest/slot-a|b`, sharing `.cache`) while the current server keeps running. When the new server is ready, the two swap. Uncommitted edits and test builds in the main tree don't affect it. A commit that fails to build or start leaves the previous server running, and a crashed server restarts with backoff.

After a swap, reload the page and use **Resume**. Saves are kept in `.local/playtest/saves`. The server runs with `--quarantine-incompatible-saves`, so a save the new build can't load (for example after a checkpoint schema or rules version change) moves to `saves/incompatible/` instead of stopping startup. Without the flag, as in `npm run engine` and the package, an unloadable save stops startup and nothing is changed.

The service stops at logout unless lingering is enabled (`loginctl enable-linger`). Open port 4180 in the firewall for LAN play.

### Playtest sandbox

The playtest server also runs with `--sandbox` (development hosts only; the package refuses it). Its top bar then has a **Sandbox** link to `/__local/sandbox`, a page listing the positions in `content/sandbox/`, in collapsible groups: one per hero, then villains and encounter sets. Groups remember whether they were open; **Open all** and **Close all** toggle them, and `/__local/sandbox#all` opens every group. **Start** creates that game for your browser, already set up, and opens it; it's saved and resumable like any other game. Positions are read on each start, so an edited or new file needs no restart.

A position is a JSON file whose name is its `id`:

```json
{
  "schemaVersion": 1,
  "id": "immortal-klaw",
  "name": "Thwart The \"Immortal\" Klaw",
  "group": "Klaw",
  "description": "What is staged, and what to do to see it.",
  "setup": { "identity": "spider-man", "scenario": "klaw", "modules": ["masters_of_evil"] },
  "seed": 1,
  "form": "hero",
  "hand": ["01090", "01088"],
  "allies": [], "supports": [], "upgrades": [],
  "minions": [],
  "sideSchemes": [{ "code": "01127", "threat": 1 }],
  "villainAttachments": ["01119"],
  "encounterTop": ["01186", "01187"],
  "villainStage": 2, "villainDamage": 20, "heroDamage": 0, "mainSchemeThreat": 3
}
```

Everything after `setup` is optional:
- `group` names the page's group; a group named after the setup's hero is listed under Heroes, any other (a villain, "Modular sets") under villains and encounter sets. It defaults to the hero.
- `modules` defaults to the scenario's first supported set; `seed` defaults to 1 and `form` to `hero` (use `alter-ego` otherwise).
- `hand` replaces the hand; `minions` replaces the engaged minions (`[]` clears the one Klaw's setup puts into play).
- `discardPile` stages player cards in the discard pile (for example, allies for Make the Call).
- `encounterTop` is listed top first. During the villain phase the villain's boost cards come first (Klaw takes two), then the encounter card.
- `invocationTop` (Doctor Strange) lists Invocation cards to put on top of the Invocation deck, top first.
- `villainStage` advances through the normal stage change, so that stage's abilities resolve (Klaw II reveals The "Immortal" Klaw; a `sideSchemes` entry then only sets its threat).

The game starts after the mulligan. Cards come from where they are in that game, or are created if the setup has none. Staged cards enter play without their "When Revealed" or enters-play responses; entry counters such as Hawkeye’s arrows are initialized. Captain Marvel has positions for identity/Energy Channel, Leadership and Yon-Rogg; Iron Man for Futurist and Pepper Potts, Aerial (Rocket Boots, Mark V Helmet, Supersonic Punch) and Whiplash with hit-point upgrades. `npm run test:engine` stages every position and plays a villain phase from it; `npm run smoke:sandbox` checks the page and plays one position in the original client.

Black Panther has positions for ordered Specials, Protection defense/reveal responses, and Ancestral Knowledge/Shuri. Setup searches finish before a sandbox position is staged.

Other development modes remain for regression work: `--board-demo` (scripted M3 board), `--fixtures` (synthetic transport exercises under `/__dev/`), and `npm run start:client` (static Node host).

## Saves

Every accepted action saves automatically; **Resume** needs the same browser (or the same signed-in local profile) and hostname. Only one host may use a save directory at a time. To back up, stop the host and copy the directory; to reset, stop it and move the directory aside. **Forget** archives a game without deleting its files. Saves contain hidden deck order and the ownership token, so keep them private. Checkpoints are schema 7: schema-6 saves migrate with an empty environment zone; schema 5 and older are refused. Details are in [architecture](architecture.md#sessions-and-saves).

### Rewind several actions

On Classic or Arena, **Undo** takes back one action. With at least two actions
available, open **Rewind several actions** beside Undo. Choose an entry to
return to just before that action. The count includes the selected action and
everything after it, including other seats' actions. The game saves the result
immediately. There is no redo.

The last 32 actions survive a restart. During prompts that hide the menu,
the local Undo button still takes back one action. Wait for playback to finish
or skip it first. Finished games cannot be rewound.

### Player profiles

Signing in is optional. **Sign in** in the header creates or opens a local profile: a name and an optional password, no email. A signed-in profile owns its games and imported decks, so any browser signed into it on this host can resume them; signing out returns to the browser's own games. The browser that creates or signs into a profile brings its in-progress games and signed-out deck imports along, and the first profile created on a host also takes the decks imported before profiles existed.

Profiles live in `<data-dir>/profiles/`: one `<id>.json` per profile (password as a salted PBKDF2 hash), `sessions.json` (hashes of sign-in tokens) and the `adopted-legacy` marker. There is no password reset: to clear a forgotten password, stop the host, set `"passwordHash": null` in that profile's file and start it again; the profile then signs in by name and can set a new password on its profile page. Deleting `sessions.json` signs every browser out.

### Campaigns

With a local profile signed in, **Campaigns** on the home page lists The Rise of Red Skull. Runs belong to the profile and live in `<data-dir>/campaigns/<id>.json`, one file per run; a chapter in progress is an ordinary saved game that also appears under Resume. Back up and reset them with the rest of the data directory. Deleting a run's file deletes the run. A run file that cannot be read is skipped with a message at startup.

### Decks and History

Decks built in the Decks tab are saved with imported decks in `<data-dir>/decks/` (one `<ref>.json` each, owned by the profile). History is read from the saved games themselves, so it needs no files of its own: forgetting a game keeps it in History, and removing its save removes it. Games saved before this release show no length.

### Computer-controlled seats

In Multi-handed setup, seats 2–4 can be toggled to **Computer** with a starting focus (`Balanced`, `Threat`, `Villain`, `Minions`, or `Protect`); seat 1 always stays human. During a game, each computer seat's panel in the top seat bar includes a focus picker that applies from its next move and survives saves and undo.

- **Pacing:** The host pauses `800 ms` between computer moves by default; pass `--bot-delay-ms <ms>` (for example `--bot-delay-ms 0` in automated tests) to adjust it.
- **Undo & concession:** Human **Undo** rewinds to before the human's last action (skipping over any computer moves in between and restoring focus changes), and **Concede** remains available to the human at any time.
- **Bot tests & smoke:** `npm run bots -- --bot planner --golden --strict-golden --fairness --determinism` runs the tactical, fairness, and determinism suites; `npm run smoke:bots` runs the Playwright browser smoke with a human + computer seat.

## Tests

Run from the repository root with the pinned Node selected.

```sh
npm run verify                  # client/content integrity + content-literal ratchet
npm run test:engine             # engine rules checks
npm run test:contracts          # client DTO contracts
npm run test:compare            # reviewed live-trace replays (Spider-Man vs Rhino)
npm run test:continuity         # saves, recovery, undo
npm run test:host               # HTTP/SignalR host, restarts at every pause type
npm run smoke:game              # scripted complete game in the original client (Chromium)
npm run smoke:game -- --setup spider-man/rhino --generic   # generic policy for any supported setup
node tools/Observe/hulk-smoke.mjs # Hulk payments, Smash, Thunderclap and Beat Cop (build host first)
npm run smoke:she-hulk          # She-Hulk multi-pick and identity response in the original client
npm run smoke:captain-marvel    # identity actions, variable payment, recruitment, attachments and responses
npm run smoke:iron-man          # look-at-top choice, generated resources, hit points from upgrades, Aerial, retaliate
npm run smoke:ultron             # Drone privacy, environments, payments and scheme choices
npm run smoke:black-panther     # setup, ordered Specials, paid interruption and defense responses
npm run smoke:sandbox           # playtest sandbox page and one position in the original client
npm run smoke:deck-import       # deck file import, MarvelCDB link (local stub) and hero × aspect precons
npm run test:client             # recovered client build: served bytes, boot integrity, tamper refusal (not in the gate)
npm run fuzz -- --games 100     # extended representative fuzz (see testing policy)
npm run gate                    # all non-browser suites + 20 fuzz seeds per representative setup, against tools/Refactor/baseline.json
npm run gate -- --browser       # plus the scripted game, validation scenarios and a generic game per representative setup
```

Suites write their reports, screenshots and recordings to the ignored `.local/evidence/` (set `MC_EVIDENCE_DIR` to change it). Nothing in the repository changes when tests run.

Local output is capped so repeated gates don't fill the disk. Browser sessions under `.local/<tool>/session-*` (and M7–M9 videos) keep the newest `MC_KEEP_SESSIONS` per folder (default 2). Release packages in `.local/releases/` keep the newest `MC_KEEP_RELEASES` (default 2, each with its checksum, manifest, acceptance report and evidence); the staging folder `.local/package-build/` is removed once the archive is written. Offline-acceptance unpacks in `.local/m9/` keep the newest `MC_KEEP_ACCEPTANCE_RUNS` (default 1). `0` keeps everything. Pruning runs when a new session, package or acceptance run starts. The live-observation archive under `research/` is never pruned. The engine-check report is `.local/evidence/$MC_EVIDENCE_MILESTONE-engine-tests.json`. The MVP-era evidence is frozen in [legacy/evidence](legacy/evidence/README.md).

### Fuzzing

`npm run fuzz` plays seeded random games for the representative setups in the [testing policy](testing-policy.md) and checks invariants after every command:
- every command built from the engine's own legal options is accepted;
- checkpoints round-trip unchanged;
- invalid probe commands are rejected without changing state;
- a next command always exists until the game ends, within 4,000 commands.

Odd seeds play randomly and even seeds follow a simple sensible policy. Options: `--games N` (default 200 per setup), `--seed-start S`, `--setup IDENTITY/SCENARIO` (or a full setup name including deck, difficulty and module). The report `.local/evidence/fuzz-report.json` lists outcomes, command counts, villain health by stage, and supported cards never seen in play. Each failing seed also saves `fuzz-failure-<identity>-<scenario>-<seed>.json`, with its command log and last checkpoint, beside it. The same seed reproduces the same game. `test:engine` runs controlled rules checks; the gate owns the 20-seed fuzz batch. Use `--all-setups` for the full matrix, or `--setups-file FILE` with a JSON list of full setup names. `npm run test:matrix` lists the default selection.

## Packaging and offline acceptance

`npm run package` builds a Linux x64 archive under `.local/releases/`, with its SHA-256 and a per-file manifest. The archive holds Release assemblies, the .NET runtime copied from the verified SDK, the frozen client, art and content, and no SDK, Node, tests or saves. `.local/package-latest.json` names the newest archive. `npm run package -- --rebuilt-client` also ships the [recovered client build](#recovered-client-build-opt-in).

Offline acceptance runs against an extracted archive, with network access blocked for the browser and server processes:

```sh
./scripts/dotnet.sh restore tests/Engine/EngineTests.csproj --locked-mode --nologo
./scripts/dotnet.sh build tests/Engine/EngineTests.csproj -c Release --no-restore --maxcpucount:1 --nologo
npm run accept:offline
```

`tools/Offline/netguard.py` uses seccomp and ptrace to deny every non-loopback connection before it happens, across all child processes, without changing machine networking. The runner verifies file hashes, probes the guard, fetches every bundled client and art resource, runs the controlled engine checks (four shards side by side, each guarded with a 600 s limit, merged into one report), plays a complete game through the original client, and exercises forced-kill recovery, Resume and undo. Its result goes to `<archive>.acceptance.json` and `<archive>.evidence.tar.gz` beside the archive, with the individual reports in `.local/evidence/`. Chromium's own background probes show up as blocked destinations; a pass means play works with them blocked.

**Deploying to the LAN machine** means extracting a new archive into its own directory and starting its `play.sh`. Point `--data-dir` at the old saves only if the checkpoint schema is the same. Imported decks live in its `decks/` folder.

**Network access.** The host makes exactly one kind of outbound request: MarvelCDB's public deck API (`https://marvelcdb.com/api/public/{decklist,deck}/{id}.json`), only when a player validates a MarvelCDB deck ID or link that is not already stored. Start with `--no-marvelcdb` to forbid it; file import and play never need the network. Tests start hosts with `--no-marvelcdb` or a local stub (`--marvelcdb-url`).

## Content pipeline

| Task | Command |
| --- | --- |
| Pin a pack's card data | `python3 scripts/fetch-cards.py core <pack> …` → `content/cards/<pack>.json`, hashes in `content/cards/sources.json` |
| Pin card art | `python3 scripts/fetch-art.py <code> …` → `assets/mvp/cards/`, `assets/mvp/asset-map.json` (a new code takes the live game's card host image, turned upright for its card type, over MarvelCDB's card image unless live has none or under half its pixels; it stops when the live host files the card under another code (Groot, Rocket Raccoon, Hela's side schemes). Since 2026-10-22, user's decision: always take the best artwork. The Cerebro store is gone; `<code>=<original>` for reprints; `<code>@live`, `<code>@live:<other>` or `<code>@marvelcdb` for one host, `@live` also re-pinning a code already pinned, a reprint following its original). A live WebP is pinned as served (`<code>.webp`, user's decision 2026-10-28: re-encoding it as JPEG was larger and lossier); a PNG and a live image needing a quarter turn become JPEG. The URL stays `/images/cards/<code>.jpg` and the host serves each file with its own type |
| Pre-fetch live card art | `python3 scripts/prefetch-live-art.py <code> … \| @file` → `.cache/live-art/<CODE>.webp` and `index.json` (sizes, SHA-256, codes the host lacks); skips cached codes. `fetch-art.py` reads live images from this cache before asking the host. Pre-fetched 2026-10-28 for every pack after Sinister Motives |
| Correct MarvelCDB data | Check the printed card, then add the fields and the reason to `content/card-corrections.json` (D037); `fetch-cards.py` keeps MarvelCDB's shown `traits` over a stale `real_traits` and reports each case |
| Offer a new setup | Add the pack to `content/supported.json`, the identity/deck/scenario to `content/identities.json`, `decks.json`, `scenarios.json`, then the setup itself to `supported.json` |
| Regenerate the Rules Reference text | See [docs/rules](rules/README.md) |
| Decompile the frozen client for DTO research | `./scripts/decompile-client.sh` → `.local/decompiled/` (see [client-dto.md](client-dto.md)) |

A new setup's cards must pass the catalog-load checks: implemented keywords only, and a script or documented core owner for every card with rules text. How to write card scripts is in the [content guide](../src/Engine/Content/README.md).

## Live observation (look and feel only)

The recorder and observer instructions in [`tools/Observe`](../tools/Observe/README.md) and [`research/gameplay-observation-agent.md`](../research/gameplay-observation-agent.md) remain available for looking at how the live game *presents* a mechanic: prompts, pacing, logs. Rules outcomes come from the Rules Reference (D030). Observation uses a fresh guest session and ordinary UI input only, and raw captures stay in the ignored `research/gameplay/sessions/`.

### Ultron sandbox positions

- **Ultron Drones and upgrades:** masked player-card minions, environment attachment payment and restoration on defeat.
- **Assault on NORAD:** stage-II attacks, phase-start choices and Android Efficiency boosts.
- **Countdown to Oblivion:** the protected final scheme and Under Attack attachments.

Positions accept `mainSchemeStage`, `facedownMinions` (player card codes), and
`environmentAttachments`. These are test staging fields; normal games create Drones through
card effects. The representative browser gate runs newly selected setup combinations before old ones. The full matrix is opt-in with `--all-setups`.

Sandbox positions may specify `setup.difficulty` (`standard` by default, or `expert`).
`villainStage` is the position in that difficulty's stage list: 1 means II in Expert.
The Biomechanical Upgrades fixture stages a tied host choice and healing replacement.
`identityCounters` places counters on the identity card (C13.2: Ironheart's `progress`), as `mainSchemeCounters` does on
the main scheme.

### Red Skull checks

`node tools/Observe/red-skull-smoke.mjs` (after `npm run build:host`) thwarts The Red House with the hero's ATK
through its interrupt and ends the turn to reveal the top of the side-scheme deck. The sandbox includes **Red Skull
Red House**. See [C6.5](history/progress/c6.5.md).

### Zola checks

`node tools/Observe/zola-smoke.mjs` (after `npm run build:host`) checks test counters on the main scheme, Hydra
Prison's held ally, the third counter's minion and Zola's Mutate with its Tech attachment. The sandbox includes
**Zola Test Counters**. See [C6.4](history/progress/c6.4.md).

### Taskmaster checks

`node tools/Observe/taskmaster-smoke.mjs` (after `npm run build:host`) rescues a facedown Captive ally by
thwarting Captured by Hydra and plays it with its paid response, attacks through Photographic Reflexes, and
answers Hunting Down Heroes' choice after a reload. The sandbox includes **Taskmaster Captive** and
**Taskmaster Reflexes**; sandbox side schemes accept `beneath` cards. See [C6.3](history/progress/c6.3.md).

### Absorbing Man checks

`node tools/Observe/absorbing-man-smoke.mjs` (after `npm run build:host`) checks environment
replacement, the main scheme's Delay tokens and reloading an indirect-damage decision in the
original client. The developer sandbox includes **Absorbing Man environments** and
**Absorbing Man Avalanche**. See [C6.2](history/progress/c6.2.md) for focused setups and acceptance evidence.

## Public releases

From v0.2.0, releases include three launcher builds for desktop and six standalone builds covering desktop, mobile and browser. See the [download table](../README.md#choose-a-download) and [platform guide](../experiments/wasm/README.md). The tag workflow verifies all nine packages and their SHA-256 files before publishing. The browser package ships as a ZIP and deployment is independent.
