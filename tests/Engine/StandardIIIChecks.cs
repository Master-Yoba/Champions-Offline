using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class StandardIIIChecks
{
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        var setup = GameSetup.Default with { AlternativeSets = ["standard_iii"] };
        string Past(GameState s) => s.Zones[Zone.Environments].Single(x => s.Cards[x].DefinitionId == "45075a");
        string Nemesis(GameState s) => s.Zones[Zone.SetAside].First(x => e.Definition(s, x).Type == "minion" &&
            e.Definition(s, x).SetCode == e.Identity(s).NemesisSet);
        GameState Reveal(GameState s, string code) => k.Settle(e.RevealEncounter(s,
            s.Cards.Values.First(c => c.DefinitionId == code && c.Zone is Zone.EncounterDeck or Zone.EncounterDiscard).Id));
        void Test(string name, Action run) => tests.Add(("C19.1 " + name, () => { run(); return Task.CompletedTask; }));

        Test("Standard III replaces only Standard and excludes competing editions", () =>
        {
            Kit.Check(e.Catalog.Offers(setup) && !e.Catalog.Offers(setup with { AlternativeSets = ["standard_ii","standard_iii"] }), "exclusive");
            var s = k.Start(setup);
            Kit.Check(s.Cards.Values.Count(c => e.Definition(s,c.Id).SetCode == "standard_iii") == 8 &&
                !s.Cards.Values.Any(c => e.Definition(s,c.Id).SetCode == "standard"), "recipe");
            Kit.Check(e.Definition(s,Past(s)).Rules.Has(Keyword.Permanent), "permanent");
        });

        SeatSetup[] seats = [new("war-machine","war-machine-leadership"), new("nebula","nebula-justice"), new("nova","nova-aggression")];
        foreach (var count in Enumerable.Range(1,4))
            Test($"Pursuit threshold for {count} players", () =>
            {
                var s = k.Start(count == 1 ? setup : setup with { Seats = [.. seats.Take(count-1)] });
                var id = Past(s);
                var nemesis = Nemesis(s);
                s.Cards[id].Counters["pursuit"] = count - 1;
                s = Reveal(s,"45078");
                Kit.Check(s.Cards[id].Counters["pursuit"] == count + 2 && s.Cards[nemesis].Zone == Zone.SetAside,"below threshold");
                s = Reveal(e.Restore(e.Checkpoint(s)),"45076");
                Kit.Check(s.Cards[nemesis].Zone == Zone.Minions && !s.Cards[id].Counters.ContainsKey("pursuit"),"entry");
            });

        foreach (var zone in new[] { Zone.PlayerDeck, Zone.PlayerDiscard, Zone.EncounterDeck, Zone.EncounterDiscard, Zone.DealtEncounter })
            Test($"Find in {zone}", () =>
            {
                var s = k.Start(setup);
                var minion = Nemesis(s);
                Move(s,minion,zone);
                s.Cards[Past(s)].Counters["pursuit"] = 3;
                s = Reveal(s,"45079");
                Kit.Check(s.Cards[minion].Zone == (zone == Zone.DealtEncounter ? zone : Zone.Minions),"find scope");
            });

        Test("An active nemesis activates instead of re-entering", () =>
        {
            var s = k.Start(setup);
            var minion = Nemesis(s);
            var past = Past(s);
            s.Cards[past].Counters["pursuit"] = 3;
            s = Reveal(s,"45079");
            s.Cards[minion].Status.Confused = 1;
            s.Cards[past].Counters["pursuit"] = 3;
            s.Villain.Status.Confused = 1;
            s = Reveal(s,"45076");
            Kit.Check(s.Cards[minion].Status.Confused == 0 && s.Villain.Status.Confused == 1, "only nemesis schemes");
        });

        Test("Permanent setup environment survives discard and blanking", () =>
        {
            var s = k.Start(setup);
            var past = Past(s);
            s.RoundUses["blanked:" + past] = 1;
            Kit.Check(!GameEngine.TextBlanked(s,past), "blanking");
            s.Queue.Add(new(EffectKind.Discard,s.Villain.CardId,past));
            s.Acknowledgment = new(NextId(s),"Test","Discard environment",[]);
            Kit.Check(Past(k.Ack(s)) == past, "discard");
        });

        Test("Drawing Near counts printed icons for the second player and brings in their nemesis", () =>
        {
            var s = k.Start(setup with { Seats = [seats[0]] });
            s = k.Settle(k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[])));
            var first = Nemesis(s);
            s.CurrentPlayer = 1;
            var second = Nemesis(s);
            s = Reveal(s,"45080");
            var top = k.Top(s,Zone.PlayerDeck,"01088");
            s.Cards[Past(s)].Counters["pursuit"] = 3;
            s.CurrentPlayer = 0;
            s = k.Settle(k.Apply(s,new(CommandKind.EndTurn,s.Player.Id)));
            Kit.Check(s.Cards[top].Zone == Zone.PlayerDiscard && s.Cards[first].Zone == Zone.SetAside &&
                s.Cards[second].Zone == Zone.Minions, "second player's nemesis");
        });

        foreach (var code in new[] { "45076", "45078", "45079" })
            Test($"Boost {code} adds pursuit after activation", () =>
            {
                var s = k.Start(setup);
                var boost = s.Zones[Zone.EncounterDeck].First(c => s.Cards[c].DefinitionId == code);
                s.Zones[Zone.EncounterDeck].Remove(boost);
                s.Zones[Zone.EncounterDeck].Insert(0,boost);
                s = k.Settle(e.ActivateEnemy(s,s.Villain.CardId,false));
                Kit.Check(s.Cards[Past(s)].Counters.GetValueOrDefault("pursuit") == 1, "boost");
            });

        Test("Drawing Near can be paid with an identity card", () =>
        {
            var s = Reveal(k.Start(setup),"45080");
            var obligation = s.Zones[Zone.Supports].Single(c => s.Cards[c].DefinitionId == "45080");
            k.ClearHand(s);
            var cost = k.Put(s,"01002",Zone.Hand);
            s = k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,obligation)));
            Kit.Check(s.Cards[cost].Zone == Zone.PlayerDiscard && s.Cards[obligation].Zone == Zone.EncounterDiscard,"paid");
        });

        tests.Add(("C19.1 Undo nemesis entry", async () =>
        {
            var s = k.Start(setup);
            var minion = Nemesis(s);
            var past = Past(s);
            s.Cards[past].Counters["pursuit"] = 3;
            s = e.RevealEncounter(s,s.Cards.Values.Single(c => c.DefinitionId == "45079").Id);
            var session = new SessionCoordinator(e,s);
            var result = await session.ExecuteAsync(new(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment!.Id));
            Kit.Check(result.Accepted && result.State.Cards[minion].Zone == Zone.Minions,"entry");
            var undo = await session.UndoAsync(s.Player.Id);
            Kit.Check(undo.Accepted && undo.State.Cards[minion].Zone == Zone.SetAside && undo.State.Cards[past].Counters["pursuit"] == 3,"undo");
        }));
    }
}
