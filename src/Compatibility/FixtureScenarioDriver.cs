using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MarvelChampions.Local.Compatibility;

// A development transport exercise, not a game engine or a GameStateSnapshot schema.
public sealed record ScenarioDefinition
{
    public required int SchemaVersion { get; init; }
    public required string FixtureId { get; init; }
    public required string EvidenceClass { get; init; }
    public required bool ClientCompatible { get; init; }
    public required string Description { get; init; }
    public required FixtureStep[] Steps { get; init; }
}
public sealed record FixtureStep
{
    public required string StepId { get; init; }
    public required JsonElement ExpectedInput { get; init; }
    public required ClientEvent[] Events { get; init; }
}
public sealed record FixtureCursor(string SessionId, string FixtureId, string? NextStepId, bool Completed);
public sealed record FixtureTransition(FixtureCursor Cursor, IReadOnlyList<ClientEvent> Events);
public sealed class FixtureRejectedException(string message) : Exception(message);

public interface IFixtureScenarioDriver
{
    IReadOnlyList<ScenarioDefinition> Scenarios { get; }
    FixtureCursor Open(string fixtureId, string ownerConnectionId);
    FixtureTransition Advance(string sessionId, string ownerConnectionId, string stepId, JsonElement input);
    void RemoveOwner(string ownerConnectionId);
}

public sealed class FixtureScenarioDriver : IFixtureScenarioDriver
{
    private static readonly HashSet<string> EventNames = ["GameStarted", "StateUpdated", "DecisionRequired", "GameOver"];
    private readonly Dictionary<string, ScenarioDefinition> definitions;
    private readonly ConcurrentDictionary<string, Session> sessions = new();
    private sealed class Session(string id, string owner, ScenarioDefinition definition)
    {
        public string Id { get; } = id;
        public string Owner { get; } = owner;
        public ScenarioDefinition Definition { get; } = definition;
        public int Index { get; set; }
    }
    public IReadOnlyList<ScenarioDefinition> Scenarios { get; }

    public FixtureScenarioDriver(string directory)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = false,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };
        var loaded = Directory.GetFiles(directory, "*.json").Order().Select(file =>
            JsonSerializer.Deserialize<ScenarioDefinition>(File.ReadAllText(file), options)
                ?? throw new InvalidDataException($"Empty fixture: {file}")).ToArray();
        if (loaded.Length == 0) throw new InvalidDataException("No development fixtures found");
        foreach (var fixture in loaded)
        {
            if (fixture.SchemaVersion != 1 || fixture.EvidenceClass != "local-synthetic" || fixture.ClientCompatible ||
                string.IsNullOrWhiteSpace(fixture.FixtureId) || fixture.Steps is not { Length: > 0 } ||
                fixture.Steps.Select(s => s.StepId).Distinct().Count() != fixture.Steps.Length)
                throw new InvalidDataException("Invalid development fixture provenance or steps");
            foreach (var step in fixture.Steps)
                if (string.IsNullOrWhiteSpace(step.StepId) || step.ExpectedInput.ValueKind != JsonValueKind.Object ||
                    step.Events is not { Length: > 0 } || step.Events.Any(e => !EventNames.Contains(e.Name) || e.Payload.ValueKind != JsonValueKind.Object))
                    throw new InvalidDataException("Invalid development fixture input/events");
        }
        definitions = loaded.ToDictionary(s => s.FixtureId, StringComparer.Ordinal);
        Scenarios = Array.AsReadOnly(loaded);
    }

    public FixtureCursor Open(string fixtureId, string ownerConnectionId)
    {
        if (!definitions.TryGetValue(fixtureId, out var definition)) throw new FixtureRejectedException("Unknown fixture");
        // Each connection owns one bounded, disposable transport exercise.
        RemoveOwner(ownerConnectionId);
        var session = new Session(Guid.NewGuid().ToString("N"), ownerConnectionId, definition);
        sessions[session.Id] = session;
        return Cursor(session);
    }

    public FixtureTransition Advance(string sessionId, string ownerConnectionId, string stepId, JsonElement input)
    {
        if (!sessions.TryGetValue(sessionId, out var session) || session.Owner != ownerConnectionId)
            throw new FixtureRejectedException("Unknown fixture session for this connection");
        lock (session)
        {
            if (session.Index >= session.Definition.Steps.Length) throw new FixtureRejectedException("Fixture already complete");
            var step = session.Definition.Steps[session.Index];
            if (step.StepId != stepId) throw new FixtureRejectedException("Unexpected or stale fixture step");
            if (!JsonElement.DeepEquals(step.ExpectedInput, input)) throw new FixtureRejectedException("Input differs from the fixture contract");
            session.Index++;
            return new FixtureTransition(Cursor(session), step.Events);
        }
    }

    public void RemoveOwner(string ownerConnectionId)
    {
        foreach (var (id, session) in sessions)
            if (session.Owner == ownerConnectionId) sessions.TryRemove(id, out _);
    }
    private static FixtureCursor Cursor(Session session) => new(session.Id, session.Definition.FixtureId,
        session.Index < session.Definition.Steps.Length ? session.Definition.Steps[session.Index].StepId : null,
        session.Index == session.Definition.Steps.Length);
}
