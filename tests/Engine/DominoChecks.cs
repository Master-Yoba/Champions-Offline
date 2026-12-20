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

        Test("The Posse readies healthy characters and heals damaged characters", () =>
        {
            var s = Start();
            var eventId = k.Put(s, "40058", Zone.Hand);
            var payment = k.Put(s, "40061", Zone.Hand);
            var healthy = k.Put(s, "40038", Zone.Allies);
            var injured = k.Put(s, "40039", Zone.Allies);
            s.Cards[injured].Damage = 1;
            foreach (var c in new[] { healthy, injured, s.Player.IdentityId }) Exhaust(s, c);
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, eventId));
            s = k.Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, eventId, CardIds: [payment])));
            Kit.Check(s.Cards[healthy].Ready && s.Cards[injured].Ready && s.Cards[s.Player.IdentityId].Ready, "Ready each character");
            Kit.Check(s.Cards[injured].Damage == 0 && s.Player.Health == s.Player.MaxHealth, "Heal only existing damage");
        });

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

        Test("A paid Plasma Rifle triggers Feedback only on resolution", () =>
        {
            var s = k.Start(k.Setup("cable", "rhino"), 7, hero: true);
            var rifle = k.Put(s, "40011", Zone.Upgrades);
            var feedback = k.Put(s, "40069", Zone.Attachments);
            s.Cards[feedback].AttachedTo = s.Player.IdentityId;
            k.Put(s, "40054", Zone.VictoryDisplay);
            var energy = k.Put(s, "01088", Zone.Hand);
            var before = s.Player.Health;
            var villain = s.Villain.Health;
            s = Use(s, rifle);
            Kit.Check(s.Payment != null && s.Player.Health == before, "opening payment");
            s = k.Apply(s, new(CommandKind.CancelPayment, s.Player.Id));
            Kit.Check(s.Player.Health == before && s.Cards[rifle].Ready, "cancelled payment");
            s = e.Restore(e.Checkpoint(Use(s, rifle)));
            s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, rifle, CardIds: [energy]));
            if (s.Decision != null) Kit.Check(s.Player.Health == before, "target still pending");
            s = k.Settle(s);
            Kit.Check(s.Villain.Health == villain - 1 && !s.Cards[rifle].Ready, "paid attack");
            Kit.Check(s.Player.Health == before - 1, "Feedback damages Cable exactly once");
        });

        Test("Probability Field boosts Neena's recovery only when used", () =>
        {
            var s = Start(false);
            s.Player.Health = 1;
            var rec = e.Value(s, s.Player.IdentityId, Stat.Recovery);
            var field = k.Put(s, "40049", Zone.Upgrades);
            var top = k.Top(s, Zone.PlayerDeck, "01088");
            s = k.Apply(s, new(CommandKind.Recover, s.Player.Id));
            Kit.Check(e.InterruptOptions(s).Contains(field) && s.Player.Health == 1, "recovery interrupt");
            var checkpoint = e.Checkpoint(s);
            var pass = k.Settle(e.Restore(checkpoint));
            Kit.Check(pass.Player.Health == 1 + rec && pass.Zones[Zone.PlayerDeck][0] == top, "pass without discard");
            GameState Boost(GameState g) => k.Settle(k.Apply(g, new(CommandKind.Interrupt, g.Player.Id, field, DecisionId: g.Window!.Id)));
            var boosted = Boost(s);
            Kit.Check(boosted.Player.Health == 1 + rec + 2 && boosted.Zones[Zone.PlayerDiscard].Contains(top), "two printed icons");
            Kit.Check(e.Checkpoint(boosted) == e.Checkpoint(Boost(e.Restore(checkpoint))), "replay recovery");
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

        Test("Painted Lady does not self-trigger from discard, Lucky and Good defends, Good Workout respects Guard, and empty decks gate luck abilities", () =>
        {
            var s = Start(hero: true);
            var lady = k.Top(s, Zone.PlayerDeck, "40045");
            var ally = k.Put(s, "40038", Zone.Allies);
            s = k.Settle(Use(s, ally));
            Kit.Check(s.Cards[lady].Zone == Zone.PlayerDiscard && s.Cards[lady].AttachedTo is null, "Painted Lady stays in discard");

            s = Start(hero: true);
            var lucky = k.Put(s, "40047", Zone.Upgrades);
            k.Top(s, Zone.EncounterDeck, "01105");
            foreach (var c in s.Zones[Zone.Hand].ToArray()) Operations.Move(s, c, Zone.PlayerDeck);
            s = k.Apply(s, new(CommandKind.EndTurn, s.Player.Id));
            if (s.Phase == Phase.Discard) s = k.Apply(s, new(CommandKind.ConfirmDiscard, s.Player.Id, CardIds: []));
            while (s.Phase == Phase.VillainBoundary || s.Acknowledgment is not null)
                s = k.Apply(s, new(CommandKind.Acknowledge, s.Player.Id, DecisionId: s.Acknowledgment?.Id));
            s = k.Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: "none", DecisionId: s.Activation!.Id));
            Kit.Check(e.InterruptOptions(s).Contains(lucky), "Lucky and Good offered");
            s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, lucky, DecisionId: s.Window!.Id));
            Kit.Check(s.Activation?.DefenderId == s.Player.IdentityId, "Lucky and Good marks Domino as defending");

            s = Start(hero: true);
            var guard = k.Put(s, "01101", Zone.Minions);
            s.Cards[guard].Status.Tough = 1;
            var workout = k.Put(s, "40040", Zone.Hand);
            var pay = k.Put(s, "40043", Zone.Hand);
            k.Top(s, Zone.PlayerDeck, "01088");
            var villainHp = s.Villain.Health;
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, workout));
            s = k.Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, workout, guard, CardIds: [pay])));
            Kit.Check(s.Zones[Zone.Minions].Contains(guard) && s.Cards[guard].Damage == 2 && s.Villain.Health == villainHp, "Good Workout bonus damage respects Guard");

            s = Start(hero: true);
            var field = k.Put(s, "40049", Zone.Upgrades);
            var bear = k.Put(s, "40056", Zone.Allies);
            foreach (var c in s.Zones[Zone.PlayerDeck].ToArray()) Operations.Move(s, c, Zone.PlayerDiscard);
            Kit.Check(!e.CanUseAbility(s, bear), "Atlas Bear requires a non-empty deck");
            s = k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId));
            Kit.Check(s.Window is null || !e.InterruptOptions(s).Contains(field), "Probability Field requires a non-empty deck");
        });
    }
}
