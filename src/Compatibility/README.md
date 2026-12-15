# Compatibility boundary

`ICompatibilityAdapter` is a repository-owned seam between HTTP handlers and the future compatibility implementation. `CompatibilityRequest` retains raw JSON; `CompatibilityReply` carries raw JSON and status. These records are not the original client's DTOs and are not engine commands. `PendingEvidenceAdapter` returns an explicit 501 without changing state. Do not wire an observed snapshot into production as if it were computed game behavior.

`IClientEventSink` delivers named events to one connection in order. `JsonElement` preserves the payload's casing, nulls, enum values, collection multiplicity and order. The four event names used by the development fixture are client-derived vocabulary, while their payloads are invented. No `PlayerAction`/`GameStateSnapshot` DTO classes or enum conventions have been guessed from managed property names.

The future verified adapter owns wire DTO deserialization and projects coordinator/domain results back to the client. The future pure engine must not reference this project, ASP.NET Core, SignalR, or client DTOs. Implement the coordinator/domain API in M4 when its state and continuation contracts are defined; do not create a second engine model here.

`IFixtureScenarioDriver` is only registered for explicit Development fixture mode. A session belongs to one connection, has one expected next step, and rejects unexpected/stale/mismatched input before advancing. It emits the recorded sequence without calculating rules. Opening another fixture replaces that connection's old session; disconnect removes it. Reconnect requires a fresh exercise. Transport failure after advancing invalidates the exercise rather than guaranteeing replay/exactly-once delivery. M8 continuity is not implemented.

See `docs/legacy/m3-contract-register.json` for exact client-derived leads and unresolved serialization fields, and `docs/legacy/m3-prep.md` for the next evidence-dependent integration steps.
