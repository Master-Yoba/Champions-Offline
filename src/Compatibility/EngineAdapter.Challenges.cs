using System.Text.Json;
using System.Text.Json.Nodes;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Compatibility;

// Dynamic "Play something new" support:
// - /api/randomizer/config disables only client villains, modular sets, and difficulties not yet in the engine catalog.
// - FilterVtChallenges filters data/vt-challenges.json to combinations playable in the engine catalog.
// - /api/challenge-assignments/* and /api/challenge-progress* persist daily/weekly progress locally per profile.
public sealed partial class EngineAdapter
{
    private sealed class OwnerChallengeState
    {
        public Dictionary<string, string> Daily { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, string> Weekly { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, LocalChallengeProgress> Progress { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, List<LocalChallengeHero>> Heroes { get; set; } = new(StringComparer.Ordinal);
    }

    private sealed class LocalChallengeProgress
    {
        public bool Played { get; set; }
        public bool WonStandard { get; set; }
        public bool WonExpert { get; set; }
        public int BestStandard { get; set; }
        public int BestExpert { get; set; }
        public DateTime UpdatedAt { get; set; }
        public int BestRank => BestExpert * 10 + BestStandard;
    }

    private sealed class LocalChallengeHero
    {
        public string ChallengeId { get; set; } = "";
        public string HeroName { get; set; } = "";
        public int BestStandard { get; set; }
        public int BestExpert { get; set; }
    }

    private static readonly JsonSerializerOptions ChallengeJson = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly SemaphoreSlim challengeLock = new(1, 1);
    private Dictionary<string, OwnerChallengeState>? challengeStates;
    private (string[] Villains, string[] Modules)? clientCatalogIds;
    private string? cachedFilteredVtChallenges;

    private (string[] Villains, string[] Modules) LoadClientCatalogIds()
    {
        if (clientCatalogIds is { } cached) return cached;
        var villains = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var modules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void TryAddCatalogFile(string filePath)
        {
            if (!File.Exists(filePath)) return;
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(filePath));
                if (doc.RootElement.TryGetProperty("villains", out var vArr) && vArr.ValueKind == JsonValueKind.Array)
                    foreach (var el in vArr.EnumerateArray())
                        if (el.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(el.GetString()))
                            villains.Add(el.GetString()!);
                if (doc.RootElement.TryGetProperty("modules", out var mArr) && mArr.ValueKind == JsonValueKind.Array)
                    foreach (var el in mArr.EnumerateArray())
                        if (el.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(el.GetString()))
                            modules.Add(el.GetString()!);
            }
            catch { }
        }

        TryAddCatalogFile(Path.Combine(root, ".local", "host-client", "client-catalog.json"));

        // Fallback when client-catalog.json hasn't been prepared (e.g. direct unit tests):
        // scan vt-challenges.json from the pinned client snapshot.
        if (villains.Count == 0 || modules.Count == 0)
        {
            var currentPath = Path.Combine(root, "vendor", "client", "current.json");
            if (File.Exists(currentPath))
            {
                try
                {
                    using var cur = JsonDocument.Parse(File.ReadAllText(currentPath));
                    var snapId = cur.RootElement.GetProperty("snapshotId").GetString();
                    if (!string.IsNullOrEmpty(snapId))
                    {
                        var vtPath = Path.Combine(root, "vendor", "client", snapId, "data", "vt-challenges.json");
                        if (File.Exists(vtPath))
                        {
                            using var vt = JsonDocument.Parse(File.ReadAllText(vtPath));
                            if (vt.RootElement.TryGetProperty("challenges", out var chArr) && chArr.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var c in chArr.EnumerateArray())
                                {
                                    if (c.TryGetProperty("villainId", out var vid) && vid.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(vid.GetString()))
                                        villains.Add(vid.GetString()!);
                                    if (c.TryGetProperty("moduleIds", out var mods) && mods.ValueKind == JsonValueKind.Array)
                                        foreach (var m in mods.EnumerateArray())
                                            if (m.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(m.GetString()))
                                                modules.Add(m.GetString()!);
                                }
                            }
                        }
                    }
                }
                catch { }
            }
        }

        var result = (villains.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray(),
                      modules.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray());
        clientCatalogIds = result;
        return result;
    }

    public object RandomizerConfig()
    {
        var (allVillains, allModules) = LoadClientCatalogIds();
        var supportedVillains = OfferedScenarios.Select(x => x.Scenario).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var supportedModules = OfferedModules.Concat(catalog.OptionalEncounters.Keys).Select(ClientModule).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var supportedDifficulties = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (OfferedScenarios.Any(x => x.Difficulties.Contains("standard", StringComparer.OrdinalIgnoreCase)))
            supportedDifficulties.Add("Standard I");
        if (OfferedScenarios.Any(x => x.Difficulties.Contains("expert", StringComparer.OrdinalIgnoreCase)))
            supportedDifficulties.Add("Expert I");
        foreach (var alt in catalog.AlternativeSets)
            supportedDifficulties.Add(AlternativeName(alt));

        var allDifficulties = new[] { "Standard I", "Standard II", "Standard III", "Expert I", "Expert II" };

        return new
        {
            disabledVillainIds = allVillains.Where(v => !supportedVillains.Contains(v)).ToArray(),
            disabledModuleIds = allModules.Where(m => !supportedModules.Contains(NormalizeModuleId(m))).ToArray(),
            disabledDifficulties = allDifficulties.Where(d => !supportedDifficulties.Contains(d)).ToArray()
        };
    }

    // Filters data/vt-challenges.json dynamically to challenges playable in the current engine catalog.
    public string FilterVtChallenges(string rawJson)
    {
        if (cachedFilteredVtChallenges is { } cached) return cached;

        var supportedVillains = OfferedScenarios.Select(x => x.Scenario).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var supportedModules = OfferedModules.Select(ClientModule).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var rootNode = JsonNode.Parse(rawJson) as JsonObject;
        if (rootNode?["challenges"] is not JsonArray challenges) return rawJson;

        var filtered = new JsonArray();
        foreach (var item in challenges)
        {
            if (item is not JsonObject obj) continue;
            if (obj["isCustomContent"]?.GetValue<bool>() == true) continue;

            var villainId = obj["villainId"]?.GetValue<string>();
            if (string.IsNullOrEmpty(villainId) || !supportedVillains.Contains(villainId)) continue;
            if (!catalog.ScenarioModules.TryGetValue(villainId, out var scenarioChoices) || scenarioChoices.Count == 0) continue;

            var fixedIds = FixedModules(villainId).Select(ClientModule).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var requiredCount = scenarioChoices[0].Count;

            var pickedCount = 0;
            var allSupported = true;
            if (obj["moduleIds"] is JsonArray modIds)
            {
                foreach (var modNode in modIds)
                {
                    var modId = modNode?.GetValue<string>();
                    if (string.IsNullOrEmpty(modId)) continue;
                    modId = NormalizeModuleId(modId);
                    if (modId is "Standard" or "Expert" || fixedIds.Contains(modId)) continue;
                    if (catalog.OptionalEncounters.Keys.Select(ClientModule).Contains(modId)) continue;
                    if (!supportedModules.Contains(modId) || catalog.SupportedScenarios[villainId].AllowedModules is {} allowed && !allowed.Select(ClientModule).Contains(modId))
                    {
                        allSupported = false;
                        break;
                    }
                    pickedCount++;
                }
            }

            if (allSupported && pickedCount == requiredCount)
                filtered.Add(obj.DeepClone());
        }

        rootNode["challenges"] = filtered;
        cachedFilteredVtChallenges = rootNode.ToJsonString();
        return cachedFilteredVtChallenges;
    }

    private string? ChallengeStorePath => profileDataRoot is null ? null : Path.Combine(profileDataRoot, "challenges.json");

    private Dictionary<string, OwnerChallengeState> LoadChallengeStatesUnlocked()
    {
        if (challengeStates is not null) return challengeStates;
        var path = ChallengeStorePath;
        if (path is not null && File.Exists(path))
        {
            try
            {
                challengeStates = JsonSerializer.Deserialize<Dictionary<string, OwnerChallengeState>>(File.ReadAllText(path), ChallengeJson)
                    ?? new(StringComparer.Ordinal);
                return challengeStates;
            }
            catch { }
        }
        challengeStates = new(StringComparer.Ordinal);
        return challengeStates;
    }

    private OwnerChallengeState GetOwnerChallengeStateUnlocked(string owner)
    {
        var all = LoadChallengeStatesUnlocked();
        if (!all.TryGetValue(owner, out var state))
        {
            state = new OwnerChallengeState();
            all[owner] = state;
        }
        return state;
    }

    private async Task PersistChallengeStatesUnlockedAsync(CancellationToken cancellationToken)
    {
        var path = ChallengeStorePath;
        if (path is null || challengeStates is null) return;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(challengeStates, ChallengeJson), cancellationToken);
        File.Move(temp, path, overwrite: true);
    }

    private static object ProgressDto(LocalChallengeProgress p) => new
    {
        played = p.Played,
        wonStandard = p.WonStandard,
        wonExpert = p.WonExpert,
        bestStandard = p.BestStandard,
        bestExpert = p.BestExpert,
        updatedAt = p.UpdatedAt
    };

    private static bool TryProp(JsonElement body, string camel, string pascal, out JsonElement value)
        => body.TryGetProperty(camel, out value) || body.TryGetProperty(pascal, out value);

    private static string StrProp(JsonElement body, string camel, string pascal)
        => TryProp(body, camel, pascal, out var el) && el.ValueKind == JsonValueKind.String ? el.GetString()! : "";

    private static int IntProp(JsonElement body, string camel, string pascal)
        => TryProp(body, camel, pascal, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var n) ? n : 0;

    private async ValueTask<CompatibilityReply?> HandleChallengesAsync(CompatibilityRequest request, CancellationToken cancellationToken)
    {
        var path = request.Path;
        if (!path.StartsWith("/api/challenge-assignments/", StringComparison.Ordinal) &&
            !path.StartsWith("/api/challenge-progress", StringComparison.Ordinal))
            return null;

        var owner = string.IsNullOrEmpty(request.Owner) ? "local" : request.Owner;
        var method = request.Method;

        await challengeLock.WaitAsync(cancellationToken);
        try
        {
            var state = GetOwnerChallengeStateUnlocked(owner);

            if (method == "GET" && path == "/api/challenge-assignments/daily")
                return Reply(200, state.Daily);

            if (method == "POST" && path == "/api/challenge-assignments/daily")
            {
                if (request.Body is { } body)
                {
                    var dateKey = StrProp(body, "dateKey", "DateKey");
                    var vtId = StrProp(body, "vtChallengeId", "VtChallengeId");
                    if (!string.IsNullOrEmpty(dateKey) && !string.IsNullOrEmpty(vtId))
                    {
                        state.Daily[dateKey] = vtId;
                        await PersistChallengeStatesUnlockedAsync(cancellationToken);
                    }
                }
                return Reply(200, new { recorded = true });
            }

            if (method == "GET" && path == "/api/challenge-assignments/weekly")
                return Reply(200, state.Weekly);

            if (method == "POST" && path == "/api/challenge-assignments/weekly")
            {
                if (request.Body is { } body)
                {
                    var dateKey = StrProp(body, "dateKey", "DateKey");
                    var vtId = StrProp(body, "vtChallengeId", "VtChallengeId");
                    if (!string.IsNullOrEmpty(dateKey) && !string.IsNullOrEmpty(vtId))
                    {
                        state.Weekly[dateKey] = vtId;
                        await PersistChallengeStatesUnlockedAsync(cancellationToken);
                    }
                }
                return Reply(200, new { recorded = true });
            }

            if (method == "GET" && path == "/api/challenge-progress")
                return Reply(200, state.Progress.ToDictionary(kv => kv.Key, kv => ProgressDto(kv.Value)));

            if (method == "GET" && path == "/api/challenge-progress/heroes")
                return Reply(200, state.Heroes.ToDictionary(
                    kv => kv.Key,
                    kv => kv.Value.Select(h => new { challengeId = h.ChallengeId, heroName = h.HeroName, bestStandard = h.BestStandard, bestExpert = h.BestExpert }).ToArray()));

            if (method == "POST" && path == "/api/challenge-progress/attach")
                return Reply(200, new { attached = true });

            if (method == "POST" && path == "/api/challenge-progress/played")
            {
                if (request.Body is not { } body) return Reject(400, "Missing challenge payload.");
                var challengeId = StrProp(body, "challengeId", "ChallengeId");
                if (string.IsNullOrEmpty(challengeId)) return Reject(400, "Missing challengeId.");
                if (!state.Progress.TryGetValue(challengeId, out var progress))
                    state.Progress[challengeId] = progress = new LocalChallengeProgress();
                progress.Played = true;
                progress.UpdatedAt = DateTime.UtcNow;
                await PersistChallengeStatesUnlockedAsync(cancellationToken);
                return Reply(200, ProgressDto(progress));
            }

            if (method == "POST" && path == "/api/challenge-progress/won")
            {
                if (request.Body is not { } body) return Reject(400, "Missing challenge payload.");
                var challengeId = StrProp(body, "challengeId", "ChallengeId");
                if (string.IsNullOrEmpty(challengeId)) return Reject(400, "Missing challengeId.");
                var difficulty = StrProp(body, "difficulty", "Difficulty");
                var isExpert = difficulty.Equals("Expert", StringComparison.OrdinalIgnoreCase);
                var standardLevel = Math.Clamp(IntProp(body, "standardLevel", "StandardLevel") is var sl && sl > 0 ? sl : 1, 1, 3);
                var expertLevel = Math.Clamp(IntProp(body, "expertLevel", "ExpertLevel") is var el && el > 0 ? el : (isExpert ? 1 : 0), 0, 2);

                if (!state.Progress.TryGetValue(challengeId, out var progress))
                    state.Progress[challengeId] = progress = new LocalChallengeProgress();
                progress.Played = true;
                progress.WonStandard = true;
                if (isExpert) progress.WonExpert = true;
                if (expertLevel * 10 + standardLevel > progress.BestRank)
                {
                    progress.BestStandard = standardLevel;
                    progress.BestExpert = expertLevel;
                }
                progress.UpdatedAt = DateTime.UtcNow;

                void RecordHero(string hero)
                {
                    if (string.IsNullOrWhiteSpace(hero)) return;
                    var trimmed = hero.Trim();
                    if (!state.Heroes.TryGetValue(challengeId, out var list))
                        state.Heroes[challengeId] = list = [];
                    var entry = list.FirstOrDefault(h => h.HeroName.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
                    if (entry is null)
                    {
                        entry = new LocalChallengeHero { ChallengeId = challengeId, HeroName = trimmed };
                        list.Add(entry);
                    }
                    if (expertLevel * 10 + standardLevel > entry.BestExpert * 10 + entry.BestStandard)
                    {
                        entry.BestStandard = standardLevel;
                        entry.BestExpert = expertLevel;
                    }
                }

                RecordHero(StrProp(body, "heroName", "HeroName"));
                if (TryProp(body, "otherHeroes", "OtherHeroes", out var others) && others.ValueKind == JsonValueKind.Array)
                {
                    foreach (var other in others.EnumerateArray())
                        if (other.ValueKind == JsonValueKind.Object)
                            RecordHero(StrProp(other, "heroName", "HeroName"));
                }

                await PersistChallengeStatesUnlockedAsync(cancellationToken);
                return Reply(200, ProgressDto(progress));
            }

            if (method == "DELETE" && path == "/api/challenge-progress")
            {
                state.Progress.Clear();
                state.Heroes.Clear();
                await PersistChallengeStatesUnlockedAsync(cancellationToken);
                return Reply(200, new { cleared = true });
            }

            return null;
        }
        finally
        {
            challengeLock.Release();
        }
    }

    private sealed class TutorialCatalogFile
    {
        public List<TutorialDefinition> Tutorials { get; set; } = [];
    }

    private sealed class TutorialDefinition
    {
        public string Id { get; set; } = "";
        public string Identity { get; set; } = "";
        public string Deck { get; set; } = "";
        public string Scenario { get; set; } = "";
        public string Difficulty { get; set; } = "standard";
        public List<string> Modules { get; set; } = [];
        public List<string> OpeningHand { get; set; } = [];
        public List<string> PlayerDeckTop { get; set; } = [];
        public List<string> EncounterDeckTop { get; set; } = [];
    }

    private async ValueTask<CompatibilityReply?> HandleTutorialAsync(CompatibilityRequest request, CancellationToken cancellationToken)
    {
        const string prefix = "/api/game/tutorial/";
        if (request.Method != "POST" || !request.Path.StartsWith(prefix, StringComparison.Ordinal))
            return null;

        var owner = request.Owner;
        if (string.IsNullOrEmpty(owner))
            return Reject(400, "Missing local session.");

        var tutorialId = Uri.UnescapeDataString(request.Path[prefix.Length..]).Trim();
        var filePath = Path.Combine(root, "content", "tutorials.json");
        if (!File.Exists(filePath))
            return Reject(404, "Tutorials are not available.");

        TutorialDefinition? tutorial;
        try
        {
            var file = JsonSerializer.Deserialize<TutorialCatalogFile>(File.ReadAllText(filePath), ChallengeJson);
            tutorial = file?.Tutorials.FirstOrDefault(t => t.Id.Equals(tutorialId, StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            return Reject(500, "Failed to load tutorial definition.");
        }

        if (tutorial is null)
            return Reject(404, $"Unknown tutorial: {tutorialId}");

        var setup = new Engine.GameSetup(tutorial.Identity, tutorial.Deck, tutorial.Scenario, tutorial.Difficulty, [.. tutorial.Modules], TutorialId: tutorial.Id);
        await creation.WaitAsync(cancellationToken);
        try
        {
            var gameId = Guid.NewGuid().ToString();
            var seed = fixedSeed ?? BitConverter.ToUInt32(System.Security.Cryptography.RandomNumberGenerator.GetBytes(4));
            var state = engine.Create(gameId, seed, setup: setup);

            var hand = state.Zones[Engine.Zone.Hand];
            var pDeck = state.Zones[Engine.Zone.PlayerDeck];
            var eDeck = state.Zones[Engine.Zone.EncounterDeck];

            if (tutorial.OpeningHand.Count > 0)
            {
                foreach (var cid in hand)
                {
                    pDeck.Add(cid);
                    state.Cards[cid] = state.Cards[cid] with { Zone = Zone.PlayerDeck };
                }
                hand.Clear();

                foreach (var code in tutorial.OpeningHand)
                {
                    var match = pDeck.FirstOrDefault(id => state.Cards[id].DefinitionId.Equals(code, StringComparison.OrdinalIgnoreCase));
                    if (match is not null)
                    {
                        pDeck.Remove(match);
                        hand.Add(match);
                        state.Cards[match] = state.Cards[match] with { Zone = Zone.Hand };
                    }
                }
            }

            for (var i = tutorial.PlayerDeckTop.Count - 1; i >= 0; i--)
            {
                var code = tutorial.PlayerDeckTop[i];
                var match = pDeck.FirstOrDefault(id => state.Cards[id].DefinitionId.Equals(code, StringComparison.OrdinalIgnoreCase));
                if (match is not null)
                {
                    pDeck.Remove(match);
                    pDeck.Insert(0, match);
                }
            }

            for (var i = tutorial.EncounterDeckTop.Count - 1; i >= 0; i--)
            {
                var code = tutorial.EncounterDeckTop[i];
                var match = eDeck.FirstOrDefault(id => state.Cards[id].DefinitionId.Equals(code, StringComparison.OrdinalIgnoreCase));
                if (match is not null)
                {
                    eDeck.Remove(match);
                    eDeck.Insert(0, match);
                }
            }

            var coordinator = new SessionCoordinator(engine, state);
            await coordinator.InitializeAsync();
            sessions[gameId] = new(owner, ClientIds(state), coordinator);
            return new(200, await coordinator.ReadAsync(projection.Snapshot, cancellationToken));
        }
        finally
        {
            creation.Release();
        }
    }
}
