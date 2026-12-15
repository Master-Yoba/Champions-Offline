using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C14.2: Project Wideawake, Zero Tolerance and Sentinels. Rules: the Mutant Genesis rulebook (docs/rules/mutant-genesis-rules.md:
// Operation Zero Tolerance), the printed cards, RR v1.8 (Victory X, Hinder, Permanent, Patrol, Quickstrike), and the FFG rulings
// in docs/rules/rulings.md (an ally defeated by an enemy attack goes under Operation Zero Tolerance wherever it went; Energy
// Barrier attached by another card gives no tough status card).
static class WideawakeChecks
{
    const string Night = "32087b", Mall = "32088a", Jubilee = "32088b", Rictor = "32089", BoomBoom = "32090", Cannonball = "32091", Wolfsbane = "32092",
        MarkIV = "32093", Gauntlet = "32094", LearningAI = "32095", Armor = "32096", SelfRepair = "32097", Detected = "32098", Warn = "32099", Abduction = "32100",
        MarkII = "32101", MarkIII = "32102", Barrier = "32103", Ozt = "32104", MarkV = "32105", MarkVI = "32106", Targeted = "32107", Robots = "32108";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C14.2 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Wide(string difficulty = "standard", string identity = "spider-man", string module = "sentinels", string scenario = "project-wideawake") =>
            c.Setups.First(x => x.Identity == identity && x.Scenario == scenario && x.Difficulty == difficulty && x.Modules.SequenceEqual([module]));
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7) { var s = k.Start(setup ?? Wide(), seed, hero); k.ClearHand(s); return s; }
        GameState Settle(GameState s, string? take = null, string defender = "none") => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value, defender: defender);
        GameState Run(GameState s, params Effect[] effects) { s.Queue.InsertRange(0, effects); s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []); return k.Ack(s); }
        GameState Reveal(GameState s, string code, string? take = null) { var id = k.Put(s, code, Zone.EncounterDeck); return Settle(e.RevealEncounter(Fresh(s), id), take); }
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
        string? SchemeOf(GameState s, string code) => s.Zones[Zone.SideSchemes].FirstOrDefault(x => s.Cards[x].DefinitionId == code);
        int Under(GameState s) => SchemeOf(s, Ozt) is { } o ? s.Zones[Zone.Captured].Count(x => s.Cards[x].AttachedTo == o) : 0;
        string Minion(GameState s, string code) { var id = k.Put(s, code, Zone.Minions); s.Cards[id] = s.Cards[id] with { AssignedTo = s.Player.Id }; return id; }
        string Mine(GameState s, string code, Zone zone) { var id = k.Put(s, code, zone); s.Cards[id] = s.Cards[id] with { ControllerId = s.Player.Id, OwnerId = s.Player.Id }; s.Cards[id].Ready = true; return id; }
        GameState Defeat(GameState s, string scheme, string? take = null) { s.Cards[scheme].Counters["threat"] = 1; return Settle(Run(s, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, scheme, 1)), take); }
        GameState Attack(GameState s, string enemy, string defender = "none") => Settle(Run(s, new Effect(EffectKind.Activate, enemy, Detail: "attack")), defender: defender);
        bool Said(GameState s, int before, string text) => Kit.Since(s, before).Any(x => x.Message.Contains(text, StringComparison.Ordinal));

        Test("catalog: Project Wideawake in both modes with Zero Tolerance required and Sentinels recommended; both sets join every pool; the Captive allies and Mutants at the Mall set aside", () =>
        {
            var (_, enc, _) = c.Recipes(Wide());
            Check(enc.ContainsKey(Ozt) && enc.ContainsKey(MarkII) && enc.ContainsKey(MarkV) && enc[Abduction] == 4 && enc[Warn] == 2, "Project Wideawake, Zero Tolerance and Sentinels in the encounter deck");
            Check(!enc.ContainsKey(Mall) && !enc.ContainsKey(Rictor), "Mutants at the Mall and the Captive allies are not");
            Check(c.Scenarios["project-wideawake"].ClientFixedModules!.SequenceEqual(["zero_tolerance"]) && c.ScenarioModules["project-wideawake"][0].SequenceEqual(["sentinels"]), "Zero Tolerance fixed, Sentinels first");
            Check(c.Setups.Any(x => x.Scenario == "rhino" && x.Modules.SequenceEqual(["zero_tolerance"])) && c.Setups.Any(x => x.Scenario == "klaw" && x.Modules.SequenceEqual(["sentinels"])), "Both join other pools");
        });
        Test("setup: Operation Zero Tolerance and Mutants at the Mall in play; no threat limit; after the mulligan Sentinel's When Revealed reveals Abduction Protocols", () =>
        {
            var s = Start();
            Check(SchemeOf(s, Ozt) is not null && SchemeOf(s, Mall) is not null, "Both side schemes in play");
            Check(e.MainSchemeLimit(s) == int.MaxValue, "Night of the Sentinels prints no threat limit");
            Check(SchemeOf(s, Abduction) is { } a && s.Cards[a].Counters["threat"] == 4, "Abduction Protocols revealed: 2 + Hinder 2");
            Check(s.Zones[Zone.SetAside].Count(x => e.HasTrait(s, x, "Captive")) == 4, "Four Captive allies set aside");
        });
        Test("Night of the Sentinels: at 5 per player threat the first player's top deck card goes under Operation Zero Tolerance and 5 threat is removed; Operation Zero Tolerance stays at 0 threat", () =>
        {
            var s = Start(); s.MainScheme.Threat = 4; var top = s.Zones[Zone.PlayerDeck][0];
            s = Settle(Run(s, new Effect(EffectKind.AddThreat, s.Villain.CardId, s.MainScheme.CardId, 2)));
            Check(s.Cards[top].Zone == Zone.Captured && Under(s) == 1 && s.MainScheme.Threat == 1, "One card under, 6 - 5 threat left");
            var o = SchemeOf(s, Ozt)!; s = Defeat(s, o); Check(s.Zones[Zone.SideSchemes].Contains(o), "Permanent: it stays in play at 0 threat");
        });
        Test("Operation Zero Tolerance: an ally an enemy attack defeats goes facedown under it; X = 3 + players facedown cards lose the game", () =>
        {
            var s = Start(); var ally = Mine(s, "01002", Zone.Allies); s.Cards[ally].Damage = e.HitPoints(s, ally) - 1;
            s = Attack(s, s.Villain.CardId, defender: ally);
            Check(s.Cards[ally].Zone == Zone.Captured && Under(s) == 1, "The defeated ally is under the scheme");
            var l = Start(); for (var i = 0; i < 3; i++) { var x = l.Zones[Zone.PlayerDeck][0]; Move(l, x, Zone.Captured); l.Cards[x].AttachedTo = SchemeOf(l, Ozt); }
            var hurt = Mine(l, "01002", Zone.Allies); l.Cards[hurt].Damage = e.HitPoints(l, hurt) - 1; l = Attack(l, l.Villain.CardId, defender: hurt);
            Check(l.Phase == Phase.GameOver && l.Result == "Defeat" && l.BoundaryReason!.Contains("Operation Zero Tolerance"), "4 facedown cards with one player: the players lose");
        });
        Test("Mutants at the Mall defeated: a SENTINEL minion is revealed and Jubilee enters play under the first player's control, outside the ally limit; her Action deals 2 damage", () =>
        {
            var s = Start(); s = Defeat(s, SchemeOf(s, Mall)!);
            var jubilee = s.Zones[Zone.Allies].Single(x => s.Cards[x].DefinitionId == Jubilee);
            Check(s.Cards[jubilee].ControllerId == s.Player.Id && s.Zones[Zone.Allies].Count == 1, "Jubilee is yours, outside the ally limit");
            Check(s.Zones[Zone.Minions].Any(m => e.HasTrait(s, m, "Sentinel")), "A Sentinel minion was revealed");
            Mine(s, "01088", Zone.Hand); Check(e.CanUseAbility(s, jubilee), "Her Action, with an [energy] to spend");
        });
        Test("Abduction Protocols (Victory 2): its defeat puts a random Captive ally into play under your control", () =>
        {
            var s = Start(); var a = SchemeOf(s, Abduction)!; s = Defeat(s, a);
            Check(s.Zones[Zone.VictoryDisplay].Contains(a), "Victory display");
            Check(s.Zones[Zone.Allies].Count(x => e.HasTrait(s, x, "Captive") && Controls(s, x)) == 1, "One Captive ally in play under your control");
        });
        Test("Captives: Wolfsbane's attacks pierce, Rictor damages the villain and engaged minions, Cannonball takes 1 less consequential damage after defeating a minion, Boom Boom's bombs go off at the end of the phase", () =>
        {
            var s = Start(); var wolf = Mine(s, Wolfsbane, Zone.Allies); Check(e.HasKeyword(s, wolf, Keyword.Piercing), "Wolfsbane: piercing");
            var r = Start(); var rictor = Mine(r, Rictor, Zone.Allies); var minion = Minion(r, MarkIV); r.Villain.Status.Tough = 0; var vh = r.Villain.Health;
            r = Settle(k.Apply(Fresh(r), new(CommandKind.AllyAttack, r.Player.Id, rictor, minion)), take: "Rictor");
            Check(r.Villain.Health == vh - 1, "Rictor's response: 1 damage to the villain");
            var b = Start(); var boom = Mine(b, BoomBoom, Zone.Allies); b.Villain.Status.Tough = 0;
            b = Settle(k.Apply(Fresh(b), new(CommandKind.AllyAttack, b.Player.Id, boom, b.Villain.CardId)), take: "Boom Boom");
            Check(b.Villain.Health < b.Villain.MaxHealth && b.Cards[b.Villain.CardId].Counters.GetValueOrDefault("bomb") == 1, "A bomb counter on the villain");
            var hp = b.Villain.Health; b = k.EndTurn(b); b = Until(b, x => x.Villain.Health <= hp - 2);
            Check(b.Villain.Health <= hp - 2 || b.Phase == Phase.GameOver, "2 damage per bomb at the end of the player phase");
            var cb = Start(); var ball = Mine(cb, Cannonball, Zone.Allies); var weak = Minion(cb, MarkII); cb.Cards[weak].Damage = e.HitPoints(cb, weak) - 1;
            cb = Settle(k.Apply(Fresh(cb), new(CommandKind.AllyAttack, cb.Player.Id, ball, weak)));
            Check(cb.Cards[ball].Damage == 0, "Cannonball: 1 consequential damage, reduced to 0 after defeating a minion");
        });
        Test("Gauntlet Beam (piercing, ranged, +1 ATK), Learning A.I. (retaliate 1, +1 SCH) and Adaptive Armor (+8 hit points) on the villain; Self-Repair", () =>
        {
            var s = Start(); var atk = e.Value(s, s.Villain.CardId, Stat.Attack); s = Reveal(s, Gauntlet);
            Check(e.HasKeyword(s, s.Villain.CardId, Keyword.Piercing) && e.HasKeyword(s, s.Villain.CardId, Keyword.Ranged) && e.Value(s, s.Villain.CardId, Stat.Attack) == atk + 1, "Gauntlet Beam");
            s = Reveal(s, LearningAI); Check(e.HasKeyword(s, s.Villain.CardId, Keyword.Retaliate), "Learning A.I.");
            var hp = s.Villain.MaxHealth; s = Reveal(s, Armor); Check(s.Villain.MaxHealth == hp + 8, "Adaptive Armor: +8 hit points");
            var r = Start(); r.Villain.Health -= 7; r.Villain.Status.Stunned = 1; r = Reveal(r, SelfRepair);
            Check(r.Villain.Status.Stunned == 0 && r.Villain.Status.Tough > 0 && r.Villain.Health == r.Villain.MaxHealth - 2, "Self-Repair: status discarded, tough, 5 healed");
        });
        Test("Mutant Detected: a deck card under Operation Zero Tolerance, or the villain and engaged minions attack you even in alter-ego form", () =>
        {
            var s = Start(hero: false); var id = k.Put(s, Detected, Zone.EncounterDeck); var p = Until(e.RevealEncounter(Fresh(s), id), x => x.Decision is not null);
            Check(e.Checkpoint(Settle(p, "deck")) == e.Checkpoint(Settle(e.Restore(e.Checkpoint(p)), "deck")), "The choice restores");
            var deck = Settle(p, "deck"); Check(Under(deck) == 1, "A deck card under the scheme");
            var before = p.Events.Count; var hp = p.Player.Health; var attack = Settle(p, "attack");
            Check(Said(attack, before, "attack") && attack.Player.Health < hp, "Attacked in alter-ego form");
        });
        Test("Warn the Others: it stays in your play area; after your turn ends it goes under Operation Zero Tolerance; an Alter-Ego Action discards it", () =>
        {
            var s = Start(); s = Reveal(s, Warn); var warn = s.Zones[Zone.Supports].Single(x => s.Cards[x].DefinitionId == Warn);
            s = k.EndTurn(s); s = Until(s, x => x.Cards[warn].Zone == Zone.Captured);
            Check(s.Cards[warn].Zone == Zone.Captured, "Under the scheme after the turn");
            var a = Start(hero: false); a = Reveal(a, Warn); var w2 = a.Zones[Zone.Supports].Single(x => a.Cards[x].DefinitionId == Warn);
            Check(e.CanUseAbility(a, w2), "The Alter-Ego Action");
            a = Settle(k.Apply(Fresh(a), new(CommandKind.UseAbility, a.Player.Id, w2))); Check(a.Cards[w2].Zone != Zone.Supports && !a.Cards[a.Player.IdentityId].Ready, "Discarded, identity exhausted");
        });
        Test("Zero Tolerance: Sentinel Mark II surges with Operation Zero Tolerance in play, else reveals it; Mark III takes Energy Barrier without its tough card; a revealed Energy Barrier gives a Sentinel minion tough and +2 ATK", () =>
        {
            var s = Start(); var before = s.Events.Count; s = Reveal(s, MarkII);
            Check(Kit.Since(s, before).Count(x => x.Message.StartsWith("Revealed ")) >= 2, "Surge: another card revealed");
            var r = Start(Wide(scenario: "rhino", module: "zero_tolerance")); r = Reveal(r, MarkII);
            Check(SchemeOf(r, Ozt) is not null, "Elsewhere: Operation Zero Tolerance is revealed");
            var m = Start(); m = Reveal(m, MarkIII); var three = m.Zones[Zone.Minions].Single(x => m.Cards[x].DefinitionId == MarkIII);
            Check(m.Zones[Zone.Attachments].Any(x => m.Cards[x].DefinitionId == Barrier && m.Cards[x].AttachedTo == three) && m.Cards[three].Status.Tough == 1, "Energy Barrier attached; tough only from its own toughness");
            var b = Start(); var four = Minion(b, MarkIV); var atk = e.Value(b, four, Stat.Attack); b = Reveal(b, Barrier);
            Check(b.Cards[four].Status.Tough == 1 && e.Value(b, four, Stat.Attack) == atk + 2, "Energy Barrier: tough and +2 ATK");
        });
        Test("Sentinels: Targeted for Elimination stops changing to alter-ego form while engaged with a Sentinel minion; Mark V attacks you if it is attached, else reveals it; Relentless Robots cannot be thwarted by players engaged with a Sentinel", () =>
        {
            var s = Start(); s = Reveal(s, Targeted); Check(!FormChangeBlocked(s, s.Player.IdentityId), "Not engaged with a Sentinel: free to change");
            Minion(s, MarkIV); Check(FormChangeBlocked(s, s.Player.IdentityId), "Engaged with a Sentinel minion: no change to alter-ego form");
            var t = s.Zones[Zone.Attachments].Single(x => s.Cards[x].DefinitionId == Targeted);
            s = Settle(k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, t))); Check(!s.Zones[Zone.Attachments].Contains(t), "Its Action discards it");
            var v = Start(); var before = v.Events.Count; v = Reveal(v, MarkV);
            Check(v.Zones[Zone.Attachments].Any(x => v.Cards[x].DefinitionId == Targeted && v.Cards[x].AttachedTo == v.Player.IdentityId), "Mark V reveals Targeted for Elimination");
            before = v.Events.Count; v = Reveal(v, MarkV); Check(Said(v, before, "Sentinel Mark V attacks you"), "Then attacks you");
            var r = Start(); r = Reveal(r, Robots); var robots = SchemeOf(r, Robots)!;
            Check(e.SchemeTargets(r, r.Player.IdentityId).Contains(robots), "Thwartable while not engaged with a Sentinel");
            Minion(r, MarkIV); Check(!e.SchemeTargets(r, r.Player.IdentityId).Contains(robots), "Not while engaged with one");
        });
        Test("fuzz: both modes, three players, and Zero Tolerance and Sentinels against other villains", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            var setups = new List<GameSetup> { Wide(), Wide("expert", "thor"),
                Wide() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core"), new SeatSetup("captain-marvel", "captain-marvel-leadership-core")] },
                Wide("expert", "iron-man") with { Seats = [new SeatSetup("black-panther", "black-panther-protection-core"), new SeatSetup("nova", c.Setups.First(x => x.Identity == "nova").Deck)] },
                Wide(scenario: "rhino", module: "zero_tolerance"), Wide("expert", scenario: "klaw", module: "sentinels"), c.WithChoices(c.Setups.First(x => x.Identity == "spider-man" && x.Scenario == "sabretooth"), ["sentinels", "zero_tolerance"], [])! };
            var seeds = uint.Parse(Environment.GetEnvironmentVariable("MC_C142_SEEDS") ?? "6");
            foreach (var setup in setups) for (uint seed = 1; seed <= seeds; seed++) { var r = fuzzer.Play(setup, seed, coverage); Check(r.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {r.Failure}"); }
            if (seeds > 6) Console.WriteLine("C14.2 fuzz outcomes: " + string.Join("; ", coverage.Outcomes.OrderByDescending(o => o.Value).Take(12).Select(o => o.Value + " " + o.Key)));
        });
    }
}
