using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class AngelChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action body) => tests.Add(("C18.2 " + name, () => { body(); return Task.CompletedTask; }));
        GameState Start(string scenario = "rhino") => k.Start(e.Catalog.FirstSetup((hero, _) => hero == "angel", scenario)!, 11);
        GameState Change(GameState s, string face) => k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id, TargetId: face));
        GameState Play(GameState s, string code, string? target = null)
        {
            k.ClearHand(s);
            var card = k.Put(s, code, Zone.Hand);
            var pay = k.Put(s, "42022", Zone.Hand);
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, card, target));
            return k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, target, CardIds: [pay]));
        }

        Test("Regrowth and voluntary change", () =>
        {
            var s = Start();
            s.Player.Health -= 2;
            s = k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, s.Player.IdentityId));
            Kit.Check(s.Player.Health == 11 && !e.CanUseAbility(s, s.Player.IdentityId) && e.HandSize(s) == 6, "Warren");
            s = Change(s, "42001c");
            Kit.Check(!GameEngine.CanChangeForm(s) && e.HandSize(s) == 5 && e.Acceleration(s) == 1, "Archangel");
            Kit.Check(e.Value(s, s.Player.IdentityId, Stat.Thwart) == 0, "zero THW");
        });

        Test("Metamorphosis restores choice and leaves voluntary change available", () =>
        {
            var s = Play(Start(), "42005");
            var saved = e.Checkpoint(s);
            s = k.Settle(k.Choose(s, "42001c"), useInterrupt: true);
            var replay = k.Settle(k.Choose(e.Restore(saved), "42001c"), useInterrupt: true);
            Kit.Check(e.Checkpoint(s).SequenceEqual(e.Checkpoint(replay)), "replay");
            Kit.Check(s.Villain.Health == 9 && GameEngine.CanChangeForm(s), "3 plus printed cost 2");
            s = Change(s, "42001a");
            Kit.Check(e.Acceleration(s) == 0 && !GameEngine.CanChangeForm(s), "Angel");
            s.MainScheme.Threat = 5;
            s = k.Settle(Play(s, "42006", s.MainScheme.CardId), useInterrupt: true);
            Kit.Check(s.MainScheme.Threat == 1 && s.Zones[Zone.Hand].Count == 1, "independent draw");
            s = k.Settle(Play(s, "42006", s.MainScheme.CardId), useInterrupt: true);
            Kit.Check(s.Zones[Zone.Hand].Count == 0, "once per phase");
        });

        Test("Wings discount preserves printed cost", () =>
        {
            var s = Change(Start(), "42001c");
            var wings = k.Put(s, "42010", Zone.Upgrades);
            s = k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, wings));
            var card = k.Put(s, "42007", Zone.Hand);
            Kit.Check(e.Cost(s, card) == 1, "discount");
            var pay = k.Put(s, "42009", Zone.Hand);
            s.Villain.Status.Tough = 1;
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, card, s.Villain.CardId));
            s = k.Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, s.Villain.CardId, CardIds: [pay])), useInterrupt: true);
            Kit.Check(s.Villain.Health == 5 && e.Cost(s, card) == 3, "piercing plus printed 3");
        });

        Test("Starter, imports, uniqueness and campaign", () =>
        {
            var deck = e.Catalog.Decks["angel-protection"];
            var slots = new Dictionary<string, int>(deck.Cards);
            DeckImportResult Import() => DeckImport.Parse(e.Catalog, System.Text.Json.JsonSerializer.Serialize(new { hero_code = "42001c", slots }));
            Kit.Check(slots.Values.Sum() == 40 && Import().IsValid, "legal starter: " + string.Join(", ", Import().AllErrors));
            slots.Remove("42020");
            slots["33019"] = 1;
            Kit.Check(Import().AllErrors.Any(x => x.Contains("matches the identity")), "Warren ally conflict");
            foreach (var face in new[] { "42001a", "42001b", "42001c" })
            {
                var s = Start();
                if (face != "42001b") s = Change(s, face);
                var ally = k.Put(s, "33019", Zone.Hand);
                Kit.Check(!e.CanPlay(s, ally, out var reason) && reason == "A copy is already in play.", reason);
            }
            var setup = e.Catalog.FirstSetup((hero, _) => hero == "angel", "crossbones")! with { Campaign = new CampaignSetup("rise-of-red-skull", 1) };
            Kit.Check(k.Start(setup, 11).Setup.Identity == "angel", "campaign entry");
        });

        Test("Archangel adds an icon to each main scheme, leaving local tokens in place", () =>
        {
            Dictionary<string, int> Threat(string face)
            {
                var s = Change(Start("tower-defense"), face);
                s.Cards[s.MainScheme.CardId].Counters[GameEngine.SchemeAcceleration] = 1;
                s = k.EndTurn(s);
                while (s.Acknowledgment != null && s.Activation == null) s = k.Ack(s);
                return new[] { s.MainScheme, s.OtherMainScheme! }.ToDictionary(m => s.Cards[m.CardId].DefinitionId, m => m.Threat);
            }
            var normal = Threat("42001a");
            var accelerated = Threat("42001c");
            Kit.Check(normal.Count == 2 && normal.All(pair => accelerated[pair.Key] == pair.Value + 1), "step one icon on both schemes");
        });

        Test("Obligation changes form, repeated reveal adds threat", () =>
        {
            var s = Start();
            var id = k.Put(s, "42024", Zone.EncounterDeck);
            s = k.Settle(e.RevealEncounter(s, id));
            Kit.Check(e.Acceleration(s) == 1 && GameEngine.CanChangeForm(s), "forced change");
            var before = s.MainScheme.Threat;
            s = k.Settle(e.RevealEncounter(s, k.Put(s, "42024", Zone.EncounterDeck)));
            Kit.Check(s.MainScheme.Threat == before + 2, "already Archangel");
        });

        Test("Harpoon discards through an event, only damage taken exhausts", () =>
        {
            foreach (var tough in new[] { 0, 1 })
            {
                var s = Start();
                s.Player.Status.Tough = tough;
                k.Put(s, "42026", Zone.SideSchemes);
                var card = k.Top(s, Zone.PlayerDeck, "42007");
                k.Top(s, Zone.PlayerDeck, "42010");
                var id = k.Put(s, "42025", Zone.EncounterDeck);
                s = k.Settle(e.RevealEncounter(s, id));
                Kit.Check(s.Cards[card].Zone == Zone.PlayerDiscard && s.Player.Health == 9 + 3 * tough, "indirect damage");
                Kit.Check(s.Cards[s.Player.IdentityId].Ready == (tough == 1), "exhaust after damage");
            }
        });

        Test("Payment response returns event and Taunt restricts defenders", () =>
        {
            var s = Change(Start(), "42001a");
            s.MainScheme.Threat = 5;
            var card = k.Put(s, "42006", Zone.Hand);
            var pay = k.Put(s, "42008", Zone.Hand);
            var second = k.Put(s, "42009", Zone.Hand);
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, card, s.MainScheme.CardId));
            s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, s.MainScheme.CardId, CardIds: [pay, second]));
            s = k.Settle(k.Choose(s, "return"));
            Kit.Check(s.Cards[card].Zone == Zone.Hand && s.MainScheme.Threat == 1, "return after resolving");
            k.ClearHand(s);
            var ally = k.Put(s, "42011", Zone.Allies);
            var taunt = k.Put(s, "42016", Zone.Hand);
            var cost = k.Put(s, "42010", Zone.Hand);
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, taunt));
            s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, taunt, CardIds: [cost]));
            Kit.Check(s.Activation != null && !e.Defenders(s).Contains(ally), "other defenders excluded");
            s = k.Settle(s);
            Kit.Check(s.Zones[Zone.Hand].Count == 3, "draw after attack");
        });

        Test("Aerial Agility uses the villain phase limit and suppresses boost text only in Angel", () =>
        {
            foreach (var face in new[] { "42001a", "42001c" })
            {
                var s = Change(Start(), face);
                s.MainScheme.Threat = 4;
                s = k.Settle(Play(s, "42006", s.MainScheme.CardId), useInterrupt: true);
                k.ClearHand(s);
                var card = k.Put(s, "42004", Zone.Hand);
                var pay = k.Put(s, "42009", Zone.Hand);
                k.Top(s, Zone.EncounterDeck, "42028");
                s.Phase = Phase.Villain;
                var hp = s.Villain.Health;
                s = e.ActivateEnemy(s, s.Villain.CardId, true);
                Kit.Check(e.InterruptOptions(s).Contains(card), "agility offered");
                s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, card, DecisionId: s.Window!.Id, CardIds: [pay]));
                s = k.Settle(s, useInterrupt: true);
                if (face == "42001a") Kit.Check(s.Player.Health == 10 && s.Zones[Zone.Hand].Count == 1, "ignore boost and draw");
                else Kit.Check(s.Villain.Health == hp - 2, "printed cost and retaliate");
            }
        });

        Test("Warpath opens a resumable payment during the villain phase", () =>
        {
            var s = Change(Start(), "42001a");
            k.ClearHand(s);
            var ally = k.Put(s, "42013", Zone.Allies);
            s.Cards[ally].Status.Tough = 1;
            var card = k.Put(s, "42006", Zone.Hand);
            var cost = k.Put(s, "42022", Zone.Hand);
            s.MainScheme.Threat = 5;
            s.Phase = Phase.Villain;
            s = k.Settle(e.ActivateEnemy(s, s.Villain.CardId, true), x => x.Decision!.Options[0].Value, defender: ally);
            Kit.Check(s.Payment?.CardId == card && s.Payment.Cost == 2, "pay for the event");
            var saved = e.Checkpoint(s);
            var cancel = k.Settle(k.Apply(e.Restore(saved), new(CommandKind.CancelPayment, s.Player.Id)));
            Kit.Check(cancel.Cards[card].Zone == Zone.Hand && cancel.MainScheme.Threat == 5, "cancel");
            s = k.Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, CardIds: [cost])));
            Kit.Check(s.MainScheme.Threat == 1 && s.Phase == Phase.Villain, "paid outside player phase");
        });

        Test("Preparation cancels a minion and reveals a replacement", () =>
        {
            var s = Change(Start(), "42001a");
            k.ClearHand(s);
            var prep = k.Put(s, "42030", Zone.Upgrades);
            var minion = k.Put(s, "42025", Zone.EncounterDeck);
            var next = k.Top(s, Zone.EncounterDeck, "42026");
            s = k.Settle(e.RevealEncounter(s, minion), useInterrupt: true);
            Kit.Check(s.Cards[minion].Zone == Zone.EncounterDiscard && s.Cards[next].Zone == Zone.SideSchemes, "replace");
            Kit.Check(s.Cards[prep].Zone == Zone.PlayerDiscard && !s.Cards[s.Player.IdentityId].Ready, "costs");
        });

        Test("X-Force Recruit and Flying Formation", () =>
        {
            var s = Start();
            var card = k.Put(s, "42032", Zone.Hand);
            Kit.Check(!e.CanPlay(s, card, out _), "no X-Force in alter ego");
            s = Change(s, "42001a");
            var ally = k.Put(s, "42020", Zone.Allies);
            var hp = e.HitPoints(s, ally);
            s = k.Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, ally)));
            Kit.Check(e.HitPoints(s, ally) == hp + 1 && e.HasTrait(s, ally, "X-Force"), "recruit");
            Exhaust(s, ally);
            Exhaust(s, s.Player.IdentityId);
            var formation = k.Put(s, "42031", Zone.Hand);
            var first = k.Put(s, "42022", Zone.Hand);
            var second = k.Put(s, "42022", Zone.Hand);
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, formation));
            s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, formation, CardIds: [first, second]));
            s = k.Choose(k.Choose(s, ally), s.Player.IdentityId);
            Kit.Check(s.Cards[ally].Ready && s.Cards[s.Player.IdentityId].Ready, "two characters");
        });

        Test("Build alternative decks and require the current team-up characters", () =>
        {
            var heroSets = e.Catalog.Definitions.Values.Where(d => d.Type == "hero").Select(d => d.SetCode).ToHashSet();
            foreach (var aspect in DeckRules.Aspects)
            {
                var slots = DeckRules.Signature(e.Catalog, "angel");
                foreach (var d in e.Catalog.Definitions.Values.Where(d => (d.Aspect == aspect || d.Aspect == "basic") && !heroSets.Contains(d.SetCode) && e.Catalog.Supported.Contains(d.Id) && d.Type == "event").OrderByDescending(d => d.Aspect == aspect).DistinctBy(d => d.Name))
                {
                    if (slots.Values.Sum() >= 40) break;
                    if (DeckRules.TeamUp(d) == null) slots[d.Id] = 1;
                }
                var setup = Start().Setup with { DeckList = new PlayerDeckList("Generated", aspect, slots) };
                Kit.Check(k.Start(setup, 11).Setup.DeckList?.Cards.Count == slots.Count, aspect);
            }
            foreach (var face in new[] { "42001a", "42001c" })
            {
                var s = Change(Start(), face);
                var card = k.Put(s, "42021", Zone.Hand);
                k.Put(s, "42006", Zone.PlayerDiscard);
                Kit.Check(!e.CanPlay(s, card, out _), "missing Psylocke");
                k.Put(s, "42002", Zone.Allies);
                Kit.Check(e.CanPlay(s, card, out _) == (face == "42001a"), "team-up uses current title");
            }
        });

        Test("Psylocke only offers healing while injured", () =>
        {
            foreach (var damage in new[] { 0, 1 })
            {
                var s = Change(Start(), "42001a");
                k.ClearHand(s);
                var ally = k.Put(s, "42002", Zone.Allies);
                s.Cards[ally].Damage = damage;
                s = k.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, ally, s.Villain.CardId));
                Kit.Check((s.Decision?.Options.Any(o => o.Value == "heal") == true) == (damage == 1), "heal eligibility");
                if (damage > 0) s = k.Choose(s, "heal");
                s = k.Settle(s);
                Kit.Check(s.Cards[ally].Damage == 1, "consequential damage after response");
            }
        });
    }
}
