using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Aggression cards of the Core She-Hulk starter (C1).
static class AggressionChecks
{
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var kit = new Kit(e);
        void Check(bool ok, string message) => Kit.Check(ok, message);
        void Test(string name, Action run) => tests.Add((name, () => { run(); return Task.CompletedTask; }));
        GameState Start(bool hero = true) { var s = kit.Start(SheHulkChecks.Setup, 11, hero); if (s.Window is not null) s = kit.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: s.Window.Id)); kit.ClearHand(s); return s; }
        GameState Play(GameState s, string card, List<string>? pay = null, string? target = null)
        {
            s = kit.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, card, target));
            return s.Payment is null ? s : kit.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, target, CardIds: pay ?? []));
        }
        List<string> Pay(GameState s, string code, int n) => Enumerable.Range(0, n).Select(_ => kit.Put(s, code, Zone.Hand)).ToList();

        Test("C1 Uppercut and Relentless Assault attack; Relentless Assault gains overkill only when paid with physical", () =>
        {
            var s = Start(); var hp = s.Villain.Health;
            s = kit.Settle(Play(s, kit.Put(s, "01054", Zone.Hand), Pay(s, "01088", 3), s.Villain.CardId));
            Check(s.Villain.Health == hp - 5, "Uppercut 5 damage");
            var o = Start(); var merc = kit.Put(o, "01101", Zone.Minions); hp = o.Villain.Health;
            var assault = kit.Put(o, "01053", Zone.Hand);
            Check(e.PlayTargets(o, assault).SequenceEqual([merc]), "Minion targets only");
            o = kit.Settle(Play(o, assault, Pay(o, "01090", 2), merc));
            Check(o.Zones[Zone.EncounterDiscard].Contains(merc) && o.Villain.Health == hp - 2, "3-HP minion defeated, 2 excess to the villain");
            var plain = Start(); merc = kit.Put(plain, "01101", Zone.Minions); hp = plain.Villain.Health;
            plain = kit.Settle(Play(plain, kit.Put(plain, "01053", Zone.Hand), Pay(plain, "01088", 2), merc));
            Check(plain.Villain.Health == hp, "Paid with energy: no overkill");
            // The client plays attack events without a target and answers the target choice afterwards.
            var chosen = Start(); merc = kit.Put(chosen, "01101", Zone.Minions); hp = chosen.Villain.Health;
            chosen = Play(chosen, kit.Put(chosen, "01053", Zone.Hand), Pay(chosen, "01090", 2));
            Check(chosen.Decision!.Options.Select(o => o.Value).SequenceEqual([merc]), "Target choice after payment offers minions only");
            chosen = kit.Settle(kit.Choose(chosen, merc));
            Check(chosen.Zones[Zone.EncounterDiscard].Contains(merc) && chosen.Villain.Health == hp - 2, "Chosen target: overkill to the villain");
        });

        Test("C1 Chase Them Down responds when your hero attacks and defeats an enemy", () =>
        {
            var s = Start(); s.MainScheme.Threat = 4; var merc = kit.Put(s, "01101", Zone.Minions);
            var chase = kit.Put(s, "01052", Zone.Hand);
            s = kit.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: merc));
            Check(e.WindowOptions(s).Select(x => x.CardId).SequenceEqual([chase]), "Offered after defeating the minion");
            s = kit.Apply(s, new(CommandKind.Interrupt, s.Player.Id, chase, DecisionId: s.Window!.Id));
            s = kit.Settle(s, choose: x => x.MainScheme.CardId);
            Check(s.MainScheme.Threat == 2, "2 threat removed");
            var alive = Start(); alive.MainScheme.Threat = 4; kit.Put(alive, "01052", Zone.Hand);
            alive = kit.Apply(alive, new(CommandKind.Attack, alive.Player.Id, TargetId: alive.Villain.CardId));
            Check(alive.Window is null, "No defeat, no response");
        });

        Test("C1 Tac Team spends attack counters for 2 damage and leaves play when empty", () =>
        {
            var s = Start(); var team = kit.Put(s, "01056", Zone.Hand);
            s = Play(s, team, Pay(s, "01088", 3));
            Check(s.Cards[team].Counters.GetValueOrDefault("attack") == 3, "Uses 3 attack counters");
            var hp = s.Villain.Health;
            s = kit.Settle(kit.Apply(s, new(CommandKind.UseAbility, s.Player.Id, team)), choose: x => x.Villain.CardId);
            Check(s.Villain.Health == hp - 2 && !s.Cards[team].Ready && s.Cards[team].Counters["attack"] == 2, "2 damage, exhausted, counter spent");
            s.Cards[team].Counters["attack"] = 1; s.Cards[team].Ready = true;
            s = kit.Settle(kit.Apply(s, new(CommandKind.UseAbility, s.Player.Id, team)), choose: x => x.Villain.CardId);
            Check(s.Zones[Zone.PlayerDiscard].Contains(team), "Discarded with no counters left");
        });

        Test("C1 Combat Training and The Power of Aggression", () =>
        {
            var s = Start(); var training = kit.Put(s, "01057", Zone.Hand);
            var power = kit.Put(s, "01055", Zone.Hand);
            Check(e.ResourceValue(s, power, training) == 2, "Power of Aggression doubles for Aggression cards");
            s = Play(s, training, [power]);
            Check(e.Value(s, s.Player.IdentityId, Stat.Attack) == 4, "She-Hulk ATK 3 + 1");
            Check(!e.CanPlay(s, kit.Put(s, "01057", Zone.Hand), out _), "Max 1 per player");
        });

        Test("C1 Tigra may heal 1 after attacking and defeating a minion", () =>
        {
            var s = Start(); var tigra = kit.Put(s, "01051", Zone.Allies); s.Cards[tigra].Damage = 1;
            var merc = kit.Put(s, "01101", Zone.Minions); s.Cards[merc].Damage = 1;
            s = kit.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, tigra, merc));
            Check(e.WindowOptions(s).Select(x => x.CardId).SequenceEqual([tigra]), "Tigra's response offered");
            s = kit.Settle(kit.Apply(s, new(CommandKind.Interrupt, s.Player.Id, tigra, DecisionId: s.Window!.Id)));
            Check(s.Cards[tigra].Damage == 1, "Healed 1, then took 1 consequential damage");
        });

        Test("C1 Hulk's forced response follows the printed resource of the discarded card", () =>
        {
            GameState Hulk(string top, out string hulk)
            {
                var s = Start(); hulk = kit.Put(s, "01050", Zone.Allies); s.Villain.Health = s.Villain.MaxHealth;
                kit.Top(s, Zone.PlayerDeck, top); return s;
            }
            var s = Hulk("01090", out var hulk);                  // Strength: physical → 2 damage to an enemy
            var hp = s.Villain.Health;
            s = kit.Settle(kit.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, hulk, s.Villain.CardId)), choose: x => x.Villain.CardId);
            Check(s.Villain.Health == hp - 5, "3 attack + 2 physical");
            s = Hulk("01088", out hulk); hp = s.Villain.Health;    // Energy: 1 damage to each character
            s = kit.Settle(kit.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, hulk, s.Villain.CardId)));
            Check(s.Villain.Health == hp - 4 && s.Player.Health == 14 && s.Cards[hulk].Damage == 2, "Villain, hero and Hulk each take 1 (Hulk also 1 consequential)");
            s = Hulk("01088", out hulk); var merc = kit.Put(s, "01101", Zone.Minions); hp = s.Villain.Health;   // Energy, after defeating a minion
            s = kit.Settle(kit.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, hulk, merc)));
            Check(s.Zones[Zone.EncounterDiscard].Contains(merc) && s.Villain.Health == hp - 1 && s.Player.Health == 14, "The defeated minion is no longer a character; the others take 1");
            s = Hulk("01089", out hulk);                          // Genius: mental → discard Hulk
            s = kit.Settle(kit.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, hulk, s.Villain.CardId)));
            Check(s.Zones[Zone.PlayerDiscard].Contains(hulk), "Hulk discarded");
        });
    }
}
