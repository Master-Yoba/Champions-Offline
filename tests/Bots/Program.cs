using System.Diagnostics;
using System.Text.Json;
using MarvelChampions.Local.Bots;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.BotHarness;

static class Program
{
    private sealed record GameSummary(
        string SetupId,
        uint Seed,
        bool Passed,
        string Result,
        string BoundaryReason,
        int Turns,
        int Rounds,
        int Commands,
        int FinalVillainStage,
        int FinalVillainHealth,
        double AvgThreatPerRound,
        string? Error);

    private sealed record SetupAggregate(
        string Id,
        string Group,
        int Seats,
        int Games,
        int Wins,
        int Losses,
        int Failures,
        double WinRate,
        double AvgTurns,
        double AvgVillainHealth,
        double AvgThreatPerRound);

    static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.Error.WriteLine("Usage: BotHarness <repo-root> [--matrix setup|per-hero|all] [--setup SPEC] [--games N] [--seats K] [--focus F] [--held-out] [--bot sensible] [--fairness] [--determinism] [--golden] [--audit] [--out FILE]");
            return 2;
        }

        var root = Path.GetFullPath(args[0]);
        var rest = args.Skip(1).ToArray();
        string? Arg(string name) { var i = Array.IndexOf(rest, name); return i >= 0 && i + 1 < rest.Length ? rest[i + 1] : null; }
        bool Flag(string name) => rest.Contains(name);

        var catalog = new Catalog(root);
        var engine = new GameEngine(catalog);
        var botName = Arg("--bot") ?? "planner";
        IBot bot = botName.ToLowerInvariant() switch
        {
            "planner" => new PlannerBot(),
            "sensible" or "sensible-fuzzer" => new SensibleFuzzerBot(),
            _ => throw new ArgumentException($"Unknown bot '{botName}'"),
        };

        var focusText = Arg("--focus");
        if (!BotSettings.TryParseFocus(focusText, out var focus))
        {
            Console.Error.WriteLine($"Unknown focus '{focusText}'. Use Balanced, Threat, Villain, Minions, or Protect.");
            return 2;
        }
        var settings = BotSettings.Uniform(focus);

        var evidenceDir = Path.Combine(root, ".local/evidence/b1");
        Directory.CreateDirectory(evidenceDir);

        var failed = false;

        if (Flag("--fairness"))
        {
            var ok = RunFairnessCheck(engine, bot, settings);
            Console.WriteLine(ok ? "PASS fairness (hidden zones, RNG, and Peril invariance)" : "FAIL fairness");
            if (!ok) failed = true;
        }

        if (Flag("--determinism"))
        {
            var ok = RunDeterminismCheck(engine, bot, settings);
            Console.WriteLine(ok ? "PASS determinism (identical command logs on repeated seeds)" : "FAIL determinism");
            if (!ok) failed = true;
        }

        if (Flag("--golden"))
        {
            var strict = Flag("--strict-golden");
            var golden = GoldenAudit.RunGolden(engine, bot, strict);
            var passedCount = golden.Count(r => r.Passed);
            foreach (var r in golden)
                Console.WriteLine($"{(r.Passed ? "PASS" : "FAIL")} golden/{r.Category}/{r.Name}: {r.Detail}");
            Console.WriteLine($"Golden: {passedCount}/{golden.Count} passed (strict={strict})");
            if (passedCount < golden.Count) failed = true;
        }

        if (Flag("--audit"))
        {
            var audit = GoldenAudit.RunAudit(engine, bot, root);
            var passedCount = audit.Count(r => r.Passed);
            foreach (var r in audit)
                Console.WriteLine($"{(r.Passed ? "PASS" : "FAIL")} audit/{r.Name}: {r.Detail}");
            Console.WriteLine($"Audit: {passedCount}/{audit.Count} passed");
            if (passedCount < audit.Count) failed = true;
        }

        var matrixKind = Arg("--matrix");
        var customSetup = Arg("--setup");
        var trace = Flag("--trace");
        if (matrixKind is not null || customSetup is not null)
        {
            var games = int.Parse(Arg("--games") ?? "10");
            var seats = int.Parse(Arg("--seats") ?? "2");
            var heldOut = Flag("--held-out");
            var seedStart = Arg("--seed") is { } seedStr ? uint.Parse(seedStr) : (heldOut ? 10001u : 1u);
            var importedSample = int.Parse(Arg("--imported-sample") ?? "10");
            var maxJobs = Arg("--jobs") is { } jobsStr ? Math.Max(1, int.Parse(jobsStr)) : Math.Max(1, Environment.ProcessorCount - 1);

            List<BotMatchEntry> entries = customSetup is not null
                ? [new(customSetup, "custom", BotMatrices.BuildCustomSetup(catalog, customSetup, seats))]
                : matrixKind!.ToLowerInvariant() switch
                {
                    "setup" => BotMatrices.SetupMatrix(),
                    "per-hero" => BotMatrices.PerHeroMatrix(catalog, root, importedSample),
                    "all" => [.. BotMatrices.SetupMatrix(), .. BotMatrices.PerHeroMatrix(catalog, root, importedSample)],
                    _ => throw new ArgumentException($"Unknown matrix '{matrixKind}'. Use setup, per-hero, or all."),
                };

            var clock = Stopwatch.StartNew();
            var aggregates = new List<SetupAggregate>();
            var allGames = new List<GameSummary>();
            var resultsByEntry = new GameSummary[entries.Count][];
            for (var e = 0; e < entries.Count; e++) resultsByEntry[e] = new GameSummary[games];

            if (trace)
            {
                for (var e = 0; e < entries.Count; e++)
                {
                    var entry = entries[e];
                    for (var g = 0; g < games; g++)
                        resultsByEntry[e][g] = PlayGame(new GameEngine(catalog), bot, entry.Id, entry.Setup, seedStart + (uint)g, settings, trace: g == 0);
                }
            }
            else
            {
                var totalWork = entries.Count * games;
                Parallel.For(0, totalWork, new ParallelOptions { MaxDegreeOfParallelism = maxJobs }, idx =>
                {
                    var e = idx / games;
                    var g = idx % games;
                    var entry = entries[e];
                    resultsByEntry[e][g] = PlayGame(new GameEngine(catalog), bot, entry.Id, entry.Setup, seedStart + (uint)g, settings, trace: false);
                });
            }

            for (var e = 0; e < entries.Count; e++)
            {
                var entry = entries[e];
                var summaries = resultsByEntry[e];
                allGames.AddRange(summaries);

                var wins = summaries.Count(x => x.Passed && x.Result == "Victory");
                var losses = summaries.Count(x => x.Passed && x.Result != "Victory");
                var failures = summaries.Count(x => !x.Passed);
                var agg = new SetupAggregate(
                    entry.Id,
                    entry.Group,
                    entry.Setup.PlayerCount,
                    games,
                    wins,
                    losses,
                    failures,
                    Math.Round((double)wins / games, 4),
                    Math.Round(summaries.Average(x => x.Turns), 2),
                    Math.Round(summaries.Average(x => x.FinalVillainHealth), 2),
                    Math.Round(summaries.Average(x => x.AvgThreatPerRound), 2));
                aggregates.Add(agg);
                var avgStage = Math.Round(summaries.Average(x => x.FinalVillainStage), 2);
                var schemeLosses = summaries.Count(x => x.Passed && x.Result != "Victory" && x.BoundaryReason.Contains("threat", StringComparison.OrdinalIgnoreCase));
                var hpLosses = summaries.Count(x => x.Passed && x.Result != "Victory" && !x.BoundaryReason.Contains("threat", StringComparison.OrdinalIgnoreCase));
                Console.WriteLine($"  {agg.Id,-36} {agg.Wins,2}/{agg.Games,-2} ({agg.WinRate * 100,5:F1}%)  turns={agg.AvgTurns,5:F1}  stg={avgStage,4:F2}  vhp={agg.AvgVillainHealth,5:F1}  threat/r={agg.AvgThreatPerRound,4:F1}  loss(sch={schemeLosses},hp={hpLosses}){(agg.Failures > 0 ? $"  FAIL={agg.Failures}" : "")}");
                if (failures > 0) failed = true;
            }

            var outPath = Arg("--out") ?? Path.Combine(evidenceDir, $"{bot.Name}-{(matrixKind ?? "custom")}-{(heldOut ? "heldout" : "tuning")}-{focus.ToString().ToLowerInvariant()}.json");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
            var report = new
            {
                recordedAtUtc = DateTime.UtcNow,
                bot = bot.Name,
                focus = focus.ToString(),
                heldOut,
                seedStart,
                gamesPerSetup = games,
                elapsedSeconds = Math.Round(clock.Elapsed.TotalSeconds, 2),
                totalGames = allGames.Count,
                totalWins = allGames.Count(x => x.Passed && x.Result == "Victory"),
                totalFailures = allGames.Count(x => !x.Passed),
                setups = aggregates,
                failures = allGames.Where(x => !x.Passed).ToList(),
            };
            File.WriteAllText(outPath, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }) + "\n");
            Console.WriteLine($"Wrote report: {outPath} ({report.totalWins}/{report.totalGames} wins, {report.totalFailures} failures, {report.elapsedSeconds}s)");
        }

        return failed ? 1 : 0;
    }

    private static GameSummary PlayGame(GameEngine engine, IBot bot, string setupId, GameSetup setup, uint seed, BotSettings settings, int maxCommands = 4000, bool trace = false)
    {
        var s = engine.Create($"bot-{setupId}-{seed}", seed, setup: setup);
        var commands = 0;
        var threatSamples = new List<int>();
        var lastRound = s.Round;

        try
        {
            while (s.Phase != Phase.GameOver && commands < maxCommands)
            {
                var cmd = bot.Decide(engine, s, settings);
                if (trace && cmd.Kind != CommandKind.Acknowledge)
                {
                    var srcName = cmd.SourceId is not null && s.Cards.ContainsKey(cmd.SourceId) ? engine.Definition(s, cmd.SourceId).Name : cmd.SourceId;
                    var tgtName = cmd.TargetId is not null && s.Cards.ContainsKey(cmd.TargetId) ? engine.Definition(s, cmd.TargetId).Name : cmd.TargetId;
                    var choiceText = cmd.ChoiceId;
                    if (cmd.ChoiceId is not null && s.Decision is not null)
                    {
                        var opt = s.Decision.Options.FirstOrDefault(o => o.Id == cmd.ChoiceId);
                        if (opt is not null) choiceText = opt.Label;
                    }
                    var tough = s.Villain.Status.Tough > 0 ? "T" : "";
                    Console.WriteLine($"  [R{s.Round} P{s.CurrentPlayer + 1} {s.Player.Form} HP={s.Player.Health}/{s.Player.MaxHealth} V=S{s.Villain.Stage}:{s.Villain.Health}{tough} MS={s.MainScheme.Threat}/{s.MainScheme.Limit} M={s.Zones[Zone.Minions].Count} SS={s.Zones[Zone.SideSchemes].Count} H={s.Zones[Zone.Hand].Count}] {cmd.Kind} src={srcName} tgt={tgtName} choice={choiceText}");
                }
                var res = engine.Apply(s, cmd);
                if (!res.Accepted)
                    return new(setupId, seed, false, "Error", "", s.Turn, s.Round, commands, s.Villain.Stage, s.Villain.Health, threatSamples.Count > 0 ? threatSamples.Average() : s.MainScheme.Threat, $"Rejected {cmd.Kind}: {res.Error}");
                s = res.State;
                commands++;
                if (s.Round != lastRound)
                {
                    threatSamples.Add(s.MainScheme.Threat);
                    lastRound = s.Round;
                }
            }

            if (s.Phase != Phase.GameOver)
                return new(setupId, seed, false, "Timeout", "", s.Turn, s.Round, commands, s.Villain.Stage, s.Villain.Health, threatSamples.Count > 0 ? threatSamples.Average() : s.MainScheme.Threat, $"Exceeded {maxCommands} commands");

            threatSamples.Add(s.MainScheme.Threat);
            return new(setupId, seed, true, s.Result, s.BoundaryReason ?? "", s.Turn, s.Round, commands, s.Villain.Stage, s.Villain.Health, threatSamples.Average(), null);
        }
        catch (Exception ex)
        {
            return new(setupId, seed, false, "Exception", "", s.Turn, s.Round, commands, s.Villain.Stage, s.Villain.Health, threatSamples.Count > 0 ? threatSamples.Average() : s.MainScheme.Threat, ex.Message);
        }
    }

    private static bool RunFairnessCheck(GameEngine engine, IBot bot, BotSettings settings)
    {
        var setups = new[]
        {
            BotMatrices.SetupMatrix().First(x => x.Id == "solo-rhino").Setup,
            BotMatrices.SetupMatrix().First(x => x.Id == "core-2p-rhino").Setup,
        };
        var checkedStates = 0;
        foreach (var setup in setups)
        {
            var s = engine.Create("fairness", 1, setup: setup);
            for (var step = 0; step < 250 && s.Phase != Phase.GameOver; step++)
            {
                var original = bot.Decide(engine, s, settings);
                var perturbed = BotVisibility.PerturbHiddenState(engine, s);
                var afterPerturb = bot.Decide(engine, perturbed, settings);
                var jsonA = JsonSerializer.Serialize(original, GameEngine.CheckpointJson);
                var jsonB = JsonSerializer.Serialize(afterPerturb, GameEngine.CheckpointJson);
                if (jsonA != jsonB)
                {
                    Console.Error.WriteLine($"Fairness violation at step {step} (phase={s.Phase}, seat={s.CurrentPlayer}): {jsonA} != {jsonB}");
                    return false;
                }
                checkedStates++;
                var res = engine.Apply(s, original);
                if (!res.Accepted)
                {
                    Console.Error.WriteLine($"Bot produced illegal move during fairness check: {res.Error}");
                    return false;
                }
                s = res.State;
            }
        }
        return checkedStates >= 50;
    }

    private static bool RunDeterminismCheck(GameEngine engine, IBot bot, BotSettings settings)
    {
        var setup = BotMatrices.SetupMatrix().First(x => x.Id == "core-2p-rhino").Setup;
        List<string> RunOnce(uint seed)
        {
            var s = engine.Create($"det-{seed}", seed, setup: setup);
            var log = new List<string>();
            for (var step = 0; step < 300 && s.Phase != Phase.GameOver; step++)
            {
                var cmd = bot.Decide(engine, s, settings);
                log.Add(JsonSerializer.Serialize(cmd, GameEngine.CheckpointJson));
                var res = engine.Apply(s, cmd);
                if (!res.Accepted) throw new InvalidOperationException($"Illegal move: {res.Error}");
                s = res.State;
            }
            log.Add($"END:{s.Result}:{s.Turn}:{s.Villain.Health}:{s.MainScheme.Threat}");
            return log;
        }

        for (uint seed = 1; seed <= 3; seed++)
        {
            var a = RunOnce(seed);
            var b = RunOnce(seed);
            if (!a.SequenceEqual(b))
            {
                Console.Error.WriteLine($"Determinism mismatch on seed {seed}");
                return false;
            }
        }
        return true;
    }
}
