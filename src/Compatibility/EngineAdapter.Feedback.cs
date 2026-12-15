using System.Collections.Concurrent;
using System.Text.Json;

namespace MarvelChampions.Local.Compatibility;

// In-game Report button (/api/feedback): saves a self-contained, reproducible bug report JSON
// (player note + active game checkpoint + context) into <saveDir>/reports/ for attaching to issues.
public sealed partial class EngineAdapter
{
    private sealed record LocalFeedbackReport(Guid Id, string Owner, DateTime CreatedAtUtc, string Category, string Text, string GameSessionId, string? HeroName, string? VillainName, int TurnNumber, string? Phase, string? FilePath);

    private readonly ConcurrentDictionary<Guid, LocalFeedbackReport> localReports = new();
    private static readonly JsonSerializerOptions ReportJson = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private async ValueTask<CompatibilityReply?> HandleFeedbackAsync(CompatibilityRequest request, CancellationToken cancellationToken)
    {
        if (!request.Path.StartsWith("/api/feedback", StringComparison.Ordinal))
            return null;

        var owner = string.IsNullOrEmpty(request.Owner) ? "local" : request.Owner;

        if (request.Method == "POST" && request.Path == "/api/feedback")
        {
            if (request.Body is not { } body)
                return Reject(400, "Missing feedback payload.");

            string Str(string key) => body.TryGetProperty(key, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString()! : "";
            int Num(string key) => body.TryGetProperty(key, out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var n) ? n : 0;

            var id = Guid.NewGuid();
            var now = DateTime.UtcNow;
            var gameId = Str("gameSessionId");
            var category = Str("category");
            var text = Str("text");
            var heroName = Str("heroName");
            var villainName = Str("villainName");
            var phase = Str("phase");
            var turn = Num("turnNumber");
            var contextJson = Str("contextJson");

            string? checkpointJson = null;
            if (!string.IsNullOrEmpty(gameId) && sessions.TryGetValue(gameId, out var session))
            {
                try
                {
                    checkpointJson = await session.Coordinator.ReadAsync(s => engine.Checkpoint(s), cancellationToken);
                }
                catch { }
            }

            string? savedPath = null;
            if (profileDataRoot is not null)
            {
                var reportsDir = Path.Combine(profileDataRoot, "reports");
                Directory.CreateDirectory(reportsDir);
                var fileName = $"report-{now:yyyyMMdd-HHmmss}-{id.ToString("N")[..8]}.json";
                savedPath = Path.Combine(reportsDir, fileName);

                var payload = new
                {
                    id,
                    createdAtUtc = now,
                    category,
                    text,
                    gameSessionId = gameId,
                    heroName,
                    villainName,
                    turnNumber = turn,
                    phase,
                    context = string.IsNullOrWhiteSpace(contextJson) ? null : TryParseJson(contextJson),
                    checkpoint = string.IsNullOrWhiteSpace(checkpointJson) ? null : TryParseJson(checkpointJson),
                };
                var tmp = savedPath + ".tmp";
                try
                {
                    await File.WriteAllTextAsync(tmp, JsonSerializer.Serialize(payload, ReportJson), cancellationToken);
                    File.Move(tmp, savedPath, overwrite: true);
                }
                finally
                {
                    if (File.Exists(tmp)) File.Delete(tmp);
                }
            }

            localReports[id] = new(id, owner, now, category, text, gameId, heroName, villainName, turn, phase, savedPath);
            return Reply(200, new { id, filePath = savedPath });
        }

        if (request.Method == "POST" && request.Path.EndsWith("/withdraw", StringComparison.Ordinal))
        {
            var middle = request.Path["/api/feedback/".Length..^"/withdraw".Length];
            if (!Guid.TryParse(middle, out var id))
                return Reject(400, "Invalid report id.");
            if (localReports.TryRemove(id, out var removed) && removed.FilePath is not null && File.Exists(removed.FilePath))
            {
                try { File.Delete(removed.FilePath); } catch { }
            }
            return Reply(200, new { withdrawn = true });
        }

        if (request.Method == "GET" && request.Path == "/api/feedback/my")
        {
            var mine = localReports.Values
                .Where(r => r.Owner == owner)
                .OrderByDescending(r => r.CreatedAtUtc)
                .Select(r => new
                {
                    id = r.Id,
                    createdAt = r.CreatedAtUtc,
                    category = r.Category,
                    text = r.Text,
                    gameSessionId = r.GameSessionId,
                    heroName = r.HeroName,
                    villainName = r.VillainName,
                    turnNumber = r.TurnNumber,
                    status = "Saved locally",
                    filePath = r.FilePath,
                })
                .ToArray();
            return Reply(200, mine);
        }

        if (request.Method == "POST" && request.Path == "/api/feedback/my/resolved/ack")
            return Reply(200, new { acknowledged = true });

        return null;
    }

    private static JsonElement? TryParseJson(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            return doc.RootElement.Clone();
        }
        catch
        {
            return null;
        }
    }
}
