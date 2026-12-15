# Pinned MarvelCDB decklists (Q3.6)

Public decklists from MarvelCDB, pinned for the engine checks and the fuzz: three for each supported identity (129 decks),
chosen by a rule a re-run reproduces (`index.json`: by publication date backwards from 2026-10-21, the first three per
identity whose cards are all supported player cards). Fetched on 2026-10-22 with

```sh
python3 scripts/fetch-decklists.py --per-hero 3 --start 2026-10-21
```

Re-pinned on 2026-10-23 for Valkyrie (C11.5) with `--days 1500`: her third deck is older than the default 540 days. A
longer window changes no other identity's picks (each keeps its first three by date); Valkyrie's cards becoming playable
did change four (Captain America, Gamora, Thor and Wasp), whose newer decks use them. Decks no longer picked are removed.
Re-pinned again on 2026-10-23 for Vision (C11.6), with the same rule and `--days 1500`: his three decks, and Vision's cards
becoming playable changed one Nebula pick and two War Machine picks. The fetcher now retries a dropped connection. Re-pinned on 2026-10-28 for Ghost-Spider (C12.6), with the same rule and `--days
1500`: her three decks, and Sinister Motives' aspect and basic cards becoming playable changed one Drax pick, one
She-Hulk pick and two Spider-Woman picks. Re-pinned on 2026-10-28 for Spider-Man (Miles Morales) (C12.7), same rule: his three decks, no other pick changed. Re-pinned on 2026-10-28 for Nova (C13.1), same rule:
his three decks, and the Nova pack's aspect and basic cards becoming playable changed three Gamora picks, two Spider-Man
(Miles Morales) picks, two Valkyrie picks and one Doctor Strange pick. Re-pinned on 2026-10-28 for Ironheart (C13.2), same rule:
her three decks, and the Ironheart pack's cards becoming playable changed one pick each for Black Widow, Captain Marvel,
Gamora, Nova, Valkyrie, War Machine and Wasp. Re-pinned on 2026-10-28 for Spider-Ham (C13.3), same rule: his three decks, and
the Spider-Ham pack's cards becoming playable changed three Spider-Man (Miles Morales) picks, two Venom picks and one
Spider-Woman pick (102 decks). Re-pinned on 2026-10-28 for SP//dr (C13.4), same rule: her three decks, and the SP//dr
pack's cards becoming playable changed three Spider-Man (Miles Morales) picks, two Iron Man picks, two Spider-Ham picks and
one pick each for Doctor Strange, Ghost-Spider, Star-Lord and Valkyrie (105 decks).

C14.6 refreshed the selection on 2026-12-14 using the same cutoff and rule. The third eligible Colossus deck was
published on 2025-04-08. The Mutant Genesis cards also changed one pick each for Rocket and War Machine.
The refresh used curl to retrieve daily API responses after Python TLS timeouts and applied the fetcher's selection
logic locally. Use `--days 1500` to cover the full range. C14.7 added Shadowcat's three qualifying decks (`41591`, `41083`, `23072`; 111 decks total).

The runtime and the tests never fetch. `rejected.json` (kept by hand) lists the decks our deck rules reject under the
Rules Reference though MarvelCDB accepts them, with the reason each must fail with.

Checks (`tests/Engine/DecklistChecks.cs`): every deck imports and is legal, except the rejected ones; each identity's first
deck plays one fuzz game against a rotation of the supported scenarios. `MC_DECKLISTS=all` plays every deck with two seeds
(`MC_DECKLIST_SEEDS=n` for more); on 2026-10-22 all 79 legal decks played 10 seeds each (790 games) to a result, and on 2026-10-23 all 82 (820 games), then all 85 with Vision (850 games).

C15 added three decks per Cycle 6 hero on 2026-12-15. The daily API responses
were read in order from the original cutoff through 2025-11-16, using the
fetcher’s supported-card filter for the six new identities. Earlier selections
are unchanged. Deck 68798 includes the Wolverine ally alongside his identity.
The rejection test checks that conflict explicitly.
