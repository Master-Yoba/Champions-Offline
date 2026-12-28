using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Compatibility;

// G4: the client's History tab (docs/progress/g4.md): every finished game of the owner, forgotten ones included,
// with the live game's summary and detail statistics. A finished game never changes, so its entry is computed once.
public sealed partial class EngineAdapter
{
    private sealed record HistoryEntry(Dictionary<string, object?> Summary, Dictionary<string, object?> Detail, string Hero, string Villain, string Aspect, string Result,
        string Difficulty, List<(string Id, string Name)> Modules, DateTime CompletedAt, int Turns, int Damage, int Threat, int Played);
    private readonly ConcurrentDictionary<string, HistoryEntry> history = new();

    private async ValueTask<CompatibilityReply?> HandleHistoryAsync(CompatibilityRequest request, CancellationToken cancellationToken)
    {
        if (request.Method != "GET" || !(request.Path == "/api/games" || request.Path.StartsWith("/api/games/", StringComparison.Ordinal))) return null;
        var games = request.Owner is null ? [] : await FinishedGamesAsync(request.Owner, cancellationToken);
        // The player's name may change, so it is added to a copy of the cached entry.
        Dictionary<string, object?> Named(Dictionary<string, object?> entry) => new(entry) { ["username"] = request.OwnerName ?? "Local Player" };
        var query = request.Query;
        switch (request.Path)
        {
            case "/api/games/filters":
                return Reply(200, new
                {
                    heroes = games.Select(g => g.Hero).Distinct().Order().ToArray(), villains = games.Select(g => g.Villain).Distinct().Order().ToArray(),
                    aspects = games.Select(g => g.Aspect).Distinct().Order().ToArray(), difficulties = games.Select(g => g.Difficulty).Distinct().Order().ToArray(),
                    modules = games.SelectMany(g => g.Modules).Distinct().OrderBy(m => m.Name, StringComparer.Ordinal).Select(m => new { id = m.Id, name = m.Name }).ToArray(),
                });
            case "/api/games":
            {
                var shown = Filtered(games, query);
                var size = Math.Clamp(Number(query, "pageSize", 20), 1, 100); var pages = Math.Max(1, (shown.Count + size - 1) / size); var page = Math.Clamp(Number(query, "page", 1), 1, pages);
                return Reply(200, new { games = shown.Skip((page - 1) * size).Take(size).Select(g => Named(g.Summary)).ToArray(), totalCount = shown.Count, page, pageSize = size, totalPages = pages, isAdmin = false, scope = query.GetValueOrDefault("scope") ?? "mine" });
            }
            case "/api/games/stats":
            {
                var shown = Filtered(games, query); var wins = shown.Count(g => g.Result == "Victory");
                double Average(Func<HistoryEntry, int> value) => shown.Count == 0 ? 0 : Math.Round(shown.Average(value), 2);
                double Rate(int won, int of) => of == 0 ? 0 : Math.Round(100.0 * won / of, 1);
                return Reply(200, new
                {
                    totalGames = shown.Count, wins, losses = shown.Count - wins, winRate = Rate(wins, shown.Count), averageTurns = Average(g => g.Turns), averageDamageDealt = Average(g => g.Damage),
                    averageThreatRemoved = Average(g => g.Threat), averageCardsPlayed = Average(g => g.Played), totalDamageDealt = shown.Sum(g => g.Damage), totalThreatRemoved = shown.Sum(g => g.Threat),
                    mostPlayedHero = shown.GroupBy(g => g.Hero).OrderByDescending(x => x.Count()).FirstOrDefault()?.Key, mostFacedVillain = shown.GroupBy(g => g.Villain).OrderByDescending(x => x.Count()).FirstOrDefault()?.Key,
                    heroWinRates = shown.GroupBy(g => g.Hero).OrderBy(x => x.Key).Select(x => new { heroName = x.Key, games = x.Count(), wins = x.Count(g => g.Result == "Victory"), winRate = Rate(x.Count(g => g.Result == "Victory"), x.Count()) }).ToArray(),
                    villainWinRates = shown.GroupBy(g => g.Villain).OrderBy(x => x.Key).Select(x => new { villainName = x.Key, games = x.Count(), playerWins = x.Count(g => g.Result == "Victory"), winRate = Rate(x.Count(g => g.Result == "Victory"), x.Count()) }).ToArray(),
                });
            }
            default:
                var id = request.Path["/api/games/".Length..];
                return games.FirstOrDefault(g => (string)g.Summary["gameSessionId"]! == id || g.Summary["id"]!.ToString() == id) is { } game ? Reply(200, Named(game.Detail)) : Reject(404, "That game is not in your history.");
        }
    }
    // The post-game panel's record (live: "First win against …", "1st win with …", "N wins this week", BEST), from History.
    private sealed record PostGameRecord(int WinsThisWeek, int TotalWins, bool IsNewPersonalBest, int? PriorBestTurns, bool IsFirstWinVsVillain, int HeroWinCount, int CurrentWinStreak);
    private async Task<PostGameRecord?> PostGameRecordAsync(string owner, string gameId, CancellationToken cancellationToken)
    {
        var games = await FinishedGamesAsync(owner, cancellationToken);
        var index = games.FindIndex(g => (string)g.Summary["gameSessionId"]! == gameId);
        if (index < 0) return null;
        var game = games[index]; var won = game.Result == "Victory"; var earlier = games.Skip(index + 1).ToList();
        var now = DateTime.UtcNow; var week = now.Date.AddDays(-(((int)now.DayOfWeek + 6) % 7));
        var prior = earlier.Where(g => g.Result == "Victory" && g.Villain == game.Villain).Select(g => (int?)g.Turns).Min();
        return new(games.Count(g => g.Result == "Victory" && g.CompletedAt >= week), games.Count(g => g.Result == "Victory"), won && (prior is null || game.Turns < prior), prior,
            won && prior is null, games.Count(g => g.Result == "Victory" && g.Hero == game.Hero), won ? games.Skip(index).TakeWhile(g => g.Result == "Victory").Count() : 0);
    }
    private static int Number(IReadOnlyDictionary<string, string> query, string key, int fallback) => int.TryParse(query.GetValueOrDefault(key), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : fallback;
    private static List<HistoryEntry> Filtered(List<HistoryEntry> games, IReadOnlyDictionary<string, string> query)
    {
        bool Match(string key, string value) => query.GetValueOrDefault(key) is not { Length: > 0 } wanted || string.Equals(wanted, value, StringComparison.OrdinalIgnoreCase);
        return games.Where(g => Match("heroName", g.Hero) && Match("villainName", g.Villain) && Match("aspectName", g.Aspect) && Match("result", g.Result) && Match("difficulty", g.Difficulty)
            && (query.GetValueOrDefault("module") is not { Length: > 0 } module || g.Modules.Any(m => m.Id == module || m.Name == module))).ToList();
    }

    private async Task<List<HistoryEntry>> FinishedGamesAsync(string owner, CancellationToken cancellationToken)
    {
        var list = new List<HistoryEntry>();
        foreach (var (id, session) in sessions.ToArray())
        {
            if (session.Owner != owner) continue;
            if (!history.TryGetValue(id, out var entry))
            {
                var coordinator = session.Coordinator;
                entry = await coordinator.ReadAsync(s => s.Phase == Phase.GameOver ? Entry(s, coordinator.StartedAt, coordinator.FinishedAt ?? coordinator.SavedAt) : null, cancellationToken);
                if (entry is null) continue;
                history[id] = entry;
            }
            list.Add(entry);
        }
        return list.OrderByDescending(g => g.CompletedAt).ToList();
    }

    private HistoryEntry Entry(GameState s, DateTime? startedAt, DateTime completedAt)
    {
        var identity = catalog.Identities[s.Setup.Identity];
        var deck = s.Setup.DeckList is { } list ? (Name: list.Name, Aspect: list.Aspect, MarvelCdb: long.TryParse(s.Setup.Deck, out var r) && r < LocalDeckStore.LocalOffset ? r : (long?)null)
            : catalog.Decks.TryGetValue(s.Setup.Deck, out var known) ? (Name: known.Name, Aspect: known.Aspect, MarvelCdb: known.MarvelCdbDeckId > 0 ? known.MarvelCdbDeckId : (long?)null) : (Name: s.Setup.Deck, Aspect: "", MarvelCdb: null);
        var hero = HeroName(s.Setup); var villain = engine.OpponentName(s); var aspect = Title(DeckAspect(deck.Aspect.Split('/')[0])); var difficulty = Title(s.Setup.Difficulty);
        var modules = FixedModules(s.Setup.Scenario).Concat(s.Setup.Modules).Select(m => (Id: ClientModule(m), Name: catalog.SetNames.GetValueOrDefault(m, m))).ToList();
        string Type(string? id) => id is not null && s.Cards.TryGetValue(id, out var c) ? engine.Definition(s, id).Type : "";
        int Sum(string kind, Func<DomainEvent, bool>? where = null) => s.Events.Where(e => e.Kind == kind && (where?.Invoke(e) ?? true)).Sum(e => e.Amount);
        int Count(string kind, Func<DomainEvent, bool>? where = null) => s.Events.Count(e => e.Kind == kind && (where?.Invoke(e) ?? true));
        int Stat(string key) => s.Stats?.GetValueOrDefault(key) ?? 0;
        var damage = Sum("Damage", e => Type(e.TargetId) is "villain" or "minion"); var threat = Sum("Thwart");
        var played = s.Events.Where(e => e.Kind == "PlayCard" && e.SourceId is not null && s.Cards.ContainsKey(e.SourceId)).Select(e => engine.Definition(s, e.SourceId!)).ToList();
        // The first seat's hero stands for the game, as on live; local multiplayer (M1.2) lists every seat's hero,
        // and B1.6 labels computer-controlled seats as "<Hero> (computer)".
        var first = s.Players[0]; var status = first.Status; var villainState = s.Villain;
        var heroes = new[] { hero }.Concat((s.Setup.Seats ?? []).Select((x, idx) => s.Setup.IsBotSeat(idx + 1) ? $"{HeroName(x.Identity)} (computer)" : HeroName(x.Identity))).ToArray();
        var summary = new Dictionary<string, object?>
        {
            ["id"] = Guid.TryParse(s.GameId, out var guid) ? guid : Guid.Empty, ["gameSessionId"] = s.GameId, ["result"] = s.Result, ["resultMessage"] = s.BoundaryReason ?? "", ["totalTurns"] = s.Turn,
            ["gameDuration"] = startedAt is { } start && completedAt > start ? completedAt - start : TimeSpan.Zero, ["completedAt"] = completedAt, ["heroName"] = hero, ["aspectName"] = aspect,
            ["deckName"] = deck.Name, ["marvelCdbDeckId"] = deck.MarvelCdb, ["villainName"] = villain, ["difficulty"] = difficulty,
            ["modulesJson"] = JsonSerializer.Serialize(ModuleIds(s.Setup)), ["modules"] = modules.Select(m => m.Name).ToArray(), ["difficultyLabel"] = string.Join(" · ", (s.Setup.AlternativeSets ?? []).Select(a => catalog.SetNames.GetValueOrDefault(a, a)).Prepend(difficulty)),
            ["totalDamageDealt"] = damage, ["totalThreatRemoved"] = threat, ["challengeLinkId"] = null, ["replayId"] = null, ["username"] = "", ["heroNames"] = heroes, ["playerCount"] = heroes.Length,
        };
        var detail = new Dictionary<string, object?>(summary)
        {
            ["finalHeroHealth"] = first.Health, ["maxHeroHealth"] = first.MaxHealth, ["villainStage"] = villainState.Stage, ["villainHealth"] = villainState.Health, ["villainMaxHealth"] = villainState.MaxHealth,
            ["mainSchemeStage"] = engine.MainSchemeStageNumber(s), ["mainSchemeThreat"] = s.MainScheme.Threat,
            ["totalAttacks"] = Stat("attacksDefended") + Stat("attacksUndefended"), ["attacksDefended"] = Stat("attacksDefended"), ["attacksUndefended"] = Stat("attacksUndefended"),
            ["totalCardsPlayed"] = played.Count, ["totalCardsDrawn"] = Sum("Draw"), ["eventsPlayed"] = played.Count(d => d.Type == "event"), ["upgradesPlayed"] = played.Count(d => d.Type == "upgrade"),
            ["supportsPlayed"] = played.Count(d => d.Type == "support"), ["alliesPlayed"] = played.Count(d => d.Type == "ally"),
            ["encounterCardsDrawn"] = s.EncounterReveals.Count, ["minionsDefeated"] = Stat("minionsDefeated"), ["sideSchemesDefeated"] = Stat("sideSchemesDefeated"), ["boostCardsDrawn"] = Count("Boost"),
            ["timesStunned"] = status.StunnedTimes, ["timesConfused"] = status.ConfusedTimes, ["timesTough"] = status.ToughTimes, ["statusEffectsApplied"] = status.StunnedTimes + status.ConfusedTimes + status.ToughTimes,
            ["timesFlipped"] = Count("ChangeForm"), ["alliesDefeated"] = Stat("alliesDefeated"),
            ["heroCardStats"] = played.GroupBy(d => d.Name).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => CardStat(g.First(), timesPlayed: g.Count(), timesRevealed: 0)).ToArray(),
            ["villainCardStats"] = s.EncounterReveals.Where(s.Cards.ContainsKey).Select(id => engine.Definition(s, id)).GroupBy(d => d.Name).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => CardStat(g.First(), timesPlayed: 0, timesRevealed: g.Count())).ToArray(),
        };
        detail["heroNames"] = Array.Empty<string>(); // As live: the detail leaves the seat list empty.
        return new(summary, detail, hero, villain, aspect, s.Result, difficulty, modules, completedAt, s.Turn, damage, threat, played.Count);
    }
    private object CardStat(CardDefinition d, int timesPlayed, int timesRevealed) => new
    {
        cardName = d.Name, cardType = CardTypes.GetValueOrDefault(d.Type, string.Join(' ', d.Type.Split('_').Select(Title))), aspect = d.Aspect is "encounter" or "" ? null : Title(d.Aspect),
        timesPlayed, timesDrawn = 0, timesRevealed, firstPlayedTurn = (int?)null, averagePlayTurn = 0, totalDamageDealt = (int?)null, totalThreatPlaced = (int?)null,
    };
}
