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
        var p = s.Player.Id; var list = new List<Candidate>();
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
        if (s.Phase == Phase.Mulligan)
        {
            var keep = s.Zones[Zone.Hand].Where(_ => rng.Next(3) == 0).Where(c => e.Discardable(s, c)).ToList();
            Add(new(CommandKind.Mulligan, p, CardIds: keep), "Mulligan"); return list;
        }
        if (s.Acknowledgment is { } ack)
        {
            Add(new(CommandKind.Acknowledge, p, DecisionId: ack.Id), "Acknowledge:" + ack.Kind);
            if (ack.Kind == "BoostReveal" && s.Activation is { DefenderSelected: true } a) Add(new(CommandKind.Defend, p, TargetId: "confirm", DecisionId: a.Id), "ConfirmDefense");
            return list;
        }
        if (s.Decision is { } d)
        {
            if(d.IndirectAmount is {} amount)
            {
                var allocation=new Dictionary<string,int>();var targets=e.AllocationTargets(s,d);
                var left=Math.Min(amount,targets.Values.Sum());
                // A divided amount (Giant Wasp) goes point by point to random targets.
                if(d.Continuation==EffectKind.Divide){var keys=targets.Keys.ToList();for(;left>0;left--){var t=keys[rng.Next(keys.Count)];allocation[t]=allocation.GetValueOrDefault(t)+1;}}
                else foreach(var pair in targets.OrderBy(_=>rng.Next())){var n=Math.Min(left,pair.Value);allocation[pair.Key]=n;left-=n;}
                Add(new(CommandKind.Choose,p,DecisionId:d.Id,ChoiceId:System.Text.Json.JsonSerializer.Serialize(allocation)),"IndirectDamage");return list;
            }
            if (d.MaxSelections > 1)
            {
                // Random subset within the allowed count, sent as the client does (comma-joined).
                var count = rng.Next(d.MinSelections, d.MaxSelections + 1);
                Add(new(CommandKind.Choose, p, DecisionId: d.Id, ChoiceId: string.Join(",", d.Options.OrderBy(_ => rng.Next()).Take(count).Select(o => o.Id))), "ChooseMany:" + d.Continuation);
                return list;
            }
            foreach (var o in d.Options) Add(new(CommandKind.Choose, p, DecisionId: d.Id, ChoiceId: o.Id), "Choose:" + d.Continuation);
            return list;
        }
        if (s.Activation?.AwaitingDefender == true)
        {
            foreach (var id in e.Defenders(s)) Add(new(CommandKind.Defend, p, TargetId: id, DecisionId: s.Activation.Id), "Defend:" + (id == "none" ? "none" : id == s.Player.IdentityId ? "hero" : "ally"), sensible && id == s.Player.IdentityId ? 6 : 1);
            return list;
        }
        if (s.Window is { } w)
        {
            Add(new(CommandKind.Interrupt, p, DecisionId: w.Id), "Interrupt:pass", 2);
            foreach (var o in e.WindowOptions(s))
                if (!o.FromHand && o.Cost==0) Add(new(CommandKind.Interrupt, p, SourceId: o.CardId, DecisionId: w.Id), "Ability:" + e.Definition(s, o.CardId).Name, 3);
                else if (Payment(s, o.CardId, o.Cost, o.Required, rng, sensible) is { } pay)
                    Add(new(CommandKind.Interrupt, p, SourceId: o.CardId, DecisionId: w.Id, CardIds: pay.Cards, ResourceAbilityIds: pay.Abilities), "Interrupt:" + e.Definition(s, o.CardId).Name, 3);
            return list;
        }
        if (s.Payment is { } pending)
        {
            Add(new(CommandKind.CancelPayment, p), "CancelPayment");
            if (Payment(s, pending.CardId, pending.Cost, pending.Required, rng, sensible, pending.Variable && !pending.Ability) is { } pay)
            {
                var command = new Command(CommandKind.PlayCard, p, pending.CardId, CardIds: pay.Cards, ResourceAbilityIds: pay.Abilities);
                // A paid card that then pays for a discard-pile target (Make the Call costing more
                // under Physical Toll): overpaying can leave that target unaffordable, which the engine
                // rightly rejects. Offer only a payment that leaves enough. The target can be in any player's discard pile, and a
                // free Make the Call can be overpaid too (C14.1: three players).
                var discardTarget = pending.TargetId is { } t && Enumerable.Range(0, s.Players.Count).Any(i => s.ZonesOf(i)[Zone.PlayerDiscard].Contains(t));
                // A cost part checked after the resources (War Machine's ammo, which a Gauntlet Gun can supply): try it too.
                if (!discardTarget && !e.HasPaidRequirement(s, pending.CardId) || e.Apply(e.Restore(e.Checkpoint(s)), command).Accepted)
                    Add(command, "Pay:" + (pending.Ability ? "ability" : "card"), 8);
            }
            return list;
        }
        if (s.Phase == Phase.Discard)
        {
            foreach (var id in s.Zones[Zone.Hand].Where(c => e.Discardable(s, c))) Add(new(CommandKind.DiscardCard, p, id), "DiscardCard");
            if (s.Zones[Zone.Hand].Count <= e.HandSize(s) || !s.Zones[Zone.Hand].Any(c => e.Discardable(s, c))) Add(new(CommandKind.ConfirmDiscard, p), "ConfirmDiscard", 3);
            return list;
        }
        foreach (var a in e.LegalActions(s))
        {
            switch (a.Kind)
            {
                case CommandKind.Attack: case CommandKind.Thwart: case CommandKind.AllyAttack: case CommandKind.AllyThwart:
                    foreach (var t in a.Targets ?? []) Add(new(a.Kind, p, a.SourceId, t), a.Kind.ToString(), a.Kind is CommandKind.Attack or CommandKind.AllyAttack ? 4 : 2, sensible && t == s.Villain.CardId ? 3 : 1);
                    break;
                case CommandKind.InitiatePlay:
                    var targets = e.PlayTargets(s, a.SourceId!);
                    var played = e.Definition(s, a.SourceId!);
                    Add(new(CommandKind.InitiatePlay, p, a.SourceId, targets.Count > 0 && rng.Next(2) == 0 ? targets[rng.Next(targets.Count)] : null), "Play:" + played.Type, 3, sensible && played.Type == "event" ? 3 : 1);
                    break;
                case CommandKind.UseAbility:
                    Add(new(CommandKind.UseAbility, p, a.SourceId, AbilityIndex: a.AbilityIndex), "Ability:" + e.Definition(s, a.SourceId!).Name, 2);
                    break;
                case CommandKind.EndTurn: Add(new(CommandKind.EndTurn, p), "EndTurn", 2); break;
                // A three-sided identity (Ant-Man) names the face to change to.
                case CommandKind.ChangeForm when a.Targets is { Count: > 0 }:
                    foreach (var t in a.Targets) Add(new(a.Kind, p, TargetId: t), a.Kind.ToString(), 1);
                    break;
                default: Add(new(a.Kind, p, a.SourceId), a.Kind.ToString()); break;
            }
        }
        return list;
    }

    // Resource cards from hand (never the paid card) and resource abilities, added in random
    // order until the cost (or the required symbol count) is met. Null when unaffordable.
    private (List<string> Cards, List<string> Abilities)? Payment(GameState s, string payingFor, int cost, string? required, Random rng, bool sensible = false, bool variable = false)
    {
        var sources = s.Zones[Zone.Hand].Where(id => id != payingFor)
            .Select(id => (Id: id, Ability: false, Symbols: e.HandResources(s,id).SelectMany(r => Enumerable.Repeat(r.Symbol, r.Amount * e.ResourceValue(s, id, payingFor) / Math.Max(1, e.HandResources(s,id).Sum(x => x.Amount)))).ToList()))
            // One entry per source, with every resource it generates (Pepper Potts: several).
            .Concat(e.ResourceAbilities(s,payingFor).GroupBy(a => a.Id).Select(g => (Id: g.Key, Ability: true, Symbols: g.Select(a => a.Symbol).ToList())))
            .Where(x => x.Symbols.Count > 0 && (e.RequiredPlaySymbol(s,payingFor) is not {} only||x.Symbols.All(v=>v==only||v=="Wild"))).OrderBy(x => sensible && (x.Ability || e.Definition(s, x.Id).Type == "resource") ? 0 : 1).ThenBy(_ => rng.Next()).ToList();
        if(required=="Different")
        {
            for(var i=0;i<sources.Count;i++)for(var j=i;j<sources.Count;j++)
            {
                var chosen=i==j?new[]{sources[i]}:new[]{sources[i],sources[j]};var pool=chosen.SelectMany(x=>x.Symbols).ToList();
                if(pool.Count>=2&&(pool.Contains("Wild")||pool.Distinct().Count()>1))return(chosen.Where(x=>!x.Ability).Select(x=>x.Id).ToList(),chosen.Where(x=>x.Ability).Select(x=>x.Id).ToList());
            }
            return null;
        }
        bool Counts(string symbol) => required is null || symbol == required || symbol == "Wild";
        var cards = new List<string>(); var abilities = new List<string>(); var paid = 0;
        // RR Requirement (Resources): first a source for each listed symbol (exact, else wild), then the rest of the cost.
        if (required is null && e.RequiredResources(s, payingFor) is { } requirement)
        {
            var left = sources.ToList();
            foreach (var symbol in requirement.Split(','))
            {
                var pick = left.FirstOrDefault(x => x.Symbols.Contains(symbol)); if (pick.Id is null) pick = left.FirstOrDefault(x => x.Symbols.Contains("Wild"));
                if (pick.Id is null) return null;
                left.Remove(pick); (pick.Ability ? abilities : cards).Add(pick.Id); paid += pick.Symbols.Count;
            }
            sources = left;
        }
        var exhausted = new HashSet<string>();
        foreach (var source in sources)
        {
            // A variable cost ("spend X") keeps adding sources at random past its minimum.
            if (paid >= cost && ((cost > 0 && !variable) || rng.Next(4) != 0)) break;
            var useful = source.Symbols.Count(Counts);
            if (useful == 0) continue;
            var costs = source.Ability ? new List<string>{GameEngine.ResourceCard(source.Id)} : s.Cards[source.Id].PaymentExhaustions ?? [];
            if (costs.Any(exhausted.Contains)) continue;
            exhausted.UnionWith(costs);
            (source.Ability ? abilities : cards).Add(source.Id); paid += useful;
        }
        // A zero-cost event targeting a discard-pile card has a further payment for that
        // target. Do not burn the resources needed by that cost as optional overpayment.
        if(cost==0&&e.PlayTargets(s,payingFor).Any(id=>s.Zones[Zone.PlayerDiscard].Contains(id))) return ([], []);
        return paid >= cost ? (cards, abilities) : null;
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
