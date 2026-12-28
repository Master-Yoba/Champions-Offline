using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Klaw scenario and the Masters of Evil modular set (C2). Rulings cite the Rules Reference v1.8.
static class KlawChecks
{
    public static readonly GameSetup Setup = new("spider-man", "spider-man-justice-core", "klaw", "standard", ["masters_of_evil"]);
    public static readonly GameSetup BombScare = Setup with { Modules = ["bomb_scare"] };

    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var kit = new Kit(e);
        void Check(bool ok, string message) => Kit.Check(ok, message);
        void Test(string name, Action run) => tests.Add((name, () => { run(); return Task.CompletedTask; }));
        string Code(GameState s, string id) => s.Cards[id].DefinitionId;
        void ClearMinions(GameState s) { foreach (var id in s.Zones[Zone.Minions].ToArray()) Move(s, id, Zone.EncounterDiscard); }
        // Threat that completes the current main scheme stage.
        GameState Complete(GameState s) => kit.Settle(e.BeginThreat(s, s.MainScheme.CardId, s.MainScheme.Limit - s.MainScheme.Threat));

        Test("C2 Klaw setup: Defense Network revealed, then a minion put into play, before the opening hand", () =>
        {
            for (uint seed = 1; seed <= 20; seed++)
            {
                var s = e.Create("klaw", seed, setup: Setup);
                var network = s.Zones[Zone.SideSchemes].Single();
                Check(Code(s, network) == "01125" && s.Cards[network].Counters["threat"] == 3, "Defense Network with 2 + 1 per hero threat");
                var minion = s.Zones[Zone.Minions].Single();
                Check(e.Definition(s, minion).Type == "minion", "1B put a minion into play");
                Check(s.Zones[Zone.EncounterDiscard].All(id => e.Definition(s, id).Type != "minion"), "Cards before the minion were discarded, none of them minions");
                Check(s.Phase == Phase.Mulligan && s.Zones[Zone.Hand].Count == e.HandSize(s) && s.Queue.Count == 0 && s.Decision is null, "Opening hand drawn after setup, nothing pending");
                Check(Code(s, s.MainScheme.CardId) == "01116b" && s.MainScheme.Threat == 0 && s.MainScheme.Limit == 6, "Underground Distribution 1B");
                Check(s.Villain.MaxHealth == 12 && Code(s, s.Villain.CardId) == "01113", "Klaw I, 12 hit points");
            }
        });

        Test("C2 Discard-until puts the minion into play without its When Revealed", () =>
        {
            var s = kit.Start(BombScare, 3); ClearMinions(s);
            var advance = kit.Top(s, Zone.EncounterDeck, "01186");
            var bomber = kit.Put(s, "01110", Zone.EncounterDeck); s.Zones[Zone.EncounterDeck].Remove(bomber); s.Zones[Zone.EncounterDeck].Insert(1, bomber);
            s = Complete(s);
            Check(Code(s, s.MainScheme.CardId) == "01117b" && s.MainScheme.Threat == 0 && s.MainScheme.Limit == 8, "Secret Rendezvous 2B is the main scheme");
            Check(s.Zones[Zone.EncounterDiscard].Contains(advance) && s.Zones[Zone.Minions].SequenceEqual([bomber]), "Advance discarded, Hydra Bomber in play");
            Check(s.Decision is null && s.Player.Health == 10, "Put into play, not revealed: no Hydra Bomber choice");
        });

        Test("C2 Discard-until minions keep their keywords; completing Secret Rendezvous loses", () =>
        {
            var s = kit.Start(Setup, 4); ClearMinions(s);
            var guard = kit.Top(s, Zone.EncounterDeck, "01120");
            s = Complete(s);
            Check(s.Zones[Zone.Minions].SequenceEqual([guard]) && s.Cards[guard].Status.Tough == 1, "Armored Guard enters with Toughness");
            Check(!e.EnemyTargets(s, true).Contains(s.Villain.CardId), "Guard: the villain cannot be attacked");
            s = Complete(s);
            Check(s.Result == "Defeat", "Secret Rendezvous completed: the players lose");
        });

        Test("C2 Klaw II reveals The \"Immortal\" Klaw: +10 hit points, lost with the scheme", () =>
        {
            GameState Stage2(out string immortal)
            {
                var s = kit.Start(Setup, 5, hero: true); ClearMinions(s); s.Villain.Health = 1;
                s = kit.Settle(kit.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)));
                immortal = s.Zones[Zone.SideSchemes].Single(id => Code(s, id) == "01127");
                s.Cards[s.Player.IdentityId].Ready = true; return s;
            }
            var s = Stage2(out var immortal);
            Check(Code(s, s.Villain.CardId) == "01114" && s.Villain.MaxHealth == 28 && s.Villain.Health == 28, "Klaw II: 18 + 10 hit points");
            Check(s.Cards[immortal].Counters["threat"] == 3, "The \"Immortal\" Klaw enters with 3 threat");
            s.Villain.Health = 13; s.Cards[immortal].Counters["threat"] = 1;
            s = kit.Settle(kit.Apply(s, new(CommandKind.Thwart, s.Player.Id, TargetId: immortal)));
            Check(s.Villain.MaxHealth == 18 && s.Villain.Health == 3, "Scheme defeated: 10 hit points lost, damage kept");
            var lethal = Stage2(out immortal); lethal.Villain.Health = 8; lethal.Cards[immortal].Counters["threat"] = 1;
            lethal = kit.Settle(kit.Apply(lethal, new(CommandKind.Thwart, lethal.Player.Id, TargetId: immortal)));
            Check(lethal.Result == "Victory", "20 damage on 18 hit points: Klaw II is defeated");
        });

        // An attack by `enemy` against an undefended player, resolved with default answers.
        GameState Attack(GameState s, string enemy) => kit.Settle(e.ActivateEnemy(s, enemy, attack: true));
        // Stack the encounter deck top: first code on top.
        void Stack(GameState s, params string[] codes) { foreach (var code in codes.Reverse()) kit.Top(s, Zone.EncounterDeck, code); }
        GameState Hero(uint seed, GameSetup? setup = null) { var s = kit.Start(setup ?? Setup, seed, hero: true); ClearMinions(s); return s; }

        Test("C2 Klaw attacks with 2 boost cards; Weapons Runner as a boost enters play", () =>
        {
            var s = Hero(7); Stack(s, "01120", "01126");
            s = e.ActivateEnemy(s, s.Villain.CardId, attack: true);
            if (s.Decision is not null) s = kit.Choose(s, "pass");   // Spider-Sense
            Check(s.Activation!.AwaitingDefender && s.Activation.BoostIds.Count == 2, "Klaw's forced interrupt: one additional boost card");
            var hp = s.Player.Health; s = kit.Settle(s);
            Check(hp - s.Player.Health == 3, "ATK 0 + boost 1 + boost 2, undefended");
            var runner = Hero(8); var wr = kit.Put(runner, "01121", Zone.EncounterDeck); Stack(runner, "01121", "01186");
            wr = runner.Zones[Zone.EncounterDeck][0];
            runner = Attack(runner, runner.Villain.CardId);
            Check(runner.Zones[Zone.Minions].Contains(wr) && runner.Cards[wr].Status.Tough == 0, "Weapons Runner boost: put into play engaged, not discarded");
        });

        Test("C2 Klaw's Vengeance: random discard, or Klaw attacks and places threat if it deals damage", () =>
        {
            var alter = kit.Start(Setup, 9); ClearMinions(alter); var hand = alter.Zones[Zone.Hand].Count;
            alter = kit.Settle(e.RevealEncounter(alter, kit.Put(alter, "01122", Zone.EncounterDeck)));
            Check(alter.Zones[Zone.Hand].Count == hand - 1, "Alter-ego: 1 random discard");
            var s = Hero(10); var threat = s.MainScheme.Threat; Stack(s, "01120", "01126");
            s = kit.Settle(e.RevealEncounter(s, kit.Put(s, "01122", Zone.EncounterDeck)));
            Check(s.Player.Health == 7 && s.MainScheme.Threat == threat + 1, "Hero: 3 damage from Klaw, then 1 threat");
            var none = Hero(11); threat = none.MainScheme.Threat; Stack(none, "01186", "01186");
            none = kit.Settle(e.RevealEncounter(none, kit.Put(none, "01122", Zone.EncounterDeck)));
            Check(none.Player.Health == 10 && none.MainScheme.Threat == threat, "No damage dealt: no threat");
        });

        Test("C2 Sound Manipulation heals Klaw; alter-ego with nothing to heal gains surge", () =>
        {
            var s = Hero(12); s.Villain.Health -= 5;
            s = kit.Settle(e.RevealEncounter(s, kit.Put(s, "01124", Zone.EncounterDeck)));
            Check(s.Player.Health == 8 && s.Villain.Health == s.Villain.MaxHealth - 3, "Hero: take 2, Klaw heals 2");
            var alter = kit.Start(Setup, 13); ClearMinions(alter); alter.Villain.Health -= 5;
            alter = kit.Settle(e.RevealEncounter(alter, kit.Put(alter, "01124", Zone.EncounterDeck)));
            Check(alter.Villain.Health == alter.Villain.MaxHealth - 1 && alter.Villain.Status.Tough == 0, "Alter-ego: Klaw heals 4, no surge");
            var surge = kit.Start(Setup, 14); ClearMinions(surge); Stack(surge, "01105");
            surge = kit.Settle(e.RevealEncounter(surge, kit.Put(surge, "01124", Zone.EncounterDeck)));
            Check(surge.Villain.Status.Tough == 1, "Nothing healed: surge revealed I'm Tough");
        });

        Test("C2 Radioactive Man and Tiger Shark after attacking; their boosts", () =>
        {
            var s = Hero(15); var man = kit.Put(s, "01129", Zone.Minions); var hand = s.Zones[Zone.Hand].Count;
            s = Attack(s, man);
            Check(s.Zones[Zone.Hand].Count == hand - 1 && s.Player.Health == 9, "Radioactive Man: 1 damage, then a random discard");
            var shark = Hero(16); var tiger = kit.Put(shark, "01131", Zone.Minions);
            shark = Attack(shark, tiger);
            Check(shark.Cards[tiger].Status.Tough == 1 && shark.Player.Health == 7, "Tiger Shark: 3 damage, then tough");
            var boosts = Hero(17); Stack(boosts, "01129", "01131"); hand = boosts.Zones[Zone.Hand].Count;
            boosts = Attack(boosts, boosts.Villain.CardId);
            Check(boosts.Zones[Zone.Hand].Count == hand - 1 && boosts.Villain.Status.Tough == 1, "Boosts: random discard, villain tough");
        });

        Test("C2 Melter must be defended by an ally; Melter and Whirlwind boosts", () =>
        {
            var s = Hero(18); var melter = kit.Put(s, "01132", Zone.Minions); var ally = kit.Put(s, "01084", Zone.Allies);
            s = e.ActivateEnemy(s, melter, attack: true);
            Check(e.Defenders(s).SequenceEqual([ally]), "Only the ready ally may defend, and must");
            var none = Hero(19); melter = kit.Put(none, "01132", Zone.Minions);
            none = e.ActivateEnemy(none, melter, attack: true);
            Check(e.Defenders(none).Contains("none") && e.Defenders(none).Contains(none.Player.IdentityId), "No ally: defend normally");
            var boosts = Hero(20); ally = kit.Put(boosts, "01084", Zone.Allies); Stack(boosts, "01132", "01130");
            boosts = Attack(boosts, boosts.Villain.CardId);
            Check(!boosts.Cards[ally].Ready && boosts.Player.Health == 9, "Allies exhausted; 1 damage to the hero (Klaw ATK 0, no icons)");
        });

        Test("C2 Masters of Mayhem: Masters of Evil minions attack, or one is put into play", () =>
        {
            var s = Hero(21); kit.Put(s, "01130", Zone.Minions); kit.Put(s, "01129", Zone.Minions);
            s = kit.Settle(e.RevealEncounter(s, kit.Put(s, "01133", Zone.EncounterDeck)));
            Check(s.Player.Health == 7, "Whirlwind 2 + Radioactive Man 1");
            var search = Hero(22); var before = search.Zones[Zone.Minions].Count;
            search = kit.Settle(e.RevealEncounter(search, kit.Put(search, "01133", Zone.EncounterDeck)));
            Check(search.Zones[Zone.Minions].Count(id => e.Definition(search, id).Traits.Contains("Masters of Evil")) == 1 && search.Player.Health == 10, "No attacks: a Masters of Evil minion enters play");
            var alter = kit.Start(Setup, 23); ClearMinions(alter); kit.Put(alter, "01130", Zone.Minions);
            alter = kit.Settle(e.RevealEncounter(alter, kit.Put(alter, "01133", Zone.EncounterDeck)));
            Check(alter.Zones[Zone.Minions].Count == 2, "Alter-ego: no attacks, so another Masters of Evil minion enters play");
        });

        string Attach(ref GameState s, string code) { var id = kit.Put(s, code, Zone.EncounterDeck); s = kit.Settle(e.RevealEncounter(s, id)); return id; }

        Test("C2 Solid-Sound Body: Klaw gains retaliate 1 against the attacker, if he survives the attack", () =>
        {
            var s = Hero(24); var body = Attach(ref s, "01119");
            Check(s.Cards[body].AttachedTo == s.Villain.CardId && e.KeywordValue(s, s.Villain.CardId, Keyword.Retaliate) == 1, "Attached to Klaw, retaliate 1");
            s = kit.Settle(kit.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)));
            Check(s.Player.Health == 9, "Basic attack: the hero takes 1");
            var ally = Hero(25); Attach(ref ally, "01119"); var fury = kit.Put(ally, "01084", Zone.Allies);
            ally = kit.Settle(kit.Apply(ally, new(CommandKind.AllyAttack, ally.Player.Id, fury, ally.Villain.CardId)));
            Check(ally.Player.Health == 10 && ally.Cards[fury].Damage == 2, "Ally attack: Nick Fury takes the retaliate damage (and 1 consequential)");
            var lethal = Hero(26); Attach(ref lethal, "01119"); lethal.Villain.Health = 1;
            lethal = kit.Settle(kit.Apply(lethal, new(CommandKind.Attack, lethal.Player.Id, TargetId: lethal.Villain.CardId)));
            Check(lethal.Player.Health == 10 && e.Definition(lethal, lethal.Villain.CardId).Stage == "II", "Klaw I defeated by the attack: no retaliate");
        });

        Test("C2 Klaw attachments are discarded by spending energy, mental and physical", () =>
        {
            var s = Hero(27); var body = Attach(ref s, "01119"); kit.ClearHand(s);
            var energy = kit.Put(s, "01088", Zone.Hand); var genius = kit.Put(s, "01089", Zone.Hand);
            Check(!e.CanUseAbility(s, body), "Missing physical: unavailable");
            var strength = kit.Put(s, "01090", Zone.Hand);
            Check(e.CanUseAbility(s, body), "Energy, mental and physical in hand: available");
            s = kit.Apply(s, new(CommandKind.UseAbility, s.Player.Id, body));
            kit.Reject(s, new(CommandKind.PlayCard, s.Player.Id, body, CardIds: [energy, genius]));
            s = kit.Apply(s, new(CommandKind.PlayCard, s.Player.Id, body, CardIds: [energy, genius, strength]));
            Check(s.Zones[Zone.EncounterDiscard].Contains(body) && e.KeywordValue(s, s.Villain.CardId, Keyword.Retaliate) == 0, "Discarded; retaliate gone");
        });

        Test("C2 Klaw mixed payment reserves wild resources for missing symbols", () =>
        {
            var s = Hero(27);
            var converter = Attach(ref s, "01118");
            kit.ClearHand(s);
            var wild = kit.Put(s, "01020", Zone.Hand);
            var energy = kit.Put(s, "01088", Zone.Hand);
            var genius = kit.Put(s, "01089", Zone.Hand);
            s = kit.Apply(s, new(CommandKind.UseAbility, s.Player.Id, converter));
            var sources = e.PaymentSources(s, converter).OrderByDescending(x => x.Id == wild).ToList();
            var pending = s.Payment!;
            var plan = e.BuildPayment(s, converter, pending.Cost, pending.Required, sources);
            Check(plan != null && plan.Cards.ToHashSet().SetEquals([wild, energy, genius]),
                "A wild listed first still fills the missing physical symbol");
            s = kit.Apply(s, MoveCommands.Pay(s.Player.Id, converter, plan!));
            Check(s.Zones[Zone.EncounterDiscard].Contains(converter), "The generated payment removes the attachment");
        });

        Test("C2 Sonic Converter: +1 ATK; Klaw stuns the character he damages", () =>
        {
            var s = Hero(28); Attach(ref s, "01118"); Stack(s, "01186", "01186");
            Check(e.VillainAttack(s) == 1, "Klaw I ATK 0 + 1");
            s = Attack(s, s.Villain.CardId);
            Check(s.Player.Health == 9 && s.Player.Status.Stunned == 1, "1 damage, hero stunned");
            var ally = Hero(29); Attach(ref ally, "01118"); Stack(ally, "01186", "01186"); var hulk = kit.Put(ally, "01050", Zone.Allies);
            ally = kit.Settle(e.ActivateEnemy(ally, ally.Villain.CardId, attack: true), defender: hulk);
            Check(ally.Cards[hulk].Damage == 1 && ally.Cards[hulk].Status.Stunned == 1 && ally.Player.Status.Stunned == 0, "The defending ally is damaged and stunned");
        });

        Test("C2 Sonic Boom: spend energy, mental and physical, or exhaust each character; its boost", () =>
        {
            var s = Hero(30); kit.ClearHand(s); var ally = kit.Put(s, "01084", Zone.Allies);
            s = kit.Settle(e.RevealEncounter(s, kit.Put(s, "01123", Zone.EncounterDeck)));
            Check(!s.Cards[s.Player.IdentityId].Ready && !s.Cards[ally].Ready, "Cannot pay: each character exhausted");
            var pay = Hero(31); kit.ClearHand(pay);
            var energy = kit.Put(pay, "01088", Zone.Hand); var genius = kit.Put(pay, "01089", Zone.Hand); var strength = kit.Put(pay, "01090", Zone.Hand);
            pay = e.RevealEncounter(pay, kit.Put(pay, "01123", Zone.EncounterDeck));
            while (pay.Decision is null) pay = pay.Acknowledgment is not null ? kit.Ack(pay) : kit.Apply(pay, new(CommandKind.Interrupt, pay.Player.Id, DecisionId: pay.Window!.Id));
            var wild = kit.Put(pay, "01020", Zone.Hand);   // Hellcat: a wild resource offers every symbol
            pay = kit.Choose(pay, "spend");
            Check(pay.Decision!.Options.Select(o => o.Value).OrderBy(x => x).SequenceEqual(new[] { energy, wild }.OrderBy(x => x)), "Energy: the energy card or the wild card");
            pay = kit.Choose(pay, wild);
            Check(pay.Decision!.Options.Select(o => o.Value).SequenceEqual([genius]), "Mental: only Genius, since Energy cannot pay mental or physical");
            pay = kit.Settle(kit.Choose(kit.Choose(pay, genius), strength));
            Check(pay.Zones[Zone.Hand].SequenceEqual([energy]) && pay.Cards[pay.Player.IdentityId].Ready, "Wild, Genius and Strength spent; hero stays ready");
            var boost = Hero(32); Stack(boost, "01123", "01120");
            boost = Attack(boost, boost.Villain.CardId);
            Check(boost.Player.Health == 9 && !boost.Cards[boost.Player.IdentityId].Ready, "Boost: the attack damaged the hero, who is exhausted");
        });

        Test("C3c Sonic Boom reassigns selected wild resources to complete atomic payment", () =>
        {
            // RR Resources / Wild Resource: wild resources may substitute for any type.
            // None of these payments has a printed physical resource.
            foreach (var codes in new[] { new[] { "01020", "01085", "01091" }, new[] { "01020", "01088", "01089" }, new[] { "01020", "01079", "01091" } })
            foreach (var order in new[] { new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 } })
            {
                var s = Hero(33); kit.ClearHand(s);
                var ally = kit.Put(s, "01084", Zone.Allies);
                var sources = codes.Select(code => kit.Put(s, code, Zone.Hand)).ToArray();
                s = e.RevealEncounter(s, kit.Put(s, "01123", Zone.EncounterDeck));
                while (s.Decision is null) s = s.Acknowledgment is not null ? kit.Ack(s) : kit.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: s.Window!.Id));
                s = kit.Choose(s, "spend");
                for (var i = 0; i < order.Length; i++)
                {
                    s = e.Restore(e.Checkpoint(s));
                    Check(s.Decision is not null && s.Decision.Options.Any(o => o.Value == sources[order[i]]), "Payment retains a completable choice after checkpoint restore");
                    Check(sources.All(s.Zones[Zone.Hand].Contains), "No resources spent before payment is complete");
                    s = kit.Choose(s, sources[order[i]]);
                }
                s = kit.Settle(s);
                Check(sources.All(s.Zones[Zone.PlayerDiscard].Contains) && s.Zones[Zone.Hand].Count == 0, "All three selected sources spent, including the wild reassigned to physical");
                Check(s.Cards[s.Player.IdentityId].Ready && s.Cards[ally].Ready, "Completed payment avoids exhausting characters");
            }
        });

        Test("C2 The Masters of Evil puts a Masters of Evil minion into play", () =>
        {
            var s = kit.Start(Setup, 6); ClearMinions(s);
            var scheme = kit.Put(s, "01128", Zone.EncounterDeck);
            var guard = kit.Top(s, Zone.EncounterDeck, "01120");
            var whirlwind = kit.Put(s, "01130", Zone.EncounterDeck); s.Zones[Zone.EncounterDeck].Remove(whirlwind); s.Zones[Zone.EncounterDeck].Insert(1, whirlwind);
            s = kit.Settle(e.RevealEncounter(s, scheme));
            Check(s.Zones[Zone.SideSchemes].Contains(scheme) && s.Cards[scheme].Counters["threat"] == 3, "Side scheme with 3 threat");
            Check(s.Zones[Zone.EncounterDiscard].Contains(guard) && s.Zones[Zone.Minions].SequenceEqual([whirlwind]), "Armored Guard is not a Masters of Evil minion: discarded; Whirlwind in play");
        });
    }
}
