using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MarvelChampions.Local.Compatibility;

// Progress -> Trophies (/achievements): per-profile achievement progress and unlock persistence.
public sealed partial class EngineAdapter
{
    private sealed class StoredAchievementProgress
    {
        public string AchievementId { get; set; } = "";
        public int CurrentProgress { get; set; }
        public bool IsUnlocked { get; set; }
        public DateTime? UnlockedAt { get; set; }
    }

    private readonly ConcurrentDictionary<string, Dictionary<string, StoredAchievementProgress>> achievementCache = new();
    private readonly object achievementLock = new();

    private string? ProfileDataFile(string folder, string owner)
    {
        if (profileDataRoot is null) return null;
        var dir = Path.Combine(profileDataRoot, folder);
        Directory.CreateDirectory(dir);
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(owner)))[..24];
        return Path.Combine(dir, hash + ".json");
    }

    private Dictionary<string, StoredAchievementProgress> LoadAchievements(string owner)
    {
        if (achievementCache.TryGetValue(owner, out var cached)) return cached;
        Dictionary<string, StoredAchievementProgress>? loaded = null;
        var path = ProfileDataFile("achievements", owner);
        if (path is not null && File.Exists(path))
        {
            try { loaded = JsonSerializer.Deserialize<Dictionary<string, StoredAchievementProgress>>(File.ReadAllText(path), WireJson.Requests); }
            catch { loaded = null; }
        }
        var dict = loaded ?? new Dictionary<string, StoredAchievementProgress>(StringComparer.Ordinal);
        achievementCache[owner] = dict;
        return dict;
    }

    private void SaveAchievements(string owner, Dictionary<string, StoredAchievementProgress> dict)
    {
        var path = ProfileDataFile("achievements", owner);
        if (path is null) return;
        var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(tmp, JsonSerializer.Serialize(dict, WireJson.Web));
            File.Move(tmp, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }

    private CompatibilityReply? HandleAchievements(CompatibilityRequest request)
    {
        if (!request.Path.StartsWith("/api/achievements/", StringComparison.Ordinal))
            return null;

        var owner = string.IsNullOrEmpty(request.Owner) ? "local" : request.Owner;

        if (request.Method == "GET" && request.Path == "/api/achievements/progress")
        {
            lock (achievementLock)
            {
                var dict = LoadAchievements(owner);
                return Reply(200, dict.ToDictionary(
                    kv => kv.Key,
                    kv => (object)new { achievementId = kv.Value.AchievementId, currentProgress = kv.Value.CurrentProgress, isUnlocked = kv.Value.IsUnlocked, unlockedAt = kv.Value.UnlockedAt }));
            }
        }

        if (request.Method == "POST" && request.Path == "/api/achievements/progress")
        {
            if (request.Body is not { } body || !body.TryGetProperty("achievementId", out var idProp) || idProp.GetString() is not { Length: > 0 } id)
                return Reject(400, "Missing achievementId.");
            var amount = body.TryGetProperty("amount", out var amtProp) && amtProp.TryGetInt32(out var a) ? a : 1;
            var increment = !body.TryGetProperty("increment", out var incProp) || incProp.GetBoolean();

            lock (achievementLock)
            {
                var dict = LoadAchievements(owner);
                if (!dict.TryGetValue(id, out var entry))
                    dict[id] = entry = new StoredAchievementProgress { AchievementId = id };
                if (!entry.IsUnlocked)
                    entry.CurrentProgress = increment ? entry.CurrentProgress + amount : amount;
                SaveAchievements(owner, dict);
                return Reply(200, new { achievementId = entry.AchievementId, currentProgress = entry.CurrentProgress, isUnlocked = entry.IsUnlocked, unlockedAt = entry.UnlockedAt });
            }
        }

        if (request.Method == "POST" && request.Path == "/api/achievements/unlock")
        {
            if (request.Body is not { } body || !body.TryGetProperty("achievementId", out var idProp) || idProp.GetString() is not { Length: > 0 } id)
                return Reject(400, "Missing achievementId.");

            lock (achievementLock)
            {
                var dict = LoadAchievements(owner);
                if (!dict.TryGetValue(id, out var entry))
                    dict[id] = entry = new StoredAchievementProgress { AchievementId = id };
                if (!entry.IsUnlocked)
                {
                    entry.IsUnlocked = true;
                    entry.UnlockedAt = DateTime.UtcNow;
                    if (entry.CurrentProgress < 1) entry.CurrentProgress = 1;
                    SaveAchievements(owner, dict);
                }
                return Reply(200, new { achievementId = entry.AchievementId, currentProgress = entry.CurrentProgress, isUnlocked = entry.IsUnlocked, unlockedAt = entry.UnlockedAt });
            }
        }

        return null;
    }
}
