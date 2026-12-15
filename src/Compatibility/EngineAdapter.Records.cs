using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Compatibility;

// Progress -> Records (/records): hero win/loss records and personal bests computed from local game history.
public sealed partial class EngineAdapter
{
    private async ValueTask<CompatibilityReply?> HandleRecordsAsync(CompatibilityRequest request, CancellationToken cancellationToken)
    {
        if (request.Method != "GET" || !request.Path.StartsWith("/api/records/", StringComparison.Ordinal))
            return null;

        var games = request.Owner is null ? [] : await FinishedGamesAsync(request.Owner, cancellationToken);

        if (request.Path == "/api/records/heroes")
        {
            var records = games
                .GroupBy(g => g.Hero, StringComparer.Ordinal)
                .Select(group =>
                {
                    var ordered = group.OrderBy(g => g.CompletedAt).ToList();
                    var wins = ordered.Count(g => g.Result == "Victory");
                    var losses = ordered.Count - wins;
                    int bestStreak = 0, curStreak = 0;
                    foreach (var g in ordered)
                    {
                        if (g.Result == "Victory") { curStreak++; if (curStreak > bestStreak) bestStreak = curStreak; }
                        else curStreak = 0;
                    }
                    int? fastest = ordered.Where(g => g.Result == "Victory").Select(g => (int?)g.Turns).Min();
                    return new
                    {
                        heroName = group.Key,
                        wins,
                        losses,
                        winRate = ordered.Count == 0 ? 0.0 : Math.Round(100.0 * wins / ordered.Count, 1),
                        fastestWinTurns = fastest,
                        longestWinStreak = bestStreak,
                        lastPlayedAt = ordered[^1].CompletedAt,
                    };
                })
                .OrderByDescending(r => r.wins)
                .ThenBy(r => r.heroName, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            return Reply(200, records);
        }

        if (request.Path == "/api/records/personal-bests")
        {
            var bests = games
                .Where(g => g.Result == "Victory")
                .GroupBy(g => (g.Hero, g.Villain, g.Difficulty, PlayerCount: g.Summary.TryGetValue("playerCount", out var pc) && pc is int n ? n : 1))
                .Select(group =>
                {
                    var best = group.OrderBy(g => g.Turns).ThenBy(g => g.CompletedAt).First();
                    return new
                    {
                        heroName = group.Key.Hero,
                        villainName = group.Key.Villain,
                        difficulty = group.Key.Difficulty,
                        playerCount = group.Key.PlayerCount,
                        bestTurns = best.Turns,
                        achievedAt = best.CompletedAt,
                        totalWinsForPair = group.Count(),
                    };
                })
                .OrderBy(b => b.villainName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(b => b.heroName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(b => b.bestTurns)
                .ToArray();
            return Reply(200, bests);
        }

        return null;
    }
}
