using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class CableChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action body) => tests.Add(("C17.2 " + name, () => { body(); return Task.CompletedTask; }));
        Test("Cable can include off-aspect player schemes but not ordinary events", () =>
        {
            var cards = new Dictionary<string, int>(e.Catalog.Decks["cable-leadership"].Cards);
            var result = DeckRules.Validate(e.Catalog, "cable", "leadership", cards);
            Kit.Check(result.IsValid && result.Count == 40, string.Join(", ", result.Errors));
            cards.Add("40054", 1);
            Kit.Check(DeckRules.Validate(e.Catalog, "cable", "leadership", cards).IsValid, "Justice scheme");
            cards.Add("01050", 1);
            Kit.Check(!DeckRules.Validate(e.Catalog, "cable", "leadership", cards).IsValid, "ordinary aspect card");
        });

        Test("Soldier X searches the discard pile and Purge grants stats and traits", () =>
        {
            var s = e.Create("cable", 7, setup: k.Setup("cable", "rhino"));
            var purge = k.Put(s, "40006", Zone.PlayerDiscard);
            s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            s = k.Settle(s, g => g.Decision?.Options.FirstOrDefault(o => o.Value == purge)?.Value);
            Kit.Check(s.Zones[Zone.SideSchemes].Contains(purge), "Soldier X");
            s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
            var id = s.Player.IdentityId;
            Kit.Check(!e.HasTrait(s, id, "Psionic"), "before Purge");
            s.Cards[purge].Counters["threat"] = 2;
            s = k.Apply(s, new(CommandKind.Thwart, s.Player.Id, TargetId: purge));
            s = k.Settle(s, g => g.Decision?.Options.FirstOrDefault(o => o.Value == "ready")?.Value);
            Kit.Check(s.Cards[id].Ready && s.Zones[Zone.VictoryDisplay].Contains(purge), "ready after defeat");
            Kit.Check(e.HasTrait(s, id, "Psionic") && new[] { Stat.Attack, Stat.Thwart, Stat.Defense }.All(stat => e.Value(s, id, stat) == 3), "Purge bonuses");
        });
        GameState Run(GameState s, params Effect[] effects)
        {
            s.Queue.InsertRange(0, effects);
            s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []);
            return k.Ack(s);
        }

        Test("Temporal Leap moves threat before checking completion again", () =>
        {
            foreach (var excess in new[] { 0, 4 })
            {
                var s = k.Start(k.Setup("cable", "rhino"), 7, hero: true);
                var leap = k.Put(s, "40013", Zone.Upgrades);
                var scheme = k.Put(s, "40006", Zone.VictoryDisplay);
                foreach (var c in s.Zones[Zone.SideSchemes].ToList()) Move(s, c, Zone.PlayerDiscard);
                var limit = e.MainSchemeLimit(s);
                s.MainScheme.Threat = limit - 1;
                s = Run(s, new Effect(EffectKind.AddThreat, s.Villain.CardId, s.MainScheme.CardId, 1 + excess));
                s = k.Settle(s, g => g.Decision?.Options.FirstOrDefault(o => o.Value == "leap" || o.Value == scheme)?.Value);
                Kit.Check(s.Cards[leap].Zone == Zone.Removed && s.Cards[scheme].Zone == Zone.SideSchemes &&
                    s.Cards[scheme].Counters["threat"] == 9, "cost and moved threat");
                Kit.Check(s.MainScheme.Threat == limit + excess - 4 && (s.Phase == Phase.GameOver) == (excess == 4), "completion threshold");
            }
        });

        Test("Cable readies only once per phase and cannot claim an ally's thwart", () =>
        {
            var s = k.Start(k.Setup("cable", "rhino"), 7, hero: true);
            var id = s.Player.IdentityId;
            var ally = k.Put(s, "40014", Zone.Allies);
            foreach (var source in new[] { ally, id, id })
            {
                var scheme = k.Put(s, "01107", Zone.SideSchemes);
                s.Cards[scheme].Counters["threat"] = 1;
                if (s.Cards[id].Ready) Exhaust(s, id);
                var used = s.RoundUses.Count;
                s = Run(s, new Effect(EffectKind.RemoveThreat, source, scheme, 1));
                s = k.Settle(s, g => g.Decision?.Options.FirstOrDefault(o => o.Value == "ready")?.Value);
                Kit.Check(s.Cards[id].Ready == (source == id && s.RoundUses.Count > used), "source and limit");
            }
            Kit.Check(s.RoundUses.Keys.Any(key => key.StartsWith(id)), "ready response used");
        });
        Test("Each player can use a scheme reward without playing a card from hand", () =>
        {
            foreach (var (code, reward, zone) in new[] { ("40018", "40015", Zone.Allies), ("40019", "40011", Zone.Upgrades), ("40027", "40008", Zone.Supports) })
            {
                var s = k.Start(k.Setup("cable", "rhino") with { Seats = [new("hulk", "hulk-aggression")] }, 7);
                while (s.Phase == Phase.Mulligan)
                    s = k.Settle(k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [])));
                var scheme = k.Put(s, code, Zone.SideSchemes);
                s.Cards[scheme].Counters["threat"] = 1;
                var card = k.Put(s, reward, Zone.PlayerDiscard);
                s = Run(s, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, scheme, 1));
                var asked = new List<string>();
                s = k.Settle(s, g =>
                {
                    if (g.Decision!.Options.Any(o => o.Value == "search"))
                    {
                        asked.Add(g.Player.Id);
                        return asked.Count == 1 ? "search" : "pass";
                    }
                    return g.Decision.Options.FirstOrDefault(o => o.Value == card)?.Value;
                });
                Kit.Check(asked.SequenceEqual(s.Players.Select(p => p.Id)), code + " player order");
                Kit.Check(s.Cards[card].Zone == zone && !s.RoundUses.ContainsKey("allies-played"), code + " put into play");
            }
        });
        Test("Fantomex puts E.V.A. into play and takes it with him on leaving", () =>
        {
            var s = k.Start(k.Setup("cable", "rhino"), 7, hero: true);
            foreach (var c in s.Zones[Zone.SideSchemes].ToArray()) Move(s, c, Zone.PlayerDiscard);
            var scheme = k.Put(s, "40018", Zone.SideSchemes);
            var eva = k.Put(s, "40021", Zone.PlayerDiscard);
            var ally = k.Put(s, "40015", Zone.PlayerDiscard);
            s.Cards[scheme].Counters["threat"] = 1;
            s = Run(s, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, scheme, 1));
            s = k.Settle(s, g => g.Decision?.Options.FirstOrDefault(o => o.Value == "search" || o.Value == ally || o.Value == "eva")?.Value);
            Kit.Check(s.Cards[ally].Zone == Zone.Allies && s.Cards[eva].Zone == Zone.Supports, "Fantomex search");
            s = k.Settle(Run(s, new Effect(EffectKind.Discard, ally, ally)));
            Kit.Check(s.Cards[ally].Zone == Zone.PlayerDiscard && s.Cards[eva].Zone == Zone.PlayerDiscard, "E.V.A. leaves");
        });
        Test("Deadpool replaces only consequential defeat and clears the lethal marker", () =>
        {
            var s = k.Start(k.Setup("cable", "rhino"), 7, hero: true);
            var ally = k.Put(s, "40024", Zone.Allies);
            s.Cards[ally].Damage = e.HitPoints(s, ally) - 1;
            s = k.Settle(Run(s, new Effect(EffectKind.Consequence, ally, Amount: 1)));
            Kit.Check(s.Cards[ally].Zone == Zone.Allies && s.Cards[ally].Damage == Math.Max(0, e.HitPoints(s, ally) - 3)
                && s.Counters.GetValueOrDefault("acceleration") == 1, "heal and accelerate");
            s = k.Settle(Run(s, new Effect(EffectKind.DamageFriendly, s.Villain.CardId, ally, 5)));
            Kit.Check(s.Cards[ally].Zone == Zone.PlayerDiscard && s.Counters["acceleration"] == 1, "ordinary defeat");
        });

        Test("Back to the Future restricts each player to their own targets", () =>
        {
            var s = k.Start(k.Setup("cable", "rhino") with { Seats = [new("hulk", "hulk-aggression")] }, 7);
            while (s.Phase == Phase.Mulligan)
                s = k.Settle(k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [])));
            var side = k.Put(s, "40033", Zone.SideSchemes);
            s.Cards[side].Counters["threat"] = 2;
            s.MainScheme.Threat = 2;
            Kit.Check(e.SchemeTargets(s).SequenceEqual([side]) && !e.EnemyTargets(s, true).Contains(s.Villain.CardId), "Cable restricted");
            s.CurrentPlayer = 1;
            Kit.Check(!e.SchemeTargets(s).Contains(side) && e.SchemeTargets(s).Contains(s.MainScheme.CardId)
                && e.EnemyTargets(s, true).Contains(s.Villain.CardId), "other player");
        });

        Test("Stryfe's field survives one damage, then absorbs two and leaves", () =>
        {
            var s = k.Start(k.Setup("cable", "rhino"), 7, hero: true);
            var stryfe = k.Put(s, "40032", Zone.Minions);
            var field = k.Put(s, "40034", Zone.Attachments);
            s.Cards[field].AttachedTo = stryfe;
            foreach (var amount in new[] { 1, 2 })
            {
                s = k.Settle(Run(s, new Effect(EffectKind.Damage, s.Player.IdentityId, stryfe, amount, Detail: "damage")));
                Kit.Check(s.Cards[stryfe].Damage == 0 && (s.Cards[field].Zone == Zone.Attachments) == (amount == 1), "field threshold");
            }
        });

        Test("Psimitar attacks a chosen enemy after a Psionic event", () =>
        {
            var s = k.Start(k.Setup("cable", "rhino"), 7, hero: true);
            var weapon = k.Put(s, "40029", Zone.Upgrades);
            var minion = k.Put(s, "01103", Zone.Minions);
            var scan = k.Put(s, "40003", Zone.Hand);
            var resource = k.Put(s, "40028", Zone.Hand);
            s.MainScheme.Threat = 3;
            var before = s.Villain.Health;
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, scan));
            s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, scan, s.MainScheme.CardId, CardIds: [resource]));
            s = k.Choose(s, "attack");
            Kit.Check(s.Decision?.Options.Count == 2 && s.Decision.Options.Any(o => o.Value == minion), "enemy choices");
            s = k.Settle(k.Choose(e.Restore(e.Checkpoint(s)), s.Villain.CardId));
            Kit.Check(s.Villain.Health == before - 2 && !s.Cards[weapon].Ready, "chosen enemy takes damage");
        });

        Test("Psionic resources double for Mind Scan, and Stryfe cancels its effect", () =>
        {
            var s = k.Start(k.Setup("cable", "rhino"), 7, hero: true);
            var stryfe = k.Put(s, "40032", Zone.Minions);
            var scan = k.Put(s, "40003", Zone.Hand);
            var resource = k.Put(s, "40028", Zone.Hand);
            s.MainScheme.Threat = 3;
            Kit.Check(e.ResourceValue(s, resource, scan) == 2 && e.ResourceValue(s, resource, k.Find(s, "40008")) == 1, "resource multiplier");
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, scan));
            s = k.Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, scan, s.MainScheme.CardId, CardIds: [resource])));
            Kit.Check(s.MainScheme.Threat == 3 && s.Cards[stryfe].Damage == 1, "canceled Psionic event");
        });

        Test("Plasma Rifle opens AbilityAttack so Sharpshooter can boost its ranged attack", () =>
        {
            var s = k.Start(k.Setup("cable", "rhino"), 7, hero: true);
            k.Put(s, "40006", Zone.VictoryDisplay);
            var rifle = k.Put(s, "40011", Zone.Upgrades);
            var sharp = k.Put(s, "40064", Zone.Upgrades);
            var energy = k.Put(s, "01088", Zone.Hand);
            k.Top(s, Zone.PlayerDeck, "40028");
            var before = s.Villain.Health;
            s = k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, rifle));
            s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, rifle, CardIds: [energy]));
            Kit.Check(s.Window?.Kind == WindowKind.AbilityAttack && e.InterruptOptions(s).Contains(sharp), "Sharpshooter offered on Plasma Rifle");
            s = k.Settle(k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, sharp, DecisionId: s.Window!.Id)));
            Kit.Check(s.Villain.Health == before - 2, "Plasma Rifle base 1 + Sharpshooter 1");
        });
    }
}
