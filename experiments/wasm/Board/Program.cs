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

    [JSExport]
    public static void Load()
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
        adapter = new EngineAdapter(root, Events);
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
