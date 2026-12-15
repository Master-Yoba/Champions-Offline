using MarvelChampions.Local.Engine;

// Playtest positions (content/sandbox): each stages validly and plays on (docs/operations.md).
static class SandboxChecks
{
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests, string root)
    {
        var kit = new Kit(e);
        void Check(bool ok, string message) => Kit.Check(ok, message);
        void Test(string name, Action run) => tests.Add((name, () => { run(); return Task.CompletedTask; }));
        var positions = SandboxPositions.Load(root);
        SandboxPosition Position(string id) => positions.Single(p => p.Id == id);
        // Resolve one pause with defaults; a defender prompt takes the last legal choice ("none", or
        // an ally when Melter requires one). Null when nothing is pending.
        GameState? Step(GameState s)
        {
            if (s.Phase == Phase.GameOver) return null;
            if (s.Acknowledgment is not null) return kit.Ack(s);
            if (s.Decision is { IndirectAmount: not null }) return kit.AllocateIndirect(s);
            if (s.Decision is { } d) return kit.Choose(s, d.Options.FirstOrDefault(o => o.Value == "pass")?.Value ?? d.Options[0].Value);
            if (s.Activation?.AwaitingDefender == true) return kit.Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: e.Defenders(s).Last(), DecisionId: s.Activation.Id));
            if (s.Window is { } w) return kit.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: w.Id));
            return null;
        }
        GameState Settle(GameState s) { for (var n = 0; n < 500 && Step(s) is { } next; n++) s = next; return s; }

        Test("Sandbox every position stages a valid, playable game that survives a villain phase", () =>
        {
            Check(positions.Count >= 8, "Positions loaded");
            foreach (var p in positions)
            {
                var s = e.CreateSandbox("sandbox", p);
                e.Validate(s);
                Check(s.Phase == Phase.Player && e.LegalActions(s).Count > 0, p.Id + ": playable");
                Check((p.Form == "hero") == (s.Player.Form == Form.Hero), p.Id + ": form");
                foreach (var code in p.Hand ?? []) Check(s.Zones[Zone.Hand].Any(id => s.Cards[id].DefinitionId == code), p.Id + ": hand has " + code);
                foreach (var code in p.Minions ?? []) Check(s.Zones[Zone.Minions].Any(id => s.Cards[id].DefinitionId == code), p.Id + ": minion " + code);
                if (p.EncounterTop is { Count: > 0 } top) Check(s.Zones[Zone.EncounterDeck].Take(top.Count).Select(id => s.Cards[id].DefinitionId).SequenceEqual(top), p.Id + ": encounter deck top");
                s = Settle(kit.EndTurn(s));
                Check(s.Phase is Phase.Player or Phase.GameOver, p.Id + ": villain phase resolved");
            }
        });

        Test("Sandbox positions do what they describe: The \"Immortal\" Klaw and Melter", () =>
        {
            var s = e.CreateSandbox("sandbox", Position("immortal-klaw"));
            var immortal = s.Zones[Zone.SideSchemes].Single(id => s.Cards[id].DefinitionId == "01127");
            Check(s.Villain.MaxHealth == 28 && s.Villain.Health == 8 && s.Cards[immortal].Counters["threat"] == 1 && s.Zones[Zone.SideSchemes].Count(id => s.Cards[id].DefinitionId == "01127") == 1, "Klaw II, 20 damage of 28, one Immortal Klaw with 1 threat");
            s = kit.Settle(kit.Apply(s, new(CommandKind.Thwart, s.Player.Id, TargetId: immortal)));
            Check(s.Result == "Victory", "Thwarting it defeats Klaw");
            var m = e.CreateSandbox("sandbox", Position("melter"));
            var melter = m.Zones[Zone.Minions].Single(); m = kit.EndTurn(m);
            for (var n = 0; n < 100 && !(m.Activation is { AwaitingDefender: true } a && a.EnemyId == melter); n++) m = Step(m) ?? throw new Exception("Melter never attacked");
            Check(e.Defenders(m).All(id => m.Zones[Zone.Allies].Contains(id)) && e.Defenders(m).Count == 2, "Melter's attack: only the two allies may defend");
            var iron = e.CreateSandbox("sandbox", Position("iron-man-whiplash"));
            Check(iron.Player.MaxHealth == 16 && iron.Player.Health == 12, "Staged Mark V Armor and Rocket Boots raise hit points before the damage");
        });
    }
}
