using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C13.2: Ironheart, her progressing identity, obligation and nemesis set, the pack's aspect and basic cards, and the Zzzax
// modular set. Rules: the printed cards, the Ironheart rulesheet (progressing identity cards), RR v1.8 (Swap, Tough,
// Indirect Damage) and the FFG rulings in docs/rules/rulings.md.
static class IronheartChecks
{
    const string Hero1 = "29001a", Alter1 = "29001b", Hero2 = "29002a", Alter2 = "29002b", Hero3 = "29003a", Alter3 = "29003b",
        Brawn = "29004", FlyOver = "29005", PhotonBeam = "29006", NewAndImproved = "29007", SectorScan = "29008", Stroke = "29009",
        Ronnie = "29010", Tony = "29011", Blasters = "29012", Jets = "29013", Cloud9 = "29014", Falcon = "29015", Patriot = "29016",
        GoAllOut = "29017", PushAhead = "29018", RAndD = "29020", Snowguard = "29023", Vivian = "29024", GoForChampions = "29025",
        Ingenuity = "29027", Setback = "29028", RuleByForce = "29029", Lucia = "29030", CyborgTech = "29031", Retribution = "29032",
        Bombshell = "29033", Wasp = "29034", Pinpoint = "29035", FeedbackLoop = "29036", Zzzax = "29037", Haywire = "29038",
        AirStatic = "29039", Zzzap = "29040", Energy = "01088", Genius = "01089", Strength = "01090", Physical1 = "28002";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C13.2 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Setup(string scenario = "rhino", string identity = "ironheart") => c.Setups.First(x => x.Identity == identity && x.Scenario == scenario && x.Difficulty == "standard");
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        string Log(GameState s) => string.Join(" | ", s.Events.TakeLast(12).Select(x => x.Message));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7)
        {
            var s = k.Start(setup ?? Setup(), seed, hero); k.ClearHand(s);
            foreach (var m in GameEngine.MainSchemes(s)) { m.Limit = 100; m.Threat = 5; }
            return s;
        }
        // Optional responses are taken: the named option, else any but "pass".
        GameState Settle(GameState s, string? take = null) => k.Settle(Fresh(s), choose: x => (take is null ? null : x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value)
            ?? x.Decision!.Options.FirstOrDefault(o => o.Value != "pass")?.Value);
        GameState Play(GameState s, string card, string? target = null, string? take = null, params string[] pay)
        {
            s = k.Apply(Fresh(s), new(CommandKind.InitiatePlay, s.Player.Id, card, target));
            if (s.Payment is not null) s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, target, CardIds: [.. pay]));
            return Settle(s, take);
        }
        GameState Use(GameState s, string card, string? take = null, params string[] pay)
        {
            s = k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, card));
            if (s.Payment is not null) s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, CardIds: [.. pay]));
            return Settle(s, take);
        }
        string Hand(GameState s, string code) => k.Put(s, code, Zone.Hand);
        string Ready(GameState s, string code, Zone zone) { var id = k.Put(s, code, zone); s.Cards[id].Ready = true; return id; }
        string Minion(GameState s) => k.Put(s, c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "minion").Id, Zone.Minions);
        int Progress(GameState s) => s.Cards[s.Player.IdentityId].Counters.GetValueOrDefault("progress");
        string Face(GameState s) => s.Cards[s.Player.IdentityId].DefinitionId;

        Test("the precon, the identity's versions, and Zzzax in every pool", () =>
        {
            var deck = c.Decks["ironheart-leadership"];
            Check(deck.MarvelCdbDeckId == 43982 && DeckRules.Validate(c, "ironheart", "leadership", deck.Cards) is { IsValid: true, Count: 40 }, "MarvelCDB's published precon (43982) is legal (40 cards)");
            Check(new[] { Hero2, Alter2, Hero3, Alter3 }.All(c.Supported.Contains), "Versions 2 and 3 are supported cards");
            Check(c.Setups.Any(x => x.Identity == "ironheart" && x.Scenario == "sinister-six") && c.Setups.Any(x => x.Scenario == "klaw" && x.Modules.SequenceEqual(["zzzax"])), "Offered; Zzzax joins the pool");
            var s = Start(hero: false);
            Check(Face(s) == Alter1 && s.Player.Version == 0 && e.HandSize(s) == 6, "Begins as Version 1 (Riri Williams), hand size 6");
        });
        Test("Child Prodigy places a progress counter, once per round, and again after flipping back to alter-ego", () =>
        {
            var s = Start(hero: false); var g = Hand(s, Genius);
            s = Use(s, s.Player.IdentityId, null, g);
            Check(Progress(s) == 1, "Spend a [mental]: 1 progress counter: " + Log(s));
            Hand(s, Genius);
            Check(!e.LegalActions(s).Any(a => a.Kind == CommandKind.UseAbility && a.SourceId == s.Player.IdentityId), "Limit once per round");
            var r = Start(hero: false); var g2 = Hand(r, Genius); r = Use(r, r.Player.IdentityId, null, g2);
            r = k.Apply(Fresh(r), new(CommandKind.ChangeForm, r.Player.Id)); r.Cards[r.Player.IdentityId].Ready = true; r.TurnUses.Clear(); r.RoundUses.Remove("form-changed:" + r.Player.Id);
            r = Settle(k.Apply(Fresh(r), new(CommandKind.ChangeForm, r.Player.Id))); Hand(r, Genius);
            Check(r.Player.Form == Form.AlterEgo && e.LegalActions(r).Any(a => a.Kind == CommandKind.UseAbility && a.SourceId == r.Player.IdentityId), "Back in alter-ego form: a new instance, usable again");
        });
        Test("Level Up!: six progress counters swap in the next version, keeping damage, status, counters and upgrades", () =>
        {
            var s = Start(); var blasters = Ready(s, "28016", Zone.Upgrades); s.Player.Health -= 3; s.Player.Status.Confused = 1;
            s.Cards[s.Player.IdentityId].Counters["progress"] = 7; Exhaust(s, s.Player.IdentityId); var hp = s.Player.Health;
            s = Use(s, s.Player.IdentityId);
            Check(Face(s) == Hero2 && s.Player.Version == 1 && Progress(s) == 1 && s.Cards[s.Player.IdentityId].Ready, "Version 2, ready, 1 counter left: " + Log(s));
            Check(s.Player.Health == hp && s.Player.Status.Confused == 1 && s.Cards[blasters].Zone == Zone.Upgrades && e.HandSize(s) == 5, $"Damage, confused, the upgrade kept; hand size 5: {s.Player.Health}/{hp} confused {s.Player.Status.Confused} {s.Cards[blasters].Zone} hand {e.HandSize(s)}");
            var r = Fresh(s);
            Check(r.Player.Version == 1 && e.Identity(r).HeroFace == Hero2, "The version survives a checkpoint");
            s.Cards[s.Player.IdentityId].Counters["progress"] = 6;
            s = Use(s, s.Player.IdentityId);
            Check(Face(s) == Hero3 && s.Player.Status.Tough > 0 && e.HandSize(s) == 6, "Version 3, tough, hand size 6");
            s.TurnUses.Clear(); s = k.Apply(Fresh(s), new(CommandKind.ChangeForm, s.Player.Id));
            Check(Face(s) == Alter3, "Changing form: Version 3's Riri Williams");
        });
        Test("Maximum Efficiency has no limit; Photon Blasters and Propulsion Jets use the version number", () =>
        {
            var s = Start(); s.Player.Version = 2; s.Cards[s.Player.IdentityId] = s.Cards[s.Player.IdentityId] with { DefinitionId = Hero3 };
            s.Cards[s.Player.IdentityId].Counters["progress"] = 2; var vh = s.Villain.Health;
            s = Use(s, s.Player.IdentityId); s = Use(s, s.Player.IdentityId);
            Check(vh - s.Villain.Health == 4 && Progress(s) == 0, "Twice: 2 damage each: " + Log(s));
            var blasters = Ready(s, Blasters, Zone.Upgrades); var jets = Ready(s, Jets, Zone.Upgrades); var vh2 = s.Villain.Health; var threat = s.MainScheme.Threat;
            Check(e.HitPoints(s, s.Player.IdentityId) == 14, "Each gives +2 hit points");
            s = Use(s, blasters); s = Use(s, jets, "scheme");
            Check(vh2 - s.Villain.Health == 3 && s.MainScheme.Threat == threat - 3, "Version 3: 3 damage and 3 threat");
        });
        Test("Fly Over, Photon Beam, Stroke of Genius and Ronnie Williams place progress counters", () =>
        {
            var s = Start(); var fly = Hand(s, FlyOver); var pay = Hand(s, Energy);
            var side = k.Put(s, c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "side_scheme").Id, Zone.SideSchemes); s.Cards[side].Counters["threat"] = 2;
            s = Play(s, fly, null, side, pay);
            Check(Progress(s) == 2, "The side scheme cleared: 2 progress counters: " + Log(s));
            var beam = Hand(s, PhotonBeam); var p2 = Hand(s, Energy);
            s = Play(s, beam, s.Villain.CardId, null, p2);
            Check(Progress(s) == 3, "Photon Beam on the villain: 1 more");
            var stroke = Hand(s, Stroke); var fluid = Hand(s, "28016"); var hand = s.Zones[Zone.Hand].Count;
            s = k.Apply(Fresh(s), new(CommandKind.InitiatePlay, s.Player.Id, fluid));
            s = Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, fluid, CardIds: [stroke])));
            Check(Progress(s) == 4 && s.Zones[Zone.Hand].Count == hand - 2 + 1, "Stroke of Genius spent: a counter and a card drawn");
            var t = Start(hero: false); var ronnie = Ready(t, Ronnie, Zone.Supports);
            t = Use(t, ronnie, "progress");
            Check(Progress(t) == 1 && !t.Cards[ronnie].Ready, "Ronnie Williams: a counter");
        });
        Test("New and Improved chooses as many options as the version; Sector Scan costs less and shows the encounter top", () =>
        {
            var s = Start(); s.Player.Version = 1; s.Cards[s.Player.IdentityId] = s.Cards[s.Player.IdentityId] with { DefinitionId = Hero2 };
            var nai = Hand(s, NewAndImproved); var g = Hand(s, Genius); var str = Hand(s, Strength); Exhaust(s, s.Player.IdentityId);
            s = Play(s, nai, null, "tough", g, str);
            Check(s.Player.Status.Tough > 0 && s.Events.Count(x => x.Message.StartsWith("New and Improved")) >= 2, "Version 2: two options: " + Log(s));
            var t = Start(); var scan = Hand(t, SectorScan);
            Check(e.Cost(t, scan) == 2, "Version 1: cost 3 − 1");
            var p = Hand(t, Energy);
            t = Play(t, scan, null, null, p);
            Check(GameEngine.EncounterTopVisible(t) && GameEngine.VisibleEncounterTop(t) is not null, "The encounter deck's top card is visible this round");
        });
        Test("A Minor Setback removes a progress counter, else deals a facedown encounter card and shuffles back", () =>
        {
            var s = Start(hero: false); s.Cards[s.Player.IdentityId].Counters["progress"] = 2; var setback = k.Put(s, Setback, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), setback));
            Check(Progress(s) == 1 && s.Cards[setback].Zone == Zone.EncounterDiscard, "A counter removed, discarded");
            var t = Start(hero: false); var s2 = k.Put(t, Setback, Zone.EncounterDeck); var dealt = t.Zones[Zone.DealtEncounter].Count;
            t = Settle(e.RevealEncounter(Fresh(t), s2));
            Check(t.Cards[s2].Zone == Zone.EncounterDeck && t.Zones[Zone.DealtEncounter].Count == dealt + 1, "No counter: dealt a card, shuffled back: " + Log(t));
        });
        Test("Brawn, Tony Stark A.I., Ingenuity and R&D Facility", () =>
        {
            var s = Start(); var brawn = Ready(s, Brawn, Zone.Allies);
            Check(!e.ResourceAbilities(s).Any(a => a.Id == brawn), "Ready: no resource");
            Exhaust(s, brawn);
            Check(e.ResourceAbilities(s).Any(a => a.Id == brawn && a.Symbol == "Mental"), "Exhausted: a [mental] resource");
            var tony = Ready(s, Tony, Zone.Supports); var a = k.Top(s, Zone.PlayerDeck, FlyOver); var b = k.Top(s, Zone.PlayerDeck, PhotonBeam);
            s = Use(s, tony, b);
            Check(s.Cards[b].Zone == Zone.Hand && s.Cards[a].Zone == Zone.PlayerDiscard, "One added, the other discarded");
            var ing = Ready(s, Ingenuity, Zone.Upgrades);
            Check(e.ResourceAbilities(s).Any(x => x.Id == ing && x.Symbol == "Mental"), "Ingenuity: a [mental] resource");
            var rd = Ready(s, RAndD, Zone.Supports); s.Cards[rd].Counters["research"] = 3; var thw = e.Value(s, s.Player.IdentityId, Stat.Thwart);
            s = Use(s, rd, s.Player.IdentityId);
            Check(e.Value(s, s.Player.IdentityId, Stat.Thwart) == thw + 1 && s.Cards[rd].Counters["research"] == 2, "R&D Facility: +1 THW, a research counter spent");
        });
        Test("Leadership: Go All Out, Push Ahead, Patriot, Falcon and Cloud 9", () =>
        {
            var s = Start(); var all = Hand(s, GoAllOut); var en = Hand(s, Energy); var vh = s.Villain.Health;
            var total = e.Value(s, s.Player.IdentityId, Stat.Thwart) + e.Value(s, s.Player.IdentityId, Stat.Attack) + e.Value(s, s.Player.IdentityId, Stat.Defense);
            s = Play(s, all, null, s.Villain.CardId, en);
            Check(vh - s.Villain.Health == total && !s.Cards[s.Player.IdentityId].Ready, $"Go All Out: {total} damage, hero exhausted: " + Log(s));
            var t = Start(); var patriot = Hand(t, Patriot); var p1 = Hand(t, Energy); var p2 = Hand(t, Genius); var atk = e.Value(t, t.Player.IdentityId, Stat.Attack);
            t = Play(t, patriot, null, t.Player.IdentityId, p1, p2);
            Check(e.Value(t, t.Player.IdentityId, Stat.Attack) == atk + 1, "Patriot: +1 to Ironheart's basic powers this round");
            var u = Start(); var cloud = Ready(u, Cloud9, Zone.Allies); var thw = e.Value(u, cloud, Stat.Thwart);
            u = Use(u, cloud);
            Check(e.Value(u, cloud, Stat.Thwart) == thw + 1, "Cloud 9 (Aerial): +1 THW this phase");
            var w = Start(); var falcon = Ready(w, Falcon, Zone.Allies); var patriot2 = Ready(w, Patriot, Zone.Allies); Exhaust(w, patriot2); Hand(w, Energy);
            w = Settle(k.Apply(Fresh(w), new(CommandKind.AllyAttack, w.Player.Id, falcon, w.Villain.CardId)), patriot2);
            Check(w.Cards[patriot2].Ready, "Falcon readies another Champion after attacking: " + Log(w));
        });
        Test("Snowguard's shift counters; Vivian blanks a card's text box this round; \"Go for Champions!\"", () =>
        {
            var s = Start(); var snow = Hand(s, Snowguard); var p1 = Hand(s, Energy); var p2 = Hand(s, Genius);
            s = Play(s, snow, null, "+5 hit points", p1, p2);
            Check(s.Cards[snow].Counters.GetValueOrDefault("shift") == 3 && e.HitPoints(s, snow) == 8 && e.HasKeyword(s, snow, Keyword.Retaliate), $"Three shift counters: +5 hit points, retaliate 1: {s.Cards[snow].Zone} shift {s.Cards[snow].Counters.GetValueOrDefault("shift")} hp {e.HitPoints(s, snow)}: " + Log(s));
            var t = Start(); var minion = Minion(t); var tech = k.Put(t, CyborgTech, Zone.EncounterDeck);
            t = Settle(e.RevealEncounter(Fresh(t), tech));
            Check(e.HasKeyword(t, minion, Keyword.Retaliate), "Cyborg Tech gives retaliate");
            var viv = Hand(t, Vivian); var v1 = Hand(t, Genius);
            t = Play(t, viv, null, tech, v1);
            Check(!e.HasKeyword(t, minion, Keyword.Retaliate) && e.Value(t, minion, Stat.Attack) == c.Definitions[t.Cards[minion].DefinitionId].Attack + 1, "Vivian blanks Cyborg Tech's text, not its +1 ATK: " + Log(t));
            var u = Start(); var gfc = Hand(u, GoForChampions); var g1 = Hand(u, Energy); var g2 = Hand(u, Genius); var hp = u.Player.Health;
            u = Play(u, gfc, null, null, g1, g2);
            Check(u.Cards[gfc].Zone == Zone.Removed, "Removed from the game");
            u = k.Settle(k.EndTurn(Fresh(u)));
            Check(u.Player.Health == hp, "Ironheart (a Champion) takes no damage this round: " + Log(u));
        });
        Test("Bombshell divides her attack's damage; Wasp ignores guard; Pinpoint shuffles a discarded card back", () =>
        {
            var s = Start(); var bomb = Ready(s, Bombshell, Zone.Allies);
            var minion = k.Put(s, "01103", Zone.Minions); var vh = s.Villain.Health; var md = s.Cards[minion].Damage; // Shocker: 3 hit points, no guard
            s = Settle(k.Apply(Fresh(s), new(CommandKind.AllyAttack, s.Player.Id, bomb, s.Villain.CardId)));
            Check(vh - s.Villain.Health == 2 && (s.Cards[minion].Zone != Zone.Minions || s.Cards[minion].Damage == md + 1), "3 damage divided: 2 to the villain, 1 to the minion: " + Log(s));
            var t = Start(); var guard = k.Put(t, "01101", Zone.Minions); var wasp = Ready(t, Wasp, Zone.Allies); // Hydra Mercenary: Guard
            Check(e.AllyAttackTargets(t, wasp).Contains(t.Villain.CardId), "Wasp may attack the villain past a Guard minion");
            var u = Start(); var pin = Ready(u, Pinpoint, Zone.Allies); var rd = Ready(u, RAndD, Zone.Supports); u.Cards[rd].Counters["research"] = 1;
            u = Use(u, rd, u.Player.IdentityId);
            Check(u.Cards[rd].Zone == Zone.PlayerDeck && !u.Cards[pin].Ready, "R&D Facility's last counter spent: shuffled into the deck, not discarded; Pinpoint exhausted: " + Log(u));
        });
        Test("the nemesis set: Lucia von Bardas, Rule by Force, Cyborg Tech, Political Retribution", () =>
        {
            var s = Start(); var scheme = k.Put(s, RuleByForce, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), scheme));
            var acc = e.Acceleration(s);
            var lucia = k.Put(s, Lucia, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), lucia));
            Check(e.Acceleration(s) == acc - 1, "Rule by Force loses its acceleration icon while Lucia is in play");
            var threat = s.Cards[scheme].Counters.GetValueOrDefault("threat"); var retribution = k.Put(s, Retribution, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), retribution));
            Check(s.Cards[scheme].Counters.GetValueOrDefault("threat") == threat + 3, "Political Retribution: 3 threat on Rule by Force: " + Log(s));
            s = k.Settle(k.EndTurn(Fresh(s)));
            Check(s.Cards[lucia].Zone != Zone.Minions || s.Cards[lucia].Status.Tough > 0, "Lucia von Bardas tough after the villain phase");
        });
        Test("Zzzax: Haywire turns your hand's resources into [energy]; Zzzax's X; Feedback Loop; Zzzap!", () =>
        {
            var s = Start(); var g = Hand(s, Genius); var haywire = k.Put(s, Haywire, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), haywire));
            Check(s.Cards[haywire].AttachedTo == s.Player.IdentityId && e.ShownResources(s, g).All(r => r.Symbol == "Energy") && e.ShownResources(s, g).Sum(r => r.Amount) == 2, "Genius counts as 2 [energy]");
            var zzzap = k.Put(s, Zzzap, Zone.EncounterDeck); var hp = s.Player.Health;
            s = Settle(e.RevealEncounter(Fresh(s), zzzap));
            Check(hp - s.Player.Health <= 2, "Zzzap!: up to 2 indirect damage");
            var t = Start(); var ally = Ready(t, Falcon, Zone.Allies); var z = k.Put(t, Zzzax, Zone.Minions);
            Check(e.Value(t, z, Stat.Attack) == c.Definitions[Zzzax].Attack + 1, "Zzzax: +1 ATK for Falcon's printed [energy]");
            var loop = k.Put(t, FeedbackLoop, Zone.EncounterDeck); Hand(t, Energy);
            t = Settle(e.RevealEncounter(Fresh(t), loop));
            Check(t.Cards[loop].Counters.GetValueOrDefault("threat") >= 3 + c.Definitions[FeedbackLoop].BaseThreat, "Feedback Loop: 3 [energy] (2 in hand, 1 in play): " + Log(t));
            var u = Start(); var air = k.Put(u, AirStatic, Zone.Environments); Hand(u, Energy);
            u = Settle(k.Apply(Fresh(u), new(CommandKind.UseAbility, u.Player.Id, air)), "indirect");
            Check(u.Cards[air].Zone == Zone.EncounterDiscard, "Air Static discarded by taking 2 indirect damage");
        });
        Test("the pack's aspect and basic cards with Ironheart and Nova (imported stress decks, fuzz)", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            foreach (var hero in new[] { "ironheart", "nova" }) foreach (var aspect in DeckRules.Aspects)
            {
                var cards = DeckRules.Signature(c, hero);
                var pack = c.Definitions.Values.Where(d => d.PackCode == "ironheart" && (d.Aspect == aspect || d.Aspect == "basic") && d.Type is not ("hero" or "alter_ego")).OrderBy(d => d.Id).ToList();
                foreach (var d in pack) cards[d.Id] = d.Unique ? 1 : d.DeckLimit;
                foreach (var d in c.Definitions.Values.Where(d => d.Aspect == aspect || d.Aspect == "basic").OrderBy(d => d.Id))
                {
                    if (cards.Values.Sum() >= 50) break;
                    if (cards.Keys.Any(code => c.Definitions[code].Name == d.Name)) continue;
                    cards[d.Id] = Math.Min(d.Unique ? 1 : d.DeckLimit, 50 - cards.Values.Sum());
                    if (DeckRules.Validate(c, hero, aspect, cards).Errors.Any(error => !error.StartsWith("A deck has "))) cards.Remove(d.Id);
                }
                Check(DeckRules.Validate(c, hero, aspect, cards) is { IsValid: true, Count: 50 }, hero + " " + aspect + " stress deck: " + string.Join("; ", DeckRules.Validate(c, hero, aspect, cards).Errors));
                Check(pack.All(d => cards.ContainsKey(d.Id)), "All of the pack's cards for this aspect included");
                var setup = k.Setup(hero, "ultron") with { Deck = "2000000291", DeckList = new("Ironheart pack stress", aspect, cards, "test") };
                foreach (var seed in Enumerable.Range(1, 4).Select(i => (uint)i))
                { var result = fuzzer.Play(setup, seed, coverage, failureDirectory: ".local/evidence/c13.2-import-failures"); Check(result.Passed, hero + " " + aspect + " seed " + seed + ": " + result.Failure); }
            }
        });
        Test("fuzz: Ironheart in Sinister Motives campaign chapters, expert, with hit points carried over", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            var campaign = CampaignPlay.Load(".").Single(x => x.Id == "sinister-motives");
            foreach (var chapter in new[] { 0, 2 })
            {
                var run = CampaignPlay.Start(c, campaign, 1, "Ironheart run", true, 1, 1, new DateTime(2026, 10, 28, 12, 0, 0, DateTimeKind.Utc));
                run.ChapterIndex = chapter; run.Seats[0].RemainingHitPoints = 6;
                var setup = CampaignPlay.Launch(c, campaign, run, "ironheart", "ironheart-leadership", "leadership", null, new Random(1));
                foreach (var seed in Enumerable.Range(1, 4).Select(i => (uint)i))
                { var r = fuzzer.Play(setup, seed, coverage, failureDirectory: ".local/evidence/c13.2-fuzz-failures"); Check(r.Passed, $"chapter {chapter + 1} seed {seed}: {r.Failure}"); }
            }
        });
        Test("fuzz: Ironheart against several scenarios and Zzzax, in multiplayer", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            var zzzax = c.Setups.First(x => x.Identity == "spider-man" && x.Scenario == "klaw" && x.Difficulty == "standard" && x.Modules.SequenceEqual(["zzzax"]));
            foreach (var setup in new[] { Setup(), Setup("klaw"), Setup("venom-goblin"), zzzax, Setup("rhino") with { Seats = [new SeatSetup("nova", "nova-aggression")] } })
                foreach (var seed in Enumerable.Range(1, 6).Select(i => (uint)i))
                { var result = fuzzer.Play(setup, seed, coverage); Check(result.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {result.Failure}"); }
        });
    }
}
