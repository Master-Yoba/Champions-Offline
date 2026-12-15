using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// She-Hulk identity and signature cards (C1). Rulings cite the Rules Reference v1.8 where relevant.
static class SheHulkChecks
{
    public static readonly GameSetup Setup = new("she-hulk", "she-hulk-aggression-core", "rhino", "standard", ["bomb_scare"]);

    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var kit = new Kit(e);
        void Check(bool ok, string message) => Kit.Check(ok, message);
        void Test(string name, Action run) => tests.Add((name, () => { run(); return Task.CompletedTask; }));
        // Flipping to She-Hulk offers her own response; the helper passes it.
        GameState Start(bool hero = false) { var s = kit.Start(Setup, 7, hero); if (s.Window is not null) s = kit.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: s.Window.Id)); kit.ClearHand(s); return s; }
        GameState Play(GameState s, string card, List<string>? pay = null, string? target = null)
        {
            s = kit.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, card, target));
            return s.Payment is null ? s : kit.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, target, CardIds: pay ?? []));
        }
        List<string> Options(GameState s) => e.WindowOptions(s).Select(o => s.Cards[o.CardId].DefinitionId).ToList();
        GameState Use(GameState s, string card, List<string>? pay = null) =>
            kit.Apply(s, new(CommandKind.Interrupt, s.Player.Id, card, DecisionId: s.Window!.Id, CardIds: pay ?? []));
        GameState Pass(GameState s) => kit.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: s.Window!.Id));
        GameState Target(GameState s, string id) => kit.Apply(s, new(CommandKind.Choose, s.Player.Id, DecisionId: s.Decision!.Id, ChoiceId: s.Decision.Options.Single(o => o.Value == id).Id));

        Test("C1 She-Hulk setup uses her printed identity values", () =>
        {
            var s = e.Create("she-hulk", 3, setup: Setup);
            Check(s.Player.MaxHealth == 15 && s.Zones[Zone.Hand].Count == 6 && e.Definition(s, s.Player.IdentityId).Name == "Jennifer Walters", "Alter-ego setup");
            Check(e.Value(s, s.Player.IdentityId, Stat.Recovery) == 5, "Jennifer Walters REC 5");
            s = kit.Apply(kit.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [])), new(CommandKind.ChangeForm, s.Player.Id));
            if (s.Window is not null) s = Pass(s);
            Check(e.Value(s, s.Player.IdentityId, Stat.Attack) == 3 && e.Value(s, s.Player.IdentityId, Stat.Defense) == 2 && e.HandSize(s) == 4, "She-Hulk ATK 3, DEF 2, hand size 4");
            var (player, encounter, nemesis) = e.Catalog.Recipes(Setup);
            Check(player.Values.Sum() == 40 && encounter.ContainsKey("01160") && nemesis.Keys.Order().SequenceEqual(["01161", "01162", "01163", "01164"]), "Deck, obligation and nemesis set");
        });

        Test("C1 Do You Even Lift? responds to changing into She-Hulk, not to Jennifer Walters", () =>
        {
            var s = Start(); s = kit.Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
            Check(Options(s).SequenceEqual(["01019a"]), "She-Hulk response offered after flipping to hero");
            var hp = s.Villain.Health;
            s = Use(s, s.Player.IdentityId); s = Target(s, s.Villain.CardId);
            Check(s.Villain.Health == hp - 2 && s.Window is null, "2 damage dealt");
            s = kit.EndTurn(s); s = kit.Settle(s);
            if (s.Phase == Phase.Player && s.Player.Form == Form.Hero) { s = kit.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)); Check(s.Window is null, "No response when changing to Jennifer Walters"); }
            var passed = Start(); passed = Pass(kit.Apply(passed, new(CommandKind.ChangeForm, passed.Player.Id)));
            Check(passed.Villain.Health == passed.Villain.MaxHealth, "Passing deals no damage");
        });

        Test("C1 I Object! prevents 1 threat once per round", () =>
        {
            var s = Start();
            s = e.BeginThreat(s, s.MainScheme.CardId, 3);
            Check(Options(s).SequenceEqual(["01019b"]), "Jennifer Walters interrupt offered");
            s = Use(s, s.Player.IdentityId);
            Check(s.Window is null && s.MainScheme.Threat == 2, "1 of 3 threat prevented");
            s = e.BeginThreat(s, s.MainScheme.CardId, 2);
            Check(s.Window is null && s.MainScheme.Threat == 4, "Limit once per round");
        });

        Test("C1 Hellcat returns to hand even when exhausted, leaving play cleanly", () =>
        {
            var s = Start(); var hellcat = kit.Put(s, "01020", Zone.Hand); var pay = new[] { kit.Put(s, "01090", Zone.Hand), kit.Put(s, "01089", Zone.Hand) }.ToList();
            s = Play(s, hellcat, pay); s.MainScheme.Threat = 3;
            s = kit.Apply(s, new(CommandKind.AllyThwart, s.Player.Id, hellcat, s.MainScheme.CardId));
            s = kit.Settle(s);
            Check(!s.Cards[hellcat].Ready && s.Cards[hellcat].Damage == 1, "Thwarted with consequential damage");
            s = kit.Apply(s, new(CommandKind.UseAbility, s.Player.Id, hellcat));
            Check(s.Zones[Zone.Hand].Contains(hellcat) && s.Cards[hellcat].Damage == 0 && s.Cards[hellcat].Ready, "Back in hand, reset");
        });

        Test("C1 Gamma Slam deals damage equal to damage sustained, at most 15", () =>
        {
            var s = Start(true); s.Player.Health = 9;
            var slam = kit.Put(s, "01021", Zone.Hand); var pay = Enumerable.Range(0, 4).Select(_ => kit.Put(s, "01088", Zone.Hand)).ToList();
            var hp = s.Villain.Health; s = Play(s, slam, pay, s.Villain.CardId); s = kit.Settle(s);
            Check(s.Villain.Health == hp - 6, "6 damage from 6 sustained");
            s = Start(true); s.Player.MaxHealth = 20; s.Player.Health = 1; s.Villain.Health = s.Villain.MaxHealth = 30;
            slam = kit.Put(s, "01021", Zone.Hand); pay = Enumerable.Range(0, 4).Select(_ => kit.Put(s, "01088", Zone.Hand)).ToList();
            s = kit.Settle(Play(s, slam, pay, s.Villain.CardId));
            Check(s.Villain.Health == 15, "19 sustained is capped at 15 damage");
        });

        Test("C1 Ground Stomp deals 1 damage to each enemy without attacking", () =>
        {
            var s = Start(true); var merc = kit.Put(s, "01101", Zone.Minions); var sandman = kit.Put(s, "01102", Zone.Minions); s.Cards[sandman].Status.Tough = 1;
            var stomp = kit.Put(s, "01022", Zone.Hand); var pay = new[] { kit.Put(s, "01090", Zone.Hand), kit.Put(s, "01089", Zone.Hand) }.ToList();
            var hp = s.Villain.Health; s = kit.Settle(Play(s, stomp, pay));
            Check(s.Villain.Health == hp - 1 && s.Cards[merc].Damage == 1 && s.Cards[sandman].Damage == 0 && s.Cards[sandman].Status.Tough == 0, "Villain and guard minion damaged; tough prevents Sandman's");
        });

        Test("C1 Legal Practice discards chosen cards as its cost and removes that much threat", () =>
        {
            var s = Start(); s.MainScheme.Threat = 5;
            var practice = kit.Put(s, "01023", Zone.Hand); var cards = Enumerable.Range(0, 4).Select(_ => kit.Put(s, "01088", Zone.Hand)).ToList();
            s = Play(s, practice);
            var d = s.Decision!; Check(d.MinSelections == 1 && d.MaxSelections == 4 && d.Options.Count == 4, "Up to 5 (here 4) hand cards");
            kit.Reject(s, new(CommandKind.Choose, s.Player.Id, DecisionId: d.Id, ChoiceId: d.Options[0].Id + "," + d.Options[0].Id));
            s = kit.Apply(s, new(CommandKind.Choose, s.Player.Id, DecisionId: d.Id, ChoiceId: string.Join(",", d.Options.Take(3).Select(o => o.Id))));
            s = kit.Settle(s, choose: x => x.MainScheme.CardId);
            Check(s.MainScheme.Threat == 2 && s.Zones[Zone.Hand].Count == 1 && cards.Take(3).All(c => s.Zones[Zone.PlayerDiscard].Contains(c)), "3 discarded, 3 threat removed");
            var confused = Start(); confused.MainScheme.Threat = 5; confused.Player.Status.Confused = 1;
            practice = kit.Put(confused, "01023", Zone.Hand); kit.Put(confused, "01088", Zone.Hand); kit.Put(confused, "01088", Zone.Hand);
            confused = Play(confused, practice);
            confused = kit.Apply(confused, new(CommandKind.Choose, confused.Player.Id, DecisionId: confused.Decision!.Id, ChoiceId: string.Join(",", confused.Decision.Options.Select(o => o.Id))));
            Check(confused.MainScheme.Threat == 5 && confused.Player.Status.Confused == 0 && confused.Zones[Zone.Hand].Count == 0, "Confused: cost paid, thwart replaced");
            var hero = Start(true); var inHero = kit.Put(hero, "01023", Zone.Hand);
            Check(!e.CanPlay(hero, inHero, out var reason) && reason == "Alter-ego form required.", "Alter-Ego Action only");
        });

        Test("C1 One-Two Punch readies She-Hulk after a basic attack only", () =>
        {
            var s = Start(true); var punch = kit.Put(s, "01024", Zone.Hand); var pay = kit.Put(s, "01090", Zone.Hand);
            Check(!e.CanPlay(s, punch, out _), "A response is not played on its own");
            s = kit.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId));
            Check(Options(s).SequenceEqual(["01024"]), "Offered after the basic attack");
            s = Use(s, punch, [pay]);
            Check(s.Cards[s.Player.IdentityId].Ready && s.Zones[Zone.PlayerDiscard].Contains(punch) && s.Window is null, "She-Hulk readied, card paid and discarded");
            var evt = Start(true); var punch2 = kit.Put(evt, "01024", Zone.Hand); kit.Put(evt, "01090", Zone.Hand);
            var haymaker = kit.Put(evt, "01087", Zone.Hand); var pay2 = Enumerable.Range(0, 2).Select(_ => kit.Put(evt, "01088", Zone.Hand)).ToList();
            evt = kit.Apply(evt, new(CommandKind.Attack, evt.Player.Id, TargetId: evt.Villain.CardId)); evt = Pass(evt);
            var health = evt.Villain.Health; evt = Play(evt, haymaker, pay2, evt.Villain.CardId);
            // Step every pause the event leaves (none, today): no window may offer One-Two Punch, still in hand and payable.
            for (var n = 0; n < 50 && (evt.Window is not null || evt.Acknowledgment is not null || evt.Decision is not null); n++)
            {
                if (evt.Acknowledgment is not null) evt = kit.Ack(evt);
                else if (evt.Window is not null) { Check(!Options(evt).Contains("01024"), "Not offered after an event attack"); evt = Pass(evt); }
                else evt = kit.Choose(evt, evt.Decision!.Options.FirstOrDefault(o => o.Value == "pass")?.Value ?? evt.Decision.Options[0].Value);
            }
            Check(evt.Villain.Health == health - 3 && evt.Zones[Zone.Hand].Contains(punch2) && !evt.Cards[evt.Player.IdentityId].Ready, "Haymaker resolved; One-Two Punch unused, She-Hulk still exhausted");
        });

        Test("C1 Split Personality flips without using the form change and draws to printed hand size", () =>
        {
            var s = Start(true); var split = kit.Put(s, "01025", Zone.Hand); var pay = Enumerable.Range(0, 3).Select(_ => kit.Put(s, "01088", Zone.Hand)).ToList();
            var used = s.TurnUses.GetValueOrDefault("change-form");
            s = kit.Settle(Play(s, split, pay));
            Check(s.Player.Form == Form.AlterEgo && s.Zones[Zone.Hand].Count == 6 && s.Window is null, "Jennifer Walters with 6 cards, no She-Hulk response");
            Check(s.TurnUses.GetValueOrDefault("change-form") == used, "Does not use the turn's form change");
            var back = Start(); split = kit.Put(back, "01025", Zone.Hand); pay = Enumerable.Range(0, 3).Select(_ => kit.Put(back, "01088", Zone.Hand)).ToList();
            back = Play(back, split, pay);
            Check(back.Player.Form == Form.Hero && back.Zones[Zone.Hand].Count == 4 && Options(back).SequenceEqual(["01019a"]), "She-Hulk with 4 cards, then her response");
        });

        Test("C1 Superhuman Law Division spends a mental resource and exhausts to remove 2 threat", () =>
        {
            var s = Start(); s.MainScheme.Threat = 4;
            var sld = kit.Put(s, "01026", Zone.Hand); s = Play(s, sld, [kit.Put(s, "01090", Zone.Hand)]);
            var physical = kit.Put(s, "01090", Zone.Hand); var mental = kit.Put(s, "01089", Zone.Hand);
            s = kit.Apply(s, new(CommandKind.UseAbility, s.Player.Id, sld));
            Check(s.Payment is { Ability: true, Required: "Mental" }, "Ability payment requires mental");
            kit.Reject(s, new(CommandKind.PlayCard, s.Player.Id, sld, CardIds: [physical]));
            s = kit.Settle(kit.Apply(s, new(CommandKind.PlayCard, s.Player.Id, sld, CardIds: [mental])), choose: x => x.MainScheme.CardId);
            Check(s.MainScheme.Threat == 2 && !s.Cards[sld].Ready && s.Zones[Zone.Supports].Contains(sld), "2 threat removed; exhausted, stays in play");
            Check(!e.CanUseAbility(s, sld), "Exhausted");
        });

        Test("C1 Focused Rage costs 1 damage, which a tough status card makes unpayable", () =>
        {
            var s = Start(true); var rage = kit.Put(s, "01027", Zone.Upgrades);
            var hand = s.Zones[Zone.Hand].Count;
            s = kit.Apply(s, new(CommandKind.UseAbility, s.Player.Id, rage));
            Check(s.Player.Health == 14 && s.Zones[Zone.Hand].Count == hand + 1 && !s.Cards[rage].Ready, "Took 1 damage, drew 1");
            var tough = Start(true); rage = kit.Put(tough, "01027", Zone.Upgrades); tough.Player.Status.Tough = 1;
            Check(!e.CanUseAbility(tough, rage), "Tough prevents paying the cost");
        });

        Test("C1 Superhuman Strength adds 2 ATK and stuns the attacked enemy once", () =>
        {
            var s = Start(true); var strength = kit.Put(s, "01028", Zone.Upgrades);
            Check(e.Value(s, s.Player.IdentityId, Stat.Attack) == 5, "ATK 3 + 2");
            var hp = s.Villain.Health; s = kit.Settle(kit.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)));
            Check(s.Villain.Health == hp - 5 && s.Villain.Status.Stunned == 1 && s.Zones[Zone.PlayerDiscard].Contains(strength), "5 damage, villain stunned, upgrade discarded");
            var stunned = Start(true); strength = kit.Put(stunned, "01028", Zone.Upgrades); stunned.Villain.Status.Stunned = 1;
            stunned = kit.Settle(kit.Apply(stunned, new(CommandKind.Attack, stunned.Player.Id, TargetId: stunned.Villain.CardId)));
            Check(stunned.Zones[Zone.Upgrades].Contains(strength), "Already stunned: it does not resolve (Rules Reference FAQ)");
            var minion = Start(true); strength = kit.Put(minion, "01028", Zone.Upgrades); var merc = kit.Put(minion, "01101", Zone.Minions);
            minion = kit.Settle(kit.Apply(minion, new(CommandKind.Attack, minion.Player.Id, TargetId: merc)));
            Check(minion.Zones[Zone.Upgrades].Contains(strength) && minion.Zones[Zone.EncounterDiscard].Contains(merc), "Defeated minion: nothing to stun, upgrade kept");
        });
    }
}
