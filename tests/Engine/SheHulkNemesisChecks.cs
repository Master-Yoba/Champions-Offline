using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// She-Hulk's obligation and nemesis set (C1).
static class SheHulkNemesisChecks
{
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var kit = new Kit(e);
        void Check(bool ok, string message) => Kit.Check(ok, message);
        void Test(string name, Action run) => tests.Add((name, () => { run(); return Task.CompletedTask; }));
        GameState Start(bool hero = true) { var s = kit.Start(SheHulkChecks.Setup, 13, hero); if (s.Window is not null) s = kit.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: s.Window.Id)); s.MainScheme.Limit = 100; return s; }

        Test("C1 Titania's attack equals her remaining hit points; Genetically Enhanced adds 3", () =>
        {
            var s = Start(); var titania = kit.Put(s, "01162", Zone.Minions);
            Check(e.Value(s, titania, Stat.Attack) == 6 && e.HitPoints(s, titania) == 6, "X = 6 of 6");
            s.Cards[titania].Damage = 2;
            Check(e.Value(s, titania, Stat.Attack) == 4, "X follows damage");
            var merc = kit.Put(s, "01101", Zone.Minions);
            s = kit.Settle(e.RevealEncounter(s, kit.Find(s, "01163")));
            var enhanced = kit.Find(s, "01163");
            Check(s.Cards[enhanced].AttachedTo == titania && e.HitPoints(s, titania) == 9 && e.Value(s, titania, Stat.Attack) == 7, "Attached to the highest printed hit points (+3 HP raises X)");
            Check(e.HitPoints(s, merc) == 3, "Only the attached minion");
            var none = Start(); var card = kit.Find(none, "01163");
            none = kit.Settle(e.RevealEncounter(none, card));
            Check(none.Zones[Zone.EncounterDiscard].Contains(card), "No minions: surge, discarded");
        });

        Test("C1 Titania's Fury makes Titania attack, or heals her and surges if she did not attack", () =>
        {
            var s = Start(); var titania = kit.Put(s, "01162", Zone.Minions); s.Cards[titania].Damage = 1;
            var hp = s.Player.Health;
            s = kit.Settle(e.RevealEncounter(s, kit.Find(s, "01164")));
            Check(hp - s.Player.Health == 5 && s.Cards[titania].Damage == 1, "Undefended attack for her remaining 5 hit points; no heal");
            var alter = Start(false); titania = kit.Put(alter, "01162", Zone.Minions); alter.Cards[titania].Damage = 3;
            alter = kit.Settle(e.RevealEncounter(alter, kit.Find(alter, "01164")));
            Check(alter.Cards[titania].Damage == 0, "Alter-ego: no attack, Titania healed (the surge reveal is random)");
            var stunned = Start(); titania = kit.Put(stunned, "01162", Zone.Minions); stunned.Cards[titania].Status.Stunned = 1; stunned.Cards[titania].Damage = 2;
            stunned = kit.Settle(e.RevealEncounter(stunned, kit.Find(stunned, "01164")));
            Check(stunned.Cards[titania].Status.Stunned == 0 && stunned.Cards[titania].Damage == 0, "Stunned: stun removed instead of attacking, healed");
            var absent = Start(); var fury = kit.Find(absent, "01164");
            absent = kit.Settle(e.RevealEncounter(absent, fury));
            Check(absent.Zones[Zone.EncounterDiscard].Contains(fury), "Not in play: surge, discarded");
        });

        Test("C1 Titania's Fury as a boost gives the villain one more boost card", () =>
        {
            var s = Start(); kit.ClearHand(s);
            var fury = kit.Top(s, Zone.EncounterDeck, "01164"); var next = s.Zones[Zone.EncounterDeck][1];
            s = e.ActivateEnemy(s, s.Villain.CardId, attack: true);
            s = kit.Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: "none", DecisionId: s.Activation!.Id));
            Check(s.Activation!.BoostIds.SequenceEqual([fury, next]), "Second boost card dealt and revealed");
            var expected = 2 + e.Definition(s, fury).Boost + e.Definition(s, next).Boost;
            Check(s.Activation.Amount == expected, "Both boost cards add their icons");
            s = kit.Settle(s);
            Check(s.Zones[Zone.EncounterDiscard].Contains(fury) && s.Zones[Zone.EncounterDiscard].Contains(next), "Both discarded after the attack");
        });

        Test("C1 Legal Work: flip, then exhaust to remove it or give the main scheme an acceleration token", () =>
        {
            var s = Start(); var work = kit.Find(s, "01160");
            s = e.RevealEncounter(s, work); while (s.Acknowledgment is not null) s = kit.Ack(s);
            Check(s.Decision!.Prompt == "Legal Work: you may flip to alter-ego form." && s.Decision.Options.Any(o => o.Label == "Flip to Jennifer Walters"), "Optional flip");
            s = kit.Choose(s, "flip");
            Check(s.Player.Form == Form.AlterEgo && s.Decision!.Options.Select(o => o.Label).SequenceEqual(["Exhaust Jennifer Walters and remove Legal Work", "Give the main scheme 1 acceleration token"]), "Both branches when Jennifer Walters is ready");
            s = kit.Settle(kit.Choose(s, "remove"));
            Check(s.Zones[Zone.Removed].Contains(work) && !s.Cards[s.Player.IdentityId].Ready, "Removed; Jennifer exhausted");
            var token = Start(); work = kit.Find(token, "01160");
            token = e.RevealEncounter(token, work); while (token.Acknowledgment is not null) token = kit.Ack(token);
            token = kit.Settle(kit.Choose(kit.Choose(token, "stay"), "discard"));
            Check(token.Counters.GetValueOrDefault("acceleration") == 1 && token.Zones[Zone.EncounterDiscard].Contains(work), "Acceleration token; obligation discarded");
        });

        Test("C1 Shadow of the Past brings in Titania and Personal Challenge, without a Quickstrike", () =>
        {
            var s = Start(); var shadow = kit.Find(s, "01190");
            s = kit.Settle(e.RevealEncounter(s, shadow));
            var titania = kit.Find(s, "01162"); var challenge = kit.Find(s, "01161");
            Check(s.Zones[Zone.Minions].Contains(titania) && s.Zones[Zone.SideSchemes].Contains(challenge), "Nemesis minion and side scheme in play");
            Check(s.Cards[challenge].Counters["threat"] == 4 && s.Player.Health == 15, "3 + 1 per player threat; Titania did not attack");
            Check(s.Zones[Zone.SetAside].All(id => e.Definition(s, id).SetCode != "she_hulk_nemesis"), "Rest of the nemesis set shuffled in");
        });
    }
}
