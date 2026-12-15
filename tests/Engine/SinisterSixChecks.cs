using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C12.4: The Sinister Six, Guerrilla Tactics and Sinister Assault. Rules: the Sinister Motives rulebook (the active counter,
// activation order, FAQ), the printed cards, RR v1.8, and the FFG rulings in docs/rules/rulings.md (Light at the End's
// hinder, its flip, Taunting Presence and the villains' When Defeated, the counter moving only after damage to an identity).
static class SinisterSixChecks
{
    const string Light = "27102a", Escape = "27102b", Morale = "27103", Taunting = "27104", Leader = "27105", TakeOne = "27106", Barricade = "27107",
        Flyers = "27108", Robotic = "27110", Partnership = "27111", Surprise = "27112", Decoy = "27142", Coordinated = "27143", Hidden = "27144", Teamwork = "27145", Direction = "27146";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C12.4 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Six(string difficulty = "standard", string identity = "spider-man") => c.Setups.First(x => x.Identity == identity && x.Scenario == "sinister-six" && x.Difficulty == difficulty);
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7) { var s = k.Start(setup ?? Six(), seed, hero); k.ClearHand(s); s.MainScheme.Limit = 100; return s; }
        GameState Settle(GameState s, string? take = null, string defender = "none") => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value, defender: defender);
        GameState Reveal(GameState s, string code, string? take = null) { var id = k.Put(s, code, Zone.EncounterDeck); return Settle(e.RevealEncounter(Fresh(s), id), take); }
        GameState Until(GameState s, Func<GameState, bool> stop, string defender = "none")
        {
            for (var n = 0; n < 200 && !stop(s) && s.Phase != Phase.GameOver; n++)
            {
                if (s.Acknowledgment is not null) s = k.Ack(s);
                else if (s.Decision is { IndirectAmount: not null }) s = k.AllocateIndirect(s);
                else if (s.Decision is { } d) s = k.Choose(s, d.Options.FirstOrDefault(o => o.Value == "pass")?.Value ?? d.Options[0].Value);
                else if (s.Activation?.AwaitingDefender == true) s = k.Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: defender, DecisionId: s.Activation.Id));
                else if (s.Window is { } w) s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: w.Id));
                else break;
            }
            return s;
        }
        GameState Run(GameState s, params Effect[] effects) { s.Queue.InsertRange(0, effects); s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []); return k.Ack(s); }
        bool Quiet(GameState s) => s.Activation is null && s.Decision is null && s.Window is null && s.Acknowledgment is null;
        List<EnemyState> InPlay(GameState s) => GameEngine.VillainsInPlay(s).ToList();
        string LightOf(GameState s) => s.Zones[Zone.SideSchemes].Single(x => s.Cards[x].DefinitionId is Light or Escape);
        // Exactly these villains (by activation order) in play, the active counter on the first.
        GameState Only(GameState s, params int[] orders)
        {
            foreach (var v in s.Villains)
            {
                var want = orders.Contains(v.Order);
                if (want && v.Defeated) { Move(s, v.CardId, Zone.Villain); v.Defeated = false; v.Health = v.MaxHealth; }
                if (!want && !v.Defeated) { Move(s, v.CardId, Zone.SetAside); v.Defeated = true; }
            }
            s.ActiveVillain = s.Villains.FindIndex(v => v.Order == orders[0]); return s;
        }
        EnemyState V(GameState s, int order) => s.Villains.Single(v => v.Order == order);
        GameState Attack(GameState s, string target) => k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: target));

        Test("catalog: six one-stage villains, no modular set, Guerrilla Tactics included; the two new sets join every pool", () =>
        {
            Check(c.Scenarios["sinister-six"].VillainList.Count == 6 && c.ScenarioModules["sinister-six"].All(m => m.Count == 0), "Six villains, no modular set");
            var (_, enc, _) = c.Recipes(Six()); Check(enc.ContainsKey(Light) && !enc.ContainsKey(Escape) && enc.ContainsKey(Decoy), "One Light at the End; Guerrilla Tactics in the deck");
            Check(c.Setups.Any(x => x.Scenario == "rhino" && x.Modules.SequenceEqual(["guerrilla_tactics"])) && c.Setups.Any(x => x.Scenario == "rhino" && x.Modules.SequenceEqual(["sinister_assault"])), "Both sets join the pool");
        });
        Test("setup: players + 1 villains at random, the active counter on the lowest order, the rest set aside; Light at the End with 10 + 10 per player", () =>
        {
            var s = k.Start(Six(), 7);
            Check(InPlay(s).Count == 2 && s.Villain == InPlay(s).OrderBy(v => v.Order).First() && s.Villains.Count(v => v.Defeated) == 4, "Solo: 2 in play, 4 set aside");
            Check(s.Cards[LightOf(s)].Counters["threat"] == 20, "Light at the End: 10 + 10, got " + s.Cards[LightOf(s)].Counters["threat"]);
            var m = e.Create("mp", 7, setup: Six() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core"), new SeatSetup("thor", "thor-aggression")] });
            Check(GameEngine.VillainsInPlay(m).Count() == 4 && m.Cards[m.Zones[Zone.SideSchemes].Single(x => m.Cards[x].DefinitionId == Light)].Counters["threat"] == 40, "Three players: 4 villains, 40 threat");
        });
        Test("a defeated villain is set aside and removes 4 threat from a side scheme (7 if no other villain is in play); the active counter moves on", () =>
        {
            var s = Only(Start(), 1, 3); V(s, 1).Health = 1; var ock = V(s, 1).CardId; var light = LightOf(s); var threat = s.Cards[light].Counters["threat"];
            s = Settle(Attack(s, ock), light);
            Check(V(s, 1).Defeated && s.Cards[ock].Zone == Zone.SetAside && s.Villain == V(s, 3), "Set aside; the counter goes to Hobgoblin: " + V(s, 1).Defeated + " " + s.Cards[ock].Zone + " " + e.Definition(s, s.Villain.CardId).Name + " | " + string.Join(" | ", s.Events.TakeLast(10).Select(x => x.Message)));
            Check(s.Cards[light].Counters["threat"] == threat - 4 && s.Phase != Phase.GameOver, "4 threat off Light at the End; no win");
            V(s, 3).Health = 1; threat = s.Cards[light].Counters["threat"]; s.Cards[s.Player.IdentityId].Ready = true;
            s = Settle(Attack(s, V(s, 3).CardId), light);
            Check(InPlay(s).Count == 0 && s.Phase != Phase.GameOver && s.Cards[light].Counters["threat"] == threat - 7, "Alone: 7; no villain left in play, and still no win");
        });
        Test("with no villain in play, the villain's activation brings one in by Ambush! (active), and it activates", () =>
        {
            var s = Only(Start(), 2); var only = V(s, 2); Move(s, only.CardId, Zone.SetAside); only.Defeated = true;
            Check(InPlay(s).Count == 0, "None in play");
            s = Until(Run(s, new Effect(EffectKind.Activate, s.Villain.CardId, Detail: "active-villain")), x => x.Activation is not null || x.Phase == Phase.GameOver);
            Check(InPlay(s).Count == 1 && s.Activation is { } a && a.EnemyId == s.Villain.CardId && s.Villain == InPlay(s)[0], "One villain entered with the counter and activates: " + InPlay(s).Count + " " + s.Phase + " " + (s.Activation?.EnemyId ?? "none") + " | " + string.Join(" | ", s.Events.TakeLast(8).Select(x => x.Message)));
        });
        Test("the active counter moves after the villain attacks and damages an identity; not when an ally takes it, nor when stunned", () =>
        {
            var s = Only(Start(), 2, 5); s = Until(Fresh(e.ActivateEnemy(s, V(s, 2).CardId, true)), Quiet);
            Check(s.Villain == V(s, 5), "Electro damaged Spider-Man: the counter moves to Scorpion");
            var a = Only(Start(), 2, 5); var maria = k.Put(a, "01067", Zone.Allies); a.Cards[maria] = a.Cards[maria] with { ControllerId = a.Player.Id }; a.Cards[maria].Ready = true;
            a = Until(Fresh(e.ActivateEnemy(a, V(a, 2).CardId, true)), Quiet, defender: maria);
            Check(a.Villain == V(a, 2), "Maria Hill defended: it stays");
            var st = Only(Start(), 2, 5); V(st, 2).Status.Stunned = 1; st = Until(Fresh(e.ActivateEnemy(st, V(st, 2).CardId, true)), Quiet);
            Check(st.Villain == V(st, 2), "Stunned: it stays (FAQ)");
        });
        Test("Light at the End: its last threat brings Ambush! and the Chase! side (5 threat); clearing that, the players escape and win", () =>
        {
            var s = Only(Start(), 1); var light = LightOf(s); s.Cards[light].Counters["threat"] = 1;
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: light)));
            Check(s.Cards[light].DefinitionId == Escape && s.Cards[light].Counters["threat"] == 5 && InPlay(s).Count == 2, "Flipped with 5 threat; Ambush! added a villain: " + s.Cards[light].DefinitionId + " " + s.Cards[light].Counters["threat"] + " " + InPlay(s).Count + " | " + string.Join(" | ", s.Events.TakeLast(8).Select(x => x.Message)));
            s.Cards[light].Counters["threat"] = 1; s.Cards[s.Player.IdentityId].Ready = true;
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: light)));
            Check(s.Phase == Phase.GameOver && s.Events.Any(x => x.Message.Contains("escape")), "Escaped: the players win");
        });
        Test("the attachments find their villain by order, hit points or ATK, and with none in play bring one in; Take One for the Team; Taunting Presence", () =>
        {
            var s = Only(Start(), 1, 6); var morale = k.Put(s, Morale, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), morale));
            Check(s.Cards[morale].AttachedTo == V(s, 6).CardId && e.Value(s, V(s, 6).CardId, Stat.Attack) == 2 + 2, "Heightened Morale on Vulture (order 6): +2 ATK for 2 villains");
            var l = Only(Start(), 1, 6); var leader = k.Put(l, Leader, Zone.EncounterDeck); l = Settle(e.RevealEncounter(Fresh(l), leader));
            Check(l.Cards[leader].AttachedTo == V(l, 1).CardId && !e.SchemeTargets(l, l.Player.IdentityId).Contains(l.MainScheme.CardId), "Team Leader on Doctor Octopus; its crisis icon guards the main scheme");
            var n = Only(Start(), 1); Move(n, V(n, 1).CardId, Zone.SetAside); V(n, 1).Defeated = true; var t1 = k.Put(n, TakeOne, Zone.EncounterDeck); n = Settle(e.RevealEncounter(Fresh(n), t1));
            Check(InPlay(n).Count == 1 && n.Cards[t1].AttachedTo == n.Villain.CardId, "None in play: Ambush!, then attached to the active villain");
            var t = Only(Start(), 2, 5); var take = k.Put(t, TakeOne, Zone.EncounterDeck); t = Settle(e.RevealEncounter(Fresh(t), take));
            Check(t.Cards[take].AttachedTo == V(t, 5).CardId, "Take One for the Team on Scorpion (3 ATK)");
            k.Reject(t, new(CommandKind.Attack, t.Player.Id, TargetId: V(t, 2).CardId));
            var p = Only(Start(), 1, 4); var light = LightOf(p); var taunt = k.Put(p, Taunting, Zone.EncounterDeck); p = Settle(e.RevealEncounter(Fresh(p), taunt));
            Check(!e.SchemeTargets(p, p.Player.IdentityId).Contains(light), "Taunting Presence: Light at the End cannot be thwarted");
            var host = GameEngine.VillainOf(p, p.Cards[taunt].AttachedTo)!; host.Health = 1; var before = p.Cards[light].Counters["threat"];
            p = Settle(Attack(p, host.CardId), light); Check(p.Cards[light].Counters["threat"] == before - 4, "…but the defeated villain still removes threat from it (ruling 158)");
        });
        Test("Brute Force Barricade blocks the other side schemes; the pair treacheries; Partnership of Pain; Surprise!", () =>
        {
            var s = Only(Start(), 1); var bar = k.Put(s, Barricade, Zone.SideSchemes); s.Cards[bar].Counters["threat"] = 9;
            Check(!e.SchemeTargets(s, s.Player.IdentityId).Contains(LightOf(s)) && e.SchemeTargets(s, s.Player.IdentityId).Contains(bar), "Only the Barricade can be thwarted");
            var f = Only(Start(), 3); var hp = f.Player.Health; f = Reveal(f, Flyers);
            Check(!V(f, 6).Defeated && f.Player.Health <= hp, "Frequent Flyers: Vulture enters; Hobgoblin was in play: 2 indirect damage");
            var r = Only(Start(), 1); r = Reveal(r, Robotic); Check(!V(r, 5).Defeated && r.Player.Status.Confused > 0, "Robotic Enhancements: Scorpion enters; Doctor Octopus in play: confused");
            var pp = Only(Start(), 1, 5); var ppId = k.Put(pp, Partnership, Zone.EncounterDeck); pp = e.RevealEncounter(Fresh(pp), ppId); pp = Until(pp, x => x.Activation is not null);
            Check(pp.Activation is { Attack: true } a && a.EnemyId == V(pp, 5).CardId && a.Amount >= 3 + 2, "Partnership of Pain (hero): Scorpion attacks with +2 (Doctor Octopus' ATK)");
            var sp = Only(Start(), 1); foreach (var v in sp.Villains.Where(v => v.Defeated)) Move(sp, v.CardId, Zone.Removed);
            var light = LightOf(sp); var t0 = sp.Cards[light].Counters["threat"]; sp = Reveal(sp, Surprise);
            Check(sp.Cards[light].Counters["threat"] == t0 + 3, "Surprise! with no set-aside villain: 3 threat on Light at the End");
        });
        Test("Guerrilla Tactics: acceleration and hazard icons per enemy, +1 SCH and ATK, From Every Direction, Life-Size Decoy", () =>
        {
            var s = Only(Start(), 1, 2); var accel = e.Acceleration(s); var co = k.Put(s, Coordinated, Zone.SideSchemes); s.Cards[co].Counters["threat"] = 6;
            Check(e.Acceleration(s) == accel + 2, "Coordinated Effort: 2 enemies, 2 acceleration icons");
            var tw = k.Put(s, Teamwork, Zone.SideSchemes); s.Cards[tw].Counters["threat"] = 5;
            Check(e.Value(s, V(s, 1).CardId, Stat.Scheme) == 2 + 1, "Teamwork: +1 SCH");
            var d = Only(Start(), 1, 2); var threat = d.MainScheme.Threat; d = Reveal(d, Direction); Check(d.MainScheme.Threat == threat + 2, "From Every Direction: 1 per enemy");
            var x = Only(Start(), 1); var decoy = k.Put(x, Decoy, Zone.Minions); x.Cards[decoy] = x.Cards[decoy] with { AssignedTo = x.Player.Id };
            var co2 = k.Put(x, Coordinated, Zone.SideSchemes); x.Cards[co2].Counters["threat"] = 6;
            Check(!e.SchemeTargets(x, x.Player.IdentityId).Contains(co2), "Life-Size Decoy: its engaged player cannot thwart side schemes");
        });
        Test("checkpoint: the defeated villain's side scheme choice restores to the same outcome", () =>
        {
            var s = Only(Start(), 1, 3); V(s, 1).Health = 1; s = Attack(s, V(s, 1).CardId); s = Until(s, x => x.Decision is not null);
            var light = LightOf(s);
            Check(e.Checkpoint(Settle(s, light)) == e.Checkpoint(Settle(e.Restore(e.Checkpoint(s)), light)), "Restores");
        });
        Test("fuzz: both modes, three and four players, and the two sets against other villains", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            GameSetup On(string scenario, string module) => c.Setups.First(x => x.Identity == "spider-man" && x.Scenario == scenario && x.Modules.SequenceEqual([module]));
            var setups = new List<GameSetup> { Six(), Six("expert", "thor"),
                Six() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core"), new SeatSetup("captain-marvel", "captain-marvel-leadership-core")] },
                Six("expert", "iron-man") with { Seats = [new SeatSetup("black-panther", "black-panther-protection-core"), new SeatSetup("hulk", "hulk-aggression"), new SeatSetup("thor", "thor-aggression")] },
                On("rhino", "guerrilla_tactics"), On("klaw", "sinister_assault") };
            foreach (var setup in setups) for (uint seed = 1; seed <= 6; seed++) { var r = fuzzer.Play(setup, seed, coverage); Check(r.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {r.Failure}"); }
        });
    }
}
