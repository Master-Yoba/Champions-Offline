using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C12.5: Venom Goblin, Goblin Gear and Osborn Tech. Rules: the Sinister Motives rulebook (the glider counter, p. 17; FAQ),
// the printed cards, RR v1.8 (Uses), and the FFG rulings in docs/rules/rulings.md (the glider's move on a tie, the second
// sentence after no move, crisis on the glider's scheme only, the bombs' cost).
static class VenomGoblinChecks
{
    const string Skies = "27116b", Lower = "27117a", Midtown = "27118a", Upper = "27119a", LowerEnv = "27117b", MidtownEnv = "27118b", UpperEnv = "27119b",
        GoblinI = "27113", GoblinII = "27114", GoblinIII = "27115", WeAreOne = "27120", Berserker = "27121", Monstrosity = "27122", Thrall = "27123",
        Festering = "27124", JoyRide = "27125", Panic = "27126", AdvancedGlider = "27136", Concussive = "27137", Incendiary = "27138", Smoke = "27139",
        Limitless = "27140", Remote = "27141", ArmCannon = "27147", IonicBoots = "27148", Kinetic = "27149", Neocarbon = "27150", Gauntlet = "27151",
        Tracking = "27152", NowOrNever = "27130", EnragedSymbiote = "27167";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C12.5 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Goblin(string difficulty = "standard", string identity = "spider-man", string module = "goblin_gear") =>
            c.Setups.First(x => x.Identity == identity && x.Scenario == "venom-goblin" && x.Difficulty == difficulty && x.Modules.SequenceEqual([module]));
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        string Log(GameState s) => string.Join(" | ", s.Events.TakeLast(12).Select(x => x.Message));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7)
        {
            var s = k.Start(setup ?? Goblin(), seed, hero); k.ClearHand(s);
            foreach (var m in GameEngine.MainSchemes(s)) m.Limit = 100;
            return s;
        }
        GameState Settle(GameState s, string? take = null, string defender = "none") => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value, defender: defender);
        GameState Reveal(GameState s, string code, string? take = null) { var id = k.Put(s, code, Zone.EncounterDeck); return Settle(e.RevealEncounter(Fresh(s), id), take); }
        GameState Run(GameState s, string? take, params Effect[] effects) { s.Queue.InsertRange(0, effects); s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []); return Settle(k.Ack(s), take); }
        string Card(GameState s, string code) => s.Cards.Values.First(x => x.DefinitionId == code).Id;
        SchemeState Scheme(GameState s, string code) => GameEngine.MainSchemes(s).Single(m => s.Cards[m.CardId].DefinitionId == code);
        string GliderOn(GameState s) => s.Cards[s.MainScheme.CardId].DefinitionId;
        void Threats(GameState s, int lower, int midtown, int upper) { Scheme(s, Lower).Threat = lower; Scheme(s, Midtown).Threat = midtown; Scheme(s, Upper).Threat = upper; }
        string Villain(GameState s) => s.Villain.CardId;
        GameState Activate(GameState s, string? take = null, string detail = "normal") => Run(s, take, new Effect(EffectKind.Activate, Villain(s), Detail: detail));
        // The Venom Goblin stage under test, in place of the current one.
        GameState Stage(GameState s, string code) { var v = s.Villain; s.Cards[v.CardId] = s.Cards[v.CardId] with { DefinitionId = code }; return s; }
        // Bombs enter play with their 2 counters (InitializeInPlay, as a reveal attaches them).
        GameState Attach(GameState s, string code) { var id = k.Put(s, code, Zone.Attachments); s.Cards[id].AttachedTo = Villain(s); if (code is Concussive or Incendiary or Smoke) s.Cards[id].Counters["bomb"] = 2; return s; }
        GameState Environment(GameState s, string code) { k.Put(s, code, Zone.Environments); return s; }
        // The glider counter on that scheme, as MoveGlider leaves it.
        void GliderTo(GameState s, string code)
        {
            var others = s.GliderlessMainSchemes!; var to = others.Single(m => s.Cards[m.CardId].DefinitionId == code);
            others[others.IndexOf(to)] = s.MainScheme; s.MainScheme = to;
        }

        Test("catalog: three main schemes, Skies Over New York set aside, Symbiotic Strength fixed, Goblin Gear by default; both sets join every pool", () =>
        {
            var sc = c.Scenarios["venom-goblin"];
            Check(sc.MainSchemeStages.SequenceEqual([Midtown, Lower, Upper]) && sc.SetAside!.SequenceEqual([Skies]), "Midtown first; Skies set aside");
            var (_, enc, _) = c.Recipes(Goblin());
            Check(enc.ContainsKey(JoyRide) && enc.ContainsKey(AdvancedGlider) && enc.ContainsKey("27164") && !enc.ContainsKey(LowerEnv) && !enc.ContainsKey(Skies), "Venom Goblin, Goblin Gear and Symbiotic Strength in the deck; no environments");
            Check(c.Setups.Any(x => x.Scenario == "rhino" && x.Modules.SequenceEqual(["goblin_gear"])) && c.Setups.Any(x => x.Scenario == "rhino" && x.Modules.SequenceEqual(["osborn_tech"]))
                && c.Setups.Any(x => x.Scenario == "venom-goblin" && x.Modules.SequenceEqual(["osborn_tech"])), "Goblin Gear and Osborn Tech in every pool");
        });
        Test("setup: Lower, Midtown and Upper Manhattan in play with their own threat and limits, the glider on Midtown; expert Venom Goblin (II) deals 2 cards", () =>
        {
            var s = k.Start(Goblin(), 7);
            Check(GameEngine.MainSchemes(s).Count() == 3 && GliderOn(s) == Midtown && s.Zones[Zone.MainSchemeDeck].Count == 0, "Three main schemes, the glider on Midtown");
            Check(Scheme(s, Midtown).Threat == 2 && Scheme(s, Lower).Threat == 1 && Scheme(s, Upper).Threat == 0, "Starting threat 2 / 1 / 0");
            Check(Scheme(s, Midtown).Limit == 12 && Scheme(s, Lower).Limit == 11 && Scheme(s, Upper).Limit == 10, "Limits 12 / 11 / 10");
            Check(s.Cards[Card(s, Skies)].Zone == Zone.SetAside, "Skies Over New York set aside");
            var m = e.Create("mp", 7, setup: Goblin("expert") with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core")] });
            Check(GameEngine.MainSchemes(m).Sum(x => x.Threat) == 6 && GameEngine.MainSchemes(m).All(x => x.Limit % 2 == 0), "Two players: per-player threat and limits");
            Check(m.Players.All(p => m.Zones[Zone.DealtEncounter].Count(x => m.Cards[x].AssignedTo == p.Id) == 2), "Expert: Venom Goblin (II) deals 2 facedown cards to each player");
        });
        Test("step one: each scheme gains its own acceleration and tokens; icons and the global tokens go to the glider's scheme only", () =>
        {
            var s = Start(hero: false); Threats(s, 0, 0, 0);
            foreach (var id in s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).ToArray()) Move(s, id, Zone.Removed);
            var icon = c.Definitions.Values.First(d => d.Type == "side_scheme" && d.Acceleration > 0 && d.Crisis == 0).Id;
            var side = k.Put(s, icon, Zone.SideSchemes); s.Cards[side].Counters["threat"] = 5;
            s.Cards[Card(s, Upper)].Counters[GameEngine.SchemeAcceleration] = 2;
            s.Villain.Status.Confused = 2;
            s = k.Settle(k.EndTurn(Fresh(s)));
            Check(Scheme(s, Midtown).Threat == 2 && Scheme(s, Lower).Threat == 1 && Scheme(s, Upper).Threat == 3, $"Midtown 1 + icon, Lower 1, Upper 1 + 2 tokens: {Scheme(s, Lower).Threat}/{Scheme(s, Midtown).Threat}/{Scheme(s, Upper).Threat} | {Log(s)}");
        });
        Test("acceleration tokens go on the glider's scheme and stay there when it moves", () =>
        {
            var s = Start(); var now = k.Put(s, NowOrNever, Zone.Removed);
            s = Run(s, null, new Effect(EffectKind.Chosen, now, Detail: "acceleration"));
            Check(s.Cards[Card(s, Midtown)].Counters.GetValueOrDefault(GameEngine.SchemeAcceleration) == 1 && s.Counters.GetValueOrDefault("acceleration") == 0, "1 token on Midtown, none global");
            Threats(s, 5, 9, 0); s = Run(s, null, new Effect(EffectKind.Chosen, Villain(s), Detail: "move-least"));
            Check(GliderOn(s) == Upper && s.Cards[Card(s, Midtown)].Counters.GetValueOrDefault(GameEngine.SchemeAcceleration) == 1, "The glider moves to Upper; the token stays on Midtown");
            s = Run(s, null, new Effect(EffectKind.Chosen, now, Detail: "acceleration"));
            Check(s.Cards[Card(s, Upper)].Counters.GetValueOrDefault(GameEngine.SchemeAcceleration) == 1, "The next token goes on Upper");
        });
        Test("the villain schemes on the glider's scheme; Venom Goblin (I) moves the glider to the least threat, then 2 threat or its Special", () =>
        {
            var s = Start(hero: false); Threats(s, 6, 4, 3);
            s = Activate(s, "threat");
            Check(Scheme(s, Midtown).Threat == 4 + 2 && GliderOn(s) == Upper && Scheme(s, Upper).Threat == 3 + 2, $"Schemes 2 on Midtown, moves to Upper, 2 threat there: {Scheme(s, Midtown).Threat} {GliderOn(s)} {Scheme(s, Upper).Threat} | {Log(s)}");
            var t = Start(hero: false); Threats(t, 6, 0, 9); t.Zones[Zone.Hand].Clear();
            t = Activate(t, "special");
            Check(GliderOn(t) == Midtown && t.Events.Any(x => x.Message.Contains("stays on Midtown")) && t.Events.Any(x => x.Message.Contains("Midtown Manhattan's Special")), "No move from the least; the second sentence still resolves (ruling 39)");
        });
        Test("a tie for the least: the glider leaves its scheme for the other (ruling 38); among two others, the first player chooses", () =>
        {
            var s = Start(); Threats(s, 5, 2, 9); var m = s.MainScheme.Threat;
            s = Run(s, null, new Effect(EffectKind.Chosen, Villain(s), Detail: "move-least"));
            Check(GliderOn(s) == Midtown, "Alone the least: stays");
            Threats(s, 2, 2, 9); s = Run(s, null, new Effect(EffectKind.Chosen, Villain(s), Detail: "move-least"));
            Check(GliderOn(s) == Lower, "Tied with Lower: moves to Lower");
            var t = Start(); Threats(t, 3, 3, 3);
            var lower = Card(t, Lower); var upper = Card(t, Upper);
            t.Queue.Insert(0, new Effect(EffectKind.Chosen, Villain(t), Detail: "move-least")); t.Acknowledgment = new(NextId(t), "Test", "Staged", []); t = k.Ack(t);
            Check(t.Decision is { } d && d.Options.Select(o => o.Value).OrderBy(x => x).SequenceEqual(new[] { lower, upper }.OrderBy(x => x)), "Three-way tie: a choice between the two others");
            var restored = Fresh(t); restored = k.Choose(restored, upper);
            Check(GliderOn(k.Settle(restored)) == Upper, "Chosen, after a checkpoint restore");
        });
        Test("Venom Goblin (II) resolves the Special; (III) places 1 threat and resolves it", () =>
        {
            var s = Stage(Start(hero: false), GoblinII); Threats(s, 6, 9, 0); var hand = k.Put(s, "01089", Zone.Hand);
            s = Activate(s);
            Check(GliderOn(s) == Upper && s.Cards[hand].Zone == Zone.PlayerDiscard, "(II): Upper's Special discards a card from hand");
            var t = Stage(Start(hero: false), GoblinIII); Threats(t, 0, 9, 6);
            t = Activate(t);
            Check(GliderOn(t) == Lower && Scheme(t, Lower).Threat == 1 + 1, $"(III): 1 threat on Lower, then Lower's Special (1 on each scheme): {Scheme(t, Lower).Threat} | {Log(t)}");
        });
        Test("the Specials, with and without a Symbiote environment", () =>
        {
            var s = Start(); Threats(s, 0, 0, 0); var side = k.Put(s, JoyRide, Zone.SideSchemes); s.Cards[side].Counters["threat"] = 1;
            var lower = Card(s, Lower); GliderTo(s, Lower);
            s = Run(s, null, new Effect(EffectKind.Chosen, Villain(s), Detail: "special"));
            Check(GameEngine.MainSchemes(s).All(m => m.Threat == 1) && s.Cards[side].Counters["threat"] == 2, "Lower: 1 on each scheme");
            s = Environment(s, MidtownEnv); s = Run(s, null, new Effect(EffectKind.Chosen, Villain(s), Detail: "special"));
            Check(Scheme(s, Lower).Threat == 3, "With an environment: 1 more on Lower");
            var t = Start();  var hp = t.Player.Health;
            t = Run(t, null, new Effect(EffectKind.Chosen, Villain(t), Detail: "special"));
            Check(hp - t.Player.Health == 2, "Midtown: 2 indirect damage");
            t = Environment(t, LowerEnv); hp = t.Player.Health; t = Run(t, null, new Effect(EffectKind.Chosen, Villain(t), Detail: "special"));
            Check(hp - t.Player.Health == 3, "With an environment: 3");
            var u = Start(); GliderTo(u, Upper); var a = k.Put(u, "01089", Zone.Hand); var deck = u.Zones[Zone.PlayerDeck].Count;
            u = Environment(u, LowerEnv); u = Run(u, null, new Effect(EffectKind.Chosen, Villain(u), Detail: "special"));
            Check(u.Cards[a].Zone == Zone.PlayerDiscard && u.Zones[Zone.PlayerDeck].Count == deck - 4, "Upper: 1 from hand, and with an environment the top 4 of the deck");
        });
        Test("a completed main scheme flips to its environment, the glider and its tokens moving to the least threat; a second one loses", () =>
        {
            var s = Start(); Threats(s, 4, 0, 7); var midtown = Card(s, Midtown);
            s.Cards[midtown].Counters[GameEngine.SchemeAcceleration] = 2; Scheme(s, Midtown).Limit = 3;
            s = Run(s, null, new Effect(EffectKind.AddThreat, Villain(s), midtown, 3));
            Check(s.Cards[midtown].Zone == Zone.Environments && s.Cards[midtown].DefinitionId == MidtownEnv && GameEngine.MainSchemes(s).Count() == 2, "Midtown flips to its environment: " + Log(s));
            Check(GliderOn(s) == Lower && s.Cards[Card(s, Lower)].Counters.GetValueOrDefault(GameEngine.SchemeAcceleration) == 2 && s.Phase != Phase.GameOver, "The glider and 2 tokens to Lower; one environment does not lose");
            var upper = Card(s, Upper); Scheme(s, Upper).Limit = 8;
            s = Run(s, null, new Effect(EffectKind.AddThreat, Villain(s), upper, 1));
            Check(s.Phase == Phase.GameOver && s.Result == "Defeat" && s.Cards[upper].DefinitionId == UpperEnv, "Upper (without the glider) flips too: two environments lose");
        });
        Test("a scheme without the glider flipping sends its tokens to the least threat; the first player breaks the tie", () =>
        {
            var s = Start(); Threats(s, 3, 3, 0); var upper = Card(s, Upper); s.Cards[upper].Counters[GameEngine.SchemeAcceleration] = 1; Scheme(s, Upper).Limit = 1;
            s.Queue.Insert(0, new Effect(EffectKind.AddThreat, Villain(s), upper, 1)); s.Acknowledgment = new(NextId(s), "Test", "Staged", []);
            s = k.Settle(k.Ack(s), choose: x => x.Decision!.Options.First(o => o.Value == Card(x, Lower)).Value);
            Check(s.Cards[upper].DefinitionId == UpperEnv && GliderOn(s) == Midtown && s.Cards[Card(s, Lower)].Counters.GetValueOrDefault(GameEngine.SchemeAcceleration) == 1, "Upper flips; its token to Lower (chosen); the glider stays on Midtown");
        });
        Test("crisis and patrol apply to the glider's scheme only; the others can still be thwarted", () =>
        {
            var s = Start(); Threats(s, 2, 2, 2);
            var crisis = c.Definitions.Values.First(d => d.Type == "side_scheme" && d.Crisis > 0).Id; var side = k.Put(s, crisis, Zone.SideSchemes); s.Cards[side].Counters["threat"] = 3;
            var targets = e.SchemeTargets(s, s.Player.IdentityId);
            Check(!targets.Contains(Card(s, Midtown)) && targets.Contains(Card(s, Lower)) && targets.Contains(Card(s, Upper)), "Crisis: only Midtown is blocked");
            Move(s, side, Zone.Removed);
            var patrol = k.Put(s, EnragedSymbiote, Zone.Minions); 
            targets = e.SchemeTargets(s, s.Player.IdentityId);
            Check(!targets.Contains(Card(s, Midtown)) && targets.Contains(Card(s, Lower)), "Patrol: only Midtown is blocked");
        });
        Test("Symbiote minions while an environment is in play; Festering Mass counts as one only alone", () =>
        {
            var s = Start(); var thrall = k.Put(s, Thrall, Zone.Minions); var berserker = k.Put(s, Berserker, Zone.Minions); var monster = k.Put(s, Monstrosity, Zone.Minions);
            Check(!e.HasKeyword(s, thrall, Keyword.Patrol) && !e.HasKeyword(s, berserker, Keyword.Quickstrike), "No environment: no patrol, no quickstrike");
            var mass = k.Put(s, Festering, Zone.SideSchemes); s.Cards[mass].Counters["threat"] = 5;
            Check(e.HasKeyword(s, thrall, Keyword.Patrol) && e.HasKeyword(s, berserker, Keyword.Quickstrike) && e.HitPoints(s, monster) == 9, "Festering Mass alone: patrol, quickstrike, +3 hit points");
            s = Environment(s, LowerEnv);
            Check(e.HasKeyword(s, thrall, Keyword.Patrol), "A real environment keeps them");
        });
        Test("Joy Ride, Spreading Panic and the Symbiote boosts", () =>
        {
            var s = Start(); Threats(s, 0, 2, 9); var hand = k.Put(s, "01089", Zone.Hand);
            s = Reveal(s, JoyRide);
            Check(GliderOn(s) == Upper && s.Cards[hand].Zone == Zone.PlayerDiscard && s.Cards[s.Zones[Zone.SideSchemes].Single(x => s.Cards[x].DefinitionId == JoyRide)].Counters["threat"] == 4, $"Joy Ride: 2 + hinder 2, the glider to the most threat, Upper's Special: {GliderOn(s)} {s.Cards[hand].Zone} {string.Join(",", s.Zones[Zone.SideSchemes].Select(x => s.Cards[x].DefinitionId + ":" + s.Cards[x].Counters.GetValueOrDefault("threat")))} | {Log(s)}");
            var t = Start(); var hp = t.Player.Health; t = Reveal(t, Panic);
            Check(hp - t.Player.Health >= 2, "Spreading Panic: Midtown's Special");
            // Boosts on Venom Goblin (I)'s scheme: it schemes on the glider's scheme, then moves it to the least threat and places 2.
            var u = Start(hero: false); Threats(u, 3, 0, 5); k.Top(u, Zone.EncounterDeck, Berserker); u = Activate(u, "threat");
            Check(Scheme(u, Upper).Threat == 5 + 1 + 2 && Scheme(u, Midtown).Threat == 2 && GliderOn(u) == Midtown, $"Berserker's boost: the glider to Upper (most), 1 there, the scheme there too: {Scheme(u, Lower).Threat}/{Scheme(u, Midtown).Threat}/{Scheme(u, Upper).Threat} | {Log(u)}");
            var th = Start(hero: false); Threats(th, 3, 0, 5); k.Top(th, Zone.EncounterDeck, Thrall); th = Activate(th, "threat");
            Check(Scheme(th, Lower).Threat == 4 && Scheme(th, Upper).Threat == 6 && Scheme(th, Midtown).Threat == 4, $"Thrall's boost: 1 on each scheme without the glider: {Scheme(th, Lower).Threat}/{Scheme(th, Midtown).Threat}/{Scheme(th, Upper).Threat}");
        });
        Test("Goblin Gear: Advanced Glider activates the villain again once per round per player, and its Hero Action", () =>
        {
            var s = Attach(Start(hero: false), AdvancedGlider); Threats(s, 0, 50, 0);
            var before = Scheme(s, Midtown).Threat; s = Activate(s);
            Check(s.Events.Count(x => x.Message.Contains("activates against you again")) == 1, "One extra activation: " + Log(s));
            var g = Card(s, AdvancedGlider); var t = Start(); t = Attach(t, AdvancedGlider); g = Card(t, AdvancedGlider);
            var one = k.Put(t, "01089", Zone.Hand); var attacks = c.Definitions.Values.Where(d => d.Type == "event" && d.Traits.Contains("Attack") && d.Cost >= 3).Select(d => d.Id).First();
            Check(!e.CanUseAbility(t, g), "No attack cards costing 3: not offered");
            var atk = k.Put(t, attacks, Zone.Hand);
            Check(e.CanUseAbility(t, g), "Offered");
            t = k.Apply(Fresh(t), new(CommandKind.UseAbility, t.Player.Id, g)); t = Settle(t, atk);
            Check(t.Cards[g].Zone == Zone.EncounterDiscard && t.Cards[atk].Zone == Zone.PlayerDiscard && t.Cards[one].Zone == Zone.Hand, "Discarded with the attack card");
        });
        Test("the bombs: Uses 2, a counter per attack, the last discards; no target, no counter removed", () =>
        {
            var s = Attach(Start(), Incendiary); var bomb = Card(s, Incendiary); s.Player.MaxHealth = s.Player.Health = 40;
            Check(s.Cards[bomb].Counters["bomb"] == 2, "2 bomb counters");
            var hp = s.Player.Health; s = Activate(s, detail: "attack");
            Check(s.Cards[bomb].Counters["bomb"] == 1 && hp - s.Player.Health >= 2, "Incendiary: 1 counter off, 2 indirect damage");
            s.Cards[s.Player.IdentityId].Ready = true; s = Activate(s, detail: "attack");
            Check(s.Cards[bomb].Zone == Zone.EncounterDiscard, $"The last counter discards it: {s.Cards[bomb].Zone} {s.Cards[bomb].Counters.GetValueOrDefault("bomb")} | {Log(s)}");
            var t = Attach(Start(), Smoke); var smoke = Card(t, Smoke); t.Player.MaxHealth = t.Player.Health = 40; t = Activate(t, detail: "attack");
            Check(t.Cards[smoke].Counters["bomb"] == 2, "Smoke Bombs with no event in hand: no counter removed");
            var cheap = c.Definitions.Values.Where(d => d.Type == "event" && d.Aspect is "basic" or "justice").OrderBy(d => d.Cost).First().Id; var ev = k.Put(t, cheap, Zone.Hand);
            t.Cards[t.Player.IdentityId].Ready = true; t = Activate(t, detail: "attack");
            Check(t.Cards[smoke].Counters["bomb"] == 1 && t.Cards[ev].Zone == Zone.PlayerDiscard, $"With one: discarded: {t.Cards[smoke].Zone} {t.Cards[smoke].Counters.GetValueOrDefault("bomb")} {t.Cards[ev].Zone} {e.Definition(t, ev).Name} | {Log(t)}");
            var u = Attach(Start(), Concussive); var conc = Card(u, Concussive); u = Activate(u, detail: "attack");
            Check(u.Cards[conc].Counters["bomb"] == 2, "Concussive Bombs with nothing ready to exhaust: no counter removed");
        });
        Test("Limitless Supply gives Tech attachments surge; Remote Navigation activates or fetches Advanced Glider; its boost", () =>
        {
            var s = Start(); var side = k.Put(s, Limitless, Zone.SideSchemes); s.Cards[side].Counters["threat"] = 5;
            var plain = Reveal(Start(), Incendiary); s = Reveal(s, Incendiary);
            bool Surged(GameState x) => x.Events.SkipWhile(v => !v.Message.StartsWith("Incendiary Bombs attached")).Any(v => v.Message.StartsWith("Revealed "));
            Check(Surged(s) && !Surged(plain), $"Incendiary Bombs surged, only with Limitless Supply | {Log(s)}");
            var t = Start(); var glider = Card(t, AdvancedGlider); if (t.Cards[glider].Zone != Zone.EncounterDeck) Move(t, glider, Zone.EncounterDeck);
            t = Reveal(t, Remote);
            Check(t.Cards[glider].Zone == Zone.Attachments && t.Cards[glider].AttachedTo == Villain(t), "No glider in play: found and attached");
            var u = Attach(Start(hero: false), AdvancedGlider); Threats(u, 0, 50, 0); var m = Scheme(u, Midtown).Threat; u = Reveal(u, Remote);
            Check(Scheme(u, Midtown).Threat > m, "In play: the villain activates");
            var w = Start(hero: false); Threats(w, 9, 0, 9); k.Top(w, Zone.EncounterDeck, Remote); var wdeck = w.Zones[Zone.EncounterDeck].Count; w = Activate(w, "threat");
            Check(w.Events.Any(x => x.Message.Contains("2 additional boost cards")) && w.Zones[Zone.EncounterDeck].Count <= wdeck - 3, "Its boost: 2 more boost cards");
        });
        Test("Osborn Tech: each attachment's constant ability and Hero Action", () =>
        {
            var s = Attach(Attach(Start(), ArmCannon), Kinetic); var v = Villain(s);
            Check(e.HasKeyword(s, v, Keyword.Overkill) && e.HasKeyword(s, v, Keyword.Piercing) && e.KeywordValue(s, v, Keyword.Retaliate) >= 1, "Arm Cannon: overkill, piercing; Kinetic Armor: retaliate");
            var arm = Card(s, ArmCannon); Check(!e.CanUseAbility(s, arm), "Arm Cannon: no upgrade, not offered");
            var kin = Card(s, Kinetic); var hp = s.Player.Health; s = k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, kin)); s = Settle(s);
            Check(s.Cards[kin].Zone == Zone.EncounterDiscard && hp - s.Player.Health == 3, "Kinetic Armor: 3 indirect damage, discarded");
            var t = Attach(Start(), Neocarbon); var neo = Card(t, Neocarbon);
            var atk = e.Value(t, t.Player.IdentityId, Stat.Attack); var vh = t.Villain.Health;
            t = Settle(k.Apply(Fresh(t), new(CommandKind.Attack, t.Player.Id, TargetId: Villain(t))));
            Check(vh - t.Villain.Health == Math.Max(0, atk - 1), $"Neocarbon Scales: 1 less damage from the attack ({vh - t.Villain.Health} of {atk})");
            t.Cards[t.Player.IdentityId].Ready = true; t = k.Apply(Fresh(t), new(CommandKind.UseAbility, t.Player.Id, neo)); t = Settle(t);
            Check(t.Cards[neo].Zone == Zone.EncounterDiscard && t.Villain.Status.Tough == 1, "Its Hero Action: tough villain, discarded");
            var u = Attach(Start(), Gauntlet); var g = Card(u, Gauntlet); u.Player.Health = 30; u.Player.MaxHealth = 30;
            u = k.Apply(Fresh(u), new(CommandKind.UseAbility, u.Player.Id, g)); u = Settle(u);
            Check(u.Cards[g].Zone == Zone.Attachments, "Spiked Gauntlet: damaged by the attack, it stays");
            var ally = c.Definitions.Values.First(d => d.Type == "ally" && d.Health >= 6).Id; var al = k.Put(u, ally, Zone.Allies); u.Cards[al].Ready = true; u.Cards[u.Player.IdentityId].Ready = true;
            u = k.Apply(Fresh(u), new(CommandKind.UseAbility, u.Player.Id, g)); u = Settle(u, defender: al);
            Check(u.Cards[g].Zone == Zone.EncounterDiscard, "Defended by an ally, the identity undamaged: discarded");
            var w = Attach(Start(), Tracking); var tr = Card(w, Tracking); var friend = k.Put(w, ally, Zone.Allies); w.Cards[friend].Ready = true;
            w.Queue.Insert(0, new Effect(EffectKind.Activate, Villain(w), Detail: "attack")); w.Acknowledgment = new(NextId(w), "Test", "Staged", []); w = k.Ack(w);
            for (var n = 0; n < 20 && w.Activation?.AwaitingDefender != true && (w.Window is not null || w.Acknowledgment is not null); n++) w = w.Acknowledgment is not null ? k.Ack(w) : k.Apply(w, new(CommandKind.Interrupt, w.Player.Id, DecisionId: w.Window!.Id));
            Check(w.Activation?.AwaitingDefender != true || e.Defenders(w).SequenceEqual(["none"]), "Tracking Display: no defender");
            w = Settle(w); k.Put(w, "01089", Zone.Hand); w.Cards[w.Player.IdentityId].Ready = true;
            w = k.Apply(Fresh(w), new(CommandKind.UseAbility, w.Player.Id, tr)); w = Settle(w);
            Check(w.Cards[tr].Zone == Zone.EncounterDiscard && w.Zones[Zone.Hand].Count == 0, "Its Hero Action: exhaust, a random discard, discarded");
            var x = Attach(Start(), IonicBoots); var boots = Card(x, IonicBoots); Threats(x, 0, 0, 0); x = Activate(x, detail: "attack");
            Check(Scheme(x, Midtown).Threat == 2, "Ionic Boots: damaged identity, 2 threat on the glider's scheme");
            var we = Attach(Start(), WeAreOne); Check(!e.CanUseAbility(we, Card(we, WeAreOne)), "We Are One: no resources, not offered");
        });
        Test("fuzz: both modes, two and three players, Osborn Tech, and the two sets against other villains", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            GameSetup On(string scenario, string module) => c.Setups.First(x => x.Identity == "spider-man" && x.Scenario == scenario && x.Modules.SequenceEqual([module]));
            var setups = new List<GameSetup> { Goblin(), Goblin("expert", "thor"), Goblin(module: "osborn_tech"),
                Goblin() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core")] },
                Goblin("expert", "iron-man") with { Seats = [new SeatSetup("black-panther", "black-panther-protection-core"), new SeatSetup("hulk", "hulk-aggression")] },
                On("rhino", "goblin_gear"), On("klaw", "osborn_tech") };
            foreach (var setup in setups) for (uint seed = 1; seed <= 6; seed++) { var r = fuzzer.Play(setup, seed, coverage); Check(r.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {r.Failure}"); }
        });
    }
}
