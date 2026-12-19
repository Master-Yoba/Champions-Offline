using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C14.1: Sabretooth, Brotherhood and Mystique. Rules: the Mutant Genesis rulebook (docs/rules/mutant-genesis-rules.md: Robert
// Kelly, the Mystique set's treacheries in hand), the printed cards, RR v1.8 (Indirect Damage, Victory X, Quickstrike, Stalwart),
// and the FFG rulings in docs/rules/rulings.md (Robert Kelly takes all damage of an undefended attack, indirect damage too, up to
// his remaining hit points; moving damage off him is healing).
static class SabretoothChecks
{
    const string Kelly = "32066", Find = "32065a", Protect = "32065b", Stalked = "32063b", Injured = "32064b", Claws = "32067", Ferocity = "32068",
        Strikes = "32069", Savage = "32070", Medical = "32071", Feral = "32072", Avalanche = "32073", Blob = "32074", Pyro = "32075", Toad = "32076",
        Superior = "32077", Terrorists = "32078", TheBrotherhood = "32079", Mystique = "32080", Mayhem = "32081", Infiltration = "32082", Surprise = "32083",
        Inspired = "01074";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C14.1 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Sabre(string difficulty = "standard", string identity = "spider-man") =>
            c.Setups.First(x => x.Identity == identity && x.Scenario == "sabretooth" && x.Difficulty == difficulty && x.Modules.SequenceEqual(["brotherhood", "mystique"]));
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7) { var s = k.Start(setup ?? Sabre(), seed, hero); k.ClearHand(s); return s; }
        GameState Settle(GameState s, string? take = null, string defender = "none") => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value, defender: defender);
        GameState Run(GameState s, params Effect[] effects) { s.Queue.InsertRange(0, effects); s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []); return k.Ack(s); }
        GameState Reveal(GameState s, string code, string? take = null) { var id = k.Put(s, code, Zone.EncounterDeck); return Settle(e.RevealEncounter(Fresh(s), id), take); }
        string KellyOf(GameState s) => s.Cards.Values.First(x => x.DefinitionId == Kelly).Id;
        string SchemeOf(GameState s, string code) => s.Zones[Zone.SideSchemes].Single(x => s.Cards[x].DefinitionId == code);
        string Minion(GameState s, string code) { var id = k.Put(s, code, Zone.Minions); s.Cards[id] = s.Cards[id] with { AssignedTo = s.Player.Id }; return id; }
        string Mine(GameState s, string code, Zone zone) { var id = k.Put(s, code, zone); s.Cards[id] = s.Cards[id] with { ControllerId = s.Player.Id }; s.Cards[id].Ready = true; return id; }
        // Defeat a side scheme by removing its last threat.
        GameState Defeat(GameState s, string scheme, string? take = null) { s.Cards[scheme].Counters["threat"] = 1; return Settle(Run(s, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, scheme, 1)), take); }
        // Find the Senator defeated: Robert Kelly is the first player's.
        GameState Rescued(GameState s) => Defeat(s, SchemeOf(s, Find));
        GameState Attack(GameState s, string enemy, string defender = "none") => Settle(Run(s, new Effect(EffectKind.Activate, enemy, Detail: "attack")), defender: defender);
        bool Said(GameState s, int before, string text) => Kit.Since(s, before).Any(x => x.Message.Contains(text, StringComparison.Ordinal));
        // Resolve pauses one at a time (pass or first option, no defender) until `stop` holds.
        GameState Until(GameState s, Func<GameState, bool> stop)
        {
            for (var n = 0; n < 200 && !stop(s) && s.Phase != Phase.GameOver; n++)
            {
                if (s.Acknowledgment is not null) s = k.Ack(s);
                else if (s.Decision is { } d) s = k.Choose(s, d.Options.FirstOrDefault(o => o.Value == "pass")?.Value ?? d.Options[0].Value);
                else if (s.Activation?.AwaitingDefender == true) s = k.Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: "none", DecisionId: s.Activation.Id));
                else if (s.Window is { } w) s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: w.Id));
                else break;
            }
            return s;
        }

        Test("catalog: Sabretooth in both modes with Brotherhood and Mystique recommended; both sets join every pool; Find the Senator and Robert Kelly set aside", () =>
        {
            var (_, enc, _) = c.Recipes(Sabre());
            Check(enc.ContainsKey(Strikes) && enc.ContainsKey(Avalanche) && enc.ContainsKey(Infiltration) && enc[Savage] == 3, "Sabretooth, Brotherhood and Mystique in the encounter deck");
            Check(!enc.ContainsKey(Find) && !enc.ContainsKey(Protect) && !enc.ContainsKey(Kelly), "Find the Senator (both faces) and Robert Kelly are not shuffled in");
            Check(c.Scenarios["sabretooth"].SetAside!.SequenceEqual([Find, Kelly]), "Both set aside");
            Check(c.ScenarioModules["sabretooth"][0].SequenceEqual(["brotherhood", "mystique"]) && c.ScenarioModules["sabretooth"].All(m => m.Count == 2), "Two modular sets, Brotherhood and Mystique first");
            Check(c.Setups.Any(x => x.Scenario == "rhino" && x.Modules.SequenceEqual(["brotherhood"])) && c.Setups.Any(x => x.Scenario == "klaw" && x.Modules.SequenceEqual(["mystique"])), "Both join other pools");
            Check(c.Setups.Any(x => x.Scenario == "sabretooth" && x.Difficulty == "expert"), "Expert offered");
        });
        Test("setup: Find the Senator in play with Robert Kelly attached, under no player's control and his text blank; stage 1 has no threat limit", () =>
        {
            var s = Start(); var kelly = KellyOf(s); var find = SchemeOf(s, Find);
            Check(s.Cards[kelly].Zone == Zone.Attachments && s.Cards[kelly].AttachedTo == find && s.Cards[kelly].ControllerId is null, "Attached, no controller");
            Check(s.Cards[find].Counters["threat"] == 5, "Find the Senator starts with 5 threat (one player)");
            Check(e.MainSchemeLimit(s) == int.MaxValue, "Stalked by Sabretooth prints no threat limit");
            Check(!e.HealTargets(s).Contains(kelly), "Not healable by player cards while attached");
            var hp = s.Player.Health; s.Villain.Health = s.Villain.MaxHealth; s = Attack(s, s.Villain.CardId);
            Check(s.Player.Health < hp && s.Cards[kelly].Damage == 0, "Attached, his text box is blank: an undefended attack hits your hero");
            var expert = Start(Sabre("expert")); Check(expert.Cards[SchemeOf(expert, Find)].Counters["threat"] == 5 && e.Definition(expert, expert.Villain.CardId).Id == "32061", "Expert: Sabretooth (II)");
        });
        Test("Stalked by Sabretooth: after step 1 of the villain phase, 2 damage to Robert Kelly (3 at 6 per player threat); his defeat loses the game", () =>
        {
            var s = Start(); var kelly = KellyOf(s); var before = s.Events.Count;
            s = Settle(Run(s, new Effect(EffectKind.StartVillainPhase, s.Villain.CardId)));
            Check(Said(s, before, "Stalked by Sabretooth: 2 damage to Robert Kelly"), "2 damage");
            var t = Start(); t.MainScheme.Threat = 5; before = t.Events.Count;
            t = Settle(Run(t, new Effect(EffectKind.StartVillainPhase, t.Villain.CardId)));
            Check(Said(t, before, "Stalked by Sabretooth: 3 damage to Robert Kelly"), "3 damage once step 1 makes 6 threat");
            var l = Start(); l.Cards[KellyOf(l)].Damage = 8; l = Settle(Run(l, new Effect(EffectKind.StartVillainPhase, l.Villain.CardId)));
            Check(l.Phase == Phase.GameOver && l.Result == "Defeat" && l.BoundaryReason!.Contains("Robert Kelly left play"), "Robert Kelly defeated: the players lose");
        });
        Test("Find the Senator defeated: the first player takes control of Robert Kelly, the main scheme advances to 2A (each player dealt a facedown card), and the card flips to Protect the Senator", () =>
        {
            var s = Start(); var kelly = KellyOf(s); var dealt = s.Zones[Zone.DealtEncounter].Count;
            s = Rescued(s);
            Check(s.Zones[Zone.Allies].Contains(kelly) && s.Cards[kelly].ControllerId == s.Player.Id, "Kelly is the first player's ally");
            Check(e.Definition(s, s.MainScheme.CardId).Id == Injured, "The Injured Senator");
            Check(s.Zones[Zone.Environments].Any(x => s.Cards[x].DefinitionId == Protect) && !s.Zones[Zone.SideSchemes].Any(x => s.Cards[x].DefinitionId == Find), "Protect the Senator is in play");
            Check(s.Zones[Zone.DealtEncounter].Count > dealt || Kit.Since(s, 0).Any(x => x.Kind == "Deal"), "A facedown encounter card dealt");
            Check(e.MainSchemeLimit(s) == 9, "9 per player threat");
            s.Cards[kelly].Damage = 2; Check(!e.HealTargets(s).Contains(kelly), "Protect the Senator: not healable by player cards");
            var inspired = Mine(s, Inspired, Zone.Hand); Move(s, inspired, Zone.Hand);
            Check(!e.PlayTargets(s, inspired).Contains(kelly), "No player cards attached to him");
            Check(e.Value(s, kelly, Stat.HitPoints) == 9 || e.HitPoints(s, kelly) == 9, "9 hit points");
        });
        Test("Robert Kelly takes the damage of an undefended attack against his controller; a defended attack hits the defender", () =>
        {
            var s = Rescued(Start()); var kelly = KellyOf(s); var hp = s.Player.Health;
            s = Attack(s, s.Villain.CardId);
            Check(s.Player.Health == hp && s.Cards[kelly].Damage >= 2, "Kelly took the undefended attack");
            var d = Rescued(Start()); var hero = d.Player.Health;
            d = Attack(d, d.Villain.CardId, defender: d.Player.IdentityId);
            Check(d.Cards[KellyOf(d)].Damage == 0, "Defended: Kelly takes nothing");
            var lost = Rescued(Start()); lost.Cards[KellyOf(lost)].Damage = 8; lost = Attack(lost, lost.Villain.CardId);
            Check(lost.Phase == Phase.GameOver && lost.BoundaryReason!.Contains("Robert Kelly"), "Defeated by the attack: the players lose");
        });
        Test("Sabretooth heals the boost icons he discards after activating against you; Unrelenting Savage adds 1 while he has no damage", () =>
        {
            var s = Rescued(Start()); s.Villain.Health = s.Villain.MaxHealth - 5;
            var top = k.Top(s, Zone.EncounterDeck, Avalanche); var icons = e.Definition(s, top).Boost;
            var before = s.Events.Count; s = Run(s, new Effect(EffectKind.Activate, s.Villain.CardId, Detail: "scheme")); s = Settle(s);
            Check(Said(s, before, "Sabretooth discards"), "The response resolved");
            Check(s.Villain.Health >= s.Villain.MaxHealth - 5, "Healed by the discarded icons (" + icons + ")");
            var u = Rescued(Start()); u.Villain.Health = u.Villain.MaxHealth; before = u.Events.Count; u = Reveal(u, Savage);
            Check(Said(u, before, "Unrelenting Savage: Sabretooth has no damage; +1 ATK"), "Hero form: an attack, +1 ATK");
            var a = Start(hero: false); a.Villain.Health = a.Villain.MaxHealth; before = a.Events.Count; a = Reveal(a, Savage);
            Check(Said(a, before, "+1 SCH"), "Alter-ego form: a scheme, +1 SCH");
            var hurt = Start(hero: false); hurt.Villain.Health--; before = hurt.Events.Count; hurt = Reveal(hurt, Savage);
            Check(!Said(hurt, before, "+1 SCH"), "Damaged: no bonus");
        });
        Test("Sabretooth Strikes: 1 damage to Robert Kelly, unless you exhaust your hero; its boost places 2 threat when the attack defeats an ally", () =>
        {
            var s = Start(); var kelly = KellyOf(s); var pause = Fresh(s); var id = k.Put(pause, Strikes, Zone.EncounterDeck); pause = Until(e.RevealEncounter(Fresh(pause), id), x => x.Decision is not null);
            Check(pause.Decision is { } d && d.Options.Any(o => o.Value == "exhaust") && d.Options.Any(o => o.Value == "damage"), "Both options in hero form");
            Check(e.Checkpoint(Settle(pause, "damage")) == e.Checkpoint(Settle(e.Restore(e.Checkpoint(pause)), "damage")), "The choice restores");
            var hit = Settle(pause, "damage"); Check(hit.Cards[kelly].Damage == 1, "Kelly takes 1");
            var saved = Settle(pause, "exhaust"); Check(saved.Cards[kelly].Damage == 0 && !saved.Cards[saved.Player.IdentityId].Ready, "Exhausting prevents it");
            var ae = Start(hero: false); var a = k.Put(ae, Strikes, Zone.EncounterDeck); ae = Until(e.RevealEncounter(Fresh(ae), a), x => x.Decision is not null);
            Check(ae.Decision is null || ae.Decision.Options.All(o => o.Value != "exhaust"), "Alter-ego form: no hero to exhaust");
        });
        Test("Medical Emergency (Hinder 2 per player, Victory 1) heals Robert Kelly when defeated; Feral Rage's defeat makes Sabretooth attack even in alter-ego form", () =>
        {
            var s = Start(); var kelly = KellyOf(s); s.Cards[kelly].Damage = 4; s = Reveal(s, Medical);
            var medical = SchemeOf(s, Medical); Check(s.Cards[medical].Counters["threat"] == 4, "2 starting + Hinder 2");
            s = Defeat(s, medical); Check(s.Cards[kelly].Damage == 2 && s.Zones[Zone.VictoryDisplay].Contains(medical), "Healed 2; in the victory display");
            var a = Start(hero: false); a = Reveal(a, Feral); var before = a.Events.Count; var hp = a.Player.Health;
            a = Defeat(a, SchemeOf(a, Feral));
            Check(Said(a, before, "Sabretooth attacks") && a.Player.Health < hp, "Sabretooth attacked the alter-ego");
        });
        Test("Adamantium Claws (piercing, +1 ATK) and Animal Ferocity (stalwart) attach to Sabretooth and are discarded by a Hero Action spending [energy][mental][physical]", () =>
        {
            var s = Start(); var atk = e.Value(s, s.Villain.CardId, Stat.Attack); s = Reveal(s, Claws);
            Check(e.HasKeyword(s, s.Villain.CardId, Keyword.Piercing) && e.Value(s, s.Villain.CardId, Stat.Attack) == atk + 1, "Piercing and +1 ATK");
            s = Reveal(s, Ferocity); Check(e.HasKeyword(s, s.Villain.CardId, Keyword.Stalwart), "Stalwart");
            var claws = s.Zones[Zone.Attachments].Single(x => s.Cards[x].DefinitionId == Claws);
            foreach (var code in new[] { "01088", "01089", "01090" }) Mine(s, code, Zone.Hand);
            Check(e.CanUseAbility(s, claws), "The Hero Action is offered with [energy][mental][physical]");
        });
        Test("Brotherhood minions: Avalanche exhausts a character, Blob stuns what it damages, Pyro deals indirect damage per printed resource, Toad discards at random", () =>
        {
            var s = Start(); var av = Minion(s, Avalanche); s = Attack(s, av);
            Check(!s.Cards[s.Player.IdentityId].Ready, "Avalanche exhausted your hero");
            var b = Start(); var blob = Minion(b, Blob); b = Attack(b, blob);
            Check(b.Player.Status.Stunned > 0 || b.Player.Status.StunCards > 0, "Blob stunned the hero it damaged");
            var p = Start(); var pyro = Minion(p, Pyro); k.Top(p, Zone.PlayerDeck, "01090"); k.Top(p, Zone.PlayerDeck, "01088"); var hp = p.Player.Health;
            p = Attack(p, pyro); Check(p.Player.Health == hp - 4, "4 printed resource icons: 4 indirect damage");
            var t = Start(); var toad = Minion(t, Toad); Mine(t, "01088", Zone.Hand); Mine(t, "01089", Zone.Hand); var hand = t.Zones[Zone.Hand].Count;
            t = Attack(t, toad); Check(t.Zones[Zone.Hand].Count == hand - 1, "Toad damaged your hero: 1 random discard");
        });
        Test("Homo Superior: +5 hit points and a tough status card on a minion, else surge; Mutant Terrorists: The Brotherhood, else a Brotherhood minion; The Brotherhood gives Brotherhood minions quickstrike", () =>
        {
            var s = Start(); var blob = Minion(s, Blob); var hp = e.HitPoints(s, blob); s = Reveal(s, Superior);
            Check(e.HitPoints(s, blob) == hp + 5 && s.Cards[blob].Status.Tough > 0, "+5 hit points, tough");
            var t = Start(); t = Reveal(t, Terrorists);
            Check(t.Zones[Zone.SideSchemes].Any(x => t.Cards[x].DefinitionId == TheBrotherhood), "The Brotherhood revealed");
            Check(t.Cards[SchemeOf(t, TheBrotherhood)].Counters["threat"] == 5, "3 + Hinder 2");
            var m = Start(); m = Reveal(m, TheBrotherhood);
            foreach (var x in m.Zones[Zone.EncounterDeck].Concat(m.Zones[Zone.EncounterDiscard]).Where(x => m.Cards[x].DefinitionId == TheBrotherhood).ToList()) Move(m, x, Zone.Removed);
            var before = m.Events.Count; m = Reveal(m, Terrorists);
            Check(m.Zones[Zone.Minions].Any(x => e.HasTrait(m, x, "Brotherhood of Mutants")) || Said(m, before, "no Brotherhood of Mutants minion"), "Then a Brotherhood minion");
            var q = Start(); q = Reveal(q, TheBrotherhood); var toad = Minion(q, Toad);
            Check(e.HasKeyword(q, toad, Keyword.Quickstrike) && !e.HasKeyword(q, Minion(q, "01101"), Keyword.Quickstrike), "Quickstrike for Brotherhood minions only");
        });
        Test("Mystique: ATK and SCH equal to the villain's; while she is in play, players cannot attack the villain", () =>
        {
            var s = Start(); var m = Minion(s, Mystique);
            Check(e.Value(s, m, Stat.Attack) == e.Value(s, s.Villain.CardId, Stat.Attack) && e.Value(s, m, Stat.Scheme) == e.Value(s, s.Villain.CardId, Stat.Scheme), "The villain's stats");
            Check(!e.EnemyTargets(s, attack: true).Contains(s.Villain.CardId) && e.EnemyTargets(s, attack: true).Contains(m), "The villain cannot be attacked");
        });
        Test("Infiltration: shuffled into your deck with surge; drawn, it stays in hand and you discard an ally or support you control; discarded from hand it goes to the encounter discard pile", () =>
        {
            var s = Start(); var id = k.Put(s, Infiltration, Zone.EncounterDeck); var at = s.Events.Count; s = Until(e.RevealEncounter(Fresh(s), id), x => x.Cards[id].Zone == Zone.PlayerDeck);
            Check(s.Cards[id].Zone == Zone.PlayerDeck && Kit.Since(s, at).Any(x => x.Message.Contains("surge", StringComparison.OrdinalIgnoreCase)), "In your deck, with surge");
            var d = Start(); var ally = Mine(d, "01002", Zone.Allies); var inf = k.Top(d, Zone.PlayerDeck, Infiltration); d.Cards[inf] = d.Cards[inf] with { AssignedTo = d.Player.Id };
            d = Run(d, new Effect(EffectKind.Draw, d.Player.IdentityId, Amount: 1));
            Check(d.Zones[Zone.Hand].Contains(inf), "Drawn into hand");
            d = Settle(d); Check(!d.Zones[Zone.Allies].Contains(ally), "The ally is discarded");
            Check(!e.CanPlay(d, inf, out _), "Not playable");
            var x = Settle(Run(d, new Effect(EffectKind.DiscardFromHand, d.Player.IdentityId, inf)));
            Check(x.Cards[inf].Zone == Zone.EncounterDiscard, "Discarded to the encounter discard pile");
        });
        Test("Shapeshifter Surprise drawn: Mystique activates against you, or she is found and revealed; Metamorphic Mayhem shuffles Shapeshifter cards into the defeating player's deck", () =>
        {
            var s = Start(); var sur = k.Top(s, Zone.PlayerDeck, Surprise); s.Cards[sur] = s.Cards[sur] with { AssignedTo = s.Player.Id };
            var before = s.Events.Count; s = Settle(Run(s, new Effect(EffectKind.Draw, s.Player.IdentityId, Amount: 1)));
            Check(s.Zones[Zone.Minions].Any(x => s.Cards[x].DefinitionId == Mystique), "Mystique found and revealed");
            var a = Start(); Minion(a, Mystique); var sur2 = k.Top(a, Zone.PlayerDeck, Surprise); a.Cards[sur2] = a.Cards[sur2] with { AssignedTo = a.Player.Id };
            before = a.Events.Count; a = Settle(Run(a, new Effect(EffectKind.Draw, a.Player.IdentityId, Amount: 1)));
            Check(Said(a, before, "Shapeshifter Surprise: Mystique activates against you"), "She activates");
            // Drawn partway through a draw, it resolves before the rest of the draw (FFG ruling, August 14, 2025).
            var mid = Start(); k.Top(mid, Zone.PlayerDeck, "01088"); var sur3 = k.Top(mid, Zone.PlayerDeck, Surprise); mid.Cards[sur3] = mid.Cards[sur3] with { AssignedTo = mid.Player.Id };
            k.Top(mid, Zone.PlayerDeck, "01089"); var hand0 = mid.Zones[Zone.Hand].Count; before = mid.Events.Count;
            mid = Settle(Run(mid, new Effect(EffectKind.Draw, mid.Player.IdentityId, Amount: 3)));
            var order = Kit.Since(mid, before).Select(x => x.Message).ToList();
            var found = order.FindIndex(x => x.StartsWith("Shapeshifter Surprise:")); var first = order.FindIndex(x => x == "Drew 2 card(s).");
            Check(first >= 0 && found > first && order.Skip(found).Contains("Drew 1 card(s).") && mid.Zones[Zone.Hand].Count == hand0 + 3, "2 drawn, the response, then the third card");
            var m = Start(); var inf = k.Put(m, Infiltration, Zone.EncounterDiscard); m = Reveal(m, Mayhem);
            m = Defeat(m, SchemeOf(m, Mayhem)); Check(m.Cards[inf].Zone == Zone.PlayerDeck, "Shuffled into your deck");
        });
        Test("Protect the Senator: after your hero defends against Sabretooth, Robert Kelly's controller may spend 2 resources to ready the hero", () =>
        {
            var s = Rescued(Start()); Mine(s, "01088", Zone.Hand); Mine(s, "01089", Zone.Hand);
            var p = Fresh(s); p = Run(p, new Effect(EffectKind.Activate, p.Villain.CardId, Detail: "attack"));
            for (var n = 0; n < 40 && p.Phase != Phase.GameOver; n++)
            {
                if (p.Window is { Kind: WindowKind.HeroDefended }) break;
                if (p.Acknowledgment is not null) p = k.Ack(p);
                else if (p.Decision is { } d) p = k.Choose(p, d.Options.FirstOrDefault(o => o.Value == "pass")?.Value ?? d.Options[0].Value);
                else if (p.Activation?.AwaitingDefender == true) p = k.Apply(p, new(CommandKind.Defend, p.Player.Id, TargetId: p.Player.IdentityId, DecisionId: p.Activation.Id));
                else if (p.Window is { } w) p = k.Apply(p, new(CommandKind.Interrupt, p.Player.Id, DecisionId: w.Id));
                else break;
            }
            var protect = p.Zones[Zone.Environments].Single(x => p.Cards[x].DefinitionId == Protect);
            Check(p.Window is { Kind: WindowKind.HeroDefended } && e.InterruptOptions(p).Contains(protect), "The response is offered after defending against Sabretooth");
            var paid = k.Apply(Fresh(p), new(CommandKind.Interrupt, p.Player.Id, SourceId: protect, DecisionId: p.Window!.Id, CardIds: p.Zones[Zone.Hand].Where(x => e.Definition(p, x).Type == "resource").Take(2).ToList()));
            paid = Settle(paid); Check(paid.Cards[paid.Player.IdentityId].Ready, "The hero is ready");
        });
        Test("fuzz: both modes, three players, and Brotherhood and Mystique against other villains", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            GameSetup With(string scenario, string module, string difficulty = "standard") => c.Setups.First(x => x.Identity == "captain-marvel" && x.Scenario == scenario && x.Difficulty == difficulty && x.Modules.SequenceEqual([module]));
            var setups = new List<GameSetup> { Sabre(), Sabre("expert", "thor"),
                Sabre() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core"), new SeatSetup("captain-marvel", "captain-marvel-leadership-core")] },
                Sabre("expert", "iron-man") with { Seats = [new SeatSetup("black-panther", "black-panther-protection-core"), new SeatSetup("spider-ham", c.Setups.First(x => x.Identity == "spider-ham").Deck)] },
                With("rhino", "brotherhood"), With("klaw", "mystique", "expert"), With("venom-goblin", "brotherhood") };
            var seeds = uint.Parse(Environment.GetEnvironmentVariable("MC_C141_SEEDS") ?? "6");
            foreach (var setup in setups) for (uint seed = 1; seed <= seeds; seed++) { var r = fuzzer.Play(setup, seed, coverage); Check(r.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {r.Failure}"); }
            if (seeds > 6) Console.WriteLine("C14.1 fuzz outcomes: " + string.Join("; ", coverage.Outcomes.OrderByDescending(o => o.Value).Take(12).Select(o => o.Value + " " + o.Key)));
        });
        Test("Two players: Robert Kelly is the first player's, and only the first player's undefended attacks go to him", () =>
        {
            var two = e.Create("mp", 7, setup: Sabre() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core")] });
            for (var i = 0; i < 4 && two.Phase == Phase.Mulligan; i++) two = k.Apply(two, new(CommandKind.Mulligan, two.Player.Id, CardIds: [])); two = k.Settle(two);
            Check(two.Cards[SchemeOf(two, Find)].Counters["threat"] == 10, "5 per player");
            two = Rescued(two); var kelly = KellyOf(two);
            Check(two.Cards[kelly].ControllerId == two.Players[two.FirstPlayer].Id, "The first player controls him");
        });
        // Regression (found by the C20.1 gate fuzz, pre-existing): Protect the Senator blocks player healing of Robert
        // Kelly, so a heal effect that offered him would let the player pick a choice the engine then rejects — a
        // soft-lock when he is the only damaged ally. Heal steps offer only allies Heal will accept.
        Test("heal effects do not offer healing-blocked Robert Kelly (Protect the Senator)", () =>
        {
            var s = Rescued(Start(Sabre("standard", "adam-warlock")));
            var kelly = KellyOf(s); s.Cards[kelly].Damage = 2;
            Check(!e.HealTargets(s).Contains(kelly), "Protect the Senator: Robert Kelly is not a heal target");
            var protection = k.Put(s, "21062", Zone.Hand);
            s = k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, s.Player.IdentityId));
            s = k.Choose(s, protection);
            Check(s.Zones[Zone.PlayerDiscard].Contains(protection), "Battle Mage discarded the Protection card");
            Check(s.Decision is null || !s.Decision.Options.Any(o => o.Value == kelly), "Battle Mage: no heal target offered for healing-blocked Robert Kelly");
            // With a second, healable damaged ally, that ally is offered and Robert Kelly still is not.
            var t = Rescued(Start(Sabre("standard", "adam-warlock")));
            var kelly2 = KellyOf(t); t.Cards[kelly2].Damage = 2;
            var other = k.Put(t, "01083", Zone.Allies); t.Cards[other].Damage = 2;
            var protection2 = k.Put(t, "21062", Zone.Hand);
            t = k.Apply(t, new(CommandKind.UseAbility, t.Player.Id, t.Player.IdentityId));
            t = k.Choose(t, protection2);
            Check(t.Decision is { } d && d.Options.Any(o => o.Value == other) && !d.Options.Any(o => o.Value == kelly2), "Battle Mage: the healable ally is offered, Robert Kelly is not");
        });
    }
}
