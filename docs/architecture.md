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
| `content/` | Game data: `supported.json` (playable setups), `identities.json`, `scenarios.json`, `decks.json`, `cards/<pack>.json` (pinned MarvelCDB snapshots). `mvp-manifest.json` and `coverage.csv` are the frozen MVP inventory, still checked by tests. |
| `src/Compatibility/`, `src/Host/` | Client-facing adapter, projection, saves and the web host |
| `vendor/client/`, `client-patches/`, `assets/mvp/` | Frozen client snapshot, its bootstrap overlays, pinned card art |
| `tests/` | Engine checks, DTO contract tests, host tests, continuity tests, browser helpers |
| `tools/` | `Compare` (replay of reviewed live traces), `Observe` (recorder and browser smokes), `Offline` (network-guarded acceptance), `Package`, `Refactor` (gate and guardrails) |
| `research/` | Live-observation archive and observer instructions; still the reference for look-and-feel questions |
| `docs/legacy/` | MVP-era plans, milestone reports and validation rounds (historical) |

## Engine

**State.** `GameState` holds everything needed to resume exactly: card instances and zones (hidden deck order included), the player and villain lists (the first player token, the current player and the active villain counter), the main scheme, the effect queue, the pending decision / payment / interrupt window / activation / acknowledgment, usage limits, lasting effects, RNG state and the command and event logs. A checkpoint is this state serialized to JSON. It records `SchemaVersion` (9), `RulesVersion` (1) and the `GameSetup` it was built from. Schema-6, 7 and 8 checkpoints migrate: the single player and villain become one-element lists, schema 6 also gains the empty environment zone, and every older save gains the empty Invocation deck and discard zones (zones stay in declaration order). New optional fields default to their prior behavior. Older schemas, another rules version, unknown setups and cards outside the catalog are refused.

C3a keeps schema 6 and rules version 1: payment and lasting-effect fields are additive with defaults matching old saves; enum values are appended. Existing setup signatures and reviewed replay results remain unchanged. New C3a pauses have restart/undo coverage.

**Commands.** `GameEngine.Apply` copies the state, applies one command, drains the effect queue until it needs player input, validates the result and returns it. A `RuleViolation` anywhere rejects the command and leaves the original state untouched (D016). Every continuation that can wait for input is serializable data, never a call stack, so any pause survives save, restart and undo.

**Randomness.** A deterministic xorshift generator is seeded per game. Tests and the comparison runner can inject an outcome tape instead (D020).

C3c adds player setup hooks after mulligan, source-based damage immunity, and ordered Specials stored in ordinary effects/choices. The optional suspended-window field defaults to null; checkpoint schema remains 6.

**Setup.** `Create(gameId, seed, setup)` builds a game from a `GameSetup` (identity, deck, scenario, difficulty, modules). `Catalog.Recipes` derives the player deck, the encounter deck (scenario + difficulty + module sets + the identity's obligation, by card set code) and the nemesis set. Villain stages and main-scheme stages come from `scenarios.json`. Stage advance and main-scheme completion are generic engine code.

### Content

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

- Solo only: `GameState` lists players and villains (R7), but hands, decks and play areas are shared zones and every setup has one player. Per-player values multiply by `PlayerCount(state)`. Several villains work, each with its own encounter deck (`CardInstance.Pile`), with The Wrecking Crew (C5.4) using four.
- Timing windows cover the implemented cards; new timing points and several glossary keywords still need card-driven additions.
- **Platforms:** the server is built and packaged for Linux x64 only; other server platforms are deferred. The client is the browser, so in principle any device on the LAN with a modern browser can play. Only Chromium is exercised by the tests; other browsers and audible sound output are untested.
- The frozen client may lack UI for some later mechanics; each new mechanic's DTO needs checking against the decompiled client first.

## C3d scenario mechanisms

`CardInstance.FacedownSourceId` points to the environment supplying a facedown minion's definition.
The physical definition and owner remain unchanged. `Definition` reads the environment's role,
and `Script` suppresses the player card's abilities. Moving it out of the minion zone clears the
role. Checkpoint validation enforces the owner, zone and environment relationship. Environments
are an appended zone, participate in modifiers/triggers and project through the frozen DTO.

The minion activation step selects each still-engaged minion once as that step proceeds. This
includes Drones or Weapons Runner created during the villain's activation. Activation state
tracks actual damage/threat and a dynamic attack bonus; Ultron II recalculates that bonus after
boost effects. A defending ally defeated by a boost makes the attack undefended.

Main-scheme scripts can prohibit threat removal and react to positive phase-start threat.
Enemy damage and scheme completion expose trigger points used by armor and Program Transmitter.
Losing a hit-point modifier checks remaining minions for defeat. Encounter quantity overrides
in scenario data disambiguate aggregate database records from physical variants.

## Core Expert and remaining modulars (C3e)

Attachment scripts can return multiple legal hosts through `AttachmentTargets`; ties use
serialized CardChoice effects. `EnemyWouldBeDefeated` runs replacement interrupts before
minion defeat, including defeat caused by losing an HP bonus. Entry Toughness uses the
enemy's status storage for both minions and villain stages. Encounter discard-until effects
stop at the first deck reset. These hooks add no persisted fields; schema 7 / rules 1 remain.
The villain's stored stage is its position in the selected sequence; the DTO displays the
printed stage, so Expert begins at II.

### C5.1 encounter continuations

Indirect damage uses a pending decision with a total and a complete allocation command.
Capacity validation precedes mutation; allocated packets retain their targets through
prevention windows. Encounter flips change the definition on the existing instance.
A card-driven stage-face hook preserves Risky Business’s face between stages.
Main-scheme completion queues advancement after its completion effects. Quickstrike can
pause an activation during stage advancement; a serialized `RestoreActivation` effect
holds the parent until the nested activation finishes. Older schema 7 saves default the
new optional fields and require no migration.

### C5.2 player timing and costs

Card scripts can modify play costs and require an additional ally attack cost. Actual
ally plays are counted separately from putting allies into play, so Steve Rogers’s
first-ally discount and Quinjet/Make the Call follow their printed timing. Lasting
discounts may filter by trait/type and consume only on a qualifying play.

Character defeat and hero defense use interrupt windows. Side-scheme defeat interrupts
resolve before the scheme and its attachments leave play; responses follow cleanup.
Multiple optional turn-begin responses can be chosen in order through serialized offers.
Restricted cards use a discard choice when the player controls more than two. Existing
schema 7 saves default the additive timing and lasting-effect fields.

OCTGN reprints share identifiers. Imports resolve shared IDs to the lowest card code,
which keeps older imports stable as packs load. JSON and text imports preserve explicit
pack choices. Single-option multi-selections now run their completion effect, fixing
Legal Practice with one remaining card as well as supporting Shield Toss.

### C5.3 event and boost timing

Every played event remains in `Resolving` through its interrupt and effects, then enters
discard before its response (Q3.1: until C11.4 only when an identity or upgrade observed
played events; a deck the event empties now resets without it, per the April 30, 2026 ruling). Serialized effects hold paid symbols and any suspended outer
window. Damage/threat modifiers belong to that event instance and clear on completion.
Unrelated queued work resumes after the event and its responses. Terminal events do
not restore continuations after game over.

Eligible boost interrupts split boost resolution into individual card continuations;
canceling icons preserves the star ability. Existing games without eligible boost
interrupts keep their observed acknowledgment ordering. An attack-initiation window
supports Nova before defender selection; defeating the attacking minion ends its attack.
Defeat windows remain suspended through Red Dagger's damage and return. Overkill waits,
and modifier cleanup cannot open that same pending defeat a second time.

Resource sources can restrict the card being paid for. The same eligibility is used for
cost affordability, actual payment, fuzz commands and client availability. Discard-play
scripts expose legal play actions without moving the card into the hand, including on
cancel. `EndOfRound` modifiers survive player-turn and phase boundaries. The checkpoint
schema remains 7: all added fields have defaults and enum values are appended.

### R7 players and villains

`GameState.Players` and `GameState.Villains` replace the single player and villain (D033).
Helpers in `Sides.cs` find a villain by card (`VillainOf`), list villains in play, move the
active villain counter, read one encounter deck (`EncounterPile`) and give player order. A
scenario lists several villains in `scenarios.json` (`villains`: key, stages, order,
encounter sets). A villain defeated while others remain leaves play; the main scheme's
`VillainDefeated` hook handles scenario cleanup. See [R7](history/progress/r7.md).

### C5.7 the Invocation deck and other Doctor Strange hooks

An identity may name an `invocationSet` (`identities.json`): its cards start shuffled in
`Zone.InvocationDeck` (schema 9), with their own `InvocationDiscard` (`Invocation.cs`).
`ResolveInvocation` moves the top card to `Resolving`, runs its script's `InvocationSpecial`, then
`FinishInvocation` puts it in the Invocation discard, reshuffles an empty deck, and for Master of
the Mystic Arts returns it to the top. Invocation cards are resolved, not played. A card captured
under a scheme (Open the Dark Dimension) is shuffled back when its holder leaves play (`Discard`).
Spell Mastery is a paid identity action whose cost is the top card's; `PaidAbilityName` names the
payment for the client. Other hooks: `CancelsPlayedEvents` on an attachment to the hero
(Counterspell, checked after status cards, in both play paths); `DiscardWithoutTarget` (an
attachment with no host is discarded without surge); `InterceptsAllyAttack` (Iron Fist's interrupt
queues the attack itself, so a defeated target means no attack); `TargetCostModifier` with
`Cost(s,id,target)` and a target chosen before paying when targets cost differently (Iron Man);
`Activation.ReadyIfUndamaged` (Desperate Defense); a `HeroDefended|undamaged` window detail
(Unflappable); and `Expiry.UntilUsed` for a cost increase that waits for the next event
(Physical Toll). Make the Call's targets now account for its own cost, which Physical Toll can raise.

### C5.6 Preparation cards and other Black Widow hooks

A Preparation card's ability ends with `Preparation.Resolved`, an after window
(`PreparationResolved`) that offers Widowmaker and Synth-Suit. New windows and events: `Surge`
(interrupts to the surge keyword, before the next card), `AllyDefeated` (after an ally is defeated
and discarded), and boost-card windows on villain schemes as well as attacks (`Detail` says which;
Preemptive Strike stays attack-only). A cancelled boost ability (`boost:ability-cancelled`) keeps the
card's icons. `Notify` defers its notice behind an open decision or window, so a single optional
response offered as a step finishes (Quake after a minion schemes) no longer collides with the
step's notice. Thor's Defender of the Nine Realms now uses `DiscardUntil`, which stops at the
encounter deck's reset (RR Encounter Deck).

### C5.5 basic-power interrupts and other Thor hooks

A basic attack or thwart that is not replaced by stunned or confused opens a `BasicPower`
window when an interrupt can change it (Mean Swing, Teamwork); the window's amount becomes the
power used, and without an option the power resolves at once as before. `PendingWindow(state)`
finds a window paused by a card's own choice (Teamwork's ally) so the choice can change it.
`Trigger.ReplaceIf` is a forced interrupt that resolves and then decides whether it replaces
the event (Loki). New card hooks: `OwnCostModifier` (Hercules, while in hand), `VariablePlayCost`
("spend X" events keep the payment open; the card reads its paid cost), and
`TargetThreatModifier` for cards attached to the main scheme (`MainSchemeLimit`), which are
discarded when the stage advances (RR Main Scheme). A `damage-ignoring-tough` detail deals
damage past a tough status card, which stays.

### C5.4 several villains in play

The Wrecking Crew uses R7's villain lists with card-driven hooks, all generic:
`SchemeRedirect` (a villain schemes onto his side scheme), `PersistsAtZeroThreat` (signature
side schemes), `BlocksThwarting` (an attachment stopping thwarts, but not other threat removal,
on its scheme), `PreventsAttack` (Distracting Taunts), `ExcessDamage` (Radioactive Buildup),
`MustDefendWithAlly` on attachments (Ramming Speed), a `ThreatPlaced` event after threat lands
on a side scheme, and `Activation.Then` for effects that follow the current activation
(Escaped Convict). `SchemeTargets(state, source)` leaves out thwart-blocked schemes when the
source thwarts (identity, ally or a "(thwart)" ability). `ScenarioDefinition.PlayerEncounterCards`
leaves out obligations and nemesis sets. The attack event's amount is now the damage dealt
(previously 1 or 0); every existing reader only tests for more than zero.

### C6.1 Crossbones: separate decks, attack keywords and delayed effects

A scenario's `separateDecks` names encounter sets that form a face-down deck of their own: their cards are in the
encounter recipe and the encounter deck zone, tagged with the deck's key as their pile, so ordinary draws, counts
and projections skip them; revealing one clears the tag, after which it is an ordinary encounter card (Crossbones'
Experimental Weapons). Incite X is resolved at the start of `RevealEffects` by queuing the threat and re-entering
the card's When Revealed resolution. An attack has piercing or ranged when its enemy has the keyword (printed or
granted) or the attack gained it (`Activation.Piercing`/`Ranged`); piercing acts in `AttackDamage`, ranged skips
retaliate. `Activation.Delayed` effects run after the activation before its retaliate and responses (Hydra
Jet-Trooper); `NoBoostCards` blocks every boost card; a card that initiated an attack can resolve its later
sentences after the initiation interrupts (`ResolvesAfterAttackInitiation`, Weapon Master). Encounter attachments
now run `InitializeInPlay` when they attach (the Machine Gun's ammo). The EnemyAttacked event carries `Undefended`.

### C5.8 form restrictions, physical payments and Hulk timing

`CanSpendFromHand` applies to regular payments, interrupt payments and encounter payments.
`SpendOnlySymbol` rejects every mismatched resource, including overpayment; physical-only
bonuses inspect the actual symbols after payment. Interrupt handlers now receive those
symbols. `BasicPower.Overkill` carries Hulk Smash’s modifier through nested choices.
`PlayerTurnEnded` resolves forced interrupts before the discard/draw step; `FormChanged`
resolves forced responses before optional responses. `ThreatRemovalBlocked` is computed
from current play state; moving threat obeys removal restrictions without being a thwart.

Activations optionally record `IdentityDamageDealt`, separate from damage to a defending
ally. The `EnemyAttackResolved` response window carries that amount. An explicit activation
target supports Clash of the Titans’s ally attack; `AtAlly` marks it (also on the
`AttackInitiated` and `EnemyAttacked` events) so “attacks you” abilities and
`MustDefendWithAlly(activation)` can skip it, since a defending ally also becomes the
target. The new persisted fields are optional and omitted when unused; older checkpoints use the previous total when their target is the
identity. The schema remains compatible. Unique-card comparisons use identity titles and
alter-ego names in both forms, following the Rules Reference.

### M1.1 Local multiplayer: each player's zones and turns

`GameState.Zones` is a view (`ZoneView`) for the player acting now (`CurrentPlayer`): a player zone (identity, deck,
hand, discard pile, play area, Invocation decks) resolves to that player's own list, the others to the shared lists.
The first player's lists stay in the stored dictionary (JSON `Zones`), so solo checkpoints are unchanged; each other
player's are on `PlayerState.Zones`. `Move` routes a card by its controller: its owner, else the player it is assigned
to (an obligation in play). `GameSetup.Seats` lists the other players' identities and decks; `Identity(s)` is the
current player's. Mulligans, turns and the discard step go in player order; `EffectKind.SetPlayer` turns the villain
phase to each player for the villain's and their minions' activations, and `EffectKind.PlayerSetup` runs each player's
setup abilities after the mulligans. Card scripts keep reading "you" as `s.Player`. Schema unchanged: the new fields are
written only when set.

### M1.2 Local multiplayer in the client

`EngineProjection` projects every seat with `PlayerDto` under that seat's perspective; `WireId` keys a seat `local_N`
when there are several (solo keeps the engine's player ID). The adapter's `ChooseSetup` turns a `play-preset` (with
`ExtraSeats`) or an `api/game/local` request into a `GameSetup` with `Seats`; the latter creates the game under the
client's GUID. A command acts for the current seat (`s.Player.Id`) after checking the wire ID against
`WireId(s, CurrentPlayer)`. A session keeps every seat's client ID for the hub; undo history on load is checked against
the whole seat list, not the seat acting now.

### M1.3 Local multiplayer: between players

Card scripts read "you" as `s.Player`, so another player's cards are read and resolved as that player:
`AsPlayer(s, p, …)` switches `CurrentPlayer` for a read; `CollectTriggers` adds each other player's identity and play
area (not "your turn" events), and `ForPlayer` wraps their trigger so its effects run between two
`SetPlayer`/"perspective" effects and its immediate resolution as that player. `s.Concerned` (not saved) names the player
an event or window concerns while another player's cards are read; `ConcernsYou(s)` lets a script keep text such as
"when you reveal" or "an attack against you" to its own player. A window asks its own player first, then each other
player in turn as that player (`AskNextSeat`, `InterruptWindow.Home` and `Passed`), so payments and the client's seat
follow; windows after something one player did (form change, attack, defense, event, ally, basic power, cleared scheme)
are that player's only. Another player's hero or ally may defend (`Defenders`); the attack then resolves as the
defender's player (`Activation.Home` returns play when it finishes). Friendly lasting bonuses apply to the source
owner's characters. New saved fields are optional and written only when set.

### M1.4 Local multiplayer: card text naming players

`EachPlayer(s, source, act)` runs a part for each player in player order from the first player, as that player; what
the part queues runs as that player (wrapped in `SetPlayer`/"perspective" effects), then play returns. A part that asks
each player something builds its effects with `EachPlayerEffects`; `AsFirstPlayer` / `AsPlayerFor` act as one player
(staying with them while they answer). `ChoosePlayer` offers each player and runs the chosen effects as them.
`CardInstance.ControllerId` (written only when set) puts a card in another player's play area while its owner keeps it:
zone lists route play-area cards by controller and everything else by owner, and `Controls(s, id)` answers "you
control". `LastingEffect.Player` keeps a chosen player's discount or bonus to them. An obligation revealed by another
player resolves as its hero's player.

### M1.5 Separate game areas (Kang)

`GameState.Areas` (written only when set) holds each game area of its own: its main scheme, villains and area zones
(villain, main scheme, side schemes, minions, attachments, environments). `PlayerState.Area` and `CardInstance.Area`
place a player and a card; `MainScheme`, `Villain(s)` and the area zones are the views of the player acting now, so card
scripts are unchanged and cannot reach another area. The stored (central) scheme, villains and zones keep their JSON names.
"Each player", other players' abilities, windows and defenders are the area's players (`AreaPlayers`, `OtherPlayers`);
per-player values count them (`PlayerCount`). The villain phase places threat on each area's main scheme; the end of the
round and of the player phase (`PlayerTurnEnded` with Amount 1) reach every area. `CreateGameArea` and `JoinGameArea`
create and merge areas; `CardScript.AreaAbandoned` runs on an area's main scheme when all its players are defeated.
Queued switches to another player are a stack (`GameState.Perspectives`): "perspective" begins one (skipped for an
eliminated player), "perspective-end" returns to whoever was acting.

### C7.6 Scarlet Witch: counting boost icons

`BoostIcons` is the one count of an encounter card's boost icons: printed, its own `BoostIconBonus` and every card in
play's `BoostIconModifier` (The Next Evolution). A count an ability can change goes through `EffectKind.CountBoost`,
which opens a `BoostCounted` window; a villain's boost card uses the existing `BoostRevealed` window. Chaos Control
records an override and the Crest a delta on the counted card (the Crest asks its direction as the window closes), and
`CountedBoostIcons` applies and clears them for the source's continuation. Two more windows: `AllyAttacking` (an ally's
attack amount, Last Stand) and `SchemeCleared` (after the hero or its thwart event removes a scheme's last threat, Turn
the Tide). No schema change.

### C7.5 Quicksilver: readying, X costs and overpaying

Super Speed responds to the `BasicPowerUsed` event (after a basic attack or thwart, and after a defended attack); its
once-per-phase limit is a round use keyed by phase. `Operations.Ready` readies upgrades flagged `ReadiesWithHero` after
the hero readies (Friction Resistance), and `CanReady` honours a ready lock counter (Need for Speed) like C7.3's form
lock. `AllyPowerBonus` adds to an ally's basic power as it is used (Scarlet Witch), `AttackDamageReduction` reduces
the damage a target takes from each attack (Vibration Resistance), and an activation's `StunIfUndamaged` stuns the
attacker after an undamaged defense (Never Back Down). The presentation's `VariableCost` (an X cost, printed -1, or
"spend X") and `CanOverpay` reach the client's card and payment DTOs. No schema change: the new activation flag is
optional.

### C7.4 Wasp: divided amounts and a cost to attack

`Divide` asks the player to divide an amount among targets with the indirect-damage allocation decision: each option
carries its target's effect for 1, which the allocation scales (`AllocationTargets` gives each target the whole amount).
An identity face's `DividesBasicPower` (Giant Wasp) turns the basic power's effect into an `EffectKind.Divide`, built
after the basic-power window so Rapid Growth's change to Giant form counts. `BasicAttackCost` (Mother's Orders) opens a
paid-ability payment on that card before a basic attack; its target travels in the payment, and the paid ability resumes
the attack. No schema change.

### C7.3 Ant-Man: a three-sided identity, Team-Up and blank text boxes

An identity's `secondHeroFace` (Ant-Man's Giant face; `heroFace` is Tiny) makes it three-sided. The player's `Form`
stays hero or alter-ego, and the identity card's definition is the current face, so stats, traits, hand size and the
face's script follow it. `FormTargets` lists the faces to change to; the `ChangeForm` command names one
(`ChangeFace`), and its after window's detail is the new form, so "after you change to this form" resolves through
the new face's script. `ChangeToOtherHeroForm` serves card effects, which do not use the turn's change. The
projection sets `identityHasThirdForm`, the current hero face's art, and the forms as named `targetOptions`.
Team-Up is a deck rule (`DeckRules.TeamUp`) and a play restriction in `PlayPrevented`. Tech Theft blanks Tech player
cards: `Script` returns the blank script and `HasKeyword` sees no printed keywords while it is in play. New hooks:
`OnSpent` (Pym Particles), `IgnoresAllyLimit` (Stinger), `AbilityRequiredSymbolFor` (Wrist Gauntlets), the
`AllyThwarted` event (Power Gloves), `OpenPayment` (Team-Building Exercise), and a form lock counter (Care for
Cassie). A defeating attack's after window carries its excess damage (Moment of Triumph). No schema change.

### C7.2 Villainous

A minion with villainous is given one boost card as it activates (`DealActivationBoost`), resolved like the villain's.
Boost abilities giving "the villain" another boost card do so only while the villain activates.
`PreventsIdentityAttack` restricts the identity's attacks only (Fear of Kang): `EnemyTargets(byAlly)` lifts it for
allies. No schema change.

### C7.1 Kang: deferred stages and obligations in play

A villain script may defer its stage change to the end of the phase (`DefersVillainAdvance`), choose the next stage
(`NextStageFace` with state), start afresh (`KeepsStateOnStageChange`), and a main scheme may take over its own
completion (`TakesOverCompletion`). Obligations that stay in play sit in Supports and are projected as the player's
Obligations. Further hooks: `PreventsPlaying`, `DiscardedInsteadOfReady`, `BoostIconBonus` and the
`BasicPowerUsed` event. No schema change.

### C6.7 Spider-Woman: two-aspect decks

An identity's `aspectCount` (Spider-Woman: 2) switches deck validation to two aspects with equal counts, the hero
set's aspect-coloured cards counting by aspect; `DeckCheck.Aspect2` and `DeckDefinition.Aspect2` carry the second
aspect to the client's `aspect2`. A deck's `Aspect` stays its primary aspect, which is what the setup request sends.
The identity's `OnCardPlaying` hook runs as the player plays a card (both the play path and interrupt events).
The keyword parser skips reminder text printed without italics. No schema change.

### C6.6 Hawkeye: playing held cards and player attack keywords

A card in play may let cards held beneath it (`Zone.Captured`) be played as if in hand (`PlaysAttachedCard`,
Hawkeye's Quiver) and show them faceup (`HoldsFaceUp`); `DiscardPlayCards` lists every playable card outside the
hand, which the projection shows as phantom hand cards. A player's attack gains piercing from a `-piercing` damage
detail or the attacker's keyword, and ranged from the attacker's keyword (the Bow grants it to Arrow events), in
`DealDamage`. `IgnoresCrisis` lets a card target the main scheme through crisis icons (Cable Arrow), and an
activation's `PreventAll` zeroes its damage (Mockingbird). Deck rules, the catalog and the verifier keep a hero
set's cards, whatever their aspect, to that hero. No schema change: the new activation flag is optional.

### C6.5 Red Skull: the side-scheme deck and The Red House

The side-scheme deck is a pile (`separateDecks: {"sidescheme": []}`, no sets): 1A's setup tags each encounter side
scheme except The Red House. A revealed side scheme keeps its tag, so discarding it lands in the pile's own discard
pile; `TakeFromPile` reshuffles that pile without the encounter deck's acceleration token. Two script hooks:
`BlocksDamageTo` lets a card in play prevent damage to another (The Red House), checked in `CanDamage`; and
`AllyThwartMayUseAttack` makes an ally's thwart against that scheme a THW/ATK choice resolved by the scheme's
script. The hero's choice is a window ability in the existing basic-thwart window. No schema change.

### C6.4 Zola: test counters and Tech attachments

Zola reuses the C6.3 hooks: `DefeatedRemovesFromGame` returns Hydra Prison's allies (the player's own cards in
`Zone.Captured`), and `CardEnteredPlay` forced responses on minions drive Zola's Experiments. Test counters are a
main-scheme card counter, so they leave with the stage; the projection types them as `Test` tokens. Tech
attachments add hit points through `ModifyStat(HitPoints)` on their host. No new engine state or schema.

### C6.3 Taskmaster: set-aside cards, captive allies and attack damage

A scenario may list `setAside` cards created out of play at game start (the Captive allies, which the
encounter recipe would not include as allies), and `clientFixedModules`, its own sets the client's setup
request always adds (OfficialCatalog `DefaultModules`: Hydra Patrol); the adapter expects them in the
request, does not count them as a choice and lists them in the created game's modules. A side scheme's
`DefeatedRemovesFromGame` hook resolves what its defeat does to cards beneath it (`Zone.Captured`) before
the discard; Captured by Hydra gives the ally to the player, changing its `OwnerId` (RR Ownership and
Control: a scenario-specific player card taken under control). The projection masks encounter-owned
facedown cards beneath a card. `DamageWouldBeDealt` carries `Attack` for damage from a player's attack
(Photographic Reflexes). Any minion entering play raises `CardEnteredPlay` forced responses (Training
Camp). An ally played from hand opens an `AllyPlayed` after window when a paid response can be used.
`MatchesUniqueInPlay` implements RR Unique Icon matching for Shadow of the Past. Checkpoint schema 9 /
rules version 1 are unchanged: the new window kind and fields are appended or optional.

### C6.2 Absorbing Man: environments and phase-step responses

`PutEnvironmentIntoPlay` calls the main scheme's `BeforeEnvironmentEntered` hook before moving
the new environment into play. None Shall Pass discards the other environments there. Reveal uses
that entry path and then normal surge; setup and boosts call it without revealing. Derived traits
use the existing `GrantedTraits` hook. A main scheme opting into `UsesVillainPhaseStepOne` queues
`VillainPhaseStepOneEnded` after phase-one threat and its prevention windows, including zero threat.
Delay is an ordinary card counter; projection sends typed tokens to the main-scheme and card DTOs.

Boosts marked `BoostRevealsCard` use the existing sequential boost resolver so their reveal finishes
before the next boost checks traits. Ball and Chain's entry updates the current activation's stat.
Card counters, decisions and effects use checkpoint schema 9 / rules version 1; the new effect kind
is appended, and existing checkpoints remain readable. Sandbox fixtures can specify environments
and main-scheme counters. No campaign behavior is added; the final main-scheme counter remains saved.
