# Architecture

## Runtime choices

The launcher starts the ASP.NET Host described below. LAN browsers share the host's data directory. Standalone builds use the [WASM board](../experiments/wasm/README.md) with a local engine worker, IndexedDB profiles and cached artwork. Tauri embeds it on desktop and Capacitor on Android and iOS. The static PWA runs it at a dedicated origin. Serving the PWA over LAN distributes the app to each browser and keeps saves separate.

How the local game is put together today. The frozen browser client stays unchanged; a local ASP.NET host replaces the online service. An opt-in build of its application assemblies from recovered sources (`src/Client/`, D040) can replace them at serve time. A pure C# engine computes every rule, and card behaviour lives in content files. Rules come from the official [Rules Reference](rules/README.md) (D030); the live game is the reference only for look and feel, and later for challenge runs and Endeavor.

```text
Frozen Marvel Simulator client (Blazor WebAssembly, vendor/client/, unchanged bytes)
        │  same-origin HTTP + SignalR, plus small bootstrap patches (client-patches/)
        ▼
Host (src/Host)                 static files, art, /gamehub, local status endpoints
        ▼
Compatibility (src/Compatibility)
  EngineAdapter                 HTTP/hub routes → engine commands; setup catalog from content/supported.json
  EngineProjection              engine state → the client's DTO shapes (pendingDecision, board, log)
  LocalSaveStore                atomic save envelopes on disk
        ▼
SessionCoordinator (src/Engine) one serialized command at a time; persist, then publish; undo frames
        ▼
GameEngine (src/Engine)         rules core: state, queue, events, keywords, values
        ▼
Content (src/Engine/Content, content/)  card scripts, card data snapshot, identities/scenarios/decks
```

## Repository map

| Path | What it holds |
| --- | --- |
| `src/Engine/` | Rules core. `GameEngine.cs` (create/apply/validate), `Resolution.cs` (effect queue, damage, targeting), `TimingWindows.cs` (interrupt windows), `EncounterLoop.cs` / `EncounterCards.cs` (villain phase, reveals, stages), `PlayerCards.cs` / `Payments.cs` (playing cards, abilities, resources), `Events.cs` (triggered abilities), `Keywords.cs`, `Stats.cs` (values, lasting effects), `Presentation.cs`, `Catalog.cs`, `Model.cs` |
| `src/Engine/Content/` | `CardScript.cs` (hook points) and one class per scripted card, grouped by card set under `CoreSet/`. See its [README](../src/Engine/Content/README.md). |
| `src/Bots/` | Deterministic computer-controlled hero bots (`PlannerBot`, visibility guard, deck roles, focuses) using only the engine's public API. |
| `content/` | Game data: `supported.json` (playable setups), `identities.json`, `scenarios.json`, `decks.json`, `cards/<pack>.json` (pinned MarvelCDB snapshots), and `i18n/<lang>/` (optional localization overlays). `mvp-manifest.json` and `coverage.csv` are the frozen MVP inventory, still checked by tests. |
| `src/Compatibility/`, `src/Host/` | Client-facing adapter, projection, saves and the web host |
| `vendor/client/`, `client-patches/`, `assets/mvp/` | Frozen client snapshot, its bootstrap overlays, pinned card art |
| `tests/` | Engine checks, DTO contract tests, host tests, continuity tests, browser helpers |
| `tools/` | `Compare` (replay of reviewed live traces), `Observe` (recorder and browser smokes), `Offline` (network-guarded acceptance), `Package`, `Refactor` (gate and guardrails) |
| `research/` | Live-observation archive and observer instructions; still the reference for look-and-feel questions |
| `docs/legacy/` | MVP-era plans, milestone reports and validation rounds (historical) |

## Engine

**State.** `GameState` holds everything needed to resume exactly: card instances and zones (hidden deck order included), the player and villain lists (the first player token, the current player and the active villain counter), the main scheme, the effect queue, the pending decision / payment / interrupt window / activation / acknowledgment, usage limits, lasting effects, RNG state and the command and event logs. A checkpoint is this state serialized to JSON. It records `SchemaVersion` (9), `RulesVersion` (1) and the `GameSetup` it was built from. Schema-6, 7 and 8 checkpoints migrate: the single player and villain become one-element lists, schema 6 also gains the empty environment zone, and every older save gains the empty Invocation deck and discard zones (zones stay in declaration order). New optional fields default to their prior behavior. Older schemas, another rules version, unknown setups and cards outside the catalog are refused.

**Commands.** `GameEngine.Apply` copies the state, applies one command, drains the effect queue until it needs player input, validates the result and returns it. A `RuleViolation` anywhere rejects the command and leaves the original state untouched (D016). Every continuation that can wait for input is serializable data, never a call stack, so any pause survives save, restart and undo.

**Randomness.** A deterministic xorshift generator is seeded per game. Tests and the comparison runner can inject an outcome tape instead (D020).

**Setup.** `Create(gameId, seed, setup)` builds a game from a `GameSetup` (identity, deck, scenario, difficulty, modules). `Catalog.Recipes` derives the player deck, the encounter deck (scenario + difficulty + module sets + the identity's obligation, by card set code) and the nemesis set. Villain stages and main-scheme stages come from `scenarios.json`. Stage advance and main-scheme completion are generic engine code.

### Content

Playable totals are tracked in [supported-content.md](supported-content.md).
Use `FirstSetup` for one matchup. Listed solo setups exclude additional
choices validated by rule. A game has one to four personal zone lists.
Use `ZonesOf` and restrict encounter queries to the active area.

- **Card data.** `content/cards/<pack>.json` is a pinned MarvelCDB snapshot, fetched with `scripts/fetch-cards.py`. The catalog loads every card in the packs listed in `supported.json`, but only cards reachable from a supported setup (`Catalog.Supported`) may appear in a game. A pack marked `"playerCards": false` is loaded for its encounter content only; its player cards stay unreachable until its hero steps (C6.0).
- **Setup combinations.** `supported.json` lists the modular pool (`modularSets`) and, per scenario, either explicit `modules` combinations or a `moduleCount`: any that many distinct pool sets except the scenario's own sets, as the Rules Reference allows (Modular Encounter Set). The scenario's `defaultModules` come first, then combinations in pool order. `Catalog.ScenarioModules`, `scripts/verify-project.py` and `tools/Observe/setups.mjs` expand them the same way. `Catalog.Setups` lists every combination in that order but computes each setup from its index rather than holding them (C14.0: about 3 million records would hold the host near 1 GB); lookups by identity and scenario use `Catalog.FirstSetup`.
- **Card scripts** (D031). A class with `[Card("code")]` overrides only the hooks it needs, for example `OnPlayed`, `PlayTargets`, `CanUseAbility`/`UseAbility`, `ResourceAbilitySymbols`, `InterruptEligible`/`ResolveInterrupt` (hand-played interrupts), `Triggers` (everything else that triggers), `WhenRevealed`, `OnMinionEntered`, `OnStageEntered`, `ModifyStat` and `HandleEffect` (card-specific continuations). Cards with no behaviour beyond printed values need no class. An engine check fails if a supported card with rules text has neither a script nor a documented core owner.
- **Keywords.** `KeywordParser` turns printed keyword lines into structured data, together with "Max N per player", "Hero form only" and "Attach to …". Guard, Toughness, Quickstrike, Uses, Surge, Overkill and Retaliate are implemented once in the core; cards in play can also grant keywords (`CardScript.GrantedKeyword`). The other glossary keywords are recognised, and a supported card that uses one fails at catalog load until it is implemented.
- **Play restrictions** derive from printed text: interrupt events only in windows; Hero Action/Interrupt events and "Hero form only" cards need hero form; unique and max-per-player limits.

### Events and triggered abilities

The engine raises `GameEvent`s (`AttackInitiated`, `DamageWouldBeDealt`, `EnemyDefeated`, `CardEnteredPlay`, `RoundEnded`) and collects `Trigger`s from the identity and every card in play. They are ordered by the Rules Reference's Simultaneous Timing Priority (p. 5): forced interrupt, interrupt, forced response, response. Status cards are core rules applied before card triggers. A trigger either resolves immediately (`Resolve`), queues serializable `Effects`, is offered as a use/pass decision (`Offer`, e.g. Spider-Sense), adds trailing `Notices`, or replaces the event (`Replaces`, e.g. Webbed Up).

Player windows collect events in hand and abilities of the identity and cards in play into one decision with Pass. `WindowKind` includes attack damage, villain scheme, threat placement, treachery reveal, resolved hero/ally attacks form changes, other character damage, minions entering play, encounter revelation and completed hero defense. Play-area interrupts can have resource costs. A response that queues effects suspends its window in a serializable continuation until those effects finish, then offers remaining responses. Card scripts declare eligibility and resolution; new timing points arrive with their first card.

### Values and modifiers

`Value(state, card, Stat)` is the only way to read ATK, THW, DEF, REC, SCH, hand size and ally limit. It adds the printed value, attached encounter attachments' ATK/SCH, every in-play card's `ModifyStat`, and matching lasting stat modifiers. Hit points, the main scheme's threat limit and escalation come from card data, multiplied by the player count where printed per player. Temporary effects are `LastingEffect`s in state, such as Helicarrier's cost reduction, which expires on the next paid card or at end of turn. Vision and Lead from the Front expire at the end of the player phase, after draw/ready. Gained traits are computed through `Traits`/`HasTrait`, from `CardScript.GrantedTraits` and trait lasting effects (Rocket Boots' Aerial until the end of the phase). Villain and hero hit points include modifiers from cards in play (The "Immortal" Klaw, Mark V Armor); they are re-derived as those cards enter or leave play, keeping damage, so losing a modifier can defeat the character. A resource ability can generate several resources (Pepper Potts copies the top discard's printed resources).

### OBSERVED behaviour

Where the MVP matched the live server rather than the printed rules, the code was marked `OBSERVED` with the decision
reference. Q1 replaced the rules quirks with the printed rules (the zero-threat follow-up window, VAL-006; Backflip
against no damage, D11; Nick Fury before the ally limit and Daredevil's consequential damage before his response,
VAL-003); the replay comparison records each as a named rules difference (`Q1-…` in `tools/Compare/adaptations.mjs`),
as it does for Q3.1's event that stays out of the discard pile until it resolves (`Q3-event-resolving`) and Q3.3's
treachery discarded after the attack it causes (`Q3-attack-treachery-resolving`; the harness then lines the encounter
discard pile up with the recorded live order, the same cards, so the recorded reshuffle reproduces the live deck). A
boundary can carry several such differences.
What remains marked `OBSERVED` is presentation (the live client's wording and labels), and the local pacing pauses
P06 and P10 stay deliberately (D036). Armored Rhino Suit before Tough (D028) follows the rules.

## Client projection and adapter

`EngineProjection` converts state into the frozen client's JSON shapes. It contains no card codes or card names: names, stages, art and keywords come from definitions, and live-client wording or quirks come from each card's `CardPresentation` hints in content. Pending decisions map to the client's `CardChoice`, `InterruptSelection`, `DefendDecision` and `VillainPhaseStep` components. Offered abilities (`PendingDecision.Offered`) use `InterruptSelection`.

`EngineAdapter` serves the client's HTTP routes: guest session, hero/precon catalogs, deck validation (starter, stored or MarvelCDB decks; `DeckRules`/`DeckImport` in the engine, `LocalDeckStore` and `MarvelCdbDecks` beside the adapter), game creation, resume, post-game, commands and undo. Setup catalogs and accepted game setups are generated from `content/supported.json`. Anything else the client asks for gets an explicit empty or unsupported reply, never a guessed success (D006).

The client's DTO types are known from the decompiled client ([client-dto.md](client-dto.md)) and reviewed live samples. The contract tests deserialize every projected snapshot with the frozen shared assembly (`tests/Compatibility`). New mechanics need their DTO shapes checked against the decompiled client first (ILSpy is cached at `.cache/tools/ilspycmd`).

## Sessions and saves

`SessionCoordinator` serializes commands, state reads and publication per game (D017). Each accepted command is persisted before it is published to the browser. Failed delivery never undoes a committed save.

- **Save envelope** (format 1, one file per game): ownership token, current checkpoint, up to 32 undo frames, timestamp and checksum. Writes go to a temporary file, flush, then atomically replace the current file; the previous generation is kept as `.json.bak`. A corrupt current file recovers from the backup, and the corrupt bytes are kept as `.corrupt-*`. One host may write a save directory at a time.
- **Ownership** is an owner key: the signed-in local profile (`profile:<id>`, cookie `mc-local-profile`) or else the browser's long-lived HTTP-only cookie (`mc-local-demo`). `LocalOwners.Resolve` in the host decides it for every HTTP request and hub connection. Signing in adopts the browser's games (their saves are rewritten with the new owner) and decks (G1).
- **Profiles** (`LocalProfileStore`, `<data-dir>/profiles/`): name, optional PBKDF2-SHA256 password hash, bio and difficulty preference; sign-in sessions store only token hashes. The host answers the client's account requests (`src/Host/Profiles.cs`); no email, verification or reset flow exists.
- **Imported decks** list their owners (`StoredDeck.Owners`); a MarvelCDB deck is stored once and can belong to several owners, and deleting removes only the caller's ownership. Decks saved before G1 have no owners and are visible to everyone until the first profile adopts them.
- **Campaign runs** (G2; `LocalCampaignStore`, `<data-dir>/campaigns/<id>.json`): the owner, the engine's `CampaignRun` (chapter, attempts, seat identity and deck changes, campaign log, pending choices, last result) and the run's chapter game IDs, written through a temporary file. The rules are the engine's (`CampaignPlay`, one `CampaignRules` script per campaign in Content, definitions in `content/campaigns.json`); `EngineAdapter.Campaigns.cs` serves the client's pages. A chapter is an ordinary saved game whose `GameSetup.Campaign` carries the campaign's changes; its result is recorded the next time the run is read after the game ends, and a forgotten chapter game frees the chapter. Signing in adopts the browser's runs like its games.
- **Decks and History** (G4): the deck builder (`EngineAdapter.Decks.cs`) saves drafts in the deck store (`Source` "builder", `ModifiedAt`); drafts may be illegal and every deck is checked when used. History (`EngineAdapter.History.cs`) reads the owner's finished sessions: the event log, `GameState.Stats` (defeats, defended attacks; absent until counted), `Statuses.*Times` (statuses received; omitted while zero) and the session save's `StartedAt`/`FinishedAt`. A finished game's entry is computed once. Requests carry the query string and the profile's display name.
- **Undo** restores the checkpoint before the selected action, hidden order and RNG included. The coordinator removes 1–32 frames in one durable commit and publishes a single revision. It derives acting seats from the checkpoints on load. Finished games cannot be undone and there is no redo. Revisions keep increasing and decision IDs are refreshed, so stale answers are rejected.
- **Stale input.** The browser overlay sends the last seen revision with every mutation; stale requests are rejected.

## Tests and guardrails

| Command | Covers |
| --- | --- |
| `npm run test:engine` | Engine checks: rules of every supported card, setup, checkpoints, keywords, content coverage and test kit (fuzz runs separately) |
| `npm run fuzz` | Seeded random-play runs on representative setups; `--all-setups` opts into the full matrix |
| `npm run test:contracts` | Projected snapshots deserialize with the frozen client types |
| `npm run test:compare` | Replays the five reviewed live traces (413 boundaries) and requires zero unexplained differences |
| `npm run test:continuity` / `npm run test:host` | Saves, recovery, undo, restarts at every pause type, ownership, stale input |
| `npm run smoke:game`, `npm run smoke:she-hulk`, `npm run smoke:captain-marvel`, `npm run smoke:iron-man`, `npm run smoke:black-panther` and `tools/Observe/validation-fixes-smoke.mjs` | Complete games and targeted scenarios in the original client |
| `npm run gate [-- --browser]` | Controlled suites and 20 fuzz seeds per representative setup; `--browser` adds targeted UI and representative full games, compared with `tools/Refactor/baseline.json` |
| `npm run verify` | Frozen client and content integrity; the content-literal ratchet (no card codes or matchup names in the core engine or projection) |

See the [testing policy](testing-policy.md) for focused acceptance, broader runs and current-run evidence.

Update the gate baseline only for an intended, reviewed change, in its own commit with the reason.

## Known limits

- Timing windows cover the implemented cards; new timing points and several glossary keywords still need card-driven additions.
- The frozen client may lack UI for some later mechanics; each new mechanic's DTO needs checking against the decompiled client first.



## Interaction checks for new cards

- Use `Shared/AttackEvent.cs` for a standard targeted attack. For an explicit
  damage effect set `Damage = new(DamageOrigin.Ability, Ranged: true)` when
  printed. Keep the amount on the effect. Do not invent a detail suffix.
- Use `Shared/EnemyUpgrade.cs` for a minion upgrade with the same targeting
  and expiry. Route a departing host through the leave-play path and
  `DetachFromHost`. Keep stage transfer separate. Check every seat's zones.
- Return a trigger for its controller. Keep the event subject separate from
  `TriggerOffer.PlayerId`. For a payment choice use `PrependPaymentOffer`.
  Verify the next player's options after a pass and the original seat on return.
- Follow `tests/Engine/R8Checks.cs`. Save at the pause, restore, use the same
  command and compare events, zones, decision owner and RNG. Undo and take
  the other branch. Check the projected choice on both boards.

## Earlier milestones

[Historical engine changes](history/architecture.md) include the following original sections.

### C5.7 the Invocation deck and other Doctor Strange hooks

[Original notes](history/architecture.md#c57-the-invocation-deck-and-other-doctor-strange-hooks)

### C5.6 Preparation cards and other Black Widow hooks

[Original notes](history/architecture.md#c56-preparation-cards-and-other-black-widow-hooks)

### C5.5 basic-power interrupts and other Thor hooks

[Original notes](history/architecture.md#c55-basic-power-interrupts-and-other-thor-hooks)

### C5.4 several villains in play

[Original notes](history/architecture.md#c54-several-villains-in-play)
