using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class NextEvolutionChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        var step = "C17.1";
        void Test(string name, Action body) => tests.Add((step + " " + name, () => { body(); return Task.CompletedTask; }));

        GameState Start(int count = 1)
        {
            SeatSetup[] others = [new("she-hulk", "she-hulk-aggression-core"), new("hulk", "hulk-aggression"),
                new("ms-marvel", "ms-marvel-protection")];
            var setup = GameSetup.Default with { Seats = count == 1 ? null : [.. others.Take(count - 1)] };
            var s = k.Start(setup, 7);
            while (s.Phase == Phase.Mulligan)
                s = k.Settle(k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [])));
            return k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
        }

        GameState Play(GameState s, string id) => k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, id, CardIds: []));

        Test("Player schemes enter the shared scheme area with starting threat and grant Victory 0 on defeat", () =>
        {
            var s = Start();
            var id = k.Put(s, "40054", Zone.Hand);
            s = k.Settle(Play(s, id));
            Kit.Check(s.Zones[Zone.SideSchemes].Contains(id) && s.Cards[id].Counters["threat"] == 4, "starting threat");
            Kit.Check(e.SchemeTargets(s, s.Player.IdentityId).Contains(id), "basic thwart target");
            s.Cards[id].Counters["threat"] = 1;
            s = k.Settle(k.Apply(s, new(CommandKind.Thwart, s.Player.Id, TargetId: id)));
            Kit.Check(s.Zones[Zone.VictoryDisplay].Contains(id) && !s.Zones[Zone.PlayerDiscard].Contains(id),
                "defeated Victory 0 scheme");
        });

        Test("Technovirus Purge has fixed threat and allows supports while restricting characters", () =>
        {
            var s = Start(2);
            var id = k.Put(s, "40006", Zone.Hand);
            var ally = k.Put(s, "01002", Zone.Allies);
            var support = k.Put(s, "01064", Zone.Supports);
            s = k.Settle(Play(s, id));
            Kit.Check(s.Cards[id].Counters["threat"] == 5, "fixed threat in multiplayer");
            // MC40 p.3, post-1.5 rulings 62 and 78. A support acts independently of the identity.
            Kit.Check(!e.SchemeTargets(s, s.Player.IdentityId).Contains(id) && !e.SchemeTargets(s, ally).Contains(id)
                && e.SchemeTargets(s, support).Contains(id), "Purge checks the source of removal");
        });

        Test("Player side scheme overflow belongs to the first player and discards without defeat", () =>
        {
            // RR Player Side Scheme Limit. A third starting seat raises the threshold to two.
            for (var seats = 1; seats <= 4; seats++)
            {
                var s = Start(seats);
                var player = s.CurrentPlayer;
                s.FirstPlayer = seats - 1;
                var encounter = k.Put(s, "01107", Zone.SideSchemes);
                s.Cards[encounter].Counters["threat"] = 2;
                var first = k.Put(s, "40006", Zone.Hand);
                s = k.Settle(Play(s, first));
                if (seats > 2)
                {
                    var second = k.Put(s, "40027", Zone.SideSchemes);
                    s.Cards[second].Counters["threat"] = 3 * seats;
                }
                var last = k.Put(s, "40054", Zone.Hand);
                s = Play(s, last);
                while (s.Acknowledgment is not null) s = k.Ack(s);
                var d = s.Decision;
                Kit.Check(d is { AllowPass: false } && d.OwnerId == s.Players[s.FirstPlayer].Id &&
                    d.Options.Count == (seats <= 2 ? 2 : 3) && d.Options.All(o => o.Value != encounter), "mandatory choice");
                var replay = e.Restore(e.Checkpoint(s));
                var kept = k.Settle(k.Choose(replay, first));
                Kit.Check(kept.CurrentPlayer == player && kept.ZonesOf(player)[Zone.PlayerDiscard].Contains(first) &&
                    kept.Zones[Zone.SideSchemes].Contains(last) && kept.Cards[last].Counters["threat"] == 4 * seats &&
                    !kept.Zones[Zone.VictoryDisplay].Contains(first), "old scheme discarded, acting seat restored");
                var rejected = k.Settle(k.Choose(s, last));
                Kit.Check(rejected.ZonesOf(player)[Zone.PlayerDiscard].Contains(last) &&
                    rejected.Zones[Zone.SideSchemes].Contains(first), "may discard the new scheme");
            }
        });

        Test("Technovirus Resurgence waits for the overflow choice before attaching (MC40 FAQ p. 21)", () =>
        {
            var s = Start();
            var active = k.Put(s, "40054", Zone.SideSchemes);
            s.Cards[active].Counters["threat"] = 4;
            var purge = k.Put(s, "40006", Zone.VictoryDisplay);
            var obligation = k.Put(s, "40031", Zone.EncounterDeck);
            s = e.RevealEncounter(s, obligation);
            while (s.Acknowledgment is not null) s = k.Ack(s);
            Kit.Check(s.Decision?.Options.Count == 2 && s.Cards[obligation].AttachedTo is null, "pending overflow");
            var snapshot = e.Checkpoint(s);
            var kept = k.Settle(k.Choose(e.Restore(snapshot), active));
            Kit.Check(kept.Cards[obligation].AttachedTo == purge && kept.Cards[purge].Counters["threat"] == 5 &&
                kept.Zones[Zone.DealtEncounter].Count == 0, "attach to retained scheme");
            var dropped = k.Settle(k.Choose(e.Restore(snapshot), purge));
            Kit.Check(dropped.Zones[Zone.EncounterDiscard].Contains(obligation) &&
                dropped.Zones[Zone.PlayerDiscard].Contains(purge) && dropped.Zones[Zone.DealtEncounter].Count == 1, "failed attachment");
        });

        Test("Player schemes use ordinary payment and stay out of Red Skull's scheme deck", () =>
        {
            var s = k.Start(k.Setup(scenario: "red-skull"), 7);
            var scheme = k.Put(s, "40027", Zone.Hand);
            var resource = k.Put(s, "01088", Zone.Hand);
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, scheme));
            Kit.Check(s.Payment?.Cost == 1, "printed cost");
            s = k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.CancelPayment, s.Player.Id));
            Kit.Check(s.Zones[Zone.Hand].Contains(scheme) && s.Zones[Zone.Hand].Contains(resource), "unspent");
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, scheme));
            s = k.Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, scheme, CardIds: [resource])));
            Kit.Check(s.Cards[scheme].Counters["threat"] == 3 && s.Cards[scheme].Pile is null, "entered outside scheme deck");
            var second = k.Put(s, "40054", Zone.Hand);
            s = Play(s, second);
            s = k.Settle(k.Choose(s, scheme));
            Kit.Check(s.Zones[Zone.PlayerDiscard].Contains(scheme) && s.Cards[scheme].Pile is null, "owner discard");
        });

        tests.Add((step + " Undoing overflow restores the mandatory decision and both player schemes", async () =>
        {
            var s = Start();
            var purge = k.Put(s, "40006", Zone.Hand);
            var guards = k.Put(s, "40054", Zone.Hand);
            s = Play(k.Settle(Play(s, purge)), guards);
            var pending = s.Decision!;
            var session = new SessionCoordinator(e, s);
            var choice = new Command(CommandKind.Choose, s.Player.Id, DecisionId: pending.Id,
                ChoiceId: pending.Options.Single(o => o.Value == guards).Id);
            var result = await session.ExecuteAsync(choice);
            Kit.Check(result.Accepted && result.State.Zones[Zone.PlayerDiscard].Contains(guards), "discard");
            var undo = await session.UndoAsync(s.Player.Id);
            Kit.Check(undo.Accepted && undo.State.Decision is { } restored && restored.Id != pending.Id &&
                restored.Options.Select(o => o.Value).SequenceEqual(pending.Options.Select(o => o.Value)) &&
                undo.State.Zones[Zone.SideSchemes].Contains(guards) && undo.State.Zones[Zone.SideSchemes].Contains(purge), "restored choice");
        }));
    }
}
