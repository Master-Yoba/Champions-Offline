using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class DominoChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action body) => tests.Add(("C17.3 " + name, () => { body(); return Task.CompletedTask; }));
        GameState Start(bool hero = true) => k.Start(k.Setup("domino", "rhino"), 7, hero);
        GameState Use(GameState s, string source) => k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, source));

        Test("Neena and Domino swap once each without triggering discard responses", () =>
        {
            var s = Start(false);
            var id = s.Player.IdentityId;
            var hand = k.Put(s, "40060", Zone.Hand);
            var discard = k.Put(s, "40043", Zone.PlayerDiscard);
            s = k.Choose(Use(s, id), hand);
            Kit.Check(s.Zones[Zone.PlayerDiscard].Last() == hand && s.Zones[Zone.Hand].Contains(discard) && s.Decision == null, "Neena swap");
            k.Reject(s, new(CommandKind.UseAbility, s.Player.Id, id));
            s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
            var first = s.Zones[Zone.PlayerDeck][0];
            s = k.Choose(Use(s, id), discard);
            Kit.Check(s.Zones[Zone.PlayerDeck][0] == discard && s.Zones[Zone.Hand].Contains(first), "Domino swap");
            k.Reject(s, new(CommandKind.UseAbility, s.Player.Id, id));
        });

        Test("Diamondback resolves at one HP and only Domino doubles printed wild icons on discard", () =>
        {
            foreach (var hero in new[] { false, true })
            {
                var s = Start(hero);
                var card = k.Top(s, Zone.PlayerDeck, "40039");
                var ally = k.Put(s, "40038", Zone.Allies);
                s.Cards[ally].Damage = e.HitPoints(s, ally) - 1;
                Kit.Check(e.ResourceValue(s, card, k.Find(s, "40040")) == 1, "ordinary resource");
                var hp = s.Villain.Health;
                s = k.Settle(Use(s, ally));
                Kit.Check(s.Cards[ally].Zone == Zone.PlayerDiscard && s.Cards[card].Zone == Zone.PlayerDiscard &&
                    s.Villain.Health == hp - (hero ? 2 : 1), "Diamondback FAQ");
            }
        });

        Test("Jackpot resets with the last card without another shuffle or a stale choice", () =>
        {
            var s = Start();
            var ally = k.Put(s, "40038", Zone.Allies);
            var jackpot = k.Top(s, Zone.PlayerDeck, "40043");
            foreach (var card in s.Zones[Zone.PlayerDeck].Skip(1).ToArray()) Move(s, card, Zone.PlayerDiscard);
            var before = s.Zones[Zone.DealtEncounter].Count;
            s = Use(s, ally);
            Kit.Check(s.Cards[jackpot].Zone == Zone.PlayerDeck && s.Decision == null &&
                s.Zones[Zone.DealtEncounter].Count == before + 1, "last card timing");
        });

        Test("Top-deck discard responses move the discarded instance to its destination", () =>
        {
            foreach (var (code, destination) in new[] { ("40043", Zone.PlayerDeck), ("40057", Zone.Allies), ("40060", Zone.Hand) })
            {
                var s = Start();
                var ally = k.Put(s, "40038", Zone.Allies);
                var card = k.Top(s, Zone.PlayerDeck, code);
                s = Use(s, ally);
                s = k.Settle(e.Restore(e.Checkpoint(s)), g => g.Decision?.Options.FirstOrDefault(o => o.Value == "recover")?.Value);
                Kit.Check(s.Cards[card].Zone == destination, code + " after discard");
            }
        });
        Test("Team Investigation scales by starting seats and accepts Alliance payments only from active players", () =>
        {
            var s = k.Start(k.Setup("domino", "rhino") with { Seats = [new("hulk", "hulk-aggression")] }, 7);
            while (s.Phase == Phase.Mulligan)
                s = k.Settle(k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [])));
            s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
            var team = k.Put(s, "40053", Zone.Hand);
            var side = k.Put(s, "01108", Zone.SideSchemes);
            s.Cards[side].Counters["threat"] = 8;
            var mine = k.Put(s, "40062", Zone.Hand);
            var theirs = AsPlayer(s, 1, () => k.Put(s, "01089", Zone.Hand));
            Kit.Check(e.Cost(s, team) == 4 && e.AllianceHelpers(s, team).Contains(1), "starting cost and helper");
            var eliminated = e.Restore(e.Checkpoint(s));
            eliminated.Players[1].Eliminated = true;
            Kit.Check(e.Cost(eliminated, team) == 4 && !e.AllianceHelpers(eliminated, team).Contains(1), "elimination");
            eliminated.LastingEffects.Add(new(LastingKind.CostReduction, team, 1, Expiry.NextPaidCard));
            Kit.Check(e.Cost(eliminated, team) == 3, "apply discount once");
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, team));
            k.Reject(s, new(CommandKind.PlayCard, s.Player.Id, team, side, CardIds: [mine]));
            s = k.Apply(s, new(CommandKind.CancelPayment, s.Player.Id));
            Kit.Check(s.Cards[mine].Zone == Zone.Hand && s.Cards[theirs].Zone == Zone.Hand, "cancel");
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, team));
            s = k.Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, team, side, CardIds: [mine, theirs])));
            Kit.Check(s.Cards[side].Counters["threat"] == 2 && s.Cards[theirs].Zone == Zone.PlayerDiscard, "shared cost and scaled removal");
        });

        Test("Topaz attaches Feedback and it damages Domino only after her swap", () =>
        {
            var s = Start();
            var card = k.Put(s, "40066", Zone.EncounterDeck);
            s = k.Settle(e.RevealEncounter(s, card));
            var feedback = s.Zones[Zone.Attachments].Single(c => s.Cards[c].DefinitionId == "40069");
            Kit.Check(s.Cards[feedback].AttachedTo == s.Player.IdentityId, "attachment host");
            var before = s.Player.Health;
            s = Use(s, s.Player.IdentityId);
            Kit.Check(s.Player.Health == before, "swap pending");
            s = k.Settle(k.Choose(s, s.Zones[Zone.Hand][0]));
            Kit.Check(s.Player.Health == before - 1, "after swap");
        });
        tests.Add(("C17.3 Undo and replay Jackpot's shuffle restores deck order and random state", async () =>
        {
            var s = Start();
            var ally = k.Put(s, "40038", Zone.Allies);
            var card = k.Top(s, Zone.PlayerDeck, "40043");
            s = Use(s, ally);
            var session = new SessionCoordinator(e, s);
            Command Recover(GameState g) => new(CommandKind.Choose, g.Player.Id, DecisionId: g.Decision!.Id,
                ChoiceId: g.Decision.Options.Single(o => o.Value == "recover").Id);
            var first = await session.ExecuteAsync(Recover(s));
            Kit.Check(first.Accepted && first.State.Cards[card].Zone == Zone.PlayerDeck, "shuffle");
            var undone = await session.UndoAsync(s.Player.Id);
            Kit.Check(undone.Accepted && undone.State.Cards[card].Zone == Zone.PlayerDiscard &&
                undone.State.Random.State == s.Random.State && undone.State.Zones[Zone.PlayerDeck].SequenceEqual(s.Zones[Zone.PlayerDeck]), "undo");
            var again = await session.ExecuteAsync(Recover(undone.State));
            Kit.Check(again.Accepted && again.State.Random.State == first.State.Random.State &&
                again.State.Zones[Zone.PlayerDeck].SequenceEqual(first.State.Zones[Zone.PlayerDeck]), "replay");
        }));
    }
}
