using MarvelChampions.Local.Engine;

static class CivilWarInteractions
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        void Test(string name, Action run) => tests.Add(("C24.6 " + name, () => { run(); return Task.CompletedTask; }));
        var k = new Kit(e);
        GameState Interrupt(GameState s, string source) =>
            k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.Interrupt, s.Player.Id, source, DecisionId: s.Window!.Id));
        Test("two Puncture Wounds on a defeated Draugr Buddy", () =>
        {
            var setup = GameSetup.Default with { Identity = "x23", Deck = "x23-aggression",
                Scenario = "god-of-lies", Difficulty = "expert", Modules = ["trickster_magic"] };
            var result = new Fuzzer(e).Play(setup, 9, new());
            Kit.Check(result.Passed, result.Failure ?? "Puncture Wound gate regression");
        });
        Test("Conditioning applies to the hero and hit points persist in alter ego", () =>
        {
            foreach (var (card, stat) in new[] { ("56013", Stat.Attack), ("56046", Stat.Defense) })
            {
                var s = k.Start(seed: 56, hero: true);
                var hero = s.Player.IdentityId;
                var hp = e.HitPoints(s, hero);
                var power = e.Value(s, hero, stat);
                s.TurnUses.Remove("change-form");
                k.Put(s, card, Zone.Upgrades);
                Kit.Check(e.Value(s, hero, stat) == power + 1 && e.HitPoints(s, hero) == hp + 3, "Hero bonuses");
                s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
                Kit.Check(e.HitPoints(s, hero) == hp + 3, "Hit points remain after changing form");
            }
        });
        Test("Savage Strike adds piercing and six damage for one attack", () =>
        {
            var s = k.Start(seed: 56, hero: true);
            k.ClearHand(s);
            var strike = k.Put(s, "56017", Zone.Hand);
            var payment = new List<string> { k.Put(s, "01088", Zone.Hand), k.Put(s, "01089", Zone.Hand) };
            var hp = s.Villain.Health;
            var power = e.Value(s, s.Player.IdentityId, Stat.Attack);
            s.Villain.Status.Tough = 1;
            s = k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId));
            s = k.Settle(k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.Interrupt, s.Player.Id, strike,
                CardIds: payment, DecisionId: s.Window!.Id)));
            Kit.Check(s.Villain.Health == hp - power - 6 && s.Villain.Status.Tough == 0 &&
                e.Value(s, s.Player.IdentityId, Stat.Attack) == power, "Piercing expires after the attack");
        });
        Test("Hidden Base exhausts and spends a stronghold on the alter ego change", () =>
        {
            var s = k.Start(seed: 56, hero: true);
            s.TurnUses.Remove("change-form");
            var support = k.Put(s, "56043", Zone.Supports);
            s.Cards[support].Counters["stronghold"] = 3;
            s = k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
            s = k.Settle(Interrupt(s, support));
            Kit.Check(!s.Cards[support].Ready && s.Cards[support].Counters["stronghold"] == 2 &&
                s.Player.Status.Tough == 1, "Tough with two counters remaining");
        });
        Test("Patriot gains tough after engagement and Coup de Grâce requires an upgrade", () =>
        {
            var s = k.Start(seed: 56, hero: false);
            var ally = k.Put(s, "56041", Zone.Allies);
            var enemy = k.Put(s, "01101", Zone.Resolving);
            s.Queue.Add(new(EffectKind.RevealCard, enemy));
            s = k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
            while (s.Acknowledgment != null) s = k.Ack(s);
            s = k.Settle(Interrupt(s, ally));
            Kit.Check(s.Cards[ally].Status.Tough == 1, "Patriot response");
            var coup = k.Put(s, "56016", Zone.Hand);
            var pay = k.Put(s, "01088", Zone.Hand);
            Kit.Check(!e.PlayTargets(s, coup).Contains(enemy), "No upgrade");
            var upgrade = k.Put(s, "56007", Zone.Upgrades);
            s.Cards[upgrade].AttachedTo = enemy;
            s.Cards[enemy].Status.Tough = 1;
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, coup, enemy));
            s = k.Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, coup, enemy, CardIds: [pay])));
            Kit.Check(s.Cards[enemy].Zone == Zone.EncounterDiscard && s.Cards[upgrade].Zone == Zone.PlayerDiscard,
                "Defeat bypasses tough and discards the upgrade");
        });
        Test("In Too Deep removes itself or activates engaged minions", () =>
        {
            foreach (var remove in new[] { false, true })
            {
                var s = k.Start(GameSetup.Default with { Identity = "tigra", Deck = "tigra-aggression" }, 56);
                var card = k.Put(s, "56023", Zone.Resolving);
                var minion = k.Put(s, "01101", Zone.Minions);
                var hp = s.Player.Health;
                s.Queue.Add(new(EffectKind.RevealCard, card));
                s = k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
                s = k.Settle(e.Restore(e.Checkpoint(s)), state =>
                    state.Decision!.Options.Any(o => o.Value == "flip") ? (remove ? "flip" : "stay") :
                    state.Decision.Options.Any(o => o.Value == "discard") ? (remove ? "remove" : "discard") : null);
                Kit.Check(remove ? s.Cards[card].Zone == Zone.Removed && !s.Cards[s.Player.IdentityId].Ready :
                    s.Cards[card].Zone == Zone.EncounterDiscard && s.Player.Health == hp - e.Value(s, minion, Stat.Attack),
                    "Obligation cost and form");
            }
        });
        Test("Defense events protect without exhaustion and Excelsior can answer", () =>
        {
            foreach (var basic in new[] { false, true })
            {
                var s = k.Start(seed: 56, hero: true);
                k.ClearHand(s);
                var defense = k.Put(s, basic ? "56047" : "56050", Zone.Hand);
                var pay = k.Put(s, "01089", Zone.Hand);
                var energy = k.Put(s, "01088", Zone.Hand);
                var weapon = k.Put(s, "56045", Zone.Upgrades);
                var enemy = k.Put(s, "01101", Zone.Minions);
                var hp = s.Player.Health;
                s.Queue.Add(new(EffectKind.Activate, enemy, Detail: "attack"));
                s.Acknowledgment = new(Operations.NextId(s), "Test", "Attack", []);
                while (s.Acknowledgment != null) s = k.Ack(s);
                s = k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.Interrupt, s.Player.Id, defense,
                    DecisionId: s.Window!.Id, CardIds: basic ? [pay] : []));
                while (s.Acknowledgment != null) s = k.Ack(s);
                if (!basic)
                {
                    Kit.Check(s.Activation?.DefenderId == s.Player.IdentityId, "Cuts Both Ways already defends");
                    s = k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.Defend, s.Player.Id,
                        TargetId: "none", DecisionId: s.Activation!.Id));
                    while (s.Acknowledgment != null) s = k.Ack(s);
                }
                Kit.Check(s.Cards[s.Player.IdentityId].Ready && s.Player.Health == hp - (basic ? 0 : 1) &&
                    s.Cards[enemy].Damage == (basic ? 0 : 1), "Defense and retaliation");
                Kit.Check(e.InterruptOptions(s).Contains(weapon), "Excelsior response after defending");
                s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, weapon, DecisionId: s.Window!.Id, CardIds: [energy]));
                s = k.Settle(s, state => state.Decision?.Options.FirstOrDefault(o => o.Value == enemy)?.Value);
                Kit.Check(s.Cards[enemy].Damage == 2 || s.Cards[enemy].Zone == Zone.EncounterDiscard, "Two more damage");
            }
        });
        Test("Cuts Both Ways permits a basic defense by the same hero", () =>
        {
            var s = k.Start(seed: 56, hero: true);
            k.ClearHand(s);
            var hero = s.Player.IdentityId;
            var defense = k.Put(s, "56050", Zone.Hand);
            var enemy = k.Put(s, "01101", Zone.Minions);
            k.Put(s, "01002", Zone.Allies);
            var hp = s.Player.Health;
            s.Queue.Add(new(EffectKind.Activate, enemy, Detail: "attack"));
            s.Acknowledgment = new(Operations.NextId(s), "Test", "Attack", []);
            while (s.Acknowledgment != null) s = k.Ack(s);
            s = Interrupt(s, defense);
            Kit.Check(s.Activation is { AwaitingDefender: true, Defense: 0 } && e.Defenders(s).SequenceEqual([hero, "none"]),
                "Only the defending hero may add DEF");
            s = k.Settle(k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.Defend, s.Player.Id,
                TargetId: hero, DecisionId: s.Activation!.Id)));
            Kit.Check(!s.Cards[hero].Ready && s.Player.Health == hp && s.Cards[enemy].Damage == 1,
                "Exhaust for DEF and retain retaliate");
        });
        Test("MC56 reprint costs, powers and resource symbols match the earlier printings", () =>
        {
            foreach (var (current, earlier) in new[] {
                ("56011", "04040"), ("56015", "19030"), ("56020", "01088"), ("56021", "01089"),
                ("56022", "01090"), ("56042", "09012"), ("56044", "09019"), ("56048", "42016"),
                ("56049", "05015"), ("56053", "12033") })
            {
                var a = e.Catalog.Definitions[current];
                var b = e.Catalog.Definitions[earlier];
                Kit.Check(a.Name == b.Name && a.Type == b.Type && a.Cost == b.Cost && a.Health == b.Health &&
                    a.Attack == b.Attack && a.Thwart == b.Thwart && a.Resources.SequenceEqual(b.Resources),
                    "Reprint mismatch " + current);
            }
        });
        Test("Assess the Situation increases hand size without changing form", () =>
        {
            var s = k.Start(seed: 56);
            var card = k.Put(s, "56053", Zone.Hand);
            var size = e.HandSize(s);
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, card));
            s = k.Settle(k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.PlayCard, s.Player.Id, card, CardIds: [])));
            Kit.Check(s.Player.Form == Form.AlterEgo && e.HandSize(s) == size + 1 &&
                s.Cards[card].Zone == Zone.PlayerDiscard, "Apply the printed hand-size effect");
        });
        Test("Two-Gun Kid attacks two distinct targets for one consequence", () =>
        {
            var s = k.Start(seed: 56, hero: true);
            var kid = k.Put(s, "56010", Zone.Allies);
            var guard = k.Put(s, "56105", Zone.Minions);
            var atk = e.Value(s, kid, Stat.Attack);
            var hp = s.Villain.Health;
            s = k.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, kid, guard));
            s = Interrupt(s, kid);
            Kit.Check(s.Decision!.Options.All(o => o.Value != guard), "No double hit");
            s = k.Settle(k.Choose(e.Restore(e.Checkpoint(s)), s.Villain.CardId));
            Kit.Check(s.Villain.Health == hp - atk && (s.Cards[guard].Damage == atk || s.Cards[guard].Zone == Zone.EncounterDiscard) &&
                s.Cards[kid].Damage == e.Definition(s, kid).AttackConsequence, "Two hits, one cost");
        });
        Test("Iron Lad exhausts a ready Avenger for the matching power", () =>
        {
            foreach (var attack in new[] { true, false })
            {
                var s = k.Start(seed: 56, hero: true);
                var lad = k.Put(s, "56052", Zone.Allies);
                var partner = k.Put(s, "01051", Zone.Allies);
                var power = attack ? Stat.Attack : Stat.Thwart;
                var total = e.Value(s, lad, power) + e.Value(s, partner, power);
                s.MainScheme.Threat = 6;
                var hp = s.Villain.Health;
                s = k.Apply(s, new(attack ? CommandKind.AllyAttack : CommandKind.AllyThwart, s.Player.Id, lad,
                    attack ? s.Villain.CardId : s.MainScheme.CardId));
                s = Interrupt(s, lad);
                s = k.Settle(k.Choose(e.Restore(e.Checkpoint(s)), partner));
                Kit.Check(!s.Cards[partner].Ready && s.Cards[partner].Damage == 0 &&
                    (attack ? hp - s.Villain.Health : 6 - s.MainScheme.Threat) == total, "Only Iron Lad uses a basic power");
            }
        });
        Test("Air Cover spends one fuel for an attachable Tactic", () =>
        {
            var s = e.Create("air", 56);
            var air = k.Put(s, "56012", Zone.Supports);
            s.Cards[air].Counters["fuel"] = 2;
            var tactic = k.Put(s, "56014", Zone.PlayerDiscard);
            var enemy = k.Put(s, "01101", Zone.Resolving);
            s.Queue.Add(new(EffectKind.RevealCard, enemy));
            s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            while (s.Acknowledgment != null) s = k.Ack(s);
            s = Interrupt(s, air);
            s = k.Settle(k.Choose(e.Restore(e.Checkpoint(s)), tactic));
            Kit.Check(!s.Cards[air].Ready && s.Cards[air].Counters["fuel"] == 1 && s.Zones[Zone.Hand].Contains(tactic), "Fuel, exhaust, retrieve");
        });
        Test("Atlantis Attacks uses distinct card types and grants acceleration", () =>
        {
            var s = e.Create("atlantis", 56);
            var side = k.Put(s, "56167", Zone.Resolving);
            var card = s.Zones[Zone.PlayerDeck][0];
            s.Queue.Add(new(EffectKind.RevealCard, side));
            s = k.Settle(k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [])));
            Kit.Check(s.Cards[card].Zone == Zone.PlayerDiscard && s.Cards[side].Counters["acceleration"] == 1 &&
                e.Acceleration(s) == 1, $"Acceleration {e.Acceleration(s)}, {s.Cards[card].Zone}, {s.Cards[side].Counters.GetValueOrDefault("acceleration")}");
        });
    }
}
