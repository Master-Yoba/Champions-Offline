# Client DTO notes

What the frozen client (snapshot `client-ab4d4c34a009b9b3`, captured 2026-12-14, previously `client-d0c6e2996666ca00`; before I9 `client-bfe2535d0de23553`, before I8 `client-fba4b57b9893cb4e`) sends and expects, read from its decompiled assemblies. It covers the parts content work needs; the frozen shared types in `tests/Compatibility` remain the authority for exact serialization. Roadmap item I4.

**I11 upgrade (2026-12-14, changelog 2026.12.13.2).** The new Shared assembly keeps all previous properties. Classic remains the default. The optional [Arena table](operations.md#arena-table-opt-in) uses the same local game contracts.

- Deck validation and save accept an empty `draftSlots`. Preset setup accepts empty `deckSlots` and null `oneShotId` and `oneShotScenarioId`. The host refuses unsupported selections before creating a game or writing a deck.
- [I15 rewind](history/progress/i15.md) accepts a bodyless `POST undo?steps=N` for 1–32 retained actions. Omitting the query means one. Only the successful reply reports `undoneSteps: N`. State reads and hub updates report zero.
- `undoHistory` lists the newest action first, with its description, one-based acting seat and null blocked reason. Finished games send an empty list.
- The client receives no custom heroes, account settings or encounter preview. These calls do not contact an upstream service. Preferences stay in browser storage.

**I14 villain phase playback.** Computed snapshots carry the latest command's
`beats` batch. A beat has a monotonic `seq`, `villainPhase`, a caption, a list of
signed changes and an optional reveal. The host still waits for the same decision
and acknowledgement commands. See [playback behavior and tests](history/progress/i14.md).

**I13 snapshot fields.** See the [projection audit](history/progress/i13.md) for scope and checks.

- Each computed game sends `stateSequence = localRevision + 1`. The client reserves zero for unsequenced snapshots. Repeated reads keep the same sequence and accepted commands, including undo, advance it. The host still checks commands against `localRevision`.
- Each seat supplies its primary `aspect`, a qualified `heroTitle` and, for Giant or Tiny hero forms, `identityModeLabel`. The current face still supplies `heroName`.
- Warren uses `identityHasThirdForm` and the `ChangeForm` action’s `targetOptions` for Angel and Archangel. The chosen face supplies `identityCardId`, `heroName` and `heroImageUrl`. The two heroes have different names, so they need no size label.
- `iconSources` groups in-play card IDs by `crisis`, `hazard`, `acceleration` and `amplify`. `textBlankedCardIds` marks blanked cards in play. `activationOrder` counts from the active villain in rotating encounters.
- `attackPiercing` and each defender's `hasTough` let the client explain damage prevention. Attack damage windows supply `attackLine` and threat placement windows supply `incomingThreat`.

**I8 upgrade (2026-09-30).** Only `MarvelChampions.Web.Client`/`.Shared`, `index.html`, six v2 stylesheets and `data/vt-challenges.json` changed; the .NET runtime and other libraries are identical. Game DTO changes are optional additions the host may fill later: `GameStateSnapshot.RemovedFromGame`/`RemovedFromGameCount` (a removed-cards viewer), `Mission` and `GameAreas` (a MISSION side scheme and multi-table play), `PendingDecisionDto.EncounterRevealIndex`/`EncounterRevealTotal` ("Encounter card X of Y"), `InterruptOptionDto.PrintedCost` ("N less than printed") and `Counters`, `CardChoiceOptionDto.SourcePile`, `DefenderOptionDto.CannotDefendReason`, `VillainLedgerEntryDto.Outcome` and `VillainLedgerCardDto.UniqueId`, `PlayerStateDto.GameAreaId`, plus multiplayer alliance payments and defend offers. The hub adds only campaign-run methods (`WatchCampaignRun`, `CampaignRunUpdated`). Campaign pages (`/campaigns`, `/campaigns/{id}`, `/campaigns/run/{id}`, `/campaigns/join/{code}`) are not gated; they need a signed-in user and `api/campaigns/*` (roadmap G1/G2). New background requests on normal pages are answered by the host: `api/labs` (`campaigns: false`), `api/changelog` (empty), `api/league/active` (null). The deck builder's MarvelCDB import (`api/deck-builder/import`) is only on the hidden `/decks` and `/deck-builder` pages; `/deck-builder` itself throws a rendering exception in both snapshots (live client bug).

**I9 upgrade (2026-10-18, live changelog 2026.10.17).** Again only the two app assemblies (DLL and PDB) among the boot resources changed; `index.html` adds `js/zone-drag.js`, `js/card-upright.js`, `js/card-language.js` and `js/coach.js` and four v2 stylesheets (`10-arena` … `13-command`). Game DTOs gain optional fields only; the hub gains only the server-to-client `OpenTablesChanged`. What the host now fills or accepts:
- `PlayerStateDto.Deck` is **shown** by the new board ("See what's left in your deck, in name order, not draw order") exactly as sent, so the projection sends it by name, then code and ID (never the draw order).
- `InterruptOptionDto.Requirement`: the resources a paid ability needs, one entry per point of cost ("Energy,Mental" listed; a single symbol repeated). The payment panel holds back the rest of the hand once the cost is met **and** the requirement is among the picked resources (wild counts); it only gates that hold-back, not the confirm button. Red Dagger's "different types" names no symbol (`Different`), so the hand stays open and the engine checks the types. The card-payment `requirement` uses the same rule.
- `GameStateSnapshot.GameStats` (the result screen's Stats tab, shown when non-null): sent once the game is over, with `Players` (`PlayerGameStatsDto`): damage to villains and minions and threat removed from main and side schemes by cards the player owns, attacks their characters defended, cards played and the three most played. `DamagePrevented` is not tracked (0); no `GameDuration` (the client then shows no time).
- `PostGameContextDto.DifficultySets` (`Standard I`, plus `Expert I`) and `ModularSets` (set names), shown under the result.
- `CardDto.OwnerName` in multi-handed games: the owner's identity name, for a team-mate defending ("X steps in") and "(X's card)" on attachments.
- Requests: `CreateLocalGameRequest` adds `FirstPlayerSeat` (1-based; **0 is Random**) and `MainSchemeStage1/2`; each `SeatSetup` repeats `FirstPlayerSeat`; `MulliganRequest` adds `DecisionId`; `DeckDraftDto` adds `Environment` (Legacy, Current, Limited) and `LimitedProducts`. The custom builder adds mode tokens to the module list (`GameModeTokens`: `heroic-N`, `escalation-N`, `skirmish-N`, `unseen-random-N`, `start-environment-<id>`, and **`team-up-swap`, on by default in multi-handed games**); the host drops `team-up-swap` (the Unique rule applies locally) and refuses the others as unsupported setups.
- Not used locally: `TutorialId` (Learn to play), `Competitive` (Civil War), `CityMap`, `IsPublicGame`/`SetGameVisibility` (Watch live), nameplates and hero rings, `DefeatNotices`, `GameLogEntryDto.Cards`, `VillainStateDto.OtherForms`, `SchemeStateDto.Siege`, `GameAreaDto` encounter counts, `AvailableActionDto.AnyPlayerMayTrigger`, the card library (`api/library…`).
- The Decks page's "Import a deck" (was "Import from MarvelCDB") takes a MarvelCDB or MC4DB link, a deck ID (the existing import request) or a pasted card list ("3x Drop Kick"), which the client parses against the deck catalog into a draft without a request. The deck name input is `.db__deckname`; the cost curve's columns are `.db__curvecol` (the class clash with `.db__bar` is gone).
- The villain art of the daily, weekly and random challenge cards is now requested as `/images/cards/<code>.webp` (formerly an external host).

**Regenerate the source:** `./scripts/decompile-client.sh` writes C# for `MarvelChampions.Web.Client` and `MarvelChampions.Web.Shared` to the ignored `.local/decompiled/` (ILSpy from `.cache/tools/`). The assemblies ship with PDBs, so names are real. Main files:
- decision DTOs: `Shared/…Models/PendingDecisionDto.cs`, `CardChoiceOptionDto.cs`, `InterruptOptionDto.cs`, `DefenderOptionDto.cs`;
- the `?ui=v2` board: `Client/…Components.Game.V2/BoardV2.cs` and `PromptHost.cs`;
- requests: `Client/…Services/GameApiService.cs`;
- setup: `Client/…Pages/Play.cs` and `Client/…Services/OfficialCatalog.cs`.

## Account requests (G1)

`CustomAuthStateProvider` signs the client in from `GET api/auth/me` (`{success, message, user: {id, email, displayName, isAdmin}}`), cached for 30 s. `Login.cs` posts `api/auth/register` (`{username, email, password}`) and `api/auth/login` (`{email, password, rememberMe}`), expects the same reply and then loads `/history` (the host redirects it to `/`). The account menu (`V2Account`) links Profile (`/profile/edit`), My records and History, and posts `api/auth/logout`. `EditProfile` uses `api/profile/me` (`MyProfileDto`: `slug`, `displayName`, `bio`, `isPublic`; `PUT` errors as `{error}`), `api/auth/password-status` (`{hasPassword}`; without one it offers "Set a password", as for Discord accounts) and `api/auth/change-password` (`{currentPassword, newPassword}` → `{success, message}`; the client requires 6+ characters). `DifficultyPreferenceService` reads and posts `api/user-preferences/difficulty` (`{standardDifficulty, expertDifficulty}`). Signed in, the client also asks for Endeavor state, the alt-art wall, campaigns and runs, challenge progress and daily/weekly assignments (and posts played/won/assignments); Endeavor and campaigns use local profile data.

## Modular sets (C6.1)

`OfficialCatalog` preselects a villain's recommended sets in order (`PreselectedModules`; Crossbones: Hydra Assault,
Weapon Master, Legions of Hydra), lists fixed sets it always sends (`DefaultModules`: Hydra Patrol for Taskmaster)
and enforces an exact count only for villains with `ExactModularCount` (The Hood). The setup request's `moduleIds`
lists the difficulty markers, then the sets in the order they were picked; the host matches them in any order.
`/__local/supported` reports each villain's set count (`moduleCounts`) for the picker patch. A required set the
client always adds (Taskmaster's Hydra Patrol, shown picked and disabled) is the scenario's `clientFixedModules`:
the host expects it in the request, does not count it toward `moduleCounts` and lists it in the game's modules.
A facedown card beneath a side scheme (C6.3: a Captive ally under Captured by Hydra) is a `Tucked` attached card
with the player card back; when the scenario owns it, its code, name, text and stats are blanked. An ally played
from hand with a paid response opens an `InterruptSelection` with `triggerType` `AllyPlayed`. Zola's test counters
are a typed `Test` token on the main scheme (C6.4); Hydra Prison's held ally is the player's own card, so it is shown.
Cards held faceup (Hawkeye's Quiver, Marked for Death; C6.6) keep their face in `attachedCards`; an Arrow held by
the Quiver is also a phantom hand card (`isPhantom`, as Lockjaw in the discard pile), played through the normal
payment picker. Valkyrie's set-aside Death-Glow (C11.5) is one too while Death Perception can play it, and stays one during
its payment; `HandFan` still names it "(in your discard pile)", as it does the Quiver's Arrows. A "when you engage a
minion" interrupt (Anticipation) opens an `InterruptSelection` with `triggerType` `MinionEngaging`, which the client
shows by its prompt (it does not branch on the trigger type); so does a boost card about to be turned faceup (Defiance:
`triggerType` `BoostTurning`, prompt "A boost card on Rhino would be turned faceup.", which names the enemy, not the
facedown card). A Defense event held facedown beneath Jocasta (C11.6) is a phantom hand card as Black Panther's are, and
its interrupt is offered from there in `InterruptSelection` (`sourceLocation` "Hand"). An identity's action is the client's
**Ability** button (Vision's Density Manipulation). A two-aspect deck (Spider-Woman; C6.7)
validates with `aspect` and `aspect2`, which the client shows as "Aggression/Justice"; the setup request still sends
one aspect. A four-aspect deck (Adam Warlock; C10.7) validates with `aspect` "all" (`DeckRules.AllAspects`).
System Shock (The Mad Titan's Shadow campaign; C10.8) is an obligation held in hand: its alter-ego action is offered as
playing the card (`canPlay`, cost 1, a [mental] resource), and it is never offered to discard. Campaign allies the first
player controls (Cosmo, King Odin) are scenario cards in the player's allies.
Looking at a card (Falcon, Jessica Drew) is a villain-phase-style acknowledgment titled "The villain
activates" by the frozen client, a known presentation difference. Counters that the
client should show use `TokenDto.Type` (the projection types `ammo` as well as the earlier ones); an untyped
`name` token is ignored by the client.

## Requests the board sends

All go to `api/game/{id}/…` and return a `GameStateSnapshot`; the adapter translates them in `EngineAdapter.Translate`.

| Route | Body | Used for | Adapter today |
| --- | --- | --- | --- |
| `action` | `PlayerAction { ActionType, PlayerId, SourceCardId, TargetCardId, ResourceCardIds, AbilityIndex, Parameters }`. Action types: `PlayCard`, `InitiatePlayCard`, `Attack`, `Thwart`, `Recover`, `Defend`, `ChangeForm`, `UseAbility`, `UseBasicPower`, `AllyAttack`, `AllyThwart`, `Pass` (end turn), `Mulligan`, `DiscardCard`, `ConfirmDiscard`, `CancelPayment` | Every player-phase action and payment | Handled; `Parameters` unused |
| `choice` | `{ ChoiceId, PlayerId }` | `CardChoice` answers. **A multi-select sends one request whose `ChoiceId` is the chosen choice IDs joined by commas.** Pass or cancel sends `"pass"` or `"cancel"`. | Splits comma-joined IDs; engine checks bounds, duplicates and eligibility |
| `interrupt` | `{ InterruptId, ResourceCardIds, ResourceAbilityIds, TargetId }` | `InterruptSelection` answers. A null `InterruptId` means pass ("Do nothing"). | Handled; `InterruptId` is `windowId:cardId`; `TargetId` is rejected |
| `defend` | `{ DefenderId }` | `DefendDecision`: a defender ID, `no_defend`, or the confirm step | Handled |
| `indirect-damage` | `{ AllocationJson }` | `IndirectDamage` allocation across `IndirectDamageTargets` | Not routed; the engine assigns damage (Explosion) one point at a time through `CardChoice` |
| `villain-phase/continue`, `acknowledge` | none | Villain-phase steps and acknowledgments | Handled |
| `mulligan` | `{ CardIdsToMulligan }` | Setup | Handled |
| `undo` | none | Undo | Handled (with the local revision header) |

Not used locally: `leave`, `lfg`, `hero`, `ready`, `start`, `join`, `playtest`, `custom`, `simulate-turn` / `apply-simulation`, `debug`, `rules-lookup`, `settings/auto-resolve-encounters`.

### Local multiplayer (M1.2)

The setup screen's **Multi-handed** mode picks a game ID and sends `POST api/game/local` with `CreateLocalGameRequest
{ GameId, Players: [{ PlayerId: "local_N", HeroId, Aspect, MarvelCdbDeckId, PreconId }], VillainId, Modules, Difficulty }`;
it reads a `GameStateSnapshot` back and opens `/game/{GameId}`. The adapter chooses each seat's deck as `play-preset`
does (which also accepts `ExtraSeats`, as live) and refuses one seat, more than four, a hero chosen twice, a used or
malformed game ID. In a game of two or more seats, `players` is keyed `local_1`…`local_N` in seat order,
`IsLocalMultiplayer` is true, `ViewerPlayerId` is null, `ActivePlayerId` and `CurrentPlayerNumber` name the seat acting
now and a pending decision's `OwnerPlayerNumber` the seat it asks. Commands act for the seat acting now; a `PlayerAction`
naming another seat is refused. The hub's `JoinGame` accepts any seat of the game. Resume shows `PlayerCount`; post-game
and history list every seat's hero in `HeroNames` (history keeps the first seat's hero as `HeroName`).

Between players (M1.3): a window that another seat may respond to asks each seat in turn, as that seat (its
`CurrentPlayerNumber` and the decision's `OwnerPlayerNumber`), so the client shows and pays from that seat's hand. A
`DefendDecision` lists other seats' ready heroes and allies with their `OwnerPlayerNumber`, `OwnerName` ("Player N") and
`IsOtherPlayer`; the client offers them as "Player N steps in" and sends the chosen card's ID as `DefenderId`. The
defended attack then shows the defender's seat until it resolves.

Separate game areas (M1.5, Kang): `GameStateSnapshot.GameAreas` lists `GameAreaDto { Id, Label, IsTable, SeatNumbers,
Villain, MainSchemes, SideSchemes, AccelerationTokens }` (decompiled client): the table (`Id` 0, the central stage 2B with
its held acceleration tokens) and each other area (`Id` index + 1, labelled by its stage 3B, as one of its players sees
it); `PlayerStateDto.GameAreaId` names the player's area (0: the table). Live sends `[]` and 0 before separate areas
exist (observed, Kang stage 1). The client's game area strip shows a chip for each area and lets the board view another;
the top-level villain and schemes stay those of the player acting.

## Pending decisions (`PendingDecisionDto`)

`DecisionType` selects the component:

| `DecisionType` | Rendered by | Fields the client reads | Answer |
| --- | --- | --- | --- |
| `Mulligan` | Hand pick ("Keep this hand" / "Mulligan N") | none beyond the hand | `mulligan` |
| `CardChoice` | Three forms: a prompt button list (`CardChoiceOptions[].Description`); **board targeting**, when every option has a `Card` on the table and `MaxSelections` is 1 (the highlighted card is clicked); or a **hand pick**, when the options are hand cards (single click, or a multi-pick with "Confirm N" when `MaxSelections > 1`) | `Prompt`, `SourceCard`/`SourceCardShortName`, `MinSelections`, `MaxSelections`, `AllowPass`/`AllowCancel`, `ResourceRequirements` (payment-style picks), and per option `ChoiceId`, `Description`, `EffectType`, `Amount`, `Card`, `RequiresTarget`, `TargetType`, `ResourceValues` | `choice`; comma-joined for multi-pick |
| `InterruptSelection` | Prompt list of `InterruptOptions`, plus "Do nothing" when `AllowPass` | `TriggerType`, `TriggerDescription`, `TriggerSourceCard`, `TriggerTargetCard`, and per option `InterruptId`, `SourceCardUniqueId`, `SourceCardId`, `SourceCardName`, `SourceLocation`, `Description`/`AbilityText`, `Cost`, `IsFree`, `IsForced`, `ImageUrl`, `Aspect` | `interrupt`. A free option (`IsFree` or cost 0) submits at once; a costed one opens the hand-payment picker first. The detail line reads "description — costs N / free / forced — from <location>". If every option is `IsForced` there's no pass. |
| `DefendDecision` | Defender prompt, and board targeting on defender cards | `Options[]` (`DefenderOptionDto`: id, name, type, health, defense, resulting damage/health, consequence, recommended), `AttackerName`, `AttackSourceName`, `AttackTriggerKind`, `IncomingDamage`, `PendingBoostCount`, `BoostIconsMax`, `DefenderSelected` (then "Resolve the attack") | `defend` |
| `VillainPhaseStep` | Phase step / beat | `VillainPhaseStepType` (the client distinguishes `VillainActivates`, `MinionActivates`, and `DealEncounterCard`/`EncounterCardRevealed` by reveal cards), `VillainPhaseStepDetails`, `RevealedEncounterCards[]` (`EncounterCardDto`: card, type, `HasSurge`, `WasCancelled`), `VillainPhaseBoostCards[]` | `villain-phase/continue` |
| `IndirectDamage` | Allocation UI | `IndirectDamageTargets[]` (current/max health, max assignable, tough, identity), `TotalIndirectDamage` | `indirect-damage` |
| `PlaceCardsIntoBins`, `DefenderSelection` | Special-purpose (later content; legacy defender UI) | `PlaceableCards`, `Bins` | Not used locally |

**Boost cards** (`BoostCardDto`): `BoostIcons`, `HasSurge`, `BoostAbilityText`. The client derives `HasBoostAbility` from `BoostAbilityText`, so the projected `hasBoostAbility:false` flag is ignored. Several boost cards per activation are simply a longer `VillainPhaseBoostCards` / `revealedBoostCards` list.

**Acknowledgments** (`PendingAcknowledgmentDto`): `AcknowledgmentType`, `Title`, `Message`, `Details`, `Cards[]`, answered with `acknowledge`.

## Board models

- **Three-sided identity (C7.3).** For Ant-Man the `ChangeForm` action lists the forms to change to as `TargetOptions`
  (`TargetId` the face code, `TargetName` "Ant-Man (Giant)", "Ant-Man (Tiny)" or "Scott Lang", `TargetType` "Form"; as
  the live `TargetOptionDto`); the client shows them as named choices and sends the chosen one as `TargetCardId`. Other
  identities send no target.
- **Boost counts (C7.6).** A count of boost icons that an ability can change opens an interrupt decision ("Use an
  ability? (Counting the boost icons on …)"); the Crest's direction follows as a card choice. An ally's attack and a
  cleared scheme open interrupt and response decisions in the same way.
- **X costs and overpaying (C7.5).** A card with an X cost (Speed Cyclone, cost 0) or a "spend X" cost has `VariableCost`,
  and a card whose overpayment counts (the Ant-Man and Wasp allies) has `CanOverpay`, on its `CardDto` and its
  `PendingCardPaymentDto`; the client then opens the payment instead of playing a 0-cost card at once.
- **Divided amounts (C7.4).** Giant Wasp's basic attack and thwart, Wasp Sting and Giant Help divide an amount among
  targets with the client's `IndirectDamage` decision: `IndirectDamageTargets` lists the enemies or schemes, each with
  `MaxAssignable` equal to the whole amount and `IsIdentity` false, and the reply is the usual allocation JSON.
  I13 sets `AllocationUnit` to `damage` or `threat` from the target effect. Ordinary indirect damage leaves the unit unset.
- **`PlayerStateDto`:**
  - identity: `IdentityCardId`, `IsHeroForm`, `IdentityHasThirdForm` (Ant-Man: true), `HeroImageUrl` (the current hero face, Tiny or Giant) / `AlterEgoImageUrl`, `CanChangeForm`;
  - values and statuses: `Attack`, `Thwart`, `Defense`, `Recovery`, `HandSize`, `Stunned`/`Confused`/`Tough` counts, `ToughStacks`, `Weakened`, `Empowered`, `Retaliate`, `ActiveKeywords`;
  - zones: `IdentityAttachments`, `Obligations`, `Allies`, `Supports`, `Upgrades`, `Hand`, `Deck`, `DiscardPile`, `TopOfDiscard`;
  - hero-specific extra decks: `InvocationDeck` (Doctor Strange), `SenseDeck`, `WeatherDeck`, `RevealedTopCard`;
  - `AvailableResourceAbilities` and `Tokens`.
- **`MinionStateDto`:** health and max health, attack, scheme, statuses, `Retaliate`, `Threat`, `EngagedWithPlayerId`, `Keywords` / `ActiveKeywords`, `Attachments` (cards on the minion), `BoostCardCount`, `AccelerationTokens`, `Tokens`, `HasActionAbility`, `ZoneLabel`.
- **`SchemeStateDto`:** threat and limit, `CanThwart`, `Crisis`, `Assault`, `AccelerationIcons`, `AmplifyIcons`, `AttachedCards` (the projection uses these for Highway Robbery's facedown card), `Tokens`, `Stage`, `TotalStages`, `IsFinalStage`, `CanUseAbility`.
- **`CardDto`:** `FaceUp` (for facedown cards, such as Ultron's drones), counters as `Tokens`, `AttachedCards`.
- **`GameStateSnapshot`:** also carries `Environments`, `AdditionalVillains`, `VillainEncounterDecks`, `VictoryDisplay`, `IsLocalMultiplayer` (projected since M1.2) and `ByRequestActionsBySeat` (empty, as live).

## Setup screens

- **Villains and modular sets are compiled into the client** (`OfficialCatalog.Villains` / `.Modules`), not fetched. Core entries: `rhino` (preselected `bomb-scare`), `klaw` (`masters-of-evil`), `ultron` (`under-attack`); modules `bomb-scare`, `masters-of-evil`, `under-attack`, `legions-of-hydra`, `doomsday-chair`. These IDs do not always match MarvelCDB set codes: `doomsday-chair` is set `the_doomsday_chair`, and the other hyphens become underscores. The adapter needs an explicit map (I5).
- **Heroes and precons come from the host:**
  - `api/cards/heroes`: `HeroInfoDto` with id, name, alter ego, aspect, health, hand size, ATK/THW/DEF/REC, pack and signature card count.
  - `api/precons/catalog`: `PreconCardDto` with `Id`, `HeroName`, `ImageUrl`, `DeckId`, `Enabled`, `Unreleased`. The picker filters by `HeroName`.
  - `api/precons/config`: `DisabledPreconIds`, and `DeckIds` (hero ID → deck ID). The adapter doesn't serve this; the catalog's `DeckId` is enough today.
- **Deck check:** `api/challenge/validate-deck` returns `HeroName`, `Aspect` and `DeckName`.
- **Game creation:** `api/challenge/play-preset` takes `PlayPresetChallengeRequest` with these fields:
  - `Name`;
  - `HeroId`, which is the **hero name** from validation, e.g. "Spider-Man";
  - `VillainId` (catalog ID);
  - `ModuleIds`, the difficulty sets followed by modular IDs, e.g. `["Standard","bomb-scare"]`. Difficulty sets appear as "Standard", "Standard II", "Standard III", "Expert" and "Expert II".
  - `Difficulty`: "Standard" or "Expert";
  - `DeckId`, `Aspect`, `ExtraSeats`, `MainSchemeStage1/2`, and Endeavor fields.
- **UI restrictions** are applied by `client-patches/board-demo.js` in engine and play modes. They follow `/__local/supported`, derived from `content/supported.json`: supported heroes, villains, difficulties and module sets. The module picker is visible after a villain is selected and replaces the current set.

## C1 mechanics → client support (implemented)

| C1 need | Client support | Work in C1 |
| --- | --- | --- |
| Unified interrupt/response windows with hand, play-area and identity sources (I Object!, One-Two Punch, Chase Them Down) | `InterruptSelection` already lists mixed sources with `SourceLocation`, cost, forced flag and payment | Project each window's options with the right location and cost. `InterruptId` needs to identify window and source for play-area and identity abilities, not just hand cards. |
| Optional identity or play-area response ("Do You Even Lift?") | The same `InterruptSelection` (Spider-Sense already uses it through `Offered`) | Reuse the offered-ability projection |
| Multi-select discard (Legal Practice: up to 5 cards) | `CardChoice` with hand-card options, `MinSelections` 0 and `MaxSelections` 5 gives a hand multi-pick | The adapter splits the comma-joined `ChoiceId`; engine decisions need multi-choice answers (comma-joined `Command.ChoiceId`) |
| Costs: take damage, exhaust, discard, return to hand | No dedicated UI; the ability description text | Ability descriptions in `availableActions` |
| Damage to each enemy or character; X damage | No choice UI needed | None |
| Minion attachments and hit-point changes (Genetically Enhanced, Titania) | `MinionStateDto.Attachments`, `MaxHealth`, `Attack` | Project minion values through `Value` |
| Several boost cards (Titania's Fury boost) | Longer boost-card lists | None |
| Treachery-initiated minion attack | `DefendDecision.AttackTriggerKind` / `AttackSourceName` / `AttackerName` ("X (from Y)") | Existing projection handles treachery attacks |
| Obligation Legal Work, acceleration token | `CardChoice` options; `accelerationTokens` on the snapshot | Same shape as Eviction Notice |
| Second hero in setup | Hero catalog and precon picker are data-driven; the villain list is built in | Serve both precons; make `board-demo.js` restrictions data-driven |
| Tac Team, Hellcat, Superhuman Law Division actions | `availableActions` `UseAbility` with `AbilityIndex` | Existing |

**Later content** has client support for: `IndirectDamage`; facedown cards (`CardDto.FaceUp`) and `Environments` (Ultron); extra hero decks (`InvocationDeck` and others); third forms; `AdditionalVillains` (several villains, projected since R7 with `IsActiveVillain` and `VillainEncounterDecks` keyed by villain name); `PlaceCardsIntoBins`; and seat fields for local multiplayer. Each needs its own look when that content arrives.

## C3a mechanics → client contract

Reviewed against the pinned decompilation before implementation (`BoardV2`, `HandPayment`,
`AvailableActionDto`, `PendingCardPaymentDto`, `CardDto`, `PlayerAction`).

| Mechanic | Frozen client contract | Engine/projection work |
| --- | --- | --- |
| Commander/Rechannel and Energy Channel's two actions | `BoardV2.Abilities` groups enabled `UseAbility` actions by `SourceCardId`; `UseAbilityAction` sends `AbilityIndex`. `IdentityAbilities` matches `SourceCardId` to `PlayerStateDto.IdentityCardId` (the face code), whereas card abilities use instance IDs. | Enumerate identity actions with face-code sources and map them back to the instance in the adapter. Validate indices in the engine. When only one action is enabled the client omits its index; resolve that sole action. |
| Spend X energy | `PendingCardPaymentDto.VariableCost` and `CanOverpay` keep the hand picker open after its minimum is met. `Requirement` describes symbols; confirmation sends selected resource IDs. | Persist variable payment, count energy/wild symbols, require at least one effective resource, and preserve cancellation. The frozen picker does not enforce all symbol requirements; the server does. |
| Make the Call | `CardChoiceOptionDto.Card` can show a discard-pile card; a subsequent `PendingCardPaymentDto` names that ally and its printed cost. | Pay for the chosen ally, including matching Power resources, without applying a play-cost discount. `HandPayment` finds its target only in `Hand`, so project a display-only `IsPhantom` ally there during recruitment; keep the engine zones and hand count unchanged. |
| Counters and Inspired | `CardDto.Tokens` uses **Type** and Count; `AttachedCards` renders an ally's upgrades. | Project arrow/energy counters with a type, and derived ally ATK/THW. |
| Aerial and partial damage prevention | `CardDto.Traits`; the existing `InterruptSelection` with a play-area source. | Project gained traits and offer Cosmic Flight on attack and other damage windows. |
| Vision / Lead from the Front | Card ATK/THW and player ATK/THW fields already exist. | Project the derived values and expire the effects at the end of the player phase, after draw/ready. |

Contract checks and `npm run smoke:captain-marvel` cover these paths, including payment cancellation and reload. Continuity tests cover persisted payment, choice and interrupt checkpoints through restart and undo. Generic full games alone do not exercise these mechanics.

## C3b mechanics → client contract

| Mechanic | Frozen client contract | Engine/projection work |
| --- | --- | --- |
| Futurist: look at the top 3, keep 1 | `CardChoice` options whose value is a card render that card (`CardChoiceOptionDto.Card`), deck cards included | Offer the top cards as options; the chosen one goes to hand, the others to the discard pile |
| Pepper Potts generating another card's resources | `ResourceAbilityDto.ResourceType` and `Amount`, plus each additional symbol and amount in `ExtraResources` (the legacy `ExtraResourceType` stays empty to avoid double counting); the payment picker sends the ability ID once in `ResourceAbilityIds` | Project each source's current generated symbols and amount; supports are listed too. The engine counts every resource a source generates |
| Hit points from upgrades | `PlayerStateDto.Health` and `MaxHealth` | Re-derive the maximum as modifiers enter or leave play, keeping damage |
| Hand size from Tech upgrades | `PlayerStateDto.HandSize` from `Value` | None beyond `ModifyStat` |

`npm run test:contracts` checks these through the frozen types, and `npm run smoke:iron-man` exercises them in the original client.


## C3c mechanics → client contract

Reviewed `PromptHost`, `HandPayment` and the existing projection before implementation:

- **Foresight, Shuri and Wakanda Forever:** successive `CardChoice` prompts show physical cards and return choice IDs. The sequence stores remaining upgrades in serializable effects, and target selection completes before the next upgrade prompt. Setup's search appears after mulligan.
- **Ancestral Knowledge:** successive optional CardChoice prompts can exclude already selected titles, including alternate Wakanda Forever codes, while allowing early completion.
- **Black Widow:** `PromptHost.ChooseInterrupt` opens payment when the option's Cost is nonzero, even for a play-area source. `ConfirmInterrupt` sends resource-card and ability IDs. The engine checks the mental resource and exhaust cost. Passing or backing out spends nothing.
- **Defense responses:** the existing `InterruptSelection` presents hand events and play-area upgrades; a new engine timing window supplies Counter-Punch and Indomitable after the attack resolves.

## C3d research: facedown minions and environments

Read before implementation: `MinionStateDto`, `CardDto`, `GameStateSnapshot`, V2 `EnemyRail`,
`SideSchemes` and their attachment controls in `.local/decompiled/`.

`MinionStateDto` exposes unique/card IDs, name, stats, statuses, `ImageUrl` and attachments,
but no facedown flag. `EnemyRail` uses the image for both the card and preview. `CardDto.FaceUp`
alone cannot hide a minion. Project a masked minion definition/name and player-card back,
retaining only the physical instance ID needed by actions. Apply the same masking to
`CardDto` target/choice views. The engine retains the original player-card definition and owner.

`GameStateSnapshot.Environments` already accepts `List<CardDto>`. V2 `SideSchemes` renders
these in its Environment section, including nested `AttachedCards`. Environment attachments
can use the ordinary `UseAbility` route and pending ability payment. No frozen-client DTO
extension is needed. Main schemes already expose `stage`, `totalStages`, `isFinalStage` and
`canThwart`; the three-stage scenario and protected final scheme map to those existing fields.

## C3e: Expert setup and minion attachments (research before implementation)

The frozen `Pages/Play.cs` custom builder already has two `.build__diff` groups.
The Standard group selects a mandatory set; the Expert group toggles `selectedExpertDifficulty`
through `ToggleExpert`. Its button label is `I`, scoped under the `Expert` group.
`GetBaseDifficulty`/the creation path send difficulty `Expert` plus both `Standard`
and `Expert` encounter-set module IDs. The local presentation patch currently hides
that entire group and all unselected difficulty buttons; enable only Standard I and
Expert I, keeping Standard II/III, Expert II and Heroic unavailable.

`CreateGameRequest` already accepts Expert. The adapter resolves difficulty and module
IDs against `Catalog.Setups`; the session projection supplies the difficulty and required
sets from scenario data. No new wire field is needed. Browser checks must explicitly
select Expert and assert the created difficulty and required sets, rather than relying
on the client preference's default.

`MinionStateDto.Attachments` already renders through the enemy rail; projection's
`AttachedCards` supports encounter attachments on minions. Equal printed-HP candidates
for Biomechanical Upgrades can use the existing serialized `CardChoice` prompt. Verify
that choice across reload and ensure attachment art/stats remain visible after its host
survives a replaced defeat. Existing schema 7 fields suffice; append new enum values.

Expert contract testing also found that `Villain.Stage` is the engine's one-based sequence
position. `VillainStateDto.Stage` now uses the printed stage (II/III in Expert), leaving
sequence advancement unchanged. Tied attachment choices and nested minion attachments
round-trip through the frozen DTO and are covered by the C3e browser fixture.

## C4 deck choice and import

- **Deck IDs** follow the client's `DeckReference`: a MarvelCDB decklist ID as typed; +500,000,000 a shared unpublished MarvelCDB deck; +1,000,000,000 / +1,500,000,000 MC4DB (refused locally); 2,000,000,001 and up a deck stored by this host (file imports).
- `POST api/challenge/validate-deck` `{deckId}` → `DeckValidationResponse` (`isValid`, `error`, `errors`, `warnings`, `deckName`, `heroName`, `aspect`). Starter decks answer without network; stored decks next; then MarvelCDB.
- `GET api/deck-builder/decks` → `SavedDraftDto[]` (`deckRef`, `name`, `heroName`, `aspect`, `slots`, `countedCards`, `isLegal`, `modifiedAt`, `heroImageUrl`) feeds the native "Your decks" picker, whose choice validates `deckRef`.
- `api/precons/catalog` tiles show only `HeroName`: each hero's official precon keeps the hero name (the generated "Hero · Aspect" starters were dropped in C10.6b).
- The client has no deck-file upload. `client-patches/board-demo.js` adds "Import deck file" beside the deck box: it posts the file to `POST /__local/decks/import?name=` and, for a legal deck, types the returned ID into the box, which the client validates by itself after a short pause (before I8 the patch pressed "Use this deck").
- `play-preset` with a stored `deckId` accepts that deck's hero with any offered scenario, difficulty and module choice; the checkpoint's `Setup.DeckList` holds the resolved cards.

## C5.1: indirect damage and two-sided encounter cards

Inspected the frozen `CardChoicePanel`, V2 `PromptHost`, `GameRoom` and
`GameApiService` before implementation. `PendingDecisionDto.DecisionType` is
`IndirectDamage`; `TotalIndirectDamage` and `IndirectDamageTargets` drive the panel.
Each target has `TargetId`, `TargetName`, `CurrentHealth`, `MaxHealth`, `MaxAssignable`,
`AssignedDamage`, `HasTough`, `IsIdentity` and `ImageUrl`. Both renderers cap the total
at the sum of capacities and enable confirmation only when that total is assigned.
Confirmation serializes a dictionary of instance IDs to integers. `GameRoom` routes
it to `POST api/game/{id}/indirect-damage`, body `{ AllocationJson: "{...}" }` (the anonymous payload preserves PascalCase).
The engine validates the entire allocation atomically, including duplicate keys,
remaining-health caps and the required total; Tough does not increase the cap (RR
Indirect Damage). The pending decision and allocation command use existing persisted
state/command records with an optional amount, so earlier schema 7 saves remain valid.

Flips retain the same physical instance ID and update its definition/art. The existing
villain and environment projections read those fields on every snapshot; environment
counters use `CardDto.Tokens` with `Type` and `Count`. No new board zone is required. Same-type flips retain
health, attachments and statuses (RR Flip); a boost-time villain flip also changes the
activation's base ATK/SCH (Green Goblin #1B FAQ).

## C5.2 — Captain America

The frozen `CardChoicePanel.IsMultipleSelection` uses `MaxSelections > 1` or
`MinSelections == 0`; a mandatory single card uses the ordinary choice button.
Both paths submit choice IDs, so a multi-choice engine continuation must also finish
when its maximum is one (Shield Toss, Strength In Numbers and obligation discards).
Shield Toss uses one discard selection followed by ordered, distinct enemy choices.

`InterruptSelectionPanel` supports abilities in play through `SourceCardUniqueId`
and explicit costs, as well as hand events. Helmet and Expert Defense use this
existing panel. No defeat-specific client request is needed. `CardDto.Tokens`
(`Type`, `Count`) renders Quinjet time counters and Enhanced Awareness mental counters.
Additional ally attack costs use a normal card choice before exhaustion; canceling
an ordinary card payment continues to use the existing payment modal.

## C5.3 — Ms. Marvel

Reviewed the frozen V2 `HandFan`, `HandPayment`, `EnemyRail`, `PromptHost`, and
`InterruptSelectionPanel` component paths. Event-playing, event-played, attack-initiation
and boost-reveal windows fit `InterruptSelection`; their trigger descriptions identify
the current event. The normal paid interrupt control submits hand and generated sources.
The engine validates Red Dagger's different symbols and Polymer Suit's event-only cost.

`HandFan.InHand` excludes `IsPhantom` cards and labels them as being in the discard pile.
The projection uses this existing path for Lockjaw before and during payment, retaining
the real hand count. `EnemyRail` renders a button from `MinionDto.HasActionAbility` and
sends the instance ID through `OnUseAbility`; this exposes the Robot's paid action.
The existing payment button says “Play Edison's Giant Robot” even for its ability.
Bruno uses indexed actions when both actions are available; the client omits the index
when only one is enabled. Stored cards use `AttachedCards`, `FaceUp=false`, `Type=Tucked`
and the player-card back image. No frozen client asset changes are needed.

## C5.7 — Doctor Strange

- **Invocation deck.** `PlayerStateDto.InvocationDeck` holds the whole deck with index 0 the faceup
  top card (the V2 board shows it as "Next spell" beside `InvocationDeckCount`); the other cards
  follow by name so their order stays hidden. It is empty during the mulligan (FFG ruling: faceup
  once the game starts). `InvocationDiscards` and `InvocationDiscardCount` fill the pile viewer's
  "Discarded" group.
- **Spell Mastery.** The identity's `Ability` button; a cost opens the ordinary payment with
  `CardName` "Spell Mastery: <Invocation card>", so the button reads "Play Spell Mastery: …".
  Specials use `CardChoice` (board targeting for one enemy, a multi-pick for Seven Rings with
  `MinSelections` 0).
- **Attached to you.** `IdentityAttachments` now carries encounter attachments on the identity
  (Counterspell, and All Tied Up and Media Coverage from earlier packs, which were not shown).
- **Target before payment.** When targets change the cost (Inspired on the Iron Man ally), playing
  the card first asks for the target as a `CardChoice`, then opens the payment for that target.
- **Tokens.** Iron Fist's mystic counters are typed tokens ("Mystic"), like glory.

## C5.6 — Black Widow

- **Preparation responses.** After a Preparation card resolves, an `InterruptSelection` with trigger
  type `PreparationResolved` ("Resolve or pass the available response.") offers Widowmaker (the
  identity face code) and Synth-Suit.
- **Other windows.** Boost-card windows also open on villain schemes; the surge interrupt
  (Espionage) is `InterruptSelection` with trigger type `Surge`. Mission Prep, Quake, Agent Coulson,
  Counterattack and Rapid Response are optional-response decisions like earlier ones.
- **Phase beats.** The client shows "The villain acts" beats without controls; browser checks wait
  them out.

## C5.5 — Thor

- **Basic-power window.** A basic attack or thwart with an eligible interrupt is an
  `InterruptSelection` with trigger type `BasicPower` and a prompt such as "Thor attacks Rhino
  for 3." Mean Swing and Teamwork are offered from the hand; their follow-up choices are
  `CardChoice` decisions. With one legal thwart target the client sends the thwart at once.
- **Variable event payment.** Lightning Strike's `PendingCardPaymentDto` sets `VariableCost` and
  `CanOverpay`; the hand picker keeps accepting resources past the cost ("4 of 1 paid"). A
  local-only `localSpendX` field (ignored by the client) names the symbol X counts, and the
  client patch shows X beside the tally.
- **Main scheme attachments.** `SchemeStateDto.AttachedCards` on the main scheme carries
  Under Surveillance, drawn under the scheme; `ThreatLimit` includes its +4.
- **Tokens.** The client reads only `TokenDto.Type` (as the tooltip), so glory counters are
  typed tokens ("Glory"), like arrow, energy and time counters.
- **Engage response.** Thor's response to an engaging minion is a play-area option on the
  `MinionEntered` window, with the identity face code as its source.
- **Plain interrupt text.** Trait markup (`[[Weapon]]`) is also removed from interrupt text.
- **Paid abilities with one symbol.** The interrupt payment (`PromptHost`) syncs no
  `Requirement`, unlike card payments, so any resource can be picked. A local-only
  `localRequired` on the interrupt option lets the client patch block other symbols; the
  engine now also requires the symbol on every resource of the cost (Distracting Taunts: two
  physical, previously only one was checked).

## C5.4 — The Wrecking Crew

- **Villain picker.** The client's villain list is compiled in (`OfficialCatalog`), and the
  local patch keeps only entries whose label is in the host's supported villain names. The
  built-in entry is `wrecking-crew` labelled "Wrecking Crew", so the scenario declares
  `clientName` in `scenarios.json`. Other screens use the scenario name, "The Wrecking Crew".
  The modular-set row stays hidden because the villain preselects no set.
- **Difficulty markers.** The setup request always sends "Standard" (plus "Expert") in
  `ModuleIds`, whatever sets the scenario uses. The adapter matches these markers by
  difficulty; a scenario with no difficulty sets (this one) still has none in the game.
- **Several villains.** `Villain` holds the first villain in activation order; the others are
  `AdditionalVillains`, drawn in the enemy rail with their stats and "Villain · Stage N". The
  `IsActiveVillain` flag adds "Active" to the card. Attacks highlight every legal villain.
  After a defeat the next villain moves into the main slot. `VillainEncounterDecks` lists the
  villains still in play.
- **Side scheme attachments.** `SchemeStateDto.AttachedCards` now also carries encounter
  attachments (Held Hostage). The client draws the card under its scheme and exposes its Hero
  Action from there.
- **Villain choices.** A tied "most/least threat" choice is a `CardChoice` over the villain (or
  scheme) cards; the client highlights them and lists their names as shortcuts.
- **Plain interrupt text.** The interrupt selector prints `description` and `abilityText` verbatim.
  Card text is projected without markup: tags are removed, `[star]` becomes ★ and icon tokens
  become words. A contract check rejects markup in every projected interrupt option.

## C5.8 — Hulk

Inspected the pinned `HandPayment`, `HandFan`, `PromptHost`, resource-ability and token
components. A payment’s built-in symbol requirement counts hand cards but ignores generated
resources, so setting that requirement would reject a valid Martial Prowess payment. The
projection instead adds `localRequired` and `localUnspendable`; the continuity patch dims
and blocks illegal hand resources and generated symbols. The engine validates all sources.
Limitless Strength keeps its printed icons while unavailable in alter-ego form. Banner’s
Laboratory uses the existing generated-resource control. Cancellation spends nothing.

Beat Cop uses both indexed `UseAbility` actions and `CardChoice` targets. Its stored threat
is a typed `Threat` token (`TokenDto` preserves type and count). Thunderclap uses the existing
zero-to-three multi-select prompt. Hulk Smash uses the paid `BasicPower` interrupt selector.
`EnemyAttackResolved` presents You’ll Pay for That! as a response and names identity damage.
A direct ally attack names that ally in the defender prompt. Frozen DTO checks and staged
browser positions cover these mappings; frozen client bytes remain pinned.

`BoardV2.CardChoiceHandPick` renders choices entirely from the hand inline. Single picks
resolve on clicking the card name; multiple picks need `Confirm N`. Other card choices
use the modal and include a description in their accessible label. The generic browser
policy now follows these paths, including encounter resource choices and Inner Demons.

### C6.2: Absorbing Man environments and delay counters

The decompiled V2 `SideSchemes` renders `GameStateSnapshot.Environments` and their card art.
`ThreatTrack` iterates `Scheme.Tokens`, rendering each positive count with a tooltip containing
`TokenDto.Type` (for example, `5 Delay counters`). The host must populate main-scheme `tokens`,
which previously was always empty. The card/zoom DTO uses the same typed tokens. Card/target trait values
come from the engine's derived traits. `VillainStateDto` has no traits field, so the main villain
panel continues to use its printed trait label. Existing indirect-damage and card-choice controls cover
all environment responses, Hydra Patrol searches and Avalanche's resource choice. The official
Absorbing Man picker recommends Hydra Patrol and sends it as the one replaceable modular set.

## Campaign pages (G2)

Captured from the live game (docs/history/progress/g2.md) and checked by decoding every reply into the pinned
`MarvelChampions.Web.Shared.Contracts` types with unknown fields refused (`npm run test:contracts`).
`GET api/labs` → `{campaigns: true}` shows the home page's Campaigns journey. The pages call:

- `GET api/campaigns` (`CampaignSummaryDto[]`: `villainIds` are scenario IDs, `run` the profile's latest run) and
  `GET api/campaigns/runs` (`CampaignRunDto[]`);
- `GET api/campaigns/{id}` and `GET api/campaigns/runs/{runId}` (`CampaignDetailDto`: introduction, rules,
  `chapters` with `villainName` as a hyphenated ID the client title-cases and `moduleNames` as client module IDs,
  `runs`, `expertDeckLock` `"none"`, `"mandatory"` for The Galaxy's Most Wanted, C8.8);
- `POST api/campaigns/start` (`StartCampaignRequest`) → `CampaignRunDto`; only `standardTier` 1 and `expertTier`
  0 or 1 are accepted;
- `GET api/campaigns/runs/{runId}/interlude` → `CampaignInterludeDto` (`choices` decided by the solo seat,
  `rewards` empty, `market` null except for The Galaxy's Most Wanted, C8.8); `POST …/interlude/decide` and `…/vote` (`{key, seat, value}`, an empty value
  takes a decision back) return it;
- `POST …/launch` (`{campaignId, seats: [{heroName, aspect, deckId, preconId, picks}]}`, one to four seats (M1.6:
  multi-handed), each a starter deck's MarvelCDB ID or an imported deck) → `{gameId, chapterTitle, chapterNumber}`; the
  first chapter fixes the seats and their heroes, in order;
- `POST …/market` (`CampaignMarketRequest {seat, action, code}`; C8.8) returns the interlude;
- `POST …/rename` (`{name}`), `…/abandon` and `…/delete` (`{confirm}`: the run number).

Invitations (`…/invite`, `…/release`, `…/leave`, `…/seats/{n}/remove`, `api/campaigns/invites/{code}`) are refused. The campaign page's play style (decompiled `Campaign.StartRun`) only picks the run page's mode:
Solo, Multi-handed (`/campaigns/run/{id}?style=hands`: a deck slot per player and "+ Add a hero") or Online (an
invite, hidden locally). Every seat of a local run is `isYou`. A run's `lastResult.outcome` is `advanced`, `replay`, `won` or `lost` (as live); `changes` carry the log
key's label and readable values, and `deckChanges` omit removals (the client reads every non-ban as "added").
`GET api/post-game/{id}` adds `campaignRunId` and `campaignTitle` for a chapter game (and, since G4, the record
fields `winsThisWeek`, `totalWins`, `isNewPersonalBest`, `priorBestTurns`, `isFirstWinVsVillain`, `heroWinCount`,
`currentWinStreak` from History, which the panel shows as chips), which the post-game panel turns
into "Back to the campaign". The game's own `campaignRunId` stays null, as it is live for a solo run.
`POST api/game/{id}/concede` (no body) ends the game in defeat.

## Set-aside groups

`setAside` lists "Villain Stages", then (when the scheme has later stages) "Main Scheme Stages" with `isSpoiler`
true, then "Nemesis Set", then a character's separately filed set-aside kit (Iceman's "Frostbite", C20.1 — labelled by
its set name and kept out of "Nemesis Set"); `setAsideCount` counts all of them, as live (Crossbones chapter 1,
2026-09-30: 8). A stage
card is shown by its setup side, `cardId` `04062a` and `name` "The Infinity Stone 2A" (stage label appended, type
`MainScheme`); the client draws the group face down until revealed. Recorded Rhino states have no stages group.

## Decks and History (G4)

Captured from the live game on 2026-10-01 (docs/history/progress/g4.md). The deck builder's replies are checked by decoding
into the pinned `MarvelChampions.Web.Shared.Contracts` types with unknown fields refused (`npm run test:contracts`);
History's types are the client page's own and are checked by field name in `tests/Compatibility/library.test.mjs`.

- `GET api/deck-builder/catalog` → `DeckCatalogDto`: `cards` (`CatalogCardDto`: one entry per card, reprints in
  `allIds` under the lowest code; `aspect` "Basic" or the aspect, `type` "Ally", "Event", "Upgrade", "Support",
  "Resource" or "Player Side Scheme"; `resources` one symbol per resource; `cycle` 1, or 2 for The Rise of Red Skull)
  and `heroes` (`CatalogHeroDto`: `availability` 0, `signatureCards` with `signatureQuantity` and aspect "Hero",
  `faces` Hero and Alter-Ego). `…/catalog/endeavor` filters this catalog to the owner’s unlocked cards and heroes.
- `POST api/deck-builder/validate` (`DeckDraftDto`: `heroName`, `aspect`, `aspects`, `name`, `slots` without the
  identity kit) → `DeckLegalityDto`: `problems` (`severity` 0 error or 1 warning; `code` size, signature, aspect,
  copies, unique or card), counts (`countedCards`, `signatureCards`, `slotCards`, `permanentCards`, 40–50), and
  `resourceCounts`, `costCurve`, `typeCounts`, `averageCost` over the counted cards.
- `GET api/deck-builder/decks` → `SavedDraftDto[]` (`id` a GUID derived from `deckRef`; `slots` without the
  identity kit; `isLegal` checked now); `POST api/deck-builder/decks` (`{id, draft}`) saves; `DELETE …/decks/{id}`.
- `POST api/deck-builder/import` (`{deckId}`) → `BuilderImportDto` (`draft`, `skipped` cards with `reason`,
  `sourceName` "MarvelCDB #id", or `error`). Sharing (`…/share`, `…/shared/{code}`) is refused.
- `GET api/games?page&pageSize&scope&heroName&villainName&aspectName&result&difficulty&module` →
  `{games, totalCount, page, pageSize, totalPages, isAdmin: false, scope}`; a game (`CompletedGameSummaryDto`) has
  `id`, `gameSessionId`, `result`, `resultMessage`, `totalTurns`, `gameDuration` (`hh:mm:ss`), `completedAt`, hero,
  `aspectName`, `deckName`, `marvelCdbDeckId`, villain, difficulty, `modulesJson` (the client's module IDs),
  `modules` (names), `totalDamageDealt` (to villains and minions), `totalThreatRemoved`, `username` (the profile's
  name), `heroNames`, `playerCount`.
- `GET api/games/stats?…` → totals, `winRate` as a percentage, averages, most played hero and faced villain, and
  per-hero and per-villain rates; `GET api/games/filters?scope=` → `heroes`, `villains`, `aspects`,
  `difficulties`, `modules` (`{id, name}`); `GET api/games/{id}` → the summary plus the detail statistics and
  `heroCardStats` (cards played) and `villainCardStats` (encounter cards revealed). The detail's `heroNames` is
  empty, as live.

## Obligations zone (C7.1)

`PlayerStateDto.Obligations` is drawn as the player's Obligations zone (`PermanentZones`). Obligations that stay in the
player's play area (Kang's Weakened, Stolen Memories, Depowered and Time-Travel Hijinks; the expert campaign's
obligations) are projected there and left out of `supports`; their Alter-Ego Actions are ordinary `UseAbility` actions on
the card.

## The Galaxy's Most Wanted (C8.0 research)

Read from the decompiled `client-d0c6e2996666ca00` for C8's steps; nothing here is projected yet (the projection
sends `collection`/`victoryDisplay` empty and `amplifyIcons` 0).

- **The Collection** (C8.2): `GameStateSnapshot.Collection` (`CardDto[]`) and `CollectionCount`. While the count is
  above 0, V2 `SideSchemes` shows a "Collection" stack with `count/limit`, the limit fixed by the client at
  `5 × PlayerCount` (The Grand Collection 1B: at least 5 per player and the players lose), marked urgent one card
  before it; it opens the pile sheet "The Collection".
- **Victory display** (C8.1): `GameStateSnapshot.VictoryDisplay` and `VictoryDisplayCount`; a "Victory" stack while
  above 0, opening the pile sheet "Victory display".
- **Amplify icon** (C8.1): `SchemeStateDto.AmplifyIcons`, drawn on the main scheme (`ThreatTrack`) and on side
  schemes with the tooltip "Amplify: +N boost icon on every boost card". `CardDto` has no amplify field, so an
  attachment's icon (The Beyonder's Blazer) has nowhere of its own to show: **live observation in C8.2** (does the
  live game add it to the main scheme's count?).
- **Typed counters** (barrage, evasion, growth, charge, poison, fury): `CardDto.Tokens` are drawn generically, the
  tooltip being the type ("N barrage counters" in prompts). The projection sends a counter as a typed token only
  when its key is in `EngineProjection`'s list (`arrow`, `delay`, …), so each step adds its own. Supports and
  upgrades show their tokens even at 0 (Rocket's emptied weapons stay in play with 0 charge). Counters on the
  identity go in `PlayerStateDto.Tokens` (Groot's growth), drawn with the acceleration icon and the type as label;
  `VillainStateDto.Tokens` is drawn by `VillainStage` (Ronan's fury counters are on the attachment, not the villain).
- **Infinite hit points** (C8.3): the client's sentinel is `int.MaxValue`. `VillainStateDto.MaxHealth ==
  int.MaxValue` draws ∞ (stage counter, game-area chip) and hides the damage preview; `Health == int.MaxValue`
  reads "unlimited health", any other health "N health". Collector A2/B2 send both as `int.MaxValue`.
- **The Milano** (C8.1): an encounter support the first player controls. No DTO field names it, so the plan is to
  project it in that player's `PlayerStateDto.Supports` (moving with the first player token), its resource ability
  offered like other play-area resources. Environments already take abilities through `SideSchemes`'
  `OnUseAbility`, the path for the First Player Actions and Interrupts on Nebula's Ship, Kree Command Ship and Rogue
  Vessel. Where the live game draws the Milano and how it marks "first player only": **live observation
  in C8.1**.
- **The Market** (C8.8): `CampaignInterludeDto.Market` (`CampaignMarketDto`: `open`, `closedReason`, `healOffered`,
  `seats`, `cards`). Each seat (`CampaignMarketSeatDto`) has `units`, `canAct`, `owned` and `returnable` codes,
  `remainingHitPoints`/`printedHitPoints`, `canHeal` and `healPaid`; each card (`CampaignMarketCardDto`) `code`,
  `name`, `type`, `traits`, `unitCost`, `resourceCost`, `imageUrl` and `ownedBySeat` (the group owns one copy). The
  run page posts `api/campaigns/runs/{id}/market` with `{seat, action, code}`, `action` being `buy`, `return`,
  `heal` or `unheal`, and applies the `CampaignInterludeDto` reply. Its help text says a card bought since the last
  scenario can be returned "until the next scenario is won", later than the C8 plan's default (until the next
  chapter launches); C8.8 settles it. Heal costs 1 unit (expert setup of scenarios 2–5).
- **Campaign detail** (C8.8): the live list names `galaxys-most-wanted` with scenario IDs `drang`,
  `collector-infiltrate`, `collector-escape`, `nebula`, `ronan`. The rulebook's expert deck customization
  restriction is not optional, so its `expertDeckLock` is `"mandatory"` (the client then states the rule and sends
  no `deckRestrictions` choice); Red Skull's stays `"none"`.

### Brotherhood of Badoon in the client (C8.1)

Checked in the browser (`tools/Observe/drang-smoke.mjs`, sandbox `drang-milano`): the Milano, an encounter-owned support,
is projected in its controller's `supports` and draws like any support; a player paying uses it through
`availableResourceAbilities`, which now lists every source the engine offers that player (another player's Milano too).
`SchemeStateDto.CanUseAbility` on the main scheme draws a **Use ability** button under the threat track; side schemes and
environments take the same `UseAbility` request. `canThwart` on the main scheme is false while a patrol minion is engaged
with you. `amplifyIcons` on a side scheme draws its icon with "+1". Barrage counters (`TokenDto` "Barrage") draw beside
the Badoon Ship; the environment's name then wraps narrowly (client layout).

### Infiltrate the Museum in the client (C8.2)

Checked in the browser (`tools/Observe/collector-smoke.mjs`, sandbox `collector-collection`): `collection` and
`collectionCount` draw the "n/5 Collection" stack (the client's limit, 5 per player); `victoryDisplay` and its count draw
the "Victory" stack. The Grand Collection's two Hero Actions share the main scheme's **Use ability** button: with your hero
ready the exhaust option is used; with it exhausted the payment panel opens for the 2 resources. A card chosen from The
Collection is offered in the "The game is asking" dialog as a card button.

### Escape the Museum in the client (C8.3)

Checked in the browser (`tools/Observe/escape-smoke.mjs`, sandbox `collector-escape`): with `health` and `maxHealth` both
`int.MaxValue` the villain stage draws ∞ (Collector A2/B2). Library Labyrinth's Hero Action is taken by clicking the
environment (`CardDto.CanUseAbility`). A main scheme stage that advances by thwarting needs nothing new: the next stage is
projected as usual.

### Nebula in the client (C8.4)

Checked in the browser (`tools/Observe/nebula-smoke.mjs`, sandbox `nebula-techniques`): the Power Stone and Technique
attachments are listed in `VillainStateDto.Attachments`; evasion counters are typed tokens ("Evasion") beside Nebula's Ship,
like barrage counters (poison counters on The Poison too).

### Ronan the Accuser in the client (C8.5)

Checked in the browser (`tools/Observe/ronan-smoke.mjs`, sandbox `ronan-power-stone`): an encounter attachment on the
identity (the Power Stone) is drawn under **Attached to you**, and the hero panel shows its +1 THW/+1 ATK. The Kree Command
Ship's interrupt appears in the treachery window's "Use an ability?" prompt with its cost ("costs 1 — from play"); its
resource is chosen with the interrupt (`CommandKind.Interrupt` with `CardIds`).

### Groot in the client (C8.6)

Checked in the browser (`tools/Observe/groot-smoke.mjs`, sandbox `groot-growth`): Groot's growth counters are typed
tokens (`PlayerStateDto.Tokens`, "Growth") drawn on his identity card in either form. His alter-ego's Growth Spurt is an
`availableActions` entry (`UseAbility`, `sourceCardId` the face's definition ID, as for other identity actions) and the
client shows it as the **Ability** button beside the form button.

### Rocket Raccoon in the client (C8.7)

Checked in the browser (`tools/Observe/rocket-smoke.mjs`, sandbox `rocket-weapons`): charge counters are typed tokens
("Charge") on the upgrade, whether or not it has the uses keyword. A weapon's Hero Action is its card's ability button, then
the target choice; "Murdered You!" is a yes/pass `PendingDecisionDto` ("Draw 1 card" / "Pass") after the attack. I've Got a
Plan is offered in an `InterruptSelection` whose `triggerType` is `HeroThwartResolved` ("Rocket Raccoon thwarted …").

### The Galaxy's Most Wanted campaign in the client (C8.8)

Checked in the browser (`tools/Observe/galaxy-campaign-smoke.mjs`) and decoded strictly into the pinned contracts
(`npm run test:contracts`). The run page draws `CampaignInterludeDto.Market` as **The Market**: the help text, each seat's
units, every card with its unit cost and type, and a **Buy <card> for N units** button for the picked card; a bought card
shows under the seat as "Market cards: … Return" while it is in `returnable`, and under Players as a campaign card outside
deck size. The market is open between chapters (`closedReason` otherwise: before the first win, while a chapter is in
progress, after the campaign ends). A card bought since the last scenario was won can be returned until the next one is
won, as the client's help text says. Expert runs get `healOffered` before chapters 2–5 and `canHeal` for a seat below its
printed hit points with a unit to spend; `heal` and `unheal` pay and refund it. `expertDeckLock` is `"mandatory"`, and each
seat's `overlay.deckLocked`/`lockedCards` list the aspect and basic cards it started with; a launch with other ones is
refused. The log keys have labels (`logLabels`): Unspent units, Market cards in player's deck, Headhunter defeated, and
so on.


## Cycle 3 heroes (C9.0 research)

What Star-Lord, Gamora, Drax and Venom need from the projection, checked against the existing DTO fields:

- **Drax's vengeance counters** sit on his identity, like Groot's growth counters: `PlayerStateDto.Tokens`, typed
  "Vengeance" once C9.3 adds the key to the identity's typed list in `EngineProjection`.
- **Star-Lord's "What could go wrong?"** deals the player a facedown encounter card from their own ability: the card joins
  the player's dealt encounter cards (`dealtEncounterCount`), as cards dealt by encounter effects do. The interrupt is
  offered while a card is being played, in the same window as other cost reductions.
- **Gamora's deck exception** (6 attack/thwart events from other aspects) is a deck-building rule: the deck builder's
  and import's legality messages (G4) must accept such decks and name the limit when it is exceeded.
- **Venom's extra restricted upgrade** changes only legality (`canPlay`, `cannotPlayReason`); Jack Flag's ammo counters
  are already typed tokens ("Ammo").

### Star-Lord in the client (C9.1)

Checked in the browser (`tools/Observe/star-lord-smoke.mjs`, sandbox `star-lord-what-could-go-wrong`): "What could go
wrong?" is a `PendingDecisionDto` opened by `InitiatePlayCard`, before `pendingCardPayment` exists: "Star-Lord: play Nova
Prime for 2 instead of 5?", with the ability and "Pay the full cost (5)" as its two options. Either one opens the payment
at its cost; the dealt card shows in `dealtEncounterCount`. A card affordable only with the reduction keeps `canPlay`.

### Gamora in the client (C9.2)

Checked in the browser (`tools/Observe/gamora-smoke.mjs`, sandbox `gamora-clobber`): a MarvelCDB deck file for Gamora with
6 attack and thwart events from other aspects imports; a seventh is refused through the import status message ("Gamora
may include up to 6 attack and/or thwart events from other aspects (found 7)"). Clobber returning to hand is an ordinary
hand change. Finesse and Precision are one `PendingDecisionDto` option on her identity in the `EventPlayed` window (one
description for both); when an event has both traits, choosing it asks which, and the window then offers her again for
the other.

### Drax in the client (C9.3)

Checked in the browser (`tools/Observe/drax-smoke.mjs`, sandbox `drax-vengeance`): Drax's response after the villain's
attack is a `CardChoice` decision ("Drax: place a vengeance counter?", options "Place a vengeance counter" and "Pass"). His
vengeance counters are a typed token on the player (`tokens`, type "Vengeance"), as Groot's growth counters are; the
identity card's ATK includes them.

### Venom in the client (C9.4)

Checked in the browser (`tools/Observe/venom-smoke.mjs`, sandbox `venom-restricted`): with Plasma Pistol and Sonic Rifle in
play, Venom's Pistol plays as a third restricted upgrade with no `PendingDecisionDto`; the restricted discard, when it
comes, names the player's limit ("limit 3"). Charge and ammo counters are the existing typed tokens. Symbiotic Bond is a
resource ability on the identity (one wild, once per phase).

## The Mad Titan's Shadow (C10.0 research)

Read from the decompiled `client-d0c6e2996666ca00` (`.local/decompiled`) for C10's steps; nothing here is projected yet.

- **Two main schemes** (C10.2): `GameStateSnapshot.MainSchemes` is a list and V2 `BoardV2` draws one `ThreatTrack` per
  entry (and per `GameAreaDto.MainSchemes` in a viewed game area), each with its own threat and abilities; the
  acceleration count is shared (`StageAcceleration`). Which one holds Focused Defense shows through the attachment in its
  `attachedCards`. Two main schemes need no new client field.
- **Two villains** (C10.2): the second villain goes in `AdditionalVillains`, drawn by `EnemyRail` beside the main
  villain as The Wrecking Crew's are (`MultipleVillains`); "the active villain" is `GameStateSnapshot.Villain`.
- **Spells in a player's play area** (C10.1): `PlayerStateDto` has no environments list; environments are only the shared
  `Environments` (and a game area's). C10.1 decides where a player's Spells go: their `Supports` (as the Milano, C8.1,
  drawn in that player's area with tokens and abilities) is the candidate; the invocation counters are a typed token
  ("Invocation").
- **Two-sided cards**: a flipped environment or villain changes `cardId`/`imageUrl` (Collector's flip, C8.3); `CardDto`
  also has `HideFlipSide`, `HasThirdSide` and a flip image for cards whose back the player may see. Avengers Tower's two
  sides, Hela's Mystic and Wounded sides and the campaign side schemes flipping into allies, a minion, an attachment and
  another side scheme all project as the face in play.
- **Card art**: MarvelCDB has no image for 18 back faces (every main scheme's B side, Avengers Tower Damaged, Hela A2 and
  B2, Odin's King side, the five campaign side schemes' backs, the Norn Stone's back). The live client builds villain art
  as `/images/cards/<CODE>.webp` (`VillainArt`), and the live host serves every card's scan there, back faces included:
  C10.0 pins those 18 from it, so every face of the box has art. Since 2026-10-21 `fetch-art.py` pins the better of the
  two hosts for every new code. It also re-pinned the 17 images MarvelCDB serves undersized (300×418 or less) from the
  live host's 710×1030 scans. Those 17 are 16 identity sides from Groot to Adam Warlock, plus Drang's Spear and the Drax
  ally. The live host stores some landscape schemes rotated (Cull the Weak), so its images are never taken blindly.
  Since 2026-10-22 the live host's image wins over MarvelCDB's (`fetch-art.py`). MarvelCDB's scans are about the same
  size (730×1045 against 710×1030), but often faded, and many carry an FFG logo watermark (Daughters of Thanos). Every
  image pinned from MarvelCDB was re-pinned from live. The live host files a few cards under another code: Groot's and
  Rocket Raccoon's hero and alter-ego sides, and Hela's Hall of Nastrond and Gjallerbru. Those are pinned from the right
  image (`<code>@live:<other>`), and `fetch-art.py` checks a new code's live image against MarvelCDB's
  (`scripts/match-art.mjs`). The images pinned from the old Cerebro store are the live host's images (identical
  thumbnails).
- **Energy forms** (C10.6): Spectrum's three energy form upgrades are facedown upgrades until flipped (`FaceUp` false and
  the player card back, as Bruno's stored cards, C5.3); the identity's `IsHeroForm` stays the hero/alter-ego flag.
- **Four-aspect decks** (C10.7): deck validation and recent decks carry `aspect` and `aspect2` only (two aspects at
  most, Spider-Woman). Adam Warlock's "all four aspects" needs a way to show on the deck builder and import messages:
  C10.7 checks how the live game labels it.
- **Infinity Stone deck** (C10.3): no DTO names a second encounter-side deck beside the encounter deck except the
  Crossbones-style `SetAsideCount`; the stone in play is an ordinary environment. Decided in C10.3: see "Thanos in the
  client" below.

### Ebony Maw in the client (C10.1)

Checked in the browser (`tools/Observe/ebony-maw-smoke.mjs`, sandbox `ebony-maw-spells`): a player's Spell environments are
projected in that player's `supports` (and left out of the shared `environments`), with the invocation counters as a typed
token ("Invocation"); Ebony Maw's activation against the player lowers it. The engine keeps them in the shared environment
zone, assigned to the player.

### Spectrum in the client (C10.6)

Checked in the browser (`tools/Observe/spectrum-smoke.mjs`, sandbox `spectrum-energy-forms`): a facedown energy form is an
upgrade with `faceUp` false and the player card back (`GameEngine.FacedownCounter` on the card); the client draws it as a
"Facedown" card with its name, which its owner knows. Changing energy forms is a "The game is asking" choice of the facedown
forms by name. A player event shuffled into the encounter deck is an ordinary encounter card there; revealed, its effect
resolves (In-Betweener's damage) and it is removed from the game.

### Loki in the client (C10.5)

Checked in the browser (`tools/Observe/loki-smoke.mjs`, sandbox `loki-swap`): a defeated Loki is in `victoryDisplay` (the
"Victory" stack) and the next Loki is the `villain` with a new `uniqueId`, full `health`, and the Gauntlet among his
`attachments`. The client chooses an attack's only legal target itself. Loki is `clientName`-less ("Loki" is both the
catalog name and the villain's); `infinity-gauntlet` is the scenario's `clientFixedModules`, as for Thanos. A Beguiled ally
is a minion like a Fallen Warrior's (C10.4).

### Hela in the client (C10.4)

Checked in the browser (`tools/Observe/hela-smoke.mjs`, sandbox `hela-wounded`): the Captive Odin is in the main scheme's
`attachedCards`; Hela's Wounded side has `maxHealth` `int.MaxValue`, drawn as ∞ (as Collector's A2); Odin rescued is among
the first player's `allies`, and Hela back on her Mystic side shows her raised hit points, ATK and SCH. An ally raised by
Fallen Warrior is a minion with its own art and name, its stats from the minion definition (SCH its printed THW). Sandbox
staging now answers the acknowledgments and windows of reveals made after the mulligans (Gnipahellir and Garm), as it
already answered setup decisions.

### Thanos in the client (C10.3)

Checked in the browser (`tools/Observe/thanos-smoke.mjs`, sandbox `thanos-infinity-stones`): the Infinity Gauntlet is in
the villain's `attachments`; a stone in play is in the shared `environments`. The Infinity Stone deck and its discard pile
are two more `setAside` groups ("Infinity Stone Deck", a spoiler, and "Infinity Stone Discard Pile"), counted in
`setAsideCount` as Crossbones' Experimental Weapons deck is; The Collection's stack was not used, since the client fixes its
limit at 5 per player. The client always sends `infinity-gauntlet` with Thanos (`OfficialCatalog` `DefaultModules`), so it
is the scenario's `clientFixedModules`, as Hydra Patrol is Taskmaster's. In the engine both piles are set-aside cards
marked by `CardInstance.Pile`, labelled through `GameEngine.SetAsidePile`.

### Tower Defense in the client (C10.2)

Checked in the browser (`tools/Observe/tower-defense-smoke.mjs`, sandbox `tower-defense-two-schemes`): `mainSchemes` carries
both schemes (stage order), each drawn as its own threat track with its threat and limit; Focused Defense is in its
scheme's `attachedCards`. The two villains are `villain` (activation order) and `additionalVillains`, `isActiveVillain`
marking the one Focused Defense names; it follows Focused Defense after the player phase. Avengers Tower is in the shared
`environments` with its damage as a "Damage" token. The scenario's `clientName` is "Tower Defense" (`OfficialCatalog`).

## Cycle 4 packs (C11.0 research)

Read from the decompiled `client-d0c6e2996666ca00` (`./scripts/decompile-client.sh`, `.local/decompiled`) for C11's
steps; nothing here is projected yet.

- **Standard II and Expert II** (C11.3, supported since): the setup page's difficulty row has I, II (and III) buttons for
  Standard and I, II for Expert. `Play.GetDifficultyModules` sends the choice as a module id beside the modular sets:
  "Standard", "Standard II" or "Standard III"; "Expert" or "Expert II". The board patch shows a II button when
  `/__local/supported` lists its edition (`editions`: "Standard II", "Expert II"); III stays hidden. The host reads the
  ids into `GameSetup.AlternativeSets`, refuses Standard III, and names the editions in the game's `modules` and the
  history's `modulesJson` and `difficultyLabel` ("Expert · Standard II").
- **Alliance** (C11.2, projected since): the payment carries `alliance` true and `payerPlayerNumber` for an Alliance
  card in a multi-handed game. `PendingCardPaymentDto` has `Alliance`, `PayerPlayerNumber`, `Contributed` and `AllianceSeats`
  (`AllianceSeatDto`: `PlayerNumber`, `HeroName`, `Answered`, `Amount`, `ResourceIds`). In a local multiplayer game
  (`IsLocalMultiplayer`), `BoardV2.AllianceTeamMates` adds every other seat's hand cards and resource abilities to the
  payment picker, grouped "player · hero". The chosen ids go in the usual payment command, so the engine must accept
  another seat's cards when the payment is an Alliance one. The per-seat ask (`AllianceAsk`, the `AllianceContribute`
  action) is for online tables only.
- **Steady** (C11.3): villains, minions, identities and cards already carry `StunnedCount` and `ConfusedCount`, projected
  from the status counts and drawn as a count by `VillainStage`, `SeatBar` and `IdentityBlock`. A steady character's
  first status card shows as a count of 1; no new field is needed.
- **The Hood** (C11.3, supported since): scenario id `hood`, `ExactModularCount` 7 and no preselected sets in the client's
  `OfficialCatalog`. Module ids `beasty-boys`, `brothers-grimm`, `crossfires-crew`, `mister-hyde`, `ransacked-armory`,
  `sinister-syndicate`, `state-of-emergency`, `streets-of-mayhem`, and `wrecking-crew` for the Wrecking Crew modular set,
  which the picker labels "Wrecking Crew (modular)" (a `clientModuleNames` entry since C11.4, as Enchantress). With no set
  preselected, the Modular sets row reads "None chosen"; the board patch now shows its button once a villain taking sets
  is chosen (before, "None chosen" hid it, for The Wrecking Crew). The module-count patch keeps the picker to seven; the
  host checks any seven sets of the pool by rule (`Catalog.WithChoices`).
- **Death-Glow and mass forms** (C11.5, C11.6): a player upgrade attached to an enemy shows through the enemy's
  attachments (the projection lists upgrades and attachments by `AttachedTo`). Vision's mass form is one upgrade among his
  `upgrades` whose `cardId` is its faceup side, `26002a` (Intangible) or `26002b` (Dense), each with its own art; flipping it
  changes the card's code, name and text, and the `FormChanged` window's prompt reads "Changed to Dense". The client's own
  label for it ends "(spend it when paying for a card)", its wording, not the card's. A facedown Drone made from a player
  card is a minion with the player card back, as in the Ultron scenario. Machine Man's "spend up to 3 resources" is a
  choice (spend none to 3) and then the ordinary ability payment, before he exhausts.

## Sinister Motives (C12.0 research)

Read from the recovered client sources (`src/Client/Client`, I10; the same code as the decompiled `client-d0c6e2996666ca00`)
for C12's steps; nothing here is projected yet.

- **Scenarios and modules** (`OfficialCatalog`): scenario ids `sandman`, `venom`, `mysterio`, `sinister-six` (label "The
  Sinister Six") and `venom-goblin`. Each scenario's `DefaultModules` holds its required set, which the client sends and
  shows as picked, so it becomes a `clientFixedModules` entry:
  - Sandman: `city-in-chaos`;
  - Venom: `symbiotic-strength`;
  - Mysterio: `personal-nightmare`;
  - The Sinister Six: `guerilla-tactics`;
  - Venom Goblin: `symbiotic-strength`.

  The preselected modular sets are Sandman's and Venom's `down-to-earth`, Mysterio's `whispers-of-paranoia` and Venom
  Goblin's `goblin-gear`. The Sinister Six preselects none and has `RecommendedRandomCount = 0`, which affects only the
  random roll.

  The nine module ids are `city-in-chaos`, `down-to-earth`, `goblin-gear`, `guerilla-tactics`, `osborn-tech`,
  `personal-nightmare`, `sinister-assault`, `symbiotic-strength` and `whispers-of-paranoia`. Guerrilla Tactics' id has one
  r, but its label "Guerrilla Tactics" has two, so the set needs only a `clientModuleIds` entry
  (`guerrilla_tactics` → `guerilla-tactics`), not a label. Each id is added in the step that supports its set, since verify
  ties `clientModuleIds` to the pool.
- **Campaign-only cards:** the client's `CampaignOnlyCards` (`Shared/…Contracts/CampaignOnlyCards.cs`) lists
  27174–27189 for "Sinister Motives", and its deck builder refuses them. MarvelCDB gives the same cards and Snitches Get
  Stitches (27181) the `campaign` faction, which the catalog already keeps to a pack with a campaign (G2). Venom (27190)
  and Symbiote Suit (27191) are basic cards, not in that list. The client defines no Sinister Motives campaign; the host
  does, as for G2.
- **Boost cards on an identity** (C12.2): no field holds facedown cards, or a count of them, on an identity.
  `PlayerStateDto.IdentityAttachments` draws as "Attached to you" (`PermanentZones`), each card by its `ImageUrl` and
  `Name` only; V2 ignores `CardDto.FaceUp`. `DealtEncounterCount` draws an encounter card back with a count on the identity
  (`IdentityBlock`), but its tooltip ("dealt to … revealed in the villain phase") is wrong for boost cards. The host serves
  only `/images/player-card-back.svg`; the encounter back exists only as CSS (`CardBack Kind="encounter"`). Default: each
  held boost card projects as an `IdentityAttachments` card whose code, name and text are masked, with an encounter-back
  image the host adds. Once the cards move to Venom, `VillainStage` shows them through `BoostCardCount` like Villainous
  boosts.
- **Encounter cards in player decks** (C12.3): no per-card back and no count of encounter cards in a deck. The Deck stack
  shows `DeckCount`, its sheet lists `Deck` faces in name order, and the hand and discard show `ImageUrl` faces.
  `RevealedTopCard` ("Top of deck", with `RevealedTopCardPlayable` false) could show that the top card is an encounter card.
  The count of encounter cards in a deck cannot be shown, and the projection must mask them in the `Deck` list.
- **Three main schemes and the glider counter** (C12.5): `GameStateSnapshot.MainSchemes` is a list drawn one
  `ThreatTrack` each (as for Tower Defense), with acceleration shown once. A main scheme's `Tokens` draw generically ("N
  Glider counters"), so the glider needs only its projected token type. A completed scheme leaves `MainSchemes` and
  joins `Environments`, which draw tokens and attachments. With none left, the board reads "No main scheme in play".
- **Several villains** (C12.4): `Villain` plus `AdditionalVillains` (the enemy rail), with `VillainStateDto.IsActiveVillain`
  shown as an "Active" chip when several villains are in play (as for The Wrecking Crew). There is no activation order
  display beyond list order; set-aside villains belong in `SetAside` groups. `Villain` is never null, so some villain must
  fill it.
- **Light at the End** (C12.4): `SchemeStateDto` has no permanent flag, and the flip is a new `SchemeId`, name and image.
  `SideSchemes` does not draw a side scheme's `Tokens` (only an environment's), so a counter on a side scheme is not shown.
- **Campaign pages** (C12.8): `CampaignRunDto.Log` entries group by `Seat` ("The table", or "Player N (Hero)"). Each
  shows `Label` and `Value`, with '|' in a value read as ", ". So Planning Ahead, Aspect Advantage and S.H.I.E.L.D. Tech
  are per-seat entries and need no new DTO. A seat-0 entry whose key ends in "Track" is hidden from the log and drawn as
  its own panel (`CampaignRun` `Tracks`). Its `Value` is PascalCase JSON:
  `{"Marked":n,"Nodes":45,"Overflow":0,"Boxes":[{"Node":k,"Side":"left","Setup":true,"Text":"…"}]}`. The panel shows
  "m of N nodes marked" (and "past the track"), then each box as "Node k · resolved / every scenario / not reached" with its
  text; `Overflow` is never read. "Track" keys are also left out of a chapter result's `Changes`. The reputation track
  therefore needs no new DTO.

### Sandman in the client (C12.1)

City Streets' sand counters are projected as `TokenDto{Type:"Sand"}` on the environment (the projection's typed token
list gains "sand"), drawn as a "Sand" token with its count and named in the environment button's label ("4 Sand"). Its
Hero Action is an environment `canUseAbility`. The engine's choice of a character to exhaust renders as the client's
target prompt: "Click the highlighted card on the table, or choose" with one button per character. Those buttons show
the card names, not the engine's labels, so the ATK each would remove is not shown. Sandman's indirect damage uses the
existing allocation panel.

### Venom in the client (C12.2)

Boost cards placed on an identity are held facedown beneath it (`Zone.Captured`). The projection lists them among the
player's `identityAttachments`, which the client draws as "Tucked under you". They are masked like any encounter card
held facedown (`cardId` "", "Facedown card"), and use the new `/images/encounter-card-back.svg` (`assets/mvp/ui`, pinned
beside the player back) instead of the player back. "Leave Us Alone!" moves them to `Zone.Boost` for Venom, so they show
in the activation's boost cards. The Bell Tower's chime counters are a typed `TokenDto{Type:"Chime"}`, and its two sides
are one environment card whose `cardId` changes (27077a Quiet, 27077b Ringing). Its "you may" offer is an engine choice,
drawn as the client's prompt with two buttons: "Deal the damage" and "Place that many chime counters here instead". An
ally's own Attack button appears after the ally card is clicked, after the hero's.

### Mysterio in the client (C12.3)

An encounter card in a player's deck is masked like a held one: `cardId` "", "Facedown card", the encounter back. The
`deck` list (the client's deck sheet, "in name order") puts such cards first, apart from the name order, so their place
names none of them. When one is on top of the deck, it is the player's `revealedTopCard`, which the client draws as "Top of
deck" with the encounter back; the rulebook FAQ says these backs are not hidden. `revealedTopCardPlayable` stays false.
Dealt cards use the existing dealt-encounter count on the identity. An Illusion boost card placed in a discard pile is a
faceup encounter card there. Sandbox positions gain `playerDeckTop` to stage encounter cards on top of the player's deck.

### The Sinister Six in the client (C12.4)

The villains in play are `Villain` (the one with the active counter) and `AdditionalVillains`, drawn on the enemy rail with
the "Active" chip as for The Wrecking Crew. A defeated villain is set aside and its card joins the set-aside group. With
no villain in play, `Villain` still carries the set-aside villain holding the counter, since the client needs one; that
case lasts only until the next activation's Ambush!. In target mode the villains are buttons ("Doctor Octopus, stage 1, …").
The villain's When Defeated is a target prompt naming the side schemes and their threat. Light at the End flips as one
side scheme whose `imageUrl` turns to 27102b.

### Venom Goblin in the client (C12.5)

The three main schemes are `MainSchemes`, ordered by card code (Lower, Midtown, Upper Manhattan), with the printed letter in
the name ("Midtown Manhattan C"). The client's scheme column shows two; the third is drawn below them in that column's
own scroll area. The glider counter is a typed `Glider` token on its scheme, and each scheme's own acceleration tokens a
typed `Acceleration` token (the snapshot's `accelerationTokens` stays the global count, 0 here). `canThwart` ignores patrol
on the schemes without the glider. `isFinalStage` asks the scheme: a Manhattan is final only while a Symbiote environment
is in play, so the client's "1 more and the villain wins" warning shows only when completing it would lose. A completed
scheme leaves `MainSchemes` and appears among `Environments` with its B side's art.

### Ghost-Spider in the client (C12.6)

Events held facedown by George Stacy are attached cards in `Zone.Captured` (the "Tucked" back on the board) and, for their
owner, face-up phantoms beside the hand (`isPhantom`), as Hawkeye's Quiver's arrows are. Two new interrupt windows use the
existing `InterruptSelection` decision: `EnemyActivating` ("X would activate", Web Binding) and `BasicPowerUsed` ("used a
basic power (thwart)", Ghost Kick and Phantom Flip), the latter opened after the power has resolved. A paid interrupt
from hand is paid in place: the client lists the resource cards, then "Use <card>". A window option from hand carries its
**Requirement** symbols in `requirement`; a card payment that misses them is refused ("Required resource symbol missing").

### Spider-Man (Miles Morales) in the client (C12.7)

His hero face is named "Spider-Man", as Peter Parker's is. The adapter names the later of two supported identities sharing
a hero name with its alter-ego in parentheses ("Spider-Man (Miles Morales)"), in every place the client reads or sends a
hero name: the supported list, `/api/precons/catalog`, `/api/cards/heroes`, the setup request, deck import replies and
saved games. Peter Parker keeps "Spider-Man", so existing setups and saves are unchanged. Venom Blast and Spider
Camouflage use the existing target prompt.

### The Sinister Motives campaign in the client (C12.8)

The campaign uses the existing campaign pages. The log shows the reputation nodes marked, the Osborn Tech, Waking
Nightmare, Community Service, Last Ones Standing and each seat's S.H.I.E.L.D. Tech, Aspect Advantage and Planning Ahead.
The reputation boxes' choices are interlude choices picked on their cards (S.H.I.E.L.D. Tech: three dealt, optional, one
copy for the group). The steps that ask something during setup (the extra mulligan, an expert heal, a minion per player, a
side scheme revealed) are prompts after the mulligans. `/api/campaigns` lists four campaigns.

## Cycle 5 packs (C13.0 research)

Read from the recovered client sources (`src/Client/Client`, I10) for C13's steps; nothing here is projected yet.

- **Modules and nemesis sets** (`OfficialCatalog`): module ids `armadillo`, `zzzax`, `the-inheritors` and
  `iron-spiders-sinister-six`, each matching its MarvelCDB set by name except The Inheritors (`inheritors`) and Iron
  Spider's Sinister Six (`ironspider_sinister`), which need `clientModuleIds` entries. The nemesis entries `nemesis-nova`,
  `nemesis-ironheart`, `nemesis-spider-ham` and `nemesis-spdr` are the client's own; the host names nemesis sets from the
  identity. Products `nova`, `ironheart`, `spiderham` and `spdr` (`GameEnvironments`).
- **Stacked tough status cards** (Armadillo, C13.1): `PlayerStateDto`, `VillainStateDto`, `MinionStateDto` and `CardDto`
  carry `ToughCount`, drawn as a count by `IdentityBlock`, `SeatBar`, `EnemyRail`, `VillainStage` and `PermanentZones`
  (`Math.Max(1, …)`). The projection already sends minions' and villains' `toughCount` from `Status.Tough`. A player's
  `ToughStacks` makes the count show even at 1; it stays false, since only Armadillo stacks.
- **An identity that changes card** (Ironheart, C13.2): `IdentityBlock` draws `AlterEgoImageUrl` in alter-ego form and
  `HeroImageUrl` in hero form, and targets the identity by `IdentityCardId`. The projection fills `heroImageUrl` from the
  identity's current hero face and `alterEgoImageUrl` from the identity's alter-ego face; after a swap both must come from
  the current version (Version 2's or 3's faces), with `identityCardId` the current face. Progress counters are identity
  counters (`PlayerStateDto.Tokens`, type "Progress"), like Groot's growth. No other field names a version.
- **An identity split over two cards** (SP//dr, C13.4): the identity slot draws one card, so it shows the card that is the
  identity: Peni Parker (`31002a`) in alter-ego form, the Active SP//dr Suit (`31001a`) in hero form, through the same two
  image fields. The other card is an ordinary card of the player: the Inactive Suit (`31001b`) among `Supports` in
  alter-ego form, and the SP//dr upgrade (`31002b`) in hero form among `IdentityAttachments`, which `PermanentZones` lists
  as "Attached to you". Cards attached to the Suit while it is a support are its `AttachedCards`.
- **The encounter deck's top card** (Sector Scan, C13.2): `GameStateSnapshot.CanPeekEncounterTop` and `TopEncounterCard`,
  drawn by `BoardV2` on the encounter deck ("Top encounter card"). The projection sends neither today; Sector Scan sets
  them for its player until the end of the round.
- **Typed counters on cards** (`CardDto.Tokens`): a card's Uses counters are typed already (research on R&D Facility,
  reflection on Energy Barrier, energy on Forcefield Generator). Shift (Snowguard) and sym (VEN#m) join
  `EngineProjection`'s list in their steps. Toon counters are identity counters.
- **Facedown cards attached to an ally** (Spider-Man Noir's treacheries, C13.4): an ally's `AttachedCards` with
  `FaceUp` false, as George Stacy's held events, but with the encounter back. Player cards from hand attached to Electro
  are her `Attachments`, face up, as Death-Glow on an enemy.

### Nova in the client (C13.1)

- **Doubled [wild]** (Lightspeed Flight, Pot Shot): the payment picker counts a card's resources and resource abilities by
  `ResourceValue.Of`, which doubles each symbol in the paid card's `CardDto.DoubleResourcesWhenPaying`. The projection sends
  `["Wild"]` for these two (it sent an empty list for every card before), so Supernova Helmet's one [wild] shows as paying 2
  and "Play Pot Shot" enables.
- **Supernova Helmet** is an ordinary resource ability (`ResourceAbilityDto`, [wild]); Nova's response after a basic power
  is an `InterruptSelection` option in the `BasicPowerUsed` window, sourced on the identity ("Nova").
- **Weight of the World** stays in the player's area as an obligation, drawn in the Obligations zone, with its Alter-Ego
  Action an ordinary `UseAbility` on the card.
- **Everyday Hero for another player:** in a multi-handed game, a card payment carries `alliance` true when another seat holds
  an Everyday Hero it can spend (its identity a Civilian), so the payment picker lists the other seats' hand cards. The engine
  refuses any other seat's card that is neither an Alliance contribution nor such a card.
- **Armadillo's tough status cards:** a minion's `toughCount` is its count of tough status cards, drawn by `EnemyRail`.

### Ironheart in the client (C13.2)

- **Level Up!** is the identity's "Ability" button. After the swap `identityCardId`, `heroImageUrl` and `alterEgoImageUrl`
  come from the current version (`GameEngine.Identity` reads `PlayerState.Version`), so the identity block shows Version 2's
  or 3's card, and `handSize` follows. Progress counters are identity tokens ("Progress").
- **Sector Scan:** `canPeekEncounterTop` true and `topEncounterCard` (sent only while visible) make the encounter deck a
  button titled "Look at the top card of the encounter deck" (`SideSchemes`), which opens the card.
- **Haywire:** cards in hand are projected with their resources as [energy], so the payment picker and Requirement checks
  count them as the engine does.
- **Shift counters** (Snowguard) are typed tokens; Vivian's blanking and "Go for Champions!" need no DTO.

### Spider-Ham in the client (C13.3)

- **Toon counters** are identity tokens (`PlayerStateDto.Tokens`, type "Toon"), drawn by `IdentityBlock` in both forms.
- **Each toon counter is a payment source of its own.** In hero form the identity lists one `ResourceAbilityDto` per toon
  counter, each 1 [wild] with its own `AbilityKey` ("<identity id>#n"). The client keys its picked abilities by
  `ResourceAbilityDto.Key` (the `AbilityKey` when set) and sends those keys back in the payment's resource ids, so picking
  one spends one counter. The engine lists such a source as "card#n" (`GameEngine.ResourceCard` gives the card) and refuses
  the same key twice. Every other source keeps its card id and sends no `AbilityKey`, so earlier snapshots are unchanged.
- **Scarlet Spider** asks "name a card type" as an ordinary `CardChoice` before the encounter card is moved to be revealed,
  so the client has not shown it yet.
- Overwatch and Lady Spider ask their second threat removal as a `CardChoice` with a pass option; Warrior of the Great Web's
  and the toon counter responses are ordinary offered abilities.

### SP//dr in the client (C13.4)

- **The split identity** follows C13.0's notes: `identityCardId` and the identity images are Peni Parker's (`31002a`) in
  alter-ego form and the Active Suit's (`31001a`) in hero form; the Inactive Suit (`31001b`) is one of the player's
  `Supports`, and SP//dr (`31002b`) is in `IdentityAttachments` while attached to the Suit.
- **Upgrades attached to the identity** are now projected in `IdentityAttachments` ("Attached to you"): before, an upgrade
  with an `AttachedTo` was left out of `Upgrades` and drawn nowhere when its host was the identity (Warrior of the Great Web,
  Clarity of Purpose on your hero, SP//dr).
- **Sync Ratio** is each Interface upgrade's own `ResourceAbilityDto`, with its printed type; picking several pays with
  several.
- **Electro's cards** are her `AttachedCards`, face up; Spider-Man Noir's treacheries are his `AttachedCards`, facedown
  with the encounter back.

## Mutant Genesis (C14.0 research & implementation)

Read from the recovered client sources (`src/Client/Client`, I10) for C14's steps; C14.1–C14.8 are now complete and
projected. "GV2" is `Components.Game.V2`.

- **Scenarios and modules** (`OfficialCatalog`): scenario ids `sabretooth`, `project-wideawake`, `master-mold`,
  `mansion-attack` and `magneto`. The client always sends `zero-tolerance` for Project Wideawake, `sentinels` for Master
  Mold and `brotherhood` for Mansion Attack (`DefaultModules`: the scenarios' `clientFixedModules`), and preselects
  `brotherhood` + `mystique` (Sabretooth), `sentinels` (Project Wideawake), `mystique` (Mansion Attack) and `acolytes`
  (Magneto). Master Mold preselects nothing (an empty `PreselectedModules`; C14.3 checked), so its recommended Zero
  Tolerance is the host's first module choice but not ticked by the client. Every module id
  matches its MarvelCDB set by name (`future-past` included), so no `clientModuleIds` entry is needed. Nemesis entries
  `nemesis-colossus` and `nemesis-shadowcat`. `CampaignOnlyCards` lists 32171–32195, which includes the Magneto ally
  (`32172b`) that standalone Master Mold puts into play at setup.
- **An ally attached to a side scheme** (Robert Kelly on Find the Senator, C14.1): `SideSchemes` passes a scheme's
  `AttachedCards` to the shared `Attached` component (GV2/SideSchemes.cs:234-243; main schemes the same in `ThreatTrack`).
  Each card is a tile with its art, name, `OwnerName`, the summed `Tokens` count, and its current `Health` when
  `MaxHealth > 0` (styled hurt below the maximum; "Health/MaxHealth health" in the tooltip). `HitPoints` is not read, so
  the projection fills `Health` and `MaxHealth`. With no `OwnerName` the tile has no owner tag. The tile is a board target:
  `BoardIds()` includes every scheme's `AttachedCards`, so a single-select `CardChoice` naming it, or an action target,
  can be clicked (BoardV2.cs:4497-4552, 4778-4786).
- **Facedown cards under a scheme** (Operation Zero Tolerance, Seized!, Bastion's Machinations; C14.2, C14.5): `Attached`
  draws every card as its own tile, with no stacking or cap, and neither `SchemeStateDto` nor `CardDto` has a count of
  cards under a scheme; `SideSchemes` does not draw a side scheme's own `Tokens`. One tile per facedown card would put up
  to 40 tiles under one scheme. The projection can send one `Tucked` tile with the card back and a typed token holding
  the count ("Facedown cards", drawn as the tile's token count), and the losing number in its name or tooltip.
- **Encounter cards in a hand** (Infiltration, Shapeshifter Surprise; C14.1): `HandFan` reads the type only for the card
  shape (wide for schemes), the events-only filter and the aria label, so a treachery draws normally from `ImageUrl` with
  cost "-". `CanPlay` false dims it with no Play action; `CannotPlayReason` is toasted when it is clicked. The end-of-turn
  `DiscardPick` refuses only phantom cards, so the treachery can be discarded there (`DiscardCard`, then
  `ConfirmDiscard`), as discard effects' card choices can.
- **Granted guard** (The Sentinel Factory and Master Mold's Agenda: "Each SENTINEL minion gains guard"; C14.3): a minion's
  `ActiveKeywords` draw its Guard and Patrol badges (VillainArea.cs:935). The projection used to list only printed ones; it
  now lists Guard and Patrol the minion has, printed or gained.
- **The victory display** exists: `GameStateSnapshot.VictoryDisplay` and `VictoryDisplayCount`, drawn as a "Victory"
  stack with its count beside the side schemes and opened as a "Victory display" sheet (SideSchemes.cs:499-513,
  BoardV2.cs:2082, 5396). Mansion Attack's defeated villains and completed main schemes show there.
- **A villain deck** (Mansion Attack, C14.4): `VillainStateDto` has no deck, remaining or next-villain field. The closest
  is a set-aside group with `IsSpoiler`, drawn as card backs with "N cards" in `PileSheet` and reached from the "Aside"
  count (VillainStage.cs:244-258): the villains still in the deck can be that group.
  C14.4 sends that: a "Villain Deck" set-aside group with `IsSpoiler` true, its cards in code order rather than deck
  order (instead of "Villain Stages"). Defeated villains are in `VictoryDisplay`.
- **A main scheme deck in random order** (Mansion Attack): `ThreatTrack` draws one pip per stage from `Stage` and
  `TotalStages`, with "final" or "+N more", and right-click flips only the current card's own other side. Nothing names
  the next stage, so the identical 2A sides need no masking beyond showing 2A.
- **Magnet counters:** a typed token on the main scheme, drawn by `ThreatTrack` as "N Magnet counters", as Zola's test
  counters are. C14.5 sends it so (a `Magnet` token, shown as a badge beside the stage pips).
- **Campaign roles** (C14.8): no role field, page or name in the client. The log is `CampaignLogEntryDto {Key, Value,
  Label, Seat}`, grouped by seat ("The table" for 0, "Player N (Hero)" otherwise); keys ending in Offer, Track, Dossier,
  Map or Missions are hidden. Interlude choices (`CampaignInterludeChoiceDto`) are per seat (`Seat`) or table-wide
  (`IsTableWide`), drawn as cards when options carry `Cards`, else as dropdowns, and answered with `CampaignChoiceRequest
  {Key, Seat, Value}`. `DistinctAcrossSeats` exists on the DTO but no client code reads it, so the host must refuse a
  role another seat already chose. A role is a per-seat choice and a per-seat log entry.

### Colossus, Shadowcat and the Mutant Genesis campaign in the client (C14.6–C14.8)

- **Colossus (C14.6):** `PlayerStateDto.ToughStacks` is projected true when `FriendlyToughLimit > 1`, so `IdentityBlock`
  displays `ToughCount` even when Colossus holds a single tough status card.
- **Shadowcat (C14.7):** generalized `MassForms` projects her mass form as one `Upgrades` card (`32031a` Solid or
  `32031b` Phased) showing the active face's `cardId` and `imageUrl`; `Phase Control` is Kitty Pryde's Alter-Ego
  `Ability` button; Solid's resource ability projects as a `ResourceAbilityDto` (`Physical`) filtered to Attack and
  Defense events; `Selective Intangibility` and `Phased` defense blocking need no new DTO fields.
- **The Mutant Genesis campaign (C14.8):** `/api/campaigns` now lists five campaigns (including `mutant-genesis`). Roles
  are chosen via an in-game `CardChoice` after mulligans (the engine filters out roles already picked by earlier seats)
  and logged per seat (`role` and `roles_used`); role-building (`role-event`, `role-upgrade`) and captive-ally
  assignments (`captive:*`) use `CampaignInterludeChoiceDto` with `Cards` so the interlude renders them as card picks.
  Transient role-building offers (`roleEventOffer`, `roleUpgradeOffer`) end in `"Offer"` so `CampaignRun.VisibleLog`
  hides them, and `Victory` clears them along with `captiveOffer:*` entries. The Future Past deck is held in
  `Zone.SetAside` with `Pile = "future_past"` until defeated campaign side schemes move its top card into
  `Zone.EncounterDeck` (without a `SetAsidePile` override on `32166`–`32170`, `EngineProjection` keeps them in the
  default set-aside group while set aside).

## Cycle 6 hero packs

The six heroes use existing board commands and DTOs. The table lists the
interaction checks for each hero.

| Step | Existing client path | Snapshot and interaction |
| --- | --- | --- |
| Cyclops | `AvailableActionDto.SourceCardId / AbilityIndex / ValidTargets / TargetOptions`, `EngineProjection.AttachedCards` | Select a Tactic and a legal enemy by instance. Check villain and minion attachment lists, Optic Blast eligibility, end-of-round removal and active player independently of first player. |
| Phoenix | `PlayerStateDto.Upgrades`, `CardDto.UniqueId / CardId / Tokens / ActiveKeywords` | Keep one unique ID across a face change. Show the correct art, traits, modifiers and typed Power counts at 1 → 0 and 3 → 4. Check the open resource prompt on restore. |
| Wolverine | `AvailableActionDto`, `PendingCardPaymentDto.CardUniqueId / OriginalCost / CurrentCost / TargetCardId`, `PlayerStateDto.Health` | Start from the Claws action. Show eligible events and legal targets, then the health change once committed. Cancel before commitment and compare the entire state. Never represent health as generated resources. |
| Storm | `PlayerStateDto.WeatherDeck / WeatherDeckCount`, `PermanentZones.cs` line 240, `BoardV2.cs` case `weather` | The button invokes `OnOpenPile("weather")` for a positive count. The viewer reads the viewing seat's deck. Project three inactive cards and one active support after setup. Reopen after swapping, undoing and changing seats. |
| Gambit | `PlayerStateDto.Tokens`, `TokenDto.Type / Count`, `InterruptOptionDto` | Show Charge on the identity and legal spend options on the acting seat. Preserve zero versus pass and the remaining count across an out-of-turn interrupt. Restrict encounter previews to their viewer. |
| Rogue | `CardDto.AttachedCards`, target options and owner/seat mapping | Follow one instance from set-aside to another player's character, then to an enemy and back. Check its owner, host, targeting, temporary traits and discard selection after reload. |

The player projection includes positive Charge counters on identities and typed
Power counters on cards. Storm's weatherDeckCount tracks her separate pile.
After mulligan the projection includes its cards in alphabetical order. Weather
stays outside the hand and draw deck. Existing choice and payment commands
resolve the pack actions.

## C17.1 — Player side schemes (contract review before implementation)

The frozen types are in `src/Client/Shared/MarvelChampions.Web.Shared.Models`.
Use the following existing snapshot fields in both the host and the WASM worker.
The cases below describe the contract to test.

| Point in play | Wire representation and assertion |
| --- | --- |
| Deck builder and library | Use the catalog type `Player Side Scheme`. The deck builder has a dedicated filter. The shared `HeroDeckRules` allowance for Cable recognizes both this spelling and `PlayerSideScheme`. Verify only player schemes get the off-aspect exception. |
| In hand | `PlayerStateDto.Hand[]` uses `CardDto`. Preserve `uniqueId` for the copy, `cardId` for the definition, `type`, `ownerName` in multiplayer, `imageUrl`, `baseThreat`, `cost`, `canPlay` and `cannotPlayReason`. Check the inactive seat cannot initiate play. |
| Paying | `GameStateSnapshot.PendingCardPayment` has `cardUniqueId`, `originalCost`, `currentCost`, `payerPlayerNumber`, `alliance`, `allianceSeats` and `contributed`. Use the same calculated cost as engine validation. Cancellation must leave the scheme in hand. |
| In play | `GameStateSnapshot.SideSchemes[]` and `GameAreaDto.SideSchemes[]` use `SchemeStateDto`, with `schemeId`, `uniqueId`, `name`, `type`, `threat`, `canThwart`, `assault`, `basicThwartStat`, `imageUrl` and `canUseAbility`. Current threat starts at the calculated value. There is no owner field on this DTO. Preserve engine ownership across seat changes and expose owner names on card choices. |
| Over limit | `PendingDecisionDto` supplies `decisionId`, `ownerPlayerNumber`, `decisionType`, `prompt`, `options`, `cardChoiceOptions`, `minSelections`, `maxSelections`, `allowPass` and `allowCancel`. Route the mandatory discard to the first player. Restore the acting seat after resolution. Verify saved and restored decisions retain copy IDs. |
| Leaves play | Check `victoryDisplayCount` and `victoryDisplay[]` (`CardDto`) by copy ID, including Victory 0. An overflow discard goes to the owner's discard pile without firing defeat rewards. Check both the old and new state after undo. |

## Cycle 7 hero packs

X-23's permanent upgrade appears in `PlayerStateDto.Upgrades` after the
mulligan. The physical ID stays stable when it exhausts. Linked specializations
stay outside that list until the owner chooses one. Each board space uses
`CardDto.Tokens` with a distinct `TokenDto.Type` and count 1. Space numbers
run left to right across each row. An acceleration icon on a player card
uses `CardDto.AccelerationIcons`. Acceleration tokens remain on the main scheme.

Git Gud uses the ordinary `PendingDecisionDto.CardChoiceOptions` before
payment. The chosen option is recorded by the existing Choose command.
The same mechanism records the break duration, speech answer, resource
space and collection weapon. Restoring a checkpoint preserves the decision
ID and legal options. No new client command or enum is required.

### C19.3 · Faceup player deck

The frozen PlayerStateDto exposes a nullable CardDto in RevealedTopCard and a boolean RevealedTopCardPlayable. PermanentZones displays the first object by its unique ID and enables its click and drag affordance only when the boolean is true. BoardV2.PlayTopCard sends UseAbility with the identity instance as SourceCardId. HandPayment locates a pending payment in Hand, so project the resolving card as a phantom during payment only. Never count that phantom in HandCount or make it a payment source.

Magik shows her own top card in hero form even after spending the permission. Hide it in alter-ego form and while blanked. A dealt encounter back on the player deck retains its existing masked representation. The second card becomes visible when a top-card payment opens. Cancelling returns the original card to the top without using the once-per-phase permission.

## C19.8 three-sided villain

The frozen board shows one VillainStateDto for En Sabah Nur. Keep uniqueId, name, villainId, stage, health, maxHealth and attachments stable during a form change, subject to the new form's healing effect. Resolve imageUrl using the active definition. The stage-I faces are 45184a (Biomorph), 45184b (Cyberpath) and 45184c (Giant). Stages II and III use 45185 and 45186 with the same suffixes. Project attack, scheme, retaliate and activeKeywords from the current face. The board renders Overkill, Retaliate 1 or Stalwart, respectively. Only actual stage advancement replaces the physical villain instance.

## C19.9 Mission Area

GameStateSnapshot.Mission is absent outside a side mission. MissionAreaDto uses the scheme instance GUID, definition code, art, name, current threat, attempt count and maximum of four. Finished, Defeated and FinishedText record the reverse face. CostReductionPending reports Mission Team's phase discount. LastAttempt, Rules and AttemptSteps supply text for MissionZone.

Enemies and Allies contain MissionCardDto rows. UniqueId identifies the physical card, CardId and ImageUrl identify its face, Health and MaxHealth reflect damage and upgrades, and Attack, Thwart, Icons and Attachments describe participation. Ally ownership uses one-based OwnerSeat and OwnerHero. IsOverseer, CannotTakeDamage, Ability, FacedownCount and Tough describe enemy restrictions and state. Mission Team itself remains a support under the first player's control. Assignment and damage choices use the ordinary pending decision and retain their decision and option GUIDs through restoration.

## C20.1 Iceman and Sauron

Iceman's six Frostbite copies are set aside at setup (Bobby Drake's SetupBeforeDraw moves them out of the deck) and project as their own `setAside` group labelled "Frostbite" (the set name), kept out of "Nemesis Set" (see Set-aside groups). Ice Wall (46008) is a support that accumulates damage; like an attachment or environment, its `Damage` now projects as a "Damage" token on the support card (the damage-token list covers `support` as well). A player upgrade attached to an enemy — Frostbite, Frozen Solid, Suppressing Fire — shows in that enemy's villain `attachments` (or a minion/target's `attachedCards`) through the ordinary attachment projection. Sauron is a standard modular encounter set (`clientModuleIds` "sauron"); no new DTO fields are required for it.

### Cycle 8 attachments

Gambit's captured encounter card appears in the ally's `attachedCards`.
The engine opts this holder into `ShowsBoostField`. The projection sets
`type` to `Tucked`, `name` to `Boost icons (N)`, `boostIcons` to the printed
integer and `imageUrl` to `/images/encounter-card-back.svg`. The host and
WASM share this projection. The Cycle Eight contract fixtures cover the
attachment and the defense window of an exhausted Nightcrawler.

### C21.3 Suit form

The player's `upgrades` array contains one permanent suit. Its `uniqueId`
stays fixed when `cardId` changes between Assault (`50035a`) and Stealth
(`50035b`). Render the active face using its current image and name. The
upgrade's `tokens` array carries `type` equal to `Threat` and the current
`count`. Omit the token at zero. This amount belongs to the upgrade and
does not contribute to main scheme threat. The identity keeps its current
hero or alter-ego face and its once-per-turn form change allowance. The
frozen contract fixture restores the same instance across both faces.

### C21.6 Holding Cell deck

BoardV2 passes `GameStateSnapshot.HoldingCellDeckCount` to SideSchemes.
The count includes the faceup top card. Only that card appears in
`environments`, with its lock tokens. A rescue moves that same `uniqueId`
to the controlling player's allies with the reverse `cardId`. Returning the
ally to an empty deck restores the environment face and fresh locks.

### C21.8 Evidence dossier

The frozen EvidenceDossier renders three rows of three items in catalog order.
Before the accusation, only the envelope counts and ruled-out items change.
The hidden combination and draw order belong to the private checkpoint.
The contract swaps sealed and remaining cards and compares the entire public
snapshot, including its log. The mole name becomes public at the accusation.
Board Members move from environments to villain attachments with the same
instance identifier and secret tokens.

### Agents of S.H.I.E.L.D. campaign dossier

The campaign run log has one unseated entry named `investigationDossier`.
The outer DTO uses web casing, but its `value` is a JSON string read with
the default deserializer in `CampaignRun.cs`. Keep the nested member names
in PascalCase. `Members` lists the three officers in campaign-log order,
with `Secrets`, `JoinedVillain` and `Combos`. Each combination contains
`Means`, `Motive`, `Opportunity`, `CrossedOut` and `Solution`. The client
reads `Gained` as name, category and card ID, and reads `History` as scenario
number, ordered secret counts and the evidence-gained flag.

Before the accusation, `Revealed` and every combination's `Solution` flag
are false. The root `Solution`, `Mole`, `Accused` and `Guess` values are
null. Only `ShieldRemaining` exposes the size of the hidden draw pile.
Keep the actual envelopes and retry seed in the private save. The contracts
check all 27 combinations and the initial sealed state. The browser check
in `tools/Observe/shield-campaign-smoke.mjs` reloads the dossier, launches
chapter one and compares the game state across a second reload.

### Cycle 9 identity cards

Silk's encounter cards use the existing player `identityAttachments` array.
An encounter card in `Captured` attached to a faceup holder keeps its own
`cardId`, name, image and `faceUp: true`. A hidden encounter card still uses
the encounter back. Venom and Gambit retain their existing concealment rules.
The Eidetic Memory fixture exchanges a Hydra Bomber and Explosion, then
compares host and WASM snapshots before and after undo.

Falcon exposes the encounter deck's top card during the player phase through
the existing visibility projection. Draw Their Fire uses the live player
count in the projected cost before payment reductions.

## MC55 attachment and villain projection

The active player's `identityAttachments` carries a Gaze as `55007a` with
`hideFlipSide` set and a `Charm` token when positive. A Trance replaces that
front under the same `uniqueId`. The real face stays in the checkpoint.
The client receives a separate indexed `UseAbility` action for each available
forced action and alter-ego discard. The engine rejects passing while a forced
action remains available.

In single-group play, `villain` is the current avatar. The other three versions
are omitted from the set-aside villain cards. A swap preserves the villain
instance and changes its printed definition, image, statistics and name.
`Shatter` appears on the villain and `Synergy` on each environment. The main
scheme's token list carries the two global dials. Neither global card can be
chosen as an enemy or scheme target. The `--trickster` mode of
`tools/Observe/cycle-eight-smoke.mjs` compares the two boards after restore
and undo using saves 16 and 17.

## Cooperative Civil War stage selection

The custom Play picker starts with an empty module selection. Choose three
or four compatible sets. The two selects submit printed titles in
`mainSchemeStage1` and `mainSchemeStage2`. A preconstructed setup can omit
both. The session returns those original choices after restore. The active
scheme appears on its B face in `mainSchemes[0]` with stage 1 of 2. The
Main Scheme Stages group in `setAside` uses the playable B face of the second choice because the A faces are setup references with incomplete art coverage.

The frozen contract in `tests/Compatibility/Program.cs` uses Captain Marvel
III with Public Outrage and No Going Back. The next villain is IV (56095),
the second scheme is 56124b and Energy Channel (56098) appears in
`villain.attachments`. Host smoke uses the sixth setup segment
`/Public Outrage+No Going Back`. The equivalent Chromium WASM check uses

```bash
BOARD_SCENARIO='Captain Marvel (Civil War)' \
BOARD_MODULES='Cape-Killer+Martial Law+Heroes for Hire+Paladin' \
BOARD_SCHEMES='Public Outrage+No Going Back' BOARD_STAGE_TWO_ID=56124b \
node experiments/wasm/board-smoke.mjs
```

## Computer-controlled seats (B1.0)

Read from the Dec 2026 client (`src/Client/Client/.../BoardV2.cs`, `SeatBar.cs`, `GameRoom.cs`, `Play.cs`).

### Online-style board projection (`BoardV2` & `GameRoom`)

- `BoardV2.Online` is `PlayerCount > 1 && !IsLocalMultiplayer`.
- `GameRoom.ResolveMyPlayerIdAsync` (`GameRoom.cs:891–899`): when `IsLocalMultiplayer` is `false` and `ViewerPlayerId` is a valid key in `Players`, the client keeps `Me` pinned to `ViewerPlayerId` instead of switching to `local_<CurrentPlayerNumber>`.
  - With **1 human + 1–3 bots**: project `isLocalMultiplayer: false` and `viewerPlayerId: <human seat id>`.
  - With **2+ humans + bots**: project `isLocalMultiplayer: false` and set `viewerPlayerId` to the active (or most recently acting) human seat so the view switches between human seats and never to a bot seat.
- `WaitingOnSeat` (`BoardV2.cs:696–736`): when `Online` is `true`, returns the seat owning `PendingDecision` (if `OwnerPlayerNumber != Me.PlayerNumber`), or the `IsActivePlayer` seat during `ActivePayment` or `IsDiscardPhase` when `!IsActingSeat`.
- `WaitingBody` (`BoardV2.cs:6986–7155`) renders the waiting banner using `waitingOn.PlayerName`, `waitingOn.HeroName`, and `waitingOn.IsConnected`:
  - `DefendDecision`: `"<AttackerName> attacks <HeroName>"` / `"Waiting for <PlayerName> to declare a defender or take the hit."` (and still surfaces inline `"Offer to defend?"` options when `MyDefendOptions` is populated).
  - Other `PendingDecision`: `"Waiting for <PlayerName> (<HeroName>)"` plus `"<HeroName> is choosing: <Prompt>"`.
  - `ActivePayment`: `"Paying for a card"`.
  - `IsDiscardPhase`: `"Discarding down and drawing up. Your turn to draw comes next."`
- `IsConnected`: **must be `true` for bot seats**. When `false`, `SeatBar` shows an `"offline"` badge and `WaitingBody` renders `.waiting__dot.is-off` plus `"Lost connection. Their turn passes automatically if they do not return."`
- `PlayerName`: rendered in `SeatBar` (`.seat__player-name` directly under `HeroName`), in `ActingBeatLabel` (`"<HeroName> · <PlayerName>"` when `PlayerName != HeroName`), and in `WaitingBody` (`"Waiting for <PlayerName> (<HeroName>)"`). Using `"Computer"` for `PlayerName` avoids duplicating the hero name in all three places (e.g., `"Spider-Man · Computer"` and `"Waiting for Computer (Spider-Man)"`).
- **Bot hand visibility (`BoardV2.cs:4683–4745`):** When viewing a non-`Me` seat (`!ViewingMine`), if `Viewing.Hand` is populated, `BoardV2` natively renders it in a read-only `HandFan` (`Enabled = false, Resting = true`). If `Viewing.Hand` is empty, it renders `CardBack` with `Viewing.HandCount`. Populating `Hand` for bot seats therefore supports RR table-talk visibility with no client changes.
- **Narration & log:** `ActingBeatLabel` and `beats` captions automatically reflect the active seat's `HeroName` / `PlayerName`.

### Setup screen & in-game focus controls (client patches + local routes)

- **Setup screen (`Play.cs:1640–1771`, `SeatRows.cs:240–425`, legacy `Play.cs:3506–3560`):**
  - Multi-handed extra seats render as `.build__seat` rows inside the Custom Scenario modal, `.hand-seat:not(.is-friend)` rows on the V2 home page (`SeatRows`), and `.extra-seat` rows (`"Hero 2"`..`"Hero 4"`) in legacy Play. `client-patches/board-demo.js` injects a `"Computer"` checkbox and focus `<select>` (`Balanced`, `Threat`, `Villain`, `Minions`, `Protect`, enabled when Computer is checked) on all three row shapes (seat 1 stays human).
  - `client-patches/continuity.js` intercepts both `POST /api/game/local` (`players[]`) and `POST /api/challenge/play-preset` (`extraSeats[]`) — decoding Blazor WASM's `Uint8Array`/`ArrayBuffer` JSON request bodies via `TextDecoder` — and attaches optional `isBot` (`bool`) and `botFocus` (`string?`) to the configured extra seats. `WireContracts.LocalPlayerSetup` and `WireContracts.SeatRequest` accept both fields as optional (defaulting to `false` / `null`).
- **In-game board focus control (`SeatBar.cs:60–160`):**
  - Each seat renders in `SeatBar` inside `.seats > .seat` with `.seat__who` and `.seat__player` (`.seat__player-name`).
  - `client-patches/board-demo.js` renders a compact focus picker (`.mc-bot-focus`) for each bot seat on its `SeatBar` panel (stopping click/pointerdown propagation so changing focus does not switch viewed boards), backed by two local host routes:
    - `GET /__local/game/{id}/bots` → `{ bots: [{ seat, playerId, focus }], botError }`
    - `POST /__local/game/{id}/bot-focus` with `{ seat, focus }` → updates the bot seat's focus from its next move, persists it in the session checkpoint with the current revision, and returns `{ bots: [...], botError }`.
- **History & session display:**
  - `EngineAdapter.History.cs` labels computer seats in `heroNames` as `"<Hero> (computer)"`, and `EngineProjection.Session()` labels their `displayName` as `"<Alter-Ego> (computer)"`.

