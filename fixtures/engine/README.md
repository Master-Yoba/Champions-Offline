# M4 semantic comparison input

`m3-opening-outcomes.json` contains reviewed M3 source hashes, a constructed bounded shuffle tape, ordered opening card definitions, and five expected semantic transitions extracted from retained source state. Regenerate with `python3 scripts/prepare-engine-evidence.py`; the source is immutable and the engine test checks its hash.

This compact test input is not a complete `schemas/fixture.schema.json` fixture. It does not include all legal actions or pending effects, recover the live PRNG, or claim compatibility for historical fields damaged by redaction. Duplicate physical-card assignments and the tape itself are locally constructed. It is an implementation input, not held-out validation. See [M4 evidence scope](../../docs/legacy/m4.md).

## M5 semantic comparison input

`m5-opening-outcomes.json` is regenerated with `python3 scripts/prepare-m5-engine-evidence.py` from the reviewed `m5-semantic-opening.json`. It contains the exact ordered opening, the selected second Surveillance Team, replacement/discard order and Interrogation Room payment with Scientist. The test compares ordered hand/deck/discard/support zones, form/readiness and Scientist availability at each step.

Source JSON hashes identify retained sanitized artifact bytes, not raw HTTP-body hashes. Definition-level duplicate assignments and the bounded shuffle tape are constructed locally. Like M4's input, this is a semantic implementation fixture rather than a full fixture-schema recording or held-out validation. It does not establish ally targeting, interrupt behavior or later rounds. See [M5 observation](../../docs/legacy/m5-observation.md).
