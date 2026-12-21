# Contributing to Marvel Champions: Offline Edition

Thanks for your interest in improving the project! *Marvel Champions: Offline
Edition* is a local, offline way to play *Marvel Champions: The Card Game* — a
deterministic C# rules engine, a local web host, and a board that ships to
desktop, mobile, and the browser.

By participating in this project you agree to abide by our
[Code of Conduct](CODE_OF_CONDUCT.md).

## Ways to contribute

- **Report bugs** using the bug report issue template.
- **Suggest features** using the feature request issue template.
- **Improve supported content** — new heroes, scenarios, modules, or campaigns
  live in data files, not hard-coded logic.
- **Submit code** — engine card scripts, UI, host, launcher, or tooling fixes.

Before opening a new issue, please [search existing issues](https://github.com/Master-Yoba/Champions-Offline/issues)
to see whether it has already been reported. For larger changes, open an issue
first so the approach can be discussed.

## Building from source

Prerequisites: the [.NET 10 SDK](https://dotnet.microsoft.com/download) (the
version is pinned by `global.json`), Node 24, and Python 3.

```sh
npm ci
python3 scripts/fetch-assets.py --url <card-assets-zip-url>   # or --archive /path/to/card-assets.zip
python3 scripts/build-client.py
node scripts/prepare-host-client.mjs
dotnet run --project src/Host/Host.csproj -c Release -- --root . --play --rebuilt-client --port 4174
```

Then open <http://localhost:4174>. The card-assets zip is published with the
`assets-v2` release; `fetch-assets.py` also accepts a local copy via
`--archive`.

## Running the checks

```sh
npm run verify            # project integrity + content-literal ratchet (must stay 0 / 0)
npm run test:contracts    # frozen client-DTO contract tests
npm run test:engine       # rules-engine test suite
```

## Project conventions

- **Data-driven content.** Card codes and hero/villain names must not be
  hard-coded in the engine or compatibility layers. Scenario, deck, tutorial,
  and campaign definitions live in `content/*.json`, and card-specific engine
  scripts live under `src/Engine/Content/`. The `npm run verify` ratchet
  enforces this and must report `0 card codes / 0 names`.
- **Frozen client DTOs.** The browser client's data-transfer shapes are frozen;
  `npm run test:contracts` guards them. Keep wire payloads camelCase.
- **Deterministic engine.** The rules engine is deterministic and seed-driven.
  Please keep it that way — avoid unseeded randomness or unordered iteration
  that would change replay results.

## Submitting changes

1. Fork the repository and create a branch from `main`.
2. Make your change, keeping the checks above green.
3. Open a pull request using the pull request template: describe what changed
   and why, and link any related issue.

## Licensing

Original project code (engine, host, adapter, launcher, scripts, and tests) is
licensed under the GNU Affero General Public License v3.0 — see [LICENSE](../LICENSE)
and [NOTICE](../NOTICE). The recovered browser client (`src/Client/` and
`vendor/client/`) is **not** covered by that license; no license is granted for
it. By contributing, you agree that your contributions are provided under the
same terms as the rest of the project.

*Marvel Champions: The Card Game* and its characters and cards are © Marvel and
Fantasy Flight Games. This is an unofficial fan project, not affiliated with or
endorsed by Marvel or Fantasy Flight Games.