# Recovered browser client

These are editable C# sources recovered from the Client and Shared assemblies in
`client-ab4d4c34a009b9b3`, using ILSpy 11.1.0.9782 with all fingerprinted framework
dependencies resolved by their logical names. They retain their upstream attribution;
decompilation does not recover original comments or Razor files. Components render
through their recovered `BuildRenderTree` methods, including the original CSS scope
attributes. CSS, JavaScript, fonts and other static files remain in the pinned snapshot.

## Build

From the repository root (or the root of the extracted client source archive):

```sh
python3 scripts/install-dotnet.py   # once, if the pinned SDK is not installed
python3 scripts/build-client.py
```

The build uses the repository's pinned .NET 10 SDK to compile .NET 9 application
assemblies against the exact browser runtime libraries already in the snapshot.
No NuGet packages, browser workload, ILSpy, Node or network access are needed to
rebuild after installing the SDK. The source archive includes actual dependency
bytes and static files, rather than Git LFS pointer files. It does not include the SDK.

Output is `.local/rebuilt-client/`: new Client and Shared DLLs and PDBs, a Blazor
boot manifest with new fingerprints and integrity hashes, and `build.json` recording
source hashes, SDK and base snapshot. The framework/runtime and third-party libraries
remain pinned binaries. This is a source rebuild of the two application assemblies,
not a source rebuild of .NET or its third-party dependencies. Existing unawaited-call
and unused-field warnings in recovered code are retained.

Two decompiler repairs were required in `BoardV2.cs`: constructing `SpendableSource`
with an initializer (preserving its init-only properties), and selecting LINQ's
non-mutating `Reverse` when displaying the player's discard pile.

## How close the rebuild is

The rebuilt DLLs are not byte-identical to the frozen ones and cannot be: the recovered
C# is not the original source, and the original was compiled by a newer Roslyn (5.9,
C# 13) than the pinned SDK's (5.0, C# 14). `npm run compare:client` compares the two
builds instead: assembly identity, references and attributes, every type and member,
and every method's IL with tokens resolved to names and branch targets as instruction
indexes. Methods fall into the first level that holds: identical; identical except
local slots; identical except nullable annotations; the same calls, fields, types,
strings and constants rearranged (inverted branches, if/else order); the same after
masking compiler lowering choices (`call`/`callvirt`, `Nullable<T>` lifting written
as null checks, Boolean constants, closures linked through a parent closure, captured
variables renamed by the decompiler); otherwise different. Compiler-generated code
(lambdas, closures, async state machines) is compared per owning type the same way.

Results for `client-ab4d4c34a009b9b3` are in [I11](../../docs/history/progress/i11.md) (building on [I10](../../docs/history/progress/i10.md)): every
frozen type, method, field, property and event is in the rebuild (which adds two inline
array types and an explicit `Main` from decompiled compiler output), and each of the
24 methods left as different has a named, behaviour-preserving cause.

## Run and ship from the full repository

```sh
npm run build:client
npm run engine -- --rebuilt-client --engine-seed 2
npm run package -- --rebuilt-client
npm run package:client-source
```

The default host still serves the frozen application. `--rebuilt-client` explicitly
selects the rebuilt assemblies; `/__local/status` reports the selection. The host
verifies the base snapshot and each overlay file before starting. A runtime package
built with `--rebuilt-client` selects those files automatically when `play.sh` runs.

`package:client-source` writes `.local/releases/marvel-champions-client-source.tar.gz`,
a checksum and a source file manifest. This archive contains the client sources,
build inputs and pinned static/runtime dependencies. It is a standalone client build
kit; running a game also requires the local host and engine from the full repository
or a runtime release. Follow the Build section above after extracting it.

To rerun existing browser regressions against this client:

```sh
npm run build:host
npm run test:client
MC_REBUILT_CLIENT=1 node tools/Observe/full-game-smoke.mjs
MC_REBUILT_CLIENT=1 node tools/Observe/deck-import-smoke.mjs
```

The integrity checks also verify that the host refuses a modified rebuilt DLL.
Fresh-directory source builds produce identical DLLs, PDBs and boot manifests through
a stable compiler path mapping.

`scripts/decompile-client.sh` regenerates ignored research output under
`.local/decompiled/`; it never overwrites these maintained sources. Snapshot upgrades
need deliberate source recovery, dependency review and browser validation.
