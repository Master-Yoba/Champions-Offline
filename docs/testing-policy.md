# Testing policy

Use representative full games plus focused rules and interaction checks. Adding a hero,
villain, module or difficulty does **not** require replaying their entire Cartesian product.
This policy supersedes the per-setup full-game requirements in earlier milestone logs.

## What runs when

| Change / occasion | Required checks |
| --- | --- |
| Docs only | Review links, commands and diff; no game replay or package rebuild |
| Card or engine change, during development | Relevant controlled engine checks and affected contracts; reproduce any reported seed |
| Before merging runtime/content changes | `npm run verify`, `npm run gate -- --browser`; focused acceptance below |
| Shared resolution, payments, phase timing, targeting, save schema or RNG changes | Normal gate plus controlled cross-content regressions and 100 seeds on each representative setup |
| New content milestone | Normal gate, focused acceptance below, package and offline acceptance |
| Release candidate or suspected combination-specific defect | Broaden the affected slice first; full fuzz matrix if the change has broad reach. Full browser matrix only for catalog/setup-routing changes that cannot be covered by focused setup tests, or explicitly requested release audits. With several-set scenarios the full catalog is tens of thousands of setups; audit a slice (each hero and aspect, each scenario/difficulty with its recommended sets, each modular set) rather than every combination |

Do not rerun a completed suite on unchanged code just to refresh a timestamp. Starting
baseline evidence can be reused from the same revision. Documentation, test-policy and
harness-only changes do not require rebuilding an unchanged runtime package; run the
checks that exercise the changed tooling. A failing legal command, unresolved decision,
state invariant or unexplained baseline change blocks acceptance.

## Keep these exhaustive

- Catalog/recipe/art validation and script coverage for all advertised content.
- Cheap setup construction and validation, including the one-round kit checks (`Kit.OneRoundSlice`): every
  deck, scenario, and difficulty on each scenario's default module combination, plus every chosen module
  combination (`Scenario × Difficulty × Module`) rotated across decks (multi-set scenarios run their default
  combination plus combinations until every pool set has appeared; set `MC_KIT_EXHAUSTIVE=1` for the full
  Cartesian `Deck × Module` product).
- Controlled rules checks for each card's printed branches and meaningful interactions.
- Checkpoint/undo/restart checks for new persistent state and pauses.
- The established live replay oracle and DTO contracts.

Full random or browser games are supplementary coverage. They do not replace card tests;
a defeat-only play policy does not establish victory behavior.

## Checks that can pass without the behaviour

Found in Q3.5: about 40 checks passed whether or not the ability they named ever worked. Write a check so it fails
without the change it tests:

- **Exact values, not bounds.** `== before + 2`, not `>= before + 1`: a bound is often met by the base value alone (the
  enemy's own ATK or SCH, the resources a helper puts in hand).
- **Staging that exercises the path.** A boost or discarded card with icons when the effect counts icons (0-icon fillers
  such as Advance multiply everything by 0); a target that survives when a later effect applies to it; an enemy with ATK
  when "the attack deals damage"; resources in hand when an option must be paid.
- **A control case** for a negative check ("X is not offered"): the same setup where X is offered, so the window,
  decision or reveal is really reached (a pending acknowledgment can hide it).
- **This action's log, not the game's.** `Kit.Since(s, before)` instead of `s.Events.Any(...)`; a captured variable that
  goes unused is a missing assertion.
- **A staged reveal behind the boost.** An enemy activation deals the encounter deck's top card as its boost first, from
  the active villain's deck; stage the card to reveal under a filler.
- **Run it against the old code once** (stash the engine change, build, run the check) when adding a check for a fix.

## Real decklists

`fixtures/decklists/` pins three public MarvelCDB decklists for each supported identity ([README](../fixtures/decklists/README.md)).
The engine suite imports and validates all of them and plays each identity's first deck once. Before accepting a new hero
or a change to deck rules or payments, run the whole corpus:
`MC_DECKLISTS=all ./scripts/dotnet.sh tests/Engine/bin/Debug/net10.0/EngineTests.dll . --filter "Q3.6"`. A new hero's
decks are pinned by re-running `scripts/fetch-decklists.py` (a deliberate development step, never the runtime).

## Representative full-game matrix

`tools/Refactor/matrix-policy.json` pins important interactions with a reason. The selector
then greedily adds supported setups until it covers every:

- hero;
- aspect (a deck is its hero's signature cards plus one aspect's cards, so every hero ×
  aspect deck is covered by covering each hero and each aspect, not each combination);
- scenario and supported difficulty together;
- modular set in the pool (each set at least once, in any combination), not every combination a
  scenario with several sets could offer (Crossbones takes any 3 of the pool: hundreds of
  combinations);
- scenario and difficulty played with the scenario's recommended modular set(s), in the first edition (Standard I,
  Expert I);
- alternative difficulty set (Standard II, Expert II).

Some choices are checked by rule instead of listed (C11.3): The Hood's seven set-aside sets (millions of combinations)
and the alternative difficulty sets. The candidate list holds The Hood's default sets, and each scenario's first module
choice with every alternative-set combination its difficulty allows. The fuzzer and the setups file also take any setup
the catalog offers by rule, by its full name (`identity/deck/scenario/difficulty+alternatives/modules`).

A villain's encounter deck is designed around its recommended modules, so every villain
is always played with them. The selector fails if a scenario does not offer them.

Among equally useful setups the selector prefers the hero, then the aspect, then the
scenario used least so far, so a new difficulty or module meets different decks. Remaining ties use the full
setup name, so catalog ordering cannot change the selection. Coverage
grows with the number of content dimensions, rather than multiplying them. There is no
hard cap that silently leaves a new hero or difficulty untested. This is individual
content coverage plus explicit interactions; it is not exhaustive pairwise coverage.
Review selection changes alongside content changes. Unsupported pins are errors.

For the C4 catalog (every Core hero with every aspect), this selects **9 of 600** setups:

| Hero | Aspect | Villain | Difficulty | Module | Reason |
| --- | --- | --- | --- | --- | --- |
| Spider-Man | Justice | Rhino | Standard | Bomb Scare | Pinned oracle and recommended module |
| Captain Marvel | Leadership | Ultron | Standard | Masters of Evil | Pinned ally-entry/Drone interaction |
| Black Panther | Protection | Ultron | Standard | Under Attack | Pinned Retaliate/Drone interaction and recommended module |
| Iron Man | Aggression | Klaw | Expert | Legions of Hydra | Hero, difficulty and module coverage |
| She-Hulk | Aggression | Klaw | Standard | Masters of Evil | Hero coverage and recommended module |
| Black Panther | Justice | Rhino | Expert | Bomb Scare | Recommended module in Expert |
| Captain Marvel | Leadership | Ultron | Expert | The Doomsday Chair | Module coverage |
| Iron Man | Protection | Klaw | Expert | Masters of Evil | Recommended module in Expert |
| She-Hulk | Aggression | Ultron | Expert | Under Attack | Recommended module in Expert |

The normal gate runs **20 deterministic seeds per selected setup** (180 games for C4).
`test:engine` contains controlled checks; it no longer repeats this fuzz batch. The browser
gate runs one generic full game per selected setup, the established scripted game and
validation scenarios, and existing targeted mechanic/UI checks. Those targeted checks
grow with distinct mechanics, not with every content combination.

## Focused acceptance for new content

Write the affected setups and reasons in the milestone progress log before testing.
Count representative games toward these requirements; do not repeat them unnecessarily.

- **Hero/deck:** one ordinary scenario and one scenario that stresses its new mechanics.
  A new deck built only from covered heroes and aspects needs no games of its own.
- **Imported decks:** exhaustive deck-rule and parser checks for every accepted format,
  real exports as fixtures, and fuzz games with unusual legal decks (maximum size and
  copies). Imported decks are not setups; they use the same card scripts. Each hero pack
  adds a stress deck with every new aspect and basic card, played by the new hero and by
  one earlier hero, because no precon reaches those cards.
- **Villain:** two mechanically different heroes, including one that stresses its new rules,
  both with the villain's recommended modular set(s). Add another module only for a named
  interaction risk.
- **Module:** two different villains; include its intended scenario if it has one. A set added to the
  pool reaches every scenario with a `moduleCount`, so also check one scenario that takes several
  sets (Crossbones) with it when one is supported.
- **Scenario with several modular sets:** its recommended combination in each supported difficulty,
  plus a controlled check that a non-default combination builds the right encounter deck.
- **Difficulty:** one hero for each affected scenario/stage sequence, plus a focused check
  for the difficulty-specific encounter/rules changes. Do not multiply by every hero/module.
- **New state or UI mechanic:** controlled rules, DTO and persisted continuity checks,
  plus a targeted browser fixture at the important pause. Test victory/stage advancement
  explicitly where applicable.

Run **100 fuzz seeds per focused setup** and **one generic browser game per focused setup**.
Most milestones need two to four such setups; a larger list needs named interaction risks.
For large packs, cover each new item through the representative selector and reuse games
that satisfy multiple requirements. Multi-villain expansions naturally require more cases.
Add adversarial interactions suggested by the actual rules (for example Hawkeye vs Drone
entry, or Retaliate vs stage transitions), rather than arbitrary extra combinations.

Every discovered defect gets a small deterministic regression, preferably a controlled
engine check. Save the original seed/checkpoint. Pin a whole-game interaction only when
it adds continuing coverage beyond that regression; do not grow the pins without review.

## Commands and evidence

```sh
npm run test:matrix                         # list representative setups, no games
npm run test:matrix -- --all-setups          # list the full catalog
npm run test:policy                         # selector and baseline-retention tests
npm run gate                               # controlled suites + representative 20-seed fuzz
npm run gate -- --browser                   # also targeted UI + representative generic games
npm run fuzz -- --games 100                 # extended representative fuzz
npm run fuzz -- --games 100 --jobs 8        # the same, split across 8 processes
npm run fuzz -- --games 100 --setup FULL_SETUP_NAME
npm run fuzz -- --games 100 --setups-file /tmp/focused-setups.json
npm run gate -- --all-setups                # opt-in full fuzz matrix
npm run gate -- --browser --all-setups       # opt-in full browser matrix too
npm run fuzz -- --all-setups --games 100     # opt-in extended full fuzz matrix
```

The gate builds once, then runs the suites side by side and the browser runs in a pool.
Worker counts follow the CPU count and available memory; `npm run gate -- --browser --jobs=N`
sets the number of browser workers. Fuzz `--jobs` gives the same per-setup signatures as
one process. The engine checks run as up to eight shards (`EngineTests.dll . --shard I/N`: every Nth check from the
Ith); the gate interleaves their check lists back into registration order, so the baseline compares the same list as one
process. Keep any single check short enough to share a shard: split a long sweep into interleaved parts, as the Kit's
setup sweep is. The runner's `--report` records each check's seconds.

A setup file is a JSON array of unique, supported full setup names printed by
`test:matrix -- --all-setups`. `--setup hero/scenario` intentionally selects all supported
difficulties/modules for that pair; use a full name to request a single combination.
Standalone fuzz defaults to 200 seeds per representative setup unless `--games` is given.
The browser equivalent for a focused game is:
`node tools/Observe/full-game-smoke.mjs --setup FULL_SETUP_NAME --generic` (build the host first).

`tools/Refactor/baseline.json` retains historical setup signatures. A sampled run compares
only executed signatures; a baseline refresh updates only those parts and preserves
unsampled results and browser signatures. Retired catalog entries still fail the gate
until explicitly reviewed. Missing signatures for selected/new setups fail normally.
`matrix` records the representative selection so changes to coverage require review too.

Each setup entry's `revisions` names the commit whose run produced its `fuzz` and `browser`
parts. An unsampled signature can go stale when later reviewed changes alter that setup.
When the selection shifts or `--all-setups` runs it again, a difference prints this
revision. Review `git log REVISION..HEAD -- src content` to decide whether an earlier,
accepted change explains it before treating it as a regression. `--update-baseline`
therefore requires the tested code to be committed; only `baseline.json` may differ.

`.local/evidence/gate-run.json` records the profile, exact executed setups, whether browser
checks ran, completion status, and whether this was a baseline refresh. An unrun baseline
entry is **not current acceptance evidence**. Use separate `MC_EVIDENCE_DIR` directories for
focused fuzz runs; keep their reports with the progress log's references.

## Accepting a series of content steps

A large content milestone (a box: C8) is built as a line of step branches, each from the previous one. Each step is
tested as it is built: its own engine checks, focused fuzzes (100 games on its setups) and browser smoke, then committed
on its branch. Acceptance is done once for the series, not per step:

1. Merge `main` into the last step's branch and run `npm run gate -- --update-baseline --browser` there.
2. Review the baseline difference: new checks and new matrix setups are expected. Fuzz each existing signature that moved
   on `main` (before the series); the same result there means the baseline was stale. A real change is explained by
   fuzzing the step branches in order to find the step that made it, and the explanation goes in the baseline commit.
3. Commit the reviewed baseline. Do not run the normal gate again: the browser gate ran every suite on the same revision,
   and only `baseline.json` changed since.
4. Build the Release tests, `npm run package` and `npm run accept:offline` once, on that branch.
5. Record the shared acceptance in each step's progress page, mark the roadmap rows and README entries, and merge the
   steps into `main` in order (`git merge --no-ff`, one "Merge cN.M: …" commit each).

Accept a step on its own instead when it changes shared rules (resolution, payments, timing, save schema), when it must
be reviewable or revertible alone, or when other work waits on it reaching `main`.

Inspect baseline differences before committing them. Commit the code, then use
`--update-baseline` with the same scope you tested; list every difference and its reason in the commit message. Never
refresh merely to hide a failure. After a policy change, verify the chosen signatures
against the previous full baseline and run a normal gate against the reviewed result.
