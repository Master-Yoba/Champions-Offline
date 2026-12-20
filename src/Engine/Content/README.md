# Card content

Card behaviour lives here, not in the core engine (D031, [architecture](../../../docs/architecture.md)).

- `CardScript.cs`: the hook points the engine calls (playing, abilities, resources, interrupts, targeting, attachments, encounter reveals, card-specific continuations). Defaults mean "no behaviour beyond printed values".
- Setups are data: `content/identities.json`, `content/scenarios.json` and `content/decks.json`; villain and main-scheme stage flow is generic engine code. A scenario with several villains lists them under `villains` (key, `stages` per difficulty, activation `order`, and `encounterSets` for a villain's own encounter deck) instead of `villainStages`.
- `CoreSet/`: one class per card, grouped by card set. A class carries `[Card("code")]`; `CardRegistry` discovers it automatically.

Printed keywords, "Max N per player", "Hero form only" and interrupt/hero-action play restrictions come from the card text (`src/Engine/Keywords.cs`); scripts don't restate them. A supported card with a keyword the engine doesn't implement yet fails at catalog load: implement it in `KeywordParser.Implemented` and the core first.

Card data comes from the pinned MarvelCDB snapshot in `content/cards/` (`python3 scripts/fetch-cards.py <pack>`; add the pack to `content/supported.json`). A game can only use cards reachable from a setup listed in `supported.json`; add identities, decks and scenarios in `content/identities.json`, `decks.json` and `scenarios.json`, and pin their art with `python3 scripts/fetch-art.py <codes>`.

To add a card, write a class in the right set file and override only the hooks it needs. Then add rules tests in `tests/Engine`, using the setup-agnostic helpers in `tests/Engine/Kit.cs`. These can stage any loaded card, stack decks and settle pauses. `npm run fuzz` then plays the new setup at random. The engine check "every supported definition with rules text has a card script or a documented core owner" fails if a supported card with text has no script. `npm run verify` fails if card codes or matchup names appear in the core engine or projection instead.

Stat changes from constant abilities use `ModifyStat`; temporary effects such as cost reductions are `LastingEffect`s in state. Triggered abilities (forced interrupts, interrupts, forced responses, responses) are declared with `Triggers(event)`; the engine orders them by the Rules Reference's timing priority (`src/Engine/Events.cs`). Events in hand use `InterruptEligible`/`ResolveInterrupt`; identity and play-area abilities use `WindowAbilityEligible`/`ResolveWindowAbility` on shared would/after windows. Code marked `OBSERVED` reproduces live behaviour that differs from the rules (D032); it is removed later with a rules citation.

For a complete hero or hero pack, follow the [hero implementation workflow](../../../docs/hero-implementation-workflow.md).

## Shared interaction checks

Follow the [attack, controller, attachment and restart examples](../../../docs/architecture.md#interaction-checks-for-new-cards) before adding a pack-specific continuation. Test a teammate acting on the host as well as the card owner.
