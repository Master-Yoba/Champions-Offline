using System.Collections.Concurrent;
using System.Text.Json;

namespace MarvelChampions.Local.Compatibility;

// Progress -> Nameplates (/nameplates): local unlockable hero and villain titles derived from finished games.
public sealed partial class EngineAdapter
{
    private sealed class StoredNameplatePrefs
    {
        public string? WornTitleId { get; set; }
        public bool Hidden { get; set; }
        public int Dynamic { get; set; }
    }

    private readonly ConcurrentDictionary<string, StoredNameplatePrefs> nameplatePrefsCache = new();
    private readonly object nameplateLock = new();

    private StoredNameplatePrefs LoadNameplatePrefs(string owner)
    {
        if (nameplatePrefsCache.TryGetValue(owner, out var cached)) return cached;
        StoredNameplatePrefs? loaded = null;
        var path = ProfileDataFile("nameplates", owner);
        if (path is not null && File.Exists(path))
        {
            try { loaded = JsonSerializer.Deserialize<StoredNameplatePrefs>(File.ReadAllText(path), WireJson.Requests); }
            catch { loaded = null; }
        }
        var prefs = loaded ?? new StoredNameplatePrefs();
        nameplatePrefsCache[owner] = prefs;
        return prefs;
    }

    private void SaveNameplatePrefs(string owner, StoredNameplatePrefs prefs)
    {
        var path = ProfileDataFile("nameplates", owner);
        if (path is null) return;
        var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(tmp, JsonSerializer.Serialize(prefs, WireJson.Web));
            File.Move(tmp, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }

    private async ValueTask<CompatibilityReply?> HandleNameplatesAsync(CompatibilityRequest request, CancellationToken cancellationToken)
    {
        if (request.Path != "/api/nameplates/me")
            return null;

        var owner = string.IsNullOrEmpty(request.Owner) ? "local" : request.Owner;

        if (request.Method == "PUT")
        {
            lock (nameplateLock)
            {
                var prefs = LoadNameplatePrefs(owner);
                if (request.Body is { } body)
                {
                    if (body.TryGetProperty("wornTitleId", out var wt))
                        prefs.WornTitleId = wt.ValueKind == JsonValueKind.String ? wt.GetString() : null;
                    if (body.TryGetProperty("hidden", out var h) && (h.ValueKind == JsonValueKind.True || h.ValueKind == JsonValueKind.False))
                        prefs.Hidden = h.GetBoolean();
                    if (body.TryGetProperty("dynamic", out var d))
                    {
                        if (d.ValueKind == JsonValueKind.Number && d.TryGetInt32(out var di)) prefs.Dynamic = Math.Clamp(di, 0, 2);
                        else if (d.ValueKind == JsonValueKind.String)
                            prefs.Dynamic = d.GetString() switch { "Hero" => 1, "Villain" => 2, _ => 0 };
                    }
                    SaveNameplatePrefs(owner, prefs);
                }
            }
        }
        else if (request.Method != "GET")
        {
            return null;
        }

        var games = request.Owner is null ? [] : await FinishedGamesAsync(request.Owner, cancellationToken);
        var wins = games.Where(g => g.Result == "Victory").ToList();
        var expertVillains = wins.Where(g => string.Equals(g.Difficulty, "Expert", StringComparison.OrdinalIgnoreCase))
            .Select(g => g.Villain).Distinct(StringComparer.OrdinalIgnoreCase).Count();

        var titles = new List<object>();
        var heroes = new List<object>();
        var villains = new List<object>();

        foreach (var entry in catalog.SupportedIdentityList.OrderBy(e => HeroName(e.Identity), StringComparer.OrdinalIgnoreCase))
        {
            var heroName = HeroName(entry.Identity);
            var heroWins = wins.Where(g => string.Equals(g.Hero, heroName, StringComparison.OrdinalIgnoreCase)).OrderBy(g => g.CompletedAt).ToList();
            var expertWin = heroWins.FirstOrDefault(g => string.Equals(g.Difficulty, "Expert", StringComparison.OrdinalIgnoreCase));
            var t1 = heroWins.Count >= 1;
            var t2 = heroWins.Count >= 5;
            var t3 = expertWin is not null;

            var earned = new List<object>();
            var goals = new List<object>();
            int tier = 0;
            string? highestTitle = null;

            void AddGoal(int gTier, string gTitle, string cond, bool done, DateTime? earnedAt)
            {
                if (done)
                {
                    tier = gTier;
                    highestTitle = gTitle;
                    earned.Add(new { tier = gTier, title = gTitle, condition = cond, open = false });
                    titles.Add(new { id = $"hero:{entry.Identity}:t{gTier}", title = gTitle, tier = gTier, kind = "hero", source = heroName, earnedAt = earnedAt ?? DateTime.UtcNow, heldBy = 0.0 });
                }
                else
                {
                    goals.Add(new { tier = gTier, title = gTitle, condition = cond, open = true });
                }
            }

            AddGoal(1, $"{heroName} Rookie", $"Win 1 game as {heroName}", t1, t1 ? heroWins[0].CompletedAt : null);
            AddGoal(2, $"{heroName} Veteran", $"Win 5 games as {heroName} ({Math.Min(heroWins.Count, 5)}/5)", t2, t2 ? heroWins[4].CompletedAt : null);
            AddGoal(3, $"{heroName} Champion", $"Win an Expert game as {heroName}", t3, expertWin?.CompletedAt);

            heroes.Add(new
            {
                kind = "hero",
                key = entry.Identity,
                name = heroName,
                tier,
                title = highestTitle,
                heldBy = 0.0,
                next = !t1 ? $"Win 1 game as {heroName}" : !t2 ? $"Win {5 - heroWins.Count} more as {heroName}" : !t3 ? $"Win on Expert as {heroName}" : null,
                nextOnExpert = !t3 ? $"Win an Expert game as {heroName}" : null,
                goals,
                earned,
            });
        }

        foreach (var entry in catalog.SupportedScenarioList.OrderBy(e => catalog.Definitions[catalog.Scenarios[e.Scenario].VillainList[0].Stages.Values.First()[0]].Name, StringComparer.OrdinalIgnoreCase))
        {
            var scenario = catalog.Scenarios[entry.Scenario];
            var firstStage = scenario.VillainList[0].Stages.Values.First()[0];
            var villainName = catalog.Definitions[firstStage].Name;
            var vWins = wins.Where(g => string.Equals(g.Villain, villainName, StringComparison.OrdinalIgnoreCase)).OrderBy(g => g.CompletedAt).ToList();
            var expertWin = vWins.FirstOrDefault(g => string.Equals(g.Difficulty, "Expert", StringComparison.OrdinalIgnoreCase));
            var distinctHeroes = vWins.Select(g => g.Hero).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            var t1 = vWins.Count >= 1;
            var t2 = expertWin is not null;
            var t3 = distinctHeroes >= 3;

            var earned = new List<object>();
            var goals = new List<object>();
            int tier = 0;
            string? highestTitle = null;

            void AddGoal(int gTier, string gTitle, string cond, bool done, DateTime? earnedAt)
            {
                if (done)
                {
                    tier = gTier;
                    highestTitle = gTitle;
                    earned.Add(new { tier = gTier, title = gTitle, condition = cond, open = false });
                    titles.Add(new { id = $"villain:{scenario.Id}:t{gTier}", title = gTitle, tier = gTier, kind = "villain", source = villainName, earnedAt = earnedAt ?? DateTime.UtcNow, heldBy = 0.0 });
                }
                else
                {
                    goals.Add(new { tier = gTier, title = gTitle, condition = cond, open = true });
                }
            }

            AddGoal(1, $"{villainName} Challenger", $"Defeat {villainName}", t1, t1 ? vWins[0].CompletedAt : null);
            AddGoal(2, $"{villainName} Bane", $"Defeat {villainName} on Expert", t2, expertWin?.CompletedAt);
            AddGoal(3, $"{villainName} Conqueror", $"Defeat {villainName} with 3 different heroes ({Math.Min(distinctHeroes, 3)}/3)", t3, t3 ? vWins[^1].CompletedAt : null);

            villains.Add(new
            {
                kind = "villain",
                key = scenario.Id,
                name = villainName,
                tier,
                title = highestTitle,
                heldBy = 0.0,
                next = !t1 ? $"Defeat {villainName}" : !t2 ? $"Defeat {villainName} on Expert" : !t3 ? $"Defeat {villainName} with {3 - distinctHeroes} more heroes" : null,
                nextOnExpert = !t2 ? $"Defeat {villainName} on Expert" : null,
                goals,
                earned,
            });
        }

        StoredNameplatePrefs currentPrefs;
        lock (nameplateLock) { currentPrefs = LoadNameplatePrefs(owner); }

        return Reply(200, new
        {
            wornTitleId = currentPrefs.WornTitleId,
            badgeCount = expertVillains,
            hidden = currentPrefs.Hidden,
            dynamic = currentPrefs.Dynamic,
            titles,
            villains,
            heroes,
            tables = Array.Empty<object>(),
            available = (heroes.Count + villains.Count) * 3,
        });
    }
}
