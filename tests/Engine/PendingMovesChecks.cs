using MarvelChampions.Local.Engine;

// B1.1: Every command produced by GameEngine.EnumerateLegalCommands / DescribePending
// is accepted by GameEngine.Apply across real multi-phase games.
static class PendingMovesChecks
{
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        tests.Add(("pending moves enumerate only accepted legal commands across real games", () =>
        {
            var setups = new[]
            {
                Kit.FromName(e.Catalog, "spider-man/spider-man-justice-core/rhino/standard/bomb_scare")!,
                Kit.FromName(e.Catalog, "captain-marvel/captain-marvel-leadership-core/ultron/standard/masters_of_evil")!,
            };
            var seenKinds = new HashSet<PendingMoveKind>();
            var checkedCommands = 0;

            foreach (var setup in setups)
            {
                for (uint seed = 1; seed <= 3; seed++)
                {
                    var s = e.Create($"pending-{seed}", seed, setup: setup);
                    var rng = new Random(unchecked((int)seed * 31 + 7));
                    for (var step = 0; step < 300 && s.Phase != Phase.GameOver; step++)
                    {
                        var pending = e.DescribePending(s);
                        seenKinds.Add(pending.Kind);
                        var commands = e.EnumerateLegalCommands(s);
                        if (commands.Count == 0)
                            throw new InvalidOperationException($"No legal commands enumerated in non-terminal state ({pending.Kind}, turn {s.Turn})");

                        // Verify every single enumerated command is accepted and TryApply matches Apply byte-for-byte.
                        var cp = e.Checkpoint(s);
                        foreach (var cmd in commands)
                        {
                            var res = e.Apply(e.Restore(cp), cmd);
                            if (!res.Accepted)
                                throw new InvalidOperationException($"Enumerated command {cmd.Kind} (source={cmd.SourceId}, target={cmd.TargetId}, choice={cmd.ChoiceId}) rejected in {pending.Kind}: {res.Error}");
                            var fast = e.TryApply(s, cmd);
                            if (!fast.Accepted || e.Checkpoint(fast.State) != e.Checkpoint(res.State))
                                throw new InvalidOperationException($"TryApply diverged from Apply on {cmd.Kind} in {pending.Kind}");
                            checkedCommands++;
                        }

                        // Advance deterministically through one of the enumerated commands.
                        var pick = commands[rng.Next(commands.Count)];
                        var applied = e.Apply(s, pick);
                        if (!applied.Accepted)
                            throw new InvalidOperationException($"Picked enumerated command {pick.Kind} failed: {applied.Error}");
                        s = applied.State;
                    }
                }
            }

            if (checkedCommands < 200)
                throw new InvalidOperationException($"Expected broad coverage, only checked {checkedCommands} commands");
            foreach (var required in new[] { PendingMoveKind.Mulligan, PendingMoveKind.Actions, PendingMoveKind.Payment, PendingMoveKind.Discard, PendingMoveKind.Defend, PendingMoveKind.Acknowledgment })
            {
                if (!seenKinds.Contains(required))
                    throw new InvalidOperationException($"Did not exercise PendingMoveKind.{required}");
            }
            return Task.CompletedTask;
        }));
    }
}
