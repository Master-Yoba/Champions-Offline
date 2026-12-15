using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MarvelChampions.Local.Compatibility;

public interface IGameStatePublisher
{
    Task PublishAsync(string gameId, JsonElement snapshot);
}

// Opt-in Development only. Finite fixture transitions, zero game rules.
public sealed class BoardDemoAdapter : ICompatibilityAdapter, IGameSessionAccess
{
    private sealed class Session(string owner, string id)
    {
        public string Owner { get; } = owner;
        public string Id { get; } = id;
        public int Cursor { get; set; }
        public SemaphoreSlim Gate { get; } = new(1, 1);
    }
    private readonly ConcurrentDictionary<string, Session> sessions = new();
    private readonly JsonElement scenario;
    private readonly JsonElement[] states;
    private readonly Dictionary<string, JsonElement> files = [];
    private readonly IGameStatePublisher publisher;
    public string PlayerId => scenario.GetProperty("playerId").GetString()!;
    private string TemplateGameId => scenario.GetProperty("gameId").GetString()!;

    public BoardDemoAdapter(string directory, IGameStatePublisher publisher)
    {
        this.publisher = publisher;
        foreach (var file in Read(Path.Combine(directory, "integrity.json")).GetProperty("files").EnumerateObject())
        {
            if (Path.GetFileName(file.Name) != file.Name) throw new InvalidDataException("Unsafe fixture path");
            if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(directory, file.Name)))) != file.Value.GetString())
                throw new InvalidDataException($"Fixture integrity mismatch: {file.Name}");
        }
        foreach (var name in new[] { "scenario", "session", "heroes", "precons", "validation", "setup-request" })
            files[name] = Read(Path.Combine(directory, name + ".json"));
        scenario = files["scenario"];
        states = Enumerable.Range(0, 8).Select(i => Read(Path.Combine(directory, $"state-{i}.json"))).ToArray();
        foreach (var state in states)
        {
            var typed = state.Deserialize<GameStateSnapshot>() ?? throw new InvalidDataException("Missing state");
            if (!JsonElement.DeepEquals(state, JsonSerializer.SerializeToElement(typed)))
                throw new InvalidDataException("Snapshot wire round trip changed data");
        }
    }
    private static JsonElement Read(string path) => JsonDocument.Parse(File.ReadAllBytes(path)).RootElement.Clone();
    private static CompatibilityReply Reply(int status, object payload) => new(status, JsonSerializer.SerializeToElement(payload));
    private static CompatibilityReply Reject(int status, string title) => Reply(status, new { type = "urn:marvel-local:board-demo", status, title });
    private JsonElement Rebind(JsonElement element, string gameId) => JsonDocument.Parse(element.GetRawText().Replace(TemplateGameId, gameId, StringComparison.Ordinal)).RootElement.Clone();
    public bool Owns(string gameId, string? owner) => owner is not null && sessions.TryGetValue(gameId, out var s) && s.Owner == owner;
    public bool IsPlayer(string gameId, string playerId, string? owner) => Owns(gameId, owner) && playerId == PlayerId;
    public async Task SendStateAsync(string gameId, string? owner, Func<JsonElement, Task> send)
    {
        if (!Owns(gameId, owner)) throw new InvalidOperationException("Local demonstration not found");
        var session = sessions[gameId];
        await session.Gate.WaitAsync();
        try { await send(Rebind(states[session.Cursor], gameId)); }
        finally { session.Gate.Release(); }
    }
    public async Task<JsonElement?> ReadStateAsync(string gameId, string? owner)
    {
        if (!Owns(gameId, owner)) return null;
        var s = sessions[gameId];
        await s.Gate.WaitAsync();
        try { return Rebind(states[s.Cursor], gameId); }
        finally { s.Gate.Release(); }
    }
    public object? Progress(string gameId, string? owner)
    {
        if (!Owns(gameId, owner)) return null;
        var s = sessions[gameId];
        return new { stage = s.Cursor, complete = s.Cursor == 7, instruction = s.Cursor == 7 ? "Demonstration complete. Start a new demo to repeat." : scenario.GetProperty("steps")[s.Cursor].GetProperty("instruction").GetString() };
    }
    public async ValueTask<CompatibilityReply> HandleAsync(CompatibilityRequest request, CancellationToken cancellationToken)
    {
        var (method, path, body, owner) = request;
        if (method == "GET")
        {
            switch (path)
            {
                case "/api/auth/me": return Reply(200, new { success = false, message = "Not authenticated", user = (object?)null });
                case "/api/precons/catalog": return new(200, files["precons"]);
                case "/api/cards/heroes": return new(200, files["heroes"]);
                case "/api/announcement": case "/api/game/open": case "/api/game/resumable":
                case "/api/feedback/my/resolved": case "/api/deck-builder/decks": return Reply(200, Array.Empty<object>());
                case "/api/live-games": return Reply(200, new { gamesInProgress = 0, windowMinutes = 10 });
                case "/api/randomizer/config": return Reply(200, new { disabledVillainIds = Array.Empty<string>() });
                case "/api/labs": return Reply(200, new { campaigns = false });
                case "/api/changelog": return Reply(200, Array.Empty<object>());
                case "/api/league/active": return new(200, JsonSerializer.SerializeToElement<object?>(null));
                // I9 client: no public games to watch, no nameplates, no private (unreleased) scenarios.
                case "/api/cards/custom-heroes": return Reply(200, Array.Empty<string>());
                case "/api/user-preferences/settings": return Reply(200, new {}); // Preferences stay in browser storage.
                case "/api/library/encounter": return new(200, JsonSerializer.SerializeToElement<object?>(null)); // No local encounter preview.
                case "/api/live-games/public": return Reply(200, Array.Empty<object>());
                case "/api/nameplates/me": return new(200, JsonSerializer.SerializeToElement<object?>(null));
                case "/api/cards/private-scenarios": return Reply(200, new { hidden = Array.Empty<string>(), visible = Array.Empty<string>() });
            }
        }
        if (method == "POST" && path == "/api/support/event") return Reply(200, new { accepted = false });
        if (method == "POST" && path == "/api/challenge/validate-deck")
            return body is { } validation && validation.TryGetProperty("deckId", out var deck) && deck.ValueKind == JsonValueKind.Number && deck.GetInt64() == 31300
                ? new(200, files["validation"]) : Reject(400, "Only the frozen Spider-Man Justice deck is supported");
        if (method == "POST" && path == "/api/challenge/play-preset")
        {
            if (string.IsNullOrEmpty(owner)) return Reject(400, "A local browser session is required");
            if (body is null) return Reject(400, "Setup required");
            PresetRequest? setup;
            try { setup = body.Value.Deserialize<PresetRequest>(WireJson.Requests); }
            catch (JsonException) { return Reject(400, "Invalid setup payload"); }
            // The name is presentation text. All gameplay setup fields must match.
            var expected = files["setup-request"].Deserialize<PresetRequest>(WireJson.Requests)!;
            if (setup is null || !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(setup with { Name = expected.Name }), JsonSerializer.SerializeToElement(expected)))
                return Reject(400, "Demo supports solo Spider-Man Justice, Rhino, Standard I and Bomb Scare only");
            var id = Guid.NewGuid().ToString();
            // A browser owns one disposable demonstration; creating another releases the old one.
            foreach (var old in sessions.Where(x => x.Value.Owner == owner)) sessions.TryRemove(old.Key, out _);
            if (sessions.Count >= 100) return Reject(503, "Restart the development host to clear unused demonstrations");
            sessions[id] = new Session(owner, id);
            return Reply(200, new PresetResponse(id));
        }
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length is < 3 or > 4 || parts[0] != "api" || parts[1] != "game")
            return Reject(404, "This operation is outside the M3 demonstration");
        var gameId = parts[2];
        if (!Owns(gameId, owner)) return Reject(404, "Local demonstration not found for this browser");
        var session = sessions[gameId];
        await session.Gate.WaitAsync(cancellationToken);
        try
        {
            if (method == "GET" && parts.Length == 3) return new(200, Rebind(files["session"], gameId));
            if (method == "GET" && parts[3] == "state") return new(200, Rebind(states[session.Cursor], gameId));
            if (method != "POST" || parts.Length != 4 || body is null) return Reject(405, "Unsupported demonstration operation");
            if (session.Cursor >= 7) return Reject(409, "Demonstration complete");
            var step = scenario.GetProperty("steps")[session.Cursor];
            if (session.Cursor == 2 && parts[3] == "action")
            {
                var cancel = new PlayerAction("CancelPayment", PlayerId, null, null, null, null, null, null);
                if (JsonElement.DeepEquals(body.Value, JsonSerializer.SerializeToElement(cancel)))
                {
                    session.Cursor = 1;
                    var restored = Rebind(states[1], gameId);
                    await publisher.PublishAsync(gameId, restored);
                    return new(200, restored);
                }
            }
            try
            {
                // Decode the narrow typed command as well as checking its exact fixture content.
                _ = parts[3] switch
                {
                    "action" => (object?)body.Value.Deserialize<PlayerAction>(WireJson.Requests),
                    "mulligan" => body.Value.Deserialize<MulliganRequest>(WireJson.Requests),
                    "choice" => body.Value.Deserialize<ChoiceRequest>(WireJson.Requests),
                    _ => null
                };
            }
            catch (JsonException) { return Reject(400, "Invalid command payload"); }
            if (parts[3] != step.GetProperty("route").GetString() || !JsonElement.DeepEquals(body.Value, step.GetProperty("expectedInput")))
                return Reject(409, "Follow the displayed scripted step; this selection is not supported");
            session.Cursor++;
            var snapshot = Rebind(states[session.Cursor], gameId);
            // Ordered per-session publication, then the same snapshot as HTTP response.
            await publisher.PublishAsync(gameId, snapshot);
            return new(200, snapshot);
        }
        finally { session.Gate.Release(); }
    }
}
