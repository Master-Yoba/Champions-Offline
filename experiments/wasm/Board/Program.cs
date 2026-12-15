using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using MarvelChampions.Local.Compatibility;

[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]

public static partial class Program
{
    private const string Owner = "local";
    private static readonly Publisher Events = new();
    private static EngineAdapter adapter = null!;
    public static void Main() { }

    private sealed class Publisher : IGameStatePublisher
    {
        public List<object> Updates { get; } = [];
        public Task PublishAsync(string gameId, JsonElement snapshot)
        {
            Updates.Add(new { gameId, snapshot });
            return Task.CompletedTask;
        }
    }

    private const string DataRoot = "/saves";

    [JSExport]
    public static string Snapshot()
    {
        var root = DataRoot;
        return JsonSerializer.Serialize(Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Where(file => !file.EndsWith(".lock", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .ToDictionary(file => Path.GetRelativePath(root, file), File.ReadAllText));
    }

    [JSExport]
    public static void Load(string snapshot)
    {
        const string root = "/board";
        var assembly = typeof(Program).Assembly;
        foreach (var name in assembly.GetManifestResourceNames())
        {
            var path = Path.Combine(root, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var file = File.Create(path);
            stream.CopyTo(file);
        }
        foreach (var (name, text) in JsonSerializer.Deserialize<Dictionary<string, string>>(snapshot)!)
        {
            var path = Path.GetFullPath(name, DataRoot);
            if (!path.StartsWith(DataRoot + "/", StringComparison.Ordinal)) throw new InvalidDataException();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }
        adapter = new EngineAdapter(root, Events, store: new LocalSaveStore(DataRoot),
            decksDirectory: DataRoot + "/decks", campaignsDirectory: DataRoot + "/campaigns");
    }

    // The worker serializes calls so each response carries exactly its own updates.
    [JSExport]
    public static async Task<string> Request(string raw)
    {
        Events.Updates.Clear();
        var request = JsonSerializer.Deserialize<CompatibilityRequest>(raw, JsonSerializerOptions.Web)!
            with { Owner = Owner };
        string Reply(int status, object? body) =>
            JsonSerializer.Serialize(new { status, body, updates = Events.Updates }, JsonSerializerOptions.Web);

        if (request.Path == "/__local/import-endeavor")
        {
            var stateRequest = new CompatibilityRequest("GET", "/api/endeavor/state", null, Owner);
            var current = await adapter.HandleAsync(stateRequest, default);
            if (current.Payload.GetProperty("hasProfile").GetBoolean())
                return Reply(409, "This profile already has an Endeavor. Create another local profile first.");

            // Validate with the same projection used on startup before replacing the empty store.
            Directory.CreateDirectory("/import");
            const string path = "/import/endeavor.json";
            try
            {
                File.WriteAllText(path, JsonSerializer.Serialize(new { local = request.Body }));
                var candidate = new EngineAdapter("/board", Events, decksDirectory: "/import/decks");
                var check = await candidate.HandleAsync(stateRequest, default);
                if (check.StatusCode != 200 || !check.Payload.GetProperty("hasProfile").GetBoolean())
                    return Reply(400, "Invalid Endeavor progress.");
                File.Move(path, DataRoot + "/endeavor.json", true);
                return Reply(200, true);
            }
            finally { File.Delete(path); }
        }
        if (request.Path == "/__local/import-save")
        {
            var envelope = request.Body!.Value.Deserialize<SaveEnvelope>(JsonSerializerOptions.Web)!;
            var saved = JsonSerializer.Deserialize<SavedGame>(envelope.Payload, JsonSerializerOptions.Web)!;
            if (!Guid.TryParseExact(saved.GameId, "D", out _) || File.Exists($"{DataRoot}/{saved.GameId}.json"))
                return Reply(409, "Invalid or duplicate game ID");
            using var staging = new LocalSaveStore("/import");
            var path = $"/import/{saved.GameId}.json";
            File.WriteAllText(path, request.Body.Value.GetRawText());
            try
            {
                var game = staging.Load().Single();
                if (game.Session.Forgotten) return Reply(400, "Desktop game was discarded. Select its earlier .json.bak file.");
                var engine = new MarvelChampions.Local.Engine.GameEngine(new MarvelChampions.Local.Engine.Catalog("/board"));
                var state = engine.Restore(game.Session.Current);
                if (state.GameId != game.GameId) throw new InvalidDataException("Game identity mismatch");
                _ = new MarvelChampions.Local.Engine.SessionCoordinator(engine, state, saved: game.Session);
                await staging.WriteAsync(game with { Owner = Owner });
                File.Move(path, $"{DataRoot}/{game.GameId}.json");
                return Reply(200, game.GameId);
            }
            finally { File.Delete(path); File.Delete(path + ".bak"); }
        }
        if (request.Path == "/__local/decks/import")
            return Reply(200, await adapter.ImportDeckAsync(request.Body!.Value.GetString()!, "deck.txt", Owner, default));
        if (request.Path == "/data/vt-challenges.json")
        {
            var filtered = adapter.FilterVtChallenges(request.Body!.Value.GetRawText());
            return Reply(200, JsonSerializer.Deserialize<JsonElement>(filtered));
        }
        if (request.Path == "/__local/supported") return Reply(200, adapter.Supported());
        if (request.Path == "/__local/sandbox/positions") return Reply(200, Array.Empty<object>());
        if (request.Path.StartsWith("/__local/engine/", StringComparison.Ordinal))
        {
            var progress = await adapter.Progress(request.Path.Split('/')[3], Owner);
            return Reply(progress == null ? 404 : 200, progress);
        }
        if (request.Path == "/gamehub")
        {
            var args = request.Body!.Value;
            var id = args[0].GetString()!;
            if (request.Method == "JoinGame" && !adapter.IsPlayer(id, args[1].GetString()!, Owner))
                return Reply(404, "Unknown player");
            JsonElement? state = null;
            await adapter.SendStateAsync(id, Owner, value =>
            {
                state = value;
                return Task.CompletedTask;
            });
            return Reply(200, state);
        }
        var result = await adapter.HandleAsync(request, default);
        return Reply(result.StatusCode, result.Payload);
    }
}
