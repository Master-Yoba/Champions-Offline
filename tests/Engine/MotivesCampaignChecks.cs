using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C12.8: the Sinister Motives campaign. Rules: the rulebook's Campaign mode rules, Campaign log, Reputation track, Expert
// campaign rules and each scenario's Campaign instructions (docs/rules/sinister-motives-rules.md), and the campaign cards
// (27174–27189).
static class MotivesCampaignChecks
{
    const string Outcry = "27174a", OutcryExpert = "27174b", Smear = "27175", Burglary = "27176", Cat = "27177", Heist = "27178", Rails = "27179", Rubble = "27180",
        Snitches = "27181", Darts = "27182a", Suit = "27183a", Goggles = "27184a", Gauntlet = "27185a", Retinal = "27186a", Knuckles = "27187a", Bracers = "27188a",
        Navigator = "27189a", VenomAlly = "27190", SymbioteSuit = "27191", Light = "27102a";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C12.8 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        string Log(GameState s) => string.Join(" | ", s.Events.TakeLast(12).Select(x => x.Message));
        GameState Settle(GameState s, string? take = null, string defender = "none") => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value, defender: defender);
        GameState Run(GameState s, string? take, params Effect[] effects) { s.Queue.InsertRange(0, effects); s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []); return Settle(k.Ack(s), take); }
        GameState Start(string scenario = "rhino", bool hero = true)
        {
            var s = k.Start(c.Setups.First(x => x.Identity == "spider-man" && x.Scenario == scenario && x.Difficulty == "standard"), 7, hero); k.ClearHand(s);
            foreach (var m in GameEngine.MainSchemes(s)) { m.Limit = 100; m.Threat = 5; }
            return s;
        }
        string Put(GameState s, string code, Zone zone, string? owner = null) { var id = NextId(s); s.Cards[id] = new(id, code, owner ?? s.Player.Id, zone); s.Zones[zone].Add(id); return id; }
        string Scheme(GameState s, string code, int threat) { var id = k.Put(s, code, Zone.SideSchemes); s.Cards[id].Counters["threat"] = threat; return id; }
        var campaign = CampaignPlay.Load(".").Single(x => x.Id == "sinister-motives");
        var now = new DateTime(2026, 10, 28, 12, 0, 0, DateTimeKind.Utc);
        CampaignRun NewRun(bool expert = false) => CampaignPlay.Start(c, campaign, 1, "Test run", expert, 1, expert ? 1 : 0, now);
        GameSetup Launch(CampaignRun run) => CampaignPlay.Launch(c, campaign, run, "spider-man", "spider-man-justice-core", "justice", null, new Random(1));
        string? Logged(CampaignRun run, string key, int? seat = null) => run.Log.FirstOrDefault(l => l.Key == key && l.Seat == seat)?.Value;
        GameState Finish(GameSetup setup, bool won, Action<GameState>? stage = null) { var s = e.Create("chapter", 11, setup: setup); stage?.Invoke(s); s.Phase = Phase.GameOver; s.Result = won ? "Victory" : "Defeat"; s.Queue.Clear(); return s; }
        // A won game with every condition of the reputation track met but the victory display's points.
        void Clean(GameState s)
        {
            foreach (var id in s.Zones[Zone.SideSchemes].Concat(s.Zones[Zone.Minions]).ToList()) Move(s, id, Zone.Removed);
            foreach (var m in GameEngine.MainSchemes(s)) m.Threat = 0;
            s.Counters.Remove("acceleration");
        }

        Test("the campaign: five chapters in order, the campaign cards supported", () =>
        {
            Check(campaign.Chapters.Select(x => x.Scenario).SequenceEqual(["sandman", "venom", "mysterio", "sinister-six", "venom-goblin"]), "Chapters in order");
            Check(new[] { Outcry, OutcryExpert, Smear, Burglary, Rubble, Snitches, Darts, "27189b" }.All(c.Supported.Contains), "The campaign cards are supported");
            Check(campaign.Chapters.All(x => x.Prologue.Length > 100 && x.SetupInstructions.Count > 0 && x.VictoryInstructions.Count > 0), "Each chapter has its prologue and instructions");
        });
        Test("chapter 1: Public Outcry in play with 2 per player notoriety counters, Smear Campaign and a Community Service side scheme in the deck", () =>
        {
            var run = NewRun(); var setup = Launch(run); var s = e.Create("ch1", 5, setup: setup);
            var outcry = s.Zones[Zone.Environments].SingleOrDefault(x => s.Cards[x].DefinitionId == Outcry);
            Check(outcry is not null && s.Cards[outcry].Counters["notoriety"] == 2, "Public Outcry (Standard side), 2 notoriety counters: " + Log(s));
            Check(s.Zones[Zone.EncounterDeck].Any(x => s.Cards[x].DefinitionId == Smear) && s.Zones[Zone.EncounterDeck].Count(x => new[] { Burglary, Cat, Heist, Rails, Rubble }.Contains(s.Cards[x].DefinitionId)) == 1, "Smear Campaign and one Community Service side scheme shuffled in");
            Check(e.Acceleration(s) >= 1, "Its acceleration icon counts");
        });
        Test("Public Outcry loses a counter per minion or side scheme defeated, and goes to the victory display; Smear Campaign", () =>
        {
            var s = Start(); var outcry = Put(s, Outcry, Zone.Environments, "encounter"); s.Cards[outcry].Counters["notoriety"] = 2;
            var side = Scheme(s, c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "side_scheme").Id, 1);
            s = Run(s, null, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, side, 1));
            Check(s.Cards[outcry].Counters.GetValueOrDefault("notoriety") == 1, "A side scheme defeated: 1 counter off: " + Log(s));
            var minion = k.Put(s, c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "minion").Id, Zone.Minions);
            s = Run(s, null, new Effect(EffectKind.Damage, s.Player.IdentityId, minion, 20, Detail: "damage"));
            Check(s.Cards[outcry].Zone == Zone.VictoryDisplay, "The last counter: Public Outcry goes to the victory display");
            var t = Start(); var o2 = Put(t, Outcry, Zone.Environments, "encounter"); t.Cards[o2].Counters["notoriety"] = 1; var smear = k.Put(t, Smear, Zone.EncounterDeck);
            t = Settle(e.RevealEncounter(Fresh(t), smear));
            Check(t.Cards[o2].Counters["notoriety"] == 3 && t.Cards[smear].Zone == Zone.Removed, "Smear Campaign: 2 counters on Public Outcry, then removed from the game");
            var u = Start(); var smear2 = k.Put(u, Smear, Zone.EncounterDeck); var threat = u.MainScheme.Threat;
            u = Settle(e.RevealEncounter(Fresh(u), smear2));
            Check(u.MainScheme.Threat == threat + 2, "Without Public Outcry: 2 threat on the main scheme");
        });
        Test("the Community Service side schemes", () =>
        {
            var s = Start(); var heist = Scheme(s, Heist, 3); var threat = s.MainScheme.Threat;
            s = Run(s, null, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, heist, 2));
            Check(s.MainScheme.Threat == threat + 2, "Henchmen Heist: the threat removed goes onto the main scheme");
            s = Run(s, null, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, heist, 1));
            Check(s.MainScheme.Threat == threat + 2 && s.Cards[heist].Zone != Zone.SideSchemes, "Defeated by the removal: no threat moves (FFG ruling, January 2025)");
            var t = Start(); var cat = Scheme(t, Cat, 3); var hp = t.Player.Health;
            t = Run(t, null, new Effect(EffectKind.RemoveThreat, t.Player.IdentityId, cat, 1));
            Check(hp - t.Player.Health == 2, "Cat in a Tree: 2 indirect damage to thwart it");
            var u = Start(); var burglary = Scheme(u, Burglary, 3); k.Put(u, "01089", Zone.Hand);
            u = Run(u, null, new Effect(EffectKind.RemoveThreat, u.Player.IdentityId, burglary, 1));
            Check(u.Zones[Zone.Hand].Count == 0, "Back Alley Burglary: no [physical] resource, a random discard");
            var w = Start(hero: false); var rails = Scheme(w, Rails, 3); var deck = w.Zones[Zone.PlayerDeck].Count;
            w.Cards[rails].Counters["speed"] = 1; w = k.Settle(k.EndTurn(Fresh(w)));
            Check(w.Cards[rails].Zone == Zone.Removed && w.Events.Any(x => x.Message.Contains("Off the Rails is removed")), "Off the Rails: the second speed counter removes it, 3 cards off each deck: " + Log(w));
            var x = Start(); var rubble = Scheme(x, Rubble, 5); var thwart = e.Value(x, x.Player.IdentityId, Stat.Thwart); var atk = e.Value(x, x.Player.IdentityId, Stat.Attack);
            x = Settle(k.Apply(Fresh(x), new(CommandKind.Thwart, x.Player.Id, TargetId: rubble)));
            Check(x.Cards[rubble].Counters.GetValueOrDefault("threat") == 5 - Math.Max(thwart, atk) || x.Cards[rubble].Zone != Zone.SideSchemes, "Rubble Rescue: the basic thwart uses the higher of ATK and THW");
        });
        Test("Snitches Get Stitches: on the Venom ally, villain attacks go to Venom; defeated, both go to the victory display", () =>
        {
            var s = Start(); var venom = Put(s, VenomAlly, Zone.Allies); s.Cards[venom].Ready = true; var snitches = k.Put(s, Snitches, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), snitches));
            Check(s.Cards[snitches].AttachedTo == venom, "Attached to Venom");
            s.Cards[venom].Damage = 5;
            s = Run(s, null, new Effect(EffectKind.Activate, s.Villain.CardId, Detail: "attack"));
            Check(s.Cards[venom].Zone == Zone.VictoryDisplay && s.Cards[snitches].Zone == Zone.VictoryDisplay, "The attack went to Venom and defeated him: both in the victory display: " + Log(s));
            var t = Start(); var no = k.Put(t, Snitches, Zone.EncounterDeck); t = Settle(e.RevealEncounter(Fresh(t), no));
            Check(t.Events.Any(x => x.Message.Contains("surge", StringComparison.OrdinalIgnoreCase)) || t.Cards[no].Zone != Zone.Attachments, "No Venom: it gains surge");
        });
        Test("S.H.I.E.L.D. Tech: stats and keywords, Retinal Display's target, Propulsion Gauntlet, Wrist Navigator", () =>
        {
            var s = Start(); var atk = e.Value(s, s.Player.IdentityId, Stat.Attack); var thw = e.Value(s, s.Player.IdentityId, Stat.Thwart);
            var goggles = Put(s, Goggles, Zone.Upgrades);
            Check(e.Value(s, s.Player.IdentityId, Stat.Attack) == atk + 1 && e.Value(s, s.Player.IdentityId, Stat.Thwart) == thw - 1 && e.HasKeyword(s, s.Player.IdentityId, Keyword.Overkill), "Laser Goggles: +1 ATK, -1 THW, overkill");
            s.Cards[goggles] = s.Cards[goggles] with { DefinitionId = "27184b" };
            Check(e.Value(s, s.Player.IdentityId, Stat.Attack) == atk + 2 && e.HasKeyword(s, s.Player.IdentityId, Keyword.Piercing), "Enhanced: +2 ATK and piercing");
            var t = Start(); Put(t, Bracers, Zone.Upgrades);
            Check(e.KeywordValue(t, t.Player.IdentityId, Keyword.Retaliate) >= 1 && e.HasKeyword(t, t.Player.IdentityId, Keyword.Steady), "Wave Bracers: retaliate 1 and steady");
            var u = Start(); Put(u, Retinal, Zone.Upgrades); var side = Scheme(u, c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "side_scheme").Id, 9);
            var thwart = e.LegalActions(u).First(a => a.Kind == CommandKind.Thwart);
            Check(thwart.Targets!.SequenceEqual([side]), "Retinal Display: the basic thwart only targets the scheme with the most threat");
            var w = Start(); var gauntlet = Put(w, Gauntlet, Zone.Upgrades); w.Cards[gauntlet].Ready = true; Exhaust(w, w.Player.IdentityId); var hp = w.Player.Health;
            w = Settle(k.Apply(Fresh(w), new(CommandKind.UseAbility, w.Player.Id, gauntlet)));
            Check(w.Cards[w.Player.IdentityId].Ready && hp - w.Player.Health == 2, "Propulsion Gauntlet: 2 indirect damage, ready");
            var x = Start(); var nav = Put(x, Navigator, Zone.Upgrades); var minion = k.Put(x, c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "minion").Id, Zone.EncounterDeck);
            x = Settle(e.RevealEncounter(Fresh(x), minion));
            Check(x.Cards[nav].AttachedTo == minion, "Wrist Navigator attaches to the minion entering play");
            var hand = x.Zones[Zone.Hand].Count;
            x = Run(x, "use", new Effect(EffectKind.Damage, x.Player.IdentityId, minion, 20, Detail: "damage"));
            Check(x.Zones[Zone.Hand].Count == hand + 1 && x.Cards[nav].Zone == Zone.Upgrades && x.Cards[nav].AttachedTo is null, "Defeated: draw 1; it returns to the play area");
        });
        Test("the reputation track: the conditions, the nodes marked, the boxes' choices and records", () =>
        {
            var run = NewRun(); var setup = Launch(run);
            var won = Finish(setup, true, Clean);
            var value = 5;
            var result = CampaignPlay.Record(c, campaign, run, won, now);
            Check(Logged(run, "reputation") == value.ToString(), $"All five conditions but victory points: {value} nodes: {Logged(run, "reputation")}");
            Check(run.Choices.Any(x => x.Key == "shield" && x.Options.Count == 3 && x.Optional) && Logged(run, "osborn") is { Length: > 0 }, "Node 1: three S.H.I.E.L.D. Tech to choose from; an Osborn Tech recorded");
            var shield = run.Choices.First(x => x.Key == "shield");
            CampaignPlay.Decide(run, "shield", shield.Seat, shield.Options[0].Value, now);
            var next = Launch(run);
            Check(next.Campaign!.AddedCards!.ContainsKey(shield.Options[0].Value), "The S.H.I.E.L.D. Tech joins the deck");
            Check(next.Campaign.EncounterCards!.Contains(Logged(run, "osborn")!) && next.Campaign.MainSchemeThreat == 1 && next.Campaign.Steps!.Contains("mulligan"), "Node 1 right: Osborn Tech shuffled in; node 5: 1 threat per player, an extra mulligan");
            var s = e.Create("ch2", 5, setup: next);
            Check(s.Zones[Zone.Upgrades].Any(x => s.Cards[x].DefinitionId == shield.Options[0].Value), "The Setup upgrade begins the game in play");
        });
        Test("chapters 3–5: the Venom ally, Waking Nightmare on Light at the End, Last Ones Standing as Sinister Assault minions, the final score", () =>
        {
            var run = NewRun(); run.ChapterIndex = 2;
            var s = e.Create("ch3", 5, setup: Launch(run));
            Check(s.Zones[Zone.Allies].Any(x => s.Cards[x].DefinitionId == VenomAlly && s.Cards[x].OwnerId == s.Players[s.FirstPlayer].Id) && s.Zones[Zone.EncounterDeck].Any(x => s.Cards[x].DefinitionId == Snitches), "Mysterio: the Venom ally in play; Snitches Get Stitches shuffled in");
            var illusion = c.Definitions.Values.First(d => d.Traits.Contains("Illusion") && d.Aspect == "encounter").Id;
            var won = Finish(s.Setup, true, g => { Clean(g); Put(g, illusion, Zone.PlayerDeck, "encounter"); Put(g, illusion, Zone.PlayerDeck, "encounter"); });
            CampaignPlay.Record(c, campaign, run, won, now);
            Check(Logged(run, "waking") == "2", "Waking Nightmare: 2 Illusion cards: " + Logged(run, "waking"));
            run.Choices.Clear();
            var four = e.Create("ch4", 5, setup: Launch(run)); var light = four.Zones[Zone.SideSchemes].Single(x => four.Cards[x].DefinitionId == Light);
            Check(four.Cards[light].Counters["threat"] == 20 + 2, "Light at the End: 10 + 10 per player, and 2 for Waking Nightmare: " + four.Cards[light].Counters["threat"]);
            var won4 = Finish(four.Setup, true, Clean);
            CampaignPlay.Record(c, campaign, run, won4, now); run.Choices.Clear();
            var names = Logged(run, "last")!.Split(',', StringSplitOptions.RemoveEmptyEntries);
            Check(names.Length >= 1, "Last Ones Standing: the villains in play: " + Logged(run, "last"));
            var five = Launch(run);
            Check(names.All(n => five.Campaign!.EncounterCards!.Any(code => c.Definitions[code].Name == n && c.Definitions[code].SetCode == "sinister_assault")), "Venom Goblin: their Sinister Assault minions shuffled in");
            var won5 = Finish(five, true, Clean); CampaignPlay.Record(c, campaign, run, won5, now);
            Check(run.Status == "Won" && Logged(run, "final") == Logged(run, "reputation"), "The campaign is won; the final score is the nodes marked");
        });
        Test("prohibited cards; expert: hit points, the heal by encounter cards, Venom Goblin's loss ends the campaign", () =>
        {
            var run = NewRun(expert: true); var setup = Launch(run);
            var s = e.Create("x1", 5, setup: setup);
            Check(s.Zones[Zone.Environments].Any(x => s.Cards[x].DefinitionId == OutcryExpert && s.Cards[x].Counters["notoriety"] == 3), "Expert: Public Outcry's Expert side, 3 counters");
            var won = Finish(setup, true, g => { Clean(g); g.Player.Health = 4; });
            CampaignPlay.Record(c, campaign, run, won, now); run.Choices.Clear();
            Check(Logged(run, "hp", 1) == "4", "Expert: remaining hit points recorded");
            var next = Launch(run);
            Check(next.Campaign!.HitPoints == 4 && next.Campaign.Steps!.Contains("heal"), "Next chapter: 4 hit points, a heal offered");
            var t = e.Create("x2", 5, setup: next); t = k.Apply(t, new(CommandKind.Mulligan, t.Player.Id, CardIds: []));
            for (var n = 0; n < 20 && t.Decision?.Options.Any(o => o.Value == "heal") != true && (t.Decision is not null || t.Acknowledgment is not null); n++)
                t = t.Acknowledgment is not null ? k.Ack(t) : k.Choose(t, t.Decision!.Options.First(o => o.Value is "no" or "keep" or "pass" or "done")?.Value ?? t.Decision.Options[0].Value);
            var dealt = t.Zones[Zone.DealtEncounter].Count;
            if (t.Decision?.Options.Any(o => o.Value == "heal") == true) t = k.Choose(t, "heal");
            Check(t.Player.Health == t.Player.MaxHealth && t.Zones[Zone.DealtEncounter].Count == dealt + 1, "Healed to full by dealing herself 1 encounter card: " + Log(t));
            var p = NewRun(expert: true); p.ChapterIndex = 4;
            var lost = Finish(Launch(p), false); CampaignPlay.Record(c, campaign, p, lost, now);
            Check(p.Status == "Lost", "Expert: losing to Venom Goblin loses the campaign");
            var v = NewRun(); var deck = new Dictionary<string, int>(c.Decks["spider-man-justice-core"].Cards) { [VenomAlly] = 1 };
            var withVenom = CampaignPlay.Launch(c, campaign, v, [new("spider-man", "spider-man-justice-core", "justice", new PlayerDeckList("With Venom", "justice", deck))], new Random(1));
            var g2 = e.Create("prohibited", 5, setup: withVenom);
            Check(!g2.Zones[Zone.PlayerDeck].Concat(g2.Zones[Zone.Hand]).Any(x => g2.Cards[x].DefinitionId == VenomAlly), "The prohibited Venom ally is out of the deck");
        });
        Test("fuzz: each chapter of the campaign, standard and expert", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            for (var chapter = 0; chapter < 5; chapter++)
                foreach (var expert in new[] { false, true })
                {
                    var run = NewRun(expert); run.ChapterIndex = chapter;
                    run.Log.Add(new() { Key = "reputation", Value = "25" }); run.Log.Add(new() { Key = "osborn", Value = "27147,27150" }); run.Log.Add(new() { Key = "last", Value = "Electro,Vulture" });
                    run.Seats[0].Added.Add(Darts);
                    var setup = Launch(run);
                    foreach (var seed in Enumerable.Range(1, 4).Select(i => (uint)i))
                    { var r = fuzzer.Play(setup, seed, coverage, failureDirectory: ".local/evidence/c12.8-fuzz-failures"); Check(r.Passed, $"chapter {chapter + 1} {(expert ? "expert" : "standard")} seed {seed}: {r.Failure}"); }
                }
        });
    }
}
