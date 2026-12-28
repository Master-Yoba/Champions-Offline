using System.Text.Json;
using MarvelChampions.Local.Engine;

// Random legal play (docs/roadmap.md, I1). From any state, enumerate every command that
// should be legal (payments built from real resources), pick one with a seeded RNG, and
// check invariants after every step:
// - a command built from the engine's own legal options is accepted;
// - a checkpoint round-trips unchanged;
// - deliberately invalid probe commands are rejected without changing state;
// - there is always a next command until the game ends, within a bounded length.
sealed class Fuzzer(GameEngine e)
{
    public sealed record Result(string Setup, uint Seed, bool Passed, int Commands, int Turn, string Outcome, string? Failure, string? LastCommand, int VillainStage = 0, int VillainHealth = 0);

    public sealed class Coverage
    {
        public Dictionary<string, int> Commands { get; } = [];
        public Dictionary<string, int> DefinitionsSeen { get; } = [];
        public Dictionary<string, int> Outcomes { get; } = [];
        public int VillainStagesAdvanced { get; set; }
    }

    internal sealed record Candidate(Command Command, int Weight, string Label);

    // prepare: stage the new game (Kang (I) defeated, so play reaches the separate game areas).
    public Result Play(GameSetup setup, uint seed, Coverage coverage, int maxCommands = 4000, int probeEvery = 7, string? failureDirectory = null, Func<GameState, GameState>? prepare = null)
    {
        var rng = new Random(unchecked((int)seed));
        // Odd seeds play randomly; even seeds follow a simple sensible policy for longer games
        // (stage advance, deck recycling, nemesis). Neither policy wins often (about 1 in 2,000);
        // victory is mainly covered by the controlled engine checks and the replays.
        var sensible = seed % 2 == 0;
        var name = Kit.Name(setup);
        var s = e.Create($"fuzz-{seed}", seed, setup: setup);
        if (prepare is not null) s = prepare(s);
        var log = new List<Command>();
        Command? last = null;
        try
        {
            for (var step = 0; step < maxCommands; step++)
            {
                if (s.Phase == Phase.GameOver)
                {
                    var outcome = $"{(sensible ? "sensible" : "random")}: {s.BoundaryReason}";
                    coverage.Outcomes[outcome] = coverage.Outcomes.GetValueOrDefault(outcome) + 1;
                    Observe(s, coverage);
                    return new(name, seed, true, log.Count, s.Turn, s.Result, null, null, s.Villain.Stage, s.Villain.Health);
                }
                if (probeEvery > 0 && step % probeEvery == 0) Probe(s, rng);
                var candidates = Candidates(s, rng, sensible);
                if (candidates.Count == 0) throw new FuzzFailure("No legal command in a non-terminal state: " + Describe(s));
                var pick = Pick(candidates, rng); last = pick.Command;
                var result = e.Apply(s, pick.Command);
                if (!result.Accepted) throw new FuzzFailure($"Legal command '{pick.Label}' was rejected: {result.Error}");
                var checkpoint = e.Checkpoint(result.State);
                if (e.Checkpoint(e.Restore(checkpoint)) != checkpoint) throw new FuzzFailure("Checkpoint round-trip changed state after " + pick.Label);
                var stageBefore = s.Villain.Stage;
                s = result.State; log.Add(pick.Command);
                if (s.Villain.Stage > stageBefore) coverage.VillainStagesAdvanced++;
                coverage.Commands[pick.Label] = coverage.Commands.GetValueOrDefault(pick.Label) + 1;
            }
            throw new FuzzFailure($"Game did not finish within {maxCommands} commands (turn {s.Turn})");
        }
        catch (Exception error) when (error is FuzzFailure or RuleViolation or InvalidDataException or InvalidOperationException or KeyNotFoundException or ArgumentException or NullReferenceException)
        {
            if (failureDirectory is not null)
            {
                Directory.CreateDirectory(failureDirectory);
                File.WriteAllText(Path.Combine(failureDirectory, $"fuzz-failure-{setup.Identity}-{setup.Scenario}-{seed}.json"), JsonSerializer.Serialize(new
                {
                    setup, seed, error = error.ToString(), lastCommand = last, commands = log, checkpoint = SafeCheckpoint(s),
                }, new JsonSerializerOptions(GameEngine.CheckpointJson) { WriteIndented = true }));
            }
            return new(name, seed, false, log.Count, s.Turn, s.Result, error.Message, last is null ? null : JsonSerializer.Serialize(last, GameEngine.CheckpointJson));
        }
    }

    private string? SafeCheckpoint(GameState s) { try { return e.Checkpoint(s); } catch (Exception) { return null; } }

    private void Observe(GameState s, Coverage coverage)
    {
        foreach (var id in s.Events.Select(x => x.SourceId).Concat(s.Events.Select(x => x.TargetId)).OfType<string>().Distinct())
            if (s.Cards.TryGetValue(id, out var card)) coverage.DefinitionsSeen[card.DefinitionId] = coverage.DefinitionsSeen.GetValueOrDefault(card.DefinitionId) + 1;
    }

    private static Candidate Pick(List<Candidate> candidates, Random rng)
    {
        var total = candidates.Sum(c => c.Weight); var roll = rng.Next(total);
        foreach (var c in candidates) { if (roll < c.Weight) return c; roll -= c.Weight; }
        return candidates[^1];
    }

    private static string Describe(GameState s) =>
        $"phase {s.Phase}, decision {s.Decision is not null}, payment {s.Payment is not null}, window {s.Window?.Kind.ToString() ?? "none"}, activation {s.Activation is not null}, ack {s.Acknowledgment?.Kind ?? "none"}, queue {s.Queue.Count}";

    // Every command that should be accepted in this state, weighted to keep games moving.
    internal List<Candidate> Candidates(GameState s, Random rng, bool sensible)
    {
        var pending = e.DescribePending(s);
        var p = pending.PlayerId; var list = new List<Candidate>();
        var urgent = s.MainScheme.Threat >= Math.Max(1, s.MainScheme.Limit - 4) || s.Zones[Zone.SideSchemes].Count > 0;
        var hurt = s.Player.Health * 2 <= s.Player.MaxHealth;
        int Sensible(CommandKind kind, int weight) => !sensible ? weight : kind switch
        {
            CommandKind.Thwart or CommandKind.AllyThwart => urgent ? 20 : 1,
            CommandKind.Attack or CommandKind.AllyAttack => urgent ? 2 : 12,
            CommandKind.Recover => hurt ? 12 : 0,
            CommandKind.ChangeForm => s.Player.Form == Form.AlterEgo ? (hurt && GameEngine.CanRecover(s) ? 0 : 30) : (hurt && !urgent ? 15 : 0),
            CommandKind.InitiatePlay or CommandKind.UseAbility => 4,
            CommandKind.EndTurn => 1,
            _ => weight,
        };
        void Add(Command c, string label, int weight = 1, int factor = 1) { var w = Sensible(c.Kind, weight) * factor; if (w > 0) list.Add(new(c, w, label)); }
        switch (pending.Kind)
        {
            case PendingMoveKind.GameOver:
                return list;
            case PendingMoveKind.Mulligan:
            {
                var discardable = pending.DiscardableHandCards.ToHashSet();
                var keep = s.Zones[Zone.Hand].Where(_ => rng.Next(3) == 0).Where(discardable.Contains).ToList();
                Add(MoveCommands.Mulligan(p, keep), "Mulligan");
                return list;
            }
            case PendingMoveKind.Acknowledgment:
            {
                var ack = pending.Acknowledgment!;
                Add(MoveCommands.Acknowledge(p, ack.Id), "Acknowledge:" + ack.Kind);
                if (pending.ConfirmDefenseActivationId is { } confirmId) Add(MoveCommands.ConfirmDefense(p, confirmId), "ConfirmDefense");
                return list;
            }
            case PendingMoveKind.IndirectAllocation:
            {
                var d = pending.Decision!;
                var allocation = new Dictionary<string, int>();
                var targets = pending.AllocationTargets!;
                var left = Math.Min(d.IndirectAmount!.Value, targets.Values.Sum());
                // A divided amount (Giant Wasp) goes point by point to random targets.
                if (d.Continuation == EffectKind.Divide)
                {
                    var keys = targets.Keys.ToList();
                    for (; left > 0; left--) { var t = keys[rng.Next(keys.Count)]; allocation[t] = allocation.GetValueOrDefault(t) + 1; }
                }
                else foreach (var pair in targets.OrderBy(_ => rng.Next())) { var n = Math.Min(left, pair.Value); allocation[pair.Key] = n; left -= n; }
                Add(MoveCommands.AllocateIndirect(p, d.Id, allocation), "IndirectDamage");
                return list;
            }
            case PendingMoveKind.Decision:
            {
                var d = pending.Decision!;
                if (d.MaxSelections > 1)
                {
                    // Random subset within the allowed count, sent as the client does (comma-joined).
                    var count = rng.Next(d.MinSelections, d.MaxSelections + 1);
                    Add(MoveCommands.ChooseMany(p, d.Id, d.Options.OrderBy(_ => rng.Next()).Take(count).Select(o => o.Id)), "ChooseMany:" + d.Continuation);
                    return list;
                }
                foreach (var o in d.Options) Add(MoveCommands.Choose(p, d.Id, o.Id), "Choose:" + d.Continuation);
                return list;
            }
            case PendingMoveKind.Defend:
                foreach (var id in pending.Defenders!) Add(MoveCommands.Defend(p, pending.ActivationId!, id), "Defend:" + (id == "none" ? "none" : id == s.Player.IdentityId ? "hero" : "ally"), sensible && id == s.Player.IdentityId ? 6 : 1);
                return list;
            case PendingMoveKind.Window:
            {
                var w = pending.Window!;
                Add(MoveCommands.PassWindow(p, w.Id), "Interrupt:pass", 2);
                foreach (var o in pending.WindowOptions!)
                    if (!o.FromHand && o.Cost == 0) Add(MoveCommands.TriggerWindow(p, w.Id, o.CardId), "Ability:" + e.Definition(s, o.CardId).Name, 3);
                    else if (Payment(s, o.CardId, o.Cost, o.Required, rng, sensible) is { } pay)
                        Add(MoveCommands.TriggerWindow(p, w.Id, o.CardId, pay), "Interrupt:" + e.Definition(s, o.CardId).Name, 3);
                return list;
            }
            case PendingMoveKind.Payment:
            {
                var payState = pending.Payment!;
                Add(MoveCommands.CancelPayment(p), "CancelPayment");
                if (Payment(s, payState.CardId, payState.Cost, payState.Required, rng, sensible, payState.Variable && !payState.Ability) is { } pay)
                {
                    var command = MoveCommands.Pay(p, payState.CardId, pay);
                    if (e.ValidatePaymentCommand(s, payState, command))
                        Add(command, "Pay:" + (payState.Ability ? "ability" : "card"), 8);
                }
                return list;
            }
            case PendingMoveKind.Discard:
                foreach (var id in pending.DiscardableHandCards) Add(MoveCommands.DiscardCard(p, id), "DiscardCard");
                if (pending.CanConfirmDiscard) Add(MoveCommands.ConfirmDiscard(p), "ConfirmDiscard", 3);
                return list;
            case PendingMoveKind.Actions:
                foreach (var a in pending.Actions!)
                {
                    switch (a.Kind)
                    {
                        case CommandKind.Attack: case CommandKind.Thwart: case CommandKind.AllyAttack: case CommandKind.AllyThwart:
                            foreach (var t in a.Targets ?? []) Add(MoveCommands.Action(p, a, t), a.Kind.ToString(), a.Kind is CommandKind.Attack or CommandKind.AllyAttack ? 4 : 2, sensible && t == s.Villain.CardId ? 3 : 1);
                            break;
                        case CommandKind.InitiatePlay:
                            var targets = e.PlayTargets(s, a.SourceId!);
                            var played = e.Definition(s, a.SourceId!);
                            Add(MoveCommands.Action(p, a, targets.Count > 0 && rng.Next(2) == 0 ? targets[rng.Next(targets.Count)] : null), "Play:" + played.Type, 3, sensible && played.Type == "event" ? 3 : 1);
                            break;
                        case CommandKind.UseAbility:
                            Add(MoveCommands.Action(p, a), "Ability:" + e.Definition(s, a.SourceId!).Name, 2);
                            break;
                        case CommandKind.EndTurn: Add(MoveCommands.Action(p, a), "EndTurn", 2); break;
                        // A three-sided identity (Ant-Man) names the face to change to.
                        case CommandKind.ChangeForm when a.Targets is { Count: > 0 }:
                            foreach (var t in a.Targets) Add(MoveCommands.Action(p, a, t), a.Kind.ToString(), 1);
                            break;
                        default: Add(MoveCommands.Action(p, a), a.Kind.ToString()); break;
                    }
                }
                return list;
        }
        return list;
    }

    // Resource cards from hand (never the paid card) and resource abilities, added in random
    // order until the cost (or the required symbol count) is met. Null when unaffordable.
    private PaymentPlan? Payment(GameState s, string payingFor, int cost, string? required, Random rng, bool sensible = false, bool variable = false)
    {
        var ordered = e.PaymentSources(s, payingFor)
            .OrderBy(x => sensible && (x.IsAbility || e.Definition(s, x.Id).Type == "resource") ? 0 : 1)
            .ThenBy(_ => rng.Next())
            .ToList();
        return e.BuildPayment(s, payingFor, cost, required, ordered, variable, () => rng.Next(4) == 0);
    }

    // Invalid commands must be rejected without touching state.
    private void Probe(GameState s, Random rng)
    {
        var p = s.Player.Id; var before = e.Checkpoint(s);
        var probes = new List<Command>
        {
            new(CommandKind.Choose, p, DecisionId: "stale-decision", ChoiceId: "stale-choice"),
            new(CommandKind.Interrupt, p, DecisionId: "stale-window"),
            new(CommandKind.Acknowledge, p, DecisionId: "stale-acknowledgment"),
            new(CommandKind.EndTurn, "someone-else"),
            new(CommandKind.PlayCard, p, s.Zones[Zone.EncounterDeck].FirstOrDefault() ?? "missing", CardIds: []),
            new(CommandKind.Attack, p, TargetId: s.MainScheme.CardId),
        };
        var probe = probes[rng.Next(probes.Count)];
        var result = e.Apply(s, probe);
        if (result.Accepted) throw new FuzzFailure("Invalid probe command was accepted: " + JsonSerializer.Serialize(probe, GameEngine.CheckpointJson));
        if (e.Checkpoint(result.State) != before || e.Checkpoint(s) != before) throw new FuzzFailure("Rejected probe command changed state");
    }
}

sealed class FuzzFailure(string message) : Exception(message);

static class FuzzChecks
{
    // `EngineTests.dll ROOT --fuzz [--games N] [--seed-start S] [--setup NAME | --setups-file FILE]`
    public static int Run(GameEngine e, string[] args, string evidence)
    {
        string? Arg(string name) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        var games = int.Parse(Arg("--games") ?? "200"); var start = uint.Parse(Arg("--seed-start") ?? "1"); var only = Arg("--setup");
        var file = Arg("--setups-file");
        if(games<1||start<1||((ulong)start+((ulong)games))>uint.MaxValue || (only is not null && file is not null))
        { Console.Error.WriteLine("Use positive games/seeds and only one setup selector"); return 2; }
        var names = file is null ? null : JsonSerializer.Deserialize<List<string>>(File.ReadAllText(file));
        if(file is not null && (names is null || names.Count==0 || names.Distinct().Count()!=names.Count || names.Any(n=>Kit.FromName(e.Catalog,n) is null)))
        { Console.Error.WriteLine("Setup file must contain unique, supported full setup names"); return 2; }
        // Full names may also be setups the catalog checks by rule (The Hood's seven sets, Standard II), not listed.
        var setups = names is not null ? names.Select(n => Kit.FromName(e.Catalog, n)!).ToList()
            : only is not null && Kit.FromName(e.Catalog, only) is { } named ? [named]
            : e.Catalog.Setups.Where(x => only is null || $"{x.Identity}/{x.Scenario}" == only).ToList();
        if (setups.Count == 0) { Console.Error.WriteLine("No supported setup matches " + only); return 2; }
        var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage(); var results = new List<Fuzzer.Result>();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        foreach (var setup in setups)
            for (var seed = start; seed < start + games; seed++)
            {
                var r = fuzzer.Play(setup, seed, coverage, failureDirectory: evidence); results.Add(r);
                if (!r.Passed) Console.WriteLine($"FAIL {r.Setup} seed {r.Seed} after {r.Commands} commands: {r.Failure}");
            }
        var supported = e.Catalog.Supported.Where(id => e.Catalog.Definitions[id].Type is not ("hero" or "alter_ego" or "main_scheme" or "villain")).ToHashSet();
        var report = new
        {
            checkedAtUtc = DateTime.UtcNow, games = results.Count, failed = results.Count(r => !r.Passed), seconds = Math.Round(clock.Elapsed.TotalSeconds, 1),
            outcomes = coverage.Outcomes, villainStagesAdvanced = coverage.VillainStagesAdvanced,
            averageCommands = results.Count == 0 ? 0 : results.Average(r => r.Commands), averageTurns = results.Count == 0 ? 0 : results.Average(r => r.Turn),
            commands = coverage.Commands.OrderByDescending(x => x.Value).ToDictionary(),
            neverSeen = supported.Where(id => !coverage.DefinitionsSeen.ContainsKey(id)).Order().Select(id => id + " " + e.Catalog.Definitions[id].Name).ToList(),
            // Deterministic per-setup signature for the gate (tools/Refactor/gate.mjs).
            setups = results.GroupBy(r => r.Setup).ToDictionary(g => g.Key, g => new
            {
                games = g.Count(), failed = g.Count(r => !r.Passed),
                outcomes = g.GroupBy(r => r.Outcome).OrderBy(o => o.Key).ToDictionary(o => o.Key, o => o.Count()),
                commands = g.Sum(r => r.Commands), turns = g.Sum(r => r.Turn),
            }),
            finalVillainHealthAtStage = results.Where(r => r.Passed).GroupBy(r => r.VillainStage).OrderBy(g => g.Key).ToDictionary(g => "stage" + g.Key, g => new { games = g.Count(), minHealth = g.Min(r => r.VillainHealth), averageHealth = Math.Round(g.Average(r => r.VillainHealth), 1) }),
            failures = results.Where(r => !r.Passed),
        };
        Directory.CreateDirectory(evidence);
        File.WriteAllText(Path.Combine(evidence, "fuzz-report.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }) + "\n");
        Console.WriteLine($"Fuzz: {results.Count} games, {report.failed} failed, outcomes {string.Join(", ", coverage.Outcomes.Select(o => o.Key + " " + o.Value))}, {report.seconds}s; report {Path.Combine(evidence, "fuzz-report.json")}");
        return report.failed == 0 ? 0 : 1;
    }
}
