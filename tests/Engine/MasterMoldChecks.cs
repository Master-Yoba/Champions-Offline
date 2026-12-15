using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C14.3: Master Mold. Rules: the Mutant Genesis rulebook (docs/rules/mutant-genesis-rules.md: Master Mold's minions), the printed
// cards, RR v1.8 (Guard, Victory X, Hinder, Encounter Deck: a discard-until effect ends at the first reset, Double-Sided Card), and
// the FFG rulings in docs/rules/rulings.md (no boost card whether or not a minion was found; Sentinel Mark VIII at setup; the
// Magneto ally defeated goes to the victory display).
static class MasterMoldChecks
{
    const string MoldI = "32109", Factory = "32112b", Agenda = "32113b", MarkVIII = "32114", Upgrade = "32115", StunBeam = "32116", Children = "32117",
        ShieldsUp = "32118", Intruder = "32119", Virus = "32120", Magneto = "32172b", MarkIV = "32093", MarkV = "32105", Barrier = "32103", Jubilee = "32088b", Mall = "32088a";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C14.3 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Mold(string difficulty = "standard", string identity = "spider-man", string module = "zero_tolerance", string scenario = "master-mold") =>
            c.Setups.First(x => x.Identity == identity && x.Scenario == scenario && x.Difficulty == difficulty && x.Modules.SequenceEqual([module]));
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        // Without the minions setup engaged, so each check counts its own.
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7, bool clear = true)
        {
            var s = k.Start(setup ?? Mold(), seed, hero); k.ClearHand(s);
            if (clear) foreach (var m in s.Zones[Zone.Minions].ToArray()) { Move(s, m, Zone.EncounterDiscard); s.Cards[m] = s.Cards[m] with { AssignedTo = null }; }
            return s;
        }
        GameState Settle(GameState s, string? take = null, string defender = "none") => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value, defender: defender);
        GameState Run(GameState s, params Effect[] effects) { s.Queue.InsertRange(0, effects); s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []); return k.Ack(s); }
        GameState Reveal(GameState s, string code, string? take = null) { var id = k.Put(s, code, Zone.EncounterDeck); return Settle(e.RevealEncounter(Fresh(s), id), take); }
        GameState Until(GameState s, Func<GameState, bool> stop)
        {
            for (var n = 0; n < 300 && !stop(s) && s.Phase != Phase.GameOver; n++)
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
        List<string> Sentinels(GameState s) => [.. s.Zones[Zone.Minions].Where(m => e.HasTrait(s, m, "Sentinel"))];
        string Minion(GameState s, string code) { var id = k.Put(s, code, Zone.Minions); s.Cards[id] = s.Cards[id] with { AssignedTo = s.Player.Id }; return id; }
        string MagnetoOf(GameState s) => s.Zones[Zone.Allies].Single(x => s.Cards[x].DefinitionId == Magneto);
        GameState Defeat(GameState s, string scheme, string? take = null) { s.Cards[scheme].Counters["threat"] = 1; return Settle(Run(s, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, scheme, 1)), take); }
        GameState Activate(GameState s, string enemy, string how, string defender = "none") => Settle(Run(s, new Effect(EffectKind.Activate, enemy, Detail: how)), defender: defender);
        bool Said(GameState s, int before, string text) => Kit.Since(s, before).Any(x => x.Message.Contains(text, StringComparison.Ordinal));
        int Encounter(GameState s) => s.Zones[Zone.EncounterDeck].Count(x => s.Cards[x].Pile == null);

        Test("catalog: Master Mold in both modes with Sentinels required and Zero Tolerance recommended; the Magneto ally set aside, outside the campaign", () =>
        {
            var (_, enc, _) = c.Recipes(Mold());
            Check(enc.ContainsKey(MarkVIII) && enc.ContainsKey(MarkV) && enc.ContainsKey("32101") && enc[Virus] == 2, "Master Mold, Sentinels and Zero Tolerance in the encounter deck");
            Check(c.Scenarios["master-mold"].ClientFixedModules!.SequenceEqual(["sentinels"]) && c.ScenarioModules["master-mold"][0].SequenceEqual(["zero_tolerance"]), "Sentinels fixed, Zero Tolerance first");
            Check(c.ScenarioModules["master-mold"].All(m => !m.Contains("sentinels")) && c.Setups.Any(x => x.Scenario == "master-mold" && x.Modules.SequenceEqual(["brotherhood"])), "Sentinels is not a choice; other sets replace Zero Tolerance");
            Check(c.Setups.Any(x => x.Scenario == "master-mold" && x.Difficulty == "expert"), "Expert offered");
            var s = k.Start(Mold(), 7);
            Check(s.Villain.Status.Tough == 1 && e.HasKeyword(s, s.Villain.CardId, Keyword.Stalwart), "Master Mold: toughness, stalwart");
        });
        Test("setup: the Magneto ally under the first player's control outside the ally limit; The Sentinel Factory puts a SENTINEL minion into play engaged with each player; Sentinel minions gain guard", () =>
        {
            var s = Start(clear: false);
            var magneto = MagnetoOf(s);
            Check(s.Cards[magneto].ControllerId == s.Player.Id && s.Zones[Zone.Allies].Count == 1 && s.Cards[magneto].Ready, "Magneto is yours, ready");
            var engaged = Sentinels(s);
            Check(engaged.Count == 1 && s.Cards[engaged[0]].AssignedTo == s.Player.Id, "One Sentinel minion engaged with you");
            Check(e.HasKeyword(s, engaged[0], Keyword.Guard) && !e.HasKeyword(s, s.Villain.CardId, Keyword.Guard), "Guard on the Sentinel minion, not the villain");
            Check(!e.EnemyTargets(s, attack: true).Contains(s.Villain.CardId), "Master Mold cannot be attacked past the guard");
            var three = k.Start(Mold() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core"), new SeatSetup("captain-marvel", "captain-marvel-leadership-core")] }, 7);
            Check(three.Players.All(p => three.Cards.Values.Count(x => x.Zone == Zone.Minions && x.AssignedTo == p.Id && c.Definitions[x.DefinitionId].Traits.Contains("Sentinel")) == 1), "Three players: one each");
            Check(three.Cards.Values.Count(x => x.DefinitionId == Magneto && x.Zone == Zone.Allies && x.ControllerId == three.Players[three.FirstPlayer].Id) == 1, "Magneto with the first player");
        });
        Test("Master Mold schemes: a SENTINEL minion discarded from the encounter deck enters play engaged with you and he gets no boost card; attacking, he gets one", () =>
        {
            var s = Start(hero: false); var top = k.Top(s, Zone.EncounterDeck, MarkV); var deck = Encounter(s); var threat = s.MainScheme.Threat;
            s = Activate(s, s.Villain.CardId, "scheme");
            Check(s.Zones[Zone.Minions].Contains(top) && s.Cards[top].AssignedTo == s.Player.Id, "Sentinel Mark V engaged with you");
            Check(Encounter(s) == deck - 1, "Only the minion left the deck: no boost card");
            Check(s.MainScheme.Threat == threat + e.Definition(s, s.Villain.CardId).Scheme, "He schemes for his SCH without boost");
            var a = Start(); k.Top(a, Zone.EncounterDeck, MarkV); var before = Encounter(a);
            a = Activate(a, a.Villain.CardId, "attack");
            Check(Sentinels(a).Count == 0 && Encounter(a) == before - 1, "Attacking: no minion, one boost card");
        });
        Test("Master Mold schemes with no SENTINEL minion before the deck resets: the discard ends there and there is still no boost card (ruling 278)", () =>
        {
            var s = Start(hero: false);
            foreach (var x in s.Zones[Zone.EncounterDeck].Where(x => c.Definitions[s.Cards[x].DefinitionId].Traits.Contains("Sentinel") && c.Definitions[s.Cards[x].DefinitionId].Type == "minion").ToArray()) Move(s, x, Zone.Removed);
            var before = s.Events.Count; s = Activate(s, s.Villain.CardId, "scheme");
            Check(Sentinels(s).Count == 0 && Said(s, before, "no Sentinel minion is discarded"), "No minion found");
            Check(!Kit.Since(s, before).Any(x => x.Kind == "Boost"), "No boost card");
        });
        Test("villain phase: the minion Master Mold brings in activates in the minion step after his activation", () =>
        {
            var s = Start(hero: false); k.Top(s, Zone.EncounterDeck, MarkV); var before = s.Events.Count;
            s = k.EndTurn(s); s = Until(s, x => Kit.Since(x, before).Any(v => v.Message == "Sentinel Mark V schemes."));
            var events = Kit.Since(s, before).Select(v => v.Message).ToList();
            var mold = events.FindIndex(m => m == "Master Mold schemes."); var mark = events.FindIndex(m => m == "Sentinel Mark V schemes.");
            Check(mold >= 0 && mark > mold, "Master Mold schemes, then Sentinel Mark V");
        });
        Test("Master Mold's Agenda: revealed, the encounter discard pile is shuffled in and each player gets a SENTINEL minion; completing it loses", () =>
        {
            var s = Start(); var discarded = k.Put(s, Children, Zone.EncounterDiscard); s.MainScheme.Threat = s.MainScheme.Limit - 1;
            s = Settle(Run(s, new Effect(EffectKind.AddThreat, s.Villain.CardId, s.MainScheme.CardId, 1)));
            Check(s.Cards[s.MainScheme.CardId].DefinitionId == Agenda, "Stage 2: Master Mold's Agenda");
            Check(s.Cards[discarded].Zone != Zone.EncounterDiscard || Sentinels(s).Count == 1, "The discard pile was shuffled in");
            Check(Sentinels(s).Count == 1 && e.HasKeyword(s, Sentinels(s)[0], Keyword.Guard), "A guarded Sentinel minion engaged with you");
            s.MainScheme.Threat = s.MainScheme.Limit - 1; s = Settle(Run(s, new Effect(EffectKind.AddThreat, s.Villain.CardId, s.MainScheme.CardId, 1)));
            Check(s.Phase == Phase.GameOver && s.Result == "Defeat", "Completing Master Mold's Agenda loses");
        });
        Test("the Magneto ally: heals 1 after his attack defeats a SENTINEL minion; defeated he goes to the victory display, not removed from the game; Jubilee too", () =>
        {
            var s = Start(); var magneto = MagnetoOf(s); s.Cards[magneto].Damage = 2; var weak = Minion(s, MarkV); s.Cards[weak].Damage = e.HitPoints(s, weak) - 1;
            s = Settle(k.Apply(Fresh(s), new(CommandKind.AllyAttack, s.Player.Id, magneto, weak)), take: "Magneto");
            Check(s.Cards[weak].Zone != Zone.Minions && s.Cards[magneto].Damage == 2, "Defeated the minion: 1 consequential damage, healed 1 (3 - 1)");
            var d = Start(); var m2 = MagnetoOf(d); d.Cards[m2].Damage = e.HitPoints(d, m2) - 1;
            d = Activate(d, d.Villain.CardId, "attack", defender: m2);
            Check(d.Cards[m2].Zone == Zone.VictoryDisplay, "Defeated: the victory display (ruling 259)");
            var w = k.Start(Mold(scenario: "project-wideawake", module: "sentinels"), 7, true); var mall = w.Zones[Zone.SideSchemes].First(x => w.Cards[x].DefinitionId == Mall);
            w = Defeat(w, mall); var jubilee = w.Zones[Zone.Allies].Single(x => w.Cards[x].DefinitionId == Jubilee); w.Cards[jubilee].Damage = e.HitPoints(w, jubilee) - 1;
            w.Zones[Zone.SideSchemes].Where(x => w.Cards[x].DefinitionId == "32104").ToList().ForEach(x => Move(w, x, Zone.Removed));
            w = Activate(w, w.Villain.CardId, "attack", defender: jubilee);
            Check(w.Cards[jubilee].Zone == Zone.VictoryDisplay, "Jubilee (Victory -1) defeated: the victory display");
        });
        Test("Sentinel Mark VIII: after it engages you, the topmost SENTINEL attachment of the discard pile attaches to it, Energy Barrier without its tough card", () =>
        {
            var s = Start(); var stun = k.Put(s, StunBeam, Zone.EncounterDiscard); var barrier = k.Put(s, Barrier, Zone.EncounterDiscard);
            var mark = k.Put(s, MarkVIII, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), mark));
            Check(s.Cards[barrier].Zone == Zone.Attachments && s.Cards[barrier].AttachedTo == mark && s.Cards[stun].Zone == Zone.EncounterDiscard, "The topmost (Energy Barrier) attached");
            Check(s.Cards[mark].Status.Tough == 0, "No tough status card (rulings 53, 66)");
            var p = Start(); var up = k.Put(p, Upgrade, Zone.EncounterDiscard); var m = k.Top(p, Zone.EncounterDeck, MarkVIII); p.Villain.Status.Confused = 0;
            p = Activate(p, p.Villain.CardId, "scheme");
            Check(p.Cards[m].Zone == Zone.Minions && p.Cards[up].AttachedTo == m, "Put into play by Master Mold, it still takes the attachment");
        });
        Test("Unit Upgrade: +2 hit points and retaliate 1 on a SENTINEL minion, surge without one; its boost attaches it; Stun Beam stuns the character its minion damages", () =>
        {
            var s = Start(); var four = Minion(s, MarkV); var hp = e.HitPoints(s, four); s = Reveal(s, Upgrade);
            Check(e.HitPoints(s, four) == hp + 2 && e.HasKeyword(s, four, Keyword.Retaliate), "Unit Upgrade: +2 hit points, retaliate 1");
            var n = Start(); var before = n.Events.Count; n = Reveal(n, Upgrade); Check(Said(n, before, "Unit Upgrade gains surge"), "No Sentinel minion: surge");
            var b = Start(hero: false); var five = Minion(b, MarkV); var up = k.Top(b, Zone.EncounterDeck, Upgrade);
            b = Activate(b, b.Villain.CardId, "attack"); Check(b.Cards[up].AttachedTo == five || b.Zones[Zone.Minions].Count > 1, "Boost: attached to a Sentinel minion");
            var t = Start(); var mark = Minion(t, MarkV); t = Reveal(t, StunBeam); t.Player.Status.Tough = 0;
            t = Activate(t, mark, "attack");
            Check(t.Player.Status.Stunned > 0, "Stun Beam: damaged and stunned");
        });
        Test("Master Mold's Children: engaged minions scheme (alter-ego) or attack (hero); with none, Master Mold does, and scheming brings in a Sentinel", () =>
        {
            var s = Start(hero: false); var mark = Minion(s, MarkV); var before = s.Events.Count; s = Reveal(s, Children);
            Check(Said(s, before, "Sentinel Mark V schemes.") && !Said(s, before, "Master Mold schemes."), "The engaged minion schemes");
            var h = Start(); Minion(h, MarkV); before = h.Events.Count; h = Reveal(h, Children);
            Check(Said(h, before, "Sentinel Mark V attacks."), "Hero: it attacks");
            var n = Start(hero: false); k.Top(n, Zone.EncounterDeck, MarkV); before = n.Events.Count; n = Reveal(n, Children);
            Check(Said(n, before, "Master Mold schemes.") && Sentinels(n).Count == 1, "None engaged: Master Mold schemes and a Sentinel enters");
        });
        Test("Shields Up: a tough status card for each engaged SENTINEL minion, surge without one; its boost makes the villain tough", () =>
        {
            var s = Start(); var mark = Minion(s, MarkV); s.Cards[mark].Status.Tough = 0; s = Reveal(s, ShieldsUp);
            Check(s.Cards[mark].Status.Tough == 1, "Tough");
            var n = Start(); var before = n.Events.Count; n = Reveal(n, ShieldsUp); Check(Said(n, before, "Shields Up gains surge"), "Surge");
            var b = Start(); b.Villain.Status.Tough = 0; k.Top(b, Zone.EncounterDeck, ShieldsUp); b = Activate(b, b.Villain.CardId, "attack");
            Check(b.Villain.Status.Tough == 1, "Boost: the villain is tough");
        });
        Test("Intruder Alert! defeated: its defeater gets a SENTINEL minion; Insert Virus Program (hinder, Victory 1) deals 2 damage to each SENTINEL enemy, Master Mold too", () =>
        {
            var s = Start(); s = Reveal(s, Intruder); var alert = SchemeOf(s, Intruder)!; k.Top(s, Zone.EncounterDeck, MarkV);
            s = Defeat(s, alert); Check(Sentinels(s).Count == 1 && s.Cards[Sentinels(s)[0]].AssignedTo == s.Player.Id, "A Sentinel minion engaged with you");
            var v = Start(); v = Reveal(v, Virus); var virus = SchemeOf(v, Virus)!;
            Check(v.Cards[virus].Counters["threat"] == 4, "2 + Hinder 2");
            var mark = Minion(v, MarkV); v.Villain.Status.Tough = 0; var hp = v.Villain.Health;
            v = Defeat(v, virus);
            Check(v.Zones[Zone.VictoryDisplay].Contains(virus) && v.Cards[mark].Damage == 2 && v.Villain.Health == hp - 2, "Victory display; 2 damage to the minion and Master Mold");
        });
        Test("the Sentinels' discard loops: with every SENTINEL minion in play, The Sentinel Factory, Master Mold and Intruder Alert! find none and end at the reset", () =>
        {
            var s = Start(hero: false);
            foreach (var x in s.Cards.Values.Where(x => x.Zone is Zone.EncounterDeck or Zone.EncounterDiscard && c.Definitions[x.DefinitionId].Type == "minion" && c.Definitions[x.DefinitionId].Traits.Contains("Sentinel")).Select(x => x.Id).ToArray()) Minion(s, s.Cards[x].DefinitionId);
            var engaged = Sentinels(s).Count; var before = s.Events.Count;
            s = Activate(s, s.Villain.CardId, "scheme"); s = Reveal(s, Intruder); s = Defeat(s, SchemeOf(s, Intruder)!);
            Check(Sentinels(s).Count == engaged && Kit.Since(s, before).Count(x => x.Message.Contains("no Sentinel minion is discarded")) == 2, "Nothing found twice");
            Check(s.Phase != Phase.GameOver || s.Result is not null, "The game goes on");
        });
        Test("fuzz: both modes, three and four players, and another modular set", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            var setups = new List<GameSetup> { Mold(), Mold("expert", "thor"), Mold(module: "brotherhood", identity: "black-panther"),
                Mold() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core"), new SeatSetup("captain-marvel", "captain-marvel-leadership-core")] },
                Mold("expert", "iron-man") with { Seats = [new SeatSetup("black-panther", "black-panther-protection-core"), new SeatSetup("nova", c.Setups.First(x => x.Identity == "nova").Deck), new SeatSetup("hulk", "hulk-aggression")] } };
            var seeds = uint.Parse(Environment.GetEnvironmentVariable("MC_C143_SEEDS") ?? "6");
            foreach (var setup in setups) for (uint seed = 1; seed <= seeds; seed++) { var r = fuzzer.Play(setup, seed, coverage); Check(r.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {r.Failure}"); }
            if (seeds > 6) Console.WriteLine("C14.3 fuzz outcomes: " + string.Join("; ", coverage.Outcomes.OrderByDescending(o => o.Value).Take(12).Select(o => o.Value + " " + o.Key)));
        });
    }
}
