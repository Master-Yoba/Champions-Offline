using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C13.3: Spider-Ham, his toon counters, obligation and nemesis set, the pack's Justice and basic cards, and The Inheritors
// modular set. Rules: the printed cards, the Spider-Ham rulesheet (gesture effects), RR v1.8 (Uses, Patrol, Stalwart,
// Villainous, Piercing) and the FFG rulings in docs/rules/rulings.md.
static class SpiderHamChecks
{
    const string Hero = "30001a", Alter = "30001b", Americat = "30002", HamItUp = "30003", Hogwashed = "30004", NotSo = "30005",
        Petulant = "30006", WebPig = "30007", Beagle = "30008", Physics = "30009", Hammer = "30010", Webbing = "30011", LadySpider = "30012",
        Pavitr = "30013", EvenTheOdds = "30014", Overwatch = "30019", Scarlet = "30020", SpdrAlly = "30021", HotDog = "30024", Trap = "30025",
        Gobbler = "30026", Glider = "30027", Feast = "30028", Warrior = "30029", Hunting = "30030", Bora = "30031", Brix = "30032",
        Daemos = "30033", Jennix = "30034", Karn = "30035", Morlun = "30036", Solus = "30037", Verna = "30038", Energy = "01088",
        Genius = "01089", WebShooter = "01008";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C13.3 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Setup(string scenario = "rhino", string identity = "spider-ham") => c.Setups.First(x => x.Identity == identity && x.Scenario == scenario && x.Difficulty == "standard");
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        string Log(GameState s) => string.Join(" | ", s.Events.TakeLast(12).Select(x => x.Message));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7)
        {
            var s = k.Start(setup ?? Setup(), seed, hero); k.ClearHand(s);
            foreach (var m in GameEngine.MainSchemes(s)) { m.Limit = 100; m.Threat = 5; }
            return s;
        }
        // Optional responses are taken: the named option, else any but "pass".
        GameState Settle(GameState s, string? take = null) => k.Settle(Fresh(s), choose: x => (take is null ? null : x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value)
            ?? x.Decision!.Options.FirstOrDefault(o => o.Value != "pass")?.Value);
        GameState Pass(GameState s) => k.Settle(Fresh(s));
        GameState Play(GameState s, string card, string? target = null, string? take = null, string[]? abilities = null, params string[] pay)
        {
            s = k.Apply(Fresh(s), new(CommandKind.InitiatePlay, s.Player.Id, card, target));
            if (s.Payment is not null) s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, target, CardIds: [.. pay], ResourceAbilityIds: abilities is null ? null : [.. abilities]));
            return Settle(s, take);
        }
        GameState Use(GameState s, string card, string? take = null) => Settle(k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, card)), take);
        string Hand(GameState s, string code) => k.Put(s, code, Zone.Hand);
        string Ready(GameState s, string code, Zone zone) { var id = k.Put(s, code, zone); s.Cards[id].Ready = true; return id; }
        string Minion(GameState s, string? code = null) => k.Put(s, code ?? c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "minion" && !d.Text.Contains("Guard")).Id, Zone.Minions);
        string Side(GameState s, int threat) { var id = k.Put(s, c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "side_scheme").Id, Zone.SideSchemes); s.Cards[id].Counters["threat"] = threat; return id; }
        int Toons(GameState s) => s.Cards[s.Player.IdentityId].Counters.GetValueOrDefault("toon");
        void SetToons(GameState s, int n) => s.Cards[s.Player.IdentityId].Counters["toon"] = n;
        bool Offered(GameState s, string card) => s.Window is not null && e.WindowOptions(s).Any(o => o.CardId == card);
        GameState UntilOffered(GameState s, string card)
        {
            for (var n = 0; n < 80 && !Offered(s, card) && s.Phase != Phase.GameOver; n++)
            {
                if (s.Acknowledgment is not null) s = k.Ack(s);
                else if (s.Decision is { } d) s = k.Choose(s, d.Options.FirstOrDefault(o => o.Value == "pass")?.Value ?? d.Options[0].Value);
                else if (s.Activation?.AwaitingDefender == true) s = k.Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: "none", DecisionId: s.Activation.Id));
                else if (s.Window is { } w) s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: w.Id));
                else break;
            }
            return s;
        }
        GameState Answer(GameState s, string card, params string[] pay) => k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, SourceId: card, DecisionId: s.Window!.Id, CardIds: [.. pay]));
        int Threat(GameState s, string scheme) => GameEngine.MainSchemeOf(s, scheme) is { } main ? main.Threat : s.Cards[scheme].Counters.GetValueOrDefault("threat");

        Test("the precon, the identity, and The Inheritors in every pool", () =>
        {
            var deck = c.Decks["spider-ham-justice"];
            Check(deck.MarvelCdbDeckId == 21000 && DeckRules.Validate(c, "spider-ham", "justice", deck.Cards) is { IsValid: true, Count: 40 }, "MarvelCDB's published precon (21000) is legal (40 cards)");
            Check(c.Setups.Any(x => x.Identity == "spider-ham" && x.Scenario == "venom-goblin"), "Spider-Ham is offered");
            Check(c.Setups.Any(x => x.Scenario == "rhino" && x.Modules.SequenceEqual(["inheritors"])) && c.Setups.Any(x => x.Scenario == "sandman" && x.Modules.Contains("inheritors")), "The Inheritors join the modular pool");
            var s = Start(hero: false);
            Check(s.Cards[s.Player.IdentityId].DefinitionId == Alter && e.HandSize(s) == 6, "Begins as Peter Porker, hand size 6");
        });
        Test("toon counters: each is a [wild] resource of its own in hero form, spent one at a time", () =>
        {
            var s = Start(); SetToons(s, 2); var physics = Hand(s, Physics);
            var keys = e.ResourceAbilities(s).Where(a => GameEngine.ResourceCard(a.Id) == s.Player.IdentityId).ToList();
            Check(keys.Count == 2 && keys.All(a => a.Symbol == "Wild") && keys.Select(a => a.Id).Distinct().Count() == 2, "Two separate [wild] sources: " + string.Join(",", keys));
            var t = k.Apply(Fresh(s), new(CommandKind.InitiatePlay, s.Player.Id, physics));
            k.Reject(t, new(CommandKind.PlayCard, t.Player.Id, physics, ResourceAbilityIds: [keys[0].Id, keys[0].Id]));
            s = Play(s, physics, abilities: [keys[0].Id]);
            Check(s.Cards[physics].Zone == Zone.Upgrades && Toons(s) == 1, "One toon counter pays for Cartoon Physics, one is left: " + Log(s));
            var a = Start(hero: false); SetToons(a, 2);
            Check(!e.ResourceAbilities(a).Any(x => GameEngine.ResourceCard(x.Id) == a.Player.IdentityId), "Not spendable as Peter Porker");
        });
        Test("Spider-Nonsense places a toon counter after Spider-Ham takes damage; Cartoon Power after a basic recovery", () =>
        {
            var s = Start();
            s = Settle(e.ActivateEnemy(Fresh(s), s.Villain.CardId, attack: true));
            Check(s.Player.Health < s.Player.MaxHealth && Toons(s) == 1, $"Damaged, then 1 toon counter: {Toons(s)}: " + Log(s));
            var p = Pass(e.ActivateEnemy(Fresh(Start()), s.Villain.CardId, attack: true));
            Check(p.Cards[p.Player.IdentityId].Counters.GetValueOrDefault("toon") == 0, "The response is optional");
            var a = Start(hero: false);
            Check(!e.LegalActions(a).Any(x => x.Kind == CommandKind.Recover), "No basic recovery at full health (FFG ruling 12)");
            a.Player.Health -= 3; a = Settle(k.Apply(Fresh(a), new(CommandKind.Recover, a.Player.Id)));
            Check(Toons(a) == 1 && a.Player.Health == a.Player.MaxHealth, "Recovered, then 1 toon counter: " + Log(a));
        });
        Test("Captain Americat: a counter of your identity's own type, and a Spider-Ham card shuffled back", () =>
        {
            var s = Start(); var cat = Hand(s, Americat); var ham = k.Put(s, HamItUp, Zone.PlayerDiscard);
            s = Play(s, cat, pay: [Hand(s, Energy), Hand(s, Genius)]);
            Check(Toons(s) == 1 && s.Cards[ham].Zone == Zone.PlayerDeck && s.Events.Any(x => x.Message.Contains("high five")), "A toon counter, Ham It Up shuffled into the deck, the gesture logged: " + Log(s));
            var d = Start(Setup(identity: "drax")); var cat2 = Hand(d, Americat);
            d = Play(d, cat2, pay: [Hand(d, Energy), Hand(d, Genius)]);
            Check(d.Cards[d.Player.IdentityId].Counters.GetValueOrDefault("vengeance") == 1 && !d.Cards[d.Player.IdentityId].Counters.ContainsKey("toon"), "On Drax it is a vengeance counter (FFG ruling, January 2026)");
        });
        Test("Ham It Up removes 1 threat per toon counter; Hogwashed spends one for 5 damage or 5 threat", () =>
        {
            var s = Start(); SetToons(s, 3); var ham = Hand(s, HamItUp); var main = s.MainScheme.CardId; var before = Threat(s, main);
            s = Play(s, ham, take: main, pay: [Hand(s, Energy)]);
            Check(Threat(s, main) == before - 3 && Toons(s) == 3, "3 threat removed, counters kept: " + Log(s));
            var t = Start(); var hog = Hand(t, Hogwashed);
            Check(!e.CanPlay(t, hog, out _), "Needs a toon counter");
            SetToons(t, 1); var minion = Minion(t);
            t = Play(t, hog, take: "Deal 5", pay: [Hand(t, Energy)]);
            Check(Toons(t) == 0 && (!t.Zones[Zone.Minions].Contains(minion) || t.Cards[minion].Damage == 5), "The counter spent; 5 damage to the minion: " + Log(t));
        });
        Test("\"I Don't Think So!\" spends a toon counter to cancel a revealed card and discard it", () =>
        {
            var s = Start(); SetToons(s, 1); var not = Hand(s, NotSo); var energy = Hand(s, Energy); var feast = k.Put(s, Feast, Zone.EncounterDeck); var hp = s.Player.Health;
            s = UntilOffered(e.RevealEncounter(Fresh(s), feast), not);
            Check(Offered(s, not), "Offered as Feast on This! is revealed");
            s = Pass(Answer(s, not, energy));
            Check(Toons(s) == 0 && s.Player.Health == hp && s.Player.Status.Confused == 0 && s.Cards[feast].Zone == Zone.EncounterDiscard, "Cancelled and discarded: " + Log(s));
        });
        Test("Petulant Pig: the villain attacks you, then you draw 3; Swinging Web Pig deals 6 and confuses", () =>
        {
            var s = Start(); var pig = Hand(s, Petulant); var hp = s.Player.Health;
            s = Play(s, pig);
            Check(s.Player.Health < hp && s.Zones[Zone.Hand].Count == 3, $"Attacked, 3 cards drawn: {s.Zones[Zone.Hand].Count}: " + Log(s));
            var t = Start(); var web = Hand(t, WebPig); var minion = Minion(t); t.Cards[minion].Damage = -10;
            t = Play(t, web, minion, pay: [Hand(t, Energy), Hand(t, Genius)]);
            Check(t.Cards[minion].Status.Confused > 0 && t.Cards[minion].Damage == -4, "6 damage and confused: " + Log(t));
        });
        Test("The Daily Beagle, Cartoon Physics, Huge Wooden Hammer and Organic Webbing", () =>
        {
            var a = Start(hero: false); var beagle = Ready(a, Beagle, Zone.Supports);
            a = Use(a, beagle);
            Check(Toons(a) == 1 && !a.Cards[beagle].Ready, "The Daily Beagle places a toon counter");
            var s = Start(); var physics = Ready(s, Physics, Zone.Upgrades); var hp = s.Player.Health;
            s = UntilOffered(e.ActivateEnemy(Fresh(s), s.Villain.CardId, attack: true), physics);
            Check(Offered(s, physics), "Offered against the villain's attack");
            s = Pass(Answer(s, physics));
            Check(s.Player.Health == hp - 1 && s.Cards[physics].Zone == Zone.PlayerDiscard, $"All but 1 prevented: {hp - s.Player.Health}: " + Log(s));
            var h = Start(); var hammer = Ready(h, Hammer, Zone.Upgrades); SetToons(h, 1); var attack = e.Value(h, h.Player.IdentityId, Stat.Attack);
            Check(attack == 2, "Huge Wooden Hammer: +1 ATK");
            var minion = Minion(h); h.Cards[minion].Damage = -10;
            h = UntilOffered(k.Apply(Fresh(h), new(CommandKind.Attack, h.Player.Id, TargetId: minion)), hammer);
            h = Pass(k.Apply(h, new(CommandKind.Interrupt, h.Player.Id, SourceId: hammer, DecisionId: h.Window!.Id)));
            Check(h.Cards[minion].Damage == -6 && Toons(h) == 0 && !h.Cards[hammer].Ready, $"+2 ATK for the attack (4): {h.Cards[minion].Damage}: " + Log(h));
            var w = Start(); var webbing = Ready(w, Webbing, Zone.Upgrades); SetToons(w, 1); Exhaust(w, w.Player.IdentityId);
            Check(e.Value(w, w.Player.IdentityId, Stat.Thwart) == 3, "Organic Webbing: +1 THW");
            w = Use(w, webbing);
            Check(w.Cards[w.Player.IdentityId].Ready && e.HasTrait(w, w.Player.IdentityId, "Aerial") && Toons(w) == 0, "Ready, Aerial this phase");
        });
        Test("\"I Really Want a Hot Dog!\": exhaust and a toon counter remove it; else stunned, or surge if already", () =>
        {
            var s = Start(hero: false); SetToons(s, 1); var dog = k.Put(s, HotDog, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), dog), "remove");
            Check(s.Cards[dog].Zone == Zone.Removed && Toons(s) == 0 && !s.Cards[s.Player.IdentityId].Ready, "Removed from the game: " + Log(s));
            var t = Start(hero: false); var dog2 = k.Put(t, HotDog, Zone.EncounterDeck);
            Check(!Settle(e.RevealEncounter(Fresh(t), dog2)).Zones[Zone.Removed].Contains(dog2), "No toon counter: the first option is not offered");
            t = Settle(e.RevealEncounter(Fresh(t), dog2));
            Check(t.Player.Status.Stunned > 0, "Stunned");
            var u = Start(hero: false); u.Player.Status.Stunned = 1; var dog3 = k.Put(u, HotDog, Zone.EncounterDeck);
            u = Settle(e.RevealEncounter(Fresh(u), dog3));
            Check(u.Events.Any(x => x.Message.Contains("gains surge")), "Already stunned: surge");
        });
        Test("Lady Spider removes the threat of her thwart again elsewhere; Spider-Man (Pavitr) counts Web-Warrior cards", () =>
        {
            var s = Start(); var lady = Ready(s, LadySpider, Zone.Allies); var side = Side(s, 5); var main = s.MainScheme.CardId; var before = Threat(s, main);
            s = Settle(k.Apply(Fresh(s), new(CommandKind.AllyThwart, s.Player.Id, lady, side)), main);
            Check(Threat(s, side) == 3 && Threat(s, main) == before - 2, $"2 from the side scheme, 2 from the main scheme: {Threat(s, side)} {Threat(s, main)}: " + Log(s));
            var a = Start(hero: false); var lady2 = Ready(a, LadySpider, Zone.Allies); var side2 = Side(a, 5); var m2 = Threat(a, a.MainScheme.CardId);
            a = Settle(k.Apply(Fresh(a), new(CommandKind.AllyThwart, a.Player.Id, lady2, side2)));
            Check(Threat(a, a.MainScheme.CardId) == m2, "Peter Porker is no Web-Warrior: no other Web-Warrior card");
            var p = Start(); var pavitr = Hand(p, Pavitr); var pm = Threat(p, p.MainScheme.CardId);
            p = Play(p, pavitr, pay: [Hand(p, Energy), Hand(p, Genius)]);
            Check(Threat(p, p.MainScheme.CardId) == pm - 2, "Spider-Ham and Spider-Man: 2 threat removed: " + Log(p));
        });
        Test("Even the Odds: 1 per hero threat from each side scheme, 1 damage to the villain per defeated one", () =>
        {
            var s = Start(); var odds = Hand(s, EvenTheOdds); var a = Side(s, 1); var b = k.Put(s, c.Definitions.Values.Where(d => d.SetCode == "rhino" && d.Type == "side_scheme").Skip(1).First().Id, Zone.SideSchemes); s.Cards[b].Counters["threat"] = 3;
            var hp = s.Villain.Health;
            k.Reject(Fresh(s), new(CommandKind.PlayCard, s.Player.Id, odds, CardIds: [Hand(Fresh(s), Genius)]));
            s = Play(s, odds, pay: [Hand(s, Energy)]);
            Check(!s.Zones[Zone.SideSchemes].Contains(a) && Threat(s, b) == 2 && s.Villain.Health == hp - 1, $"One defeated, 1 damage: {hp - s.Villain.Health}: " + Log(s));
        });
        Test("Overwatch: threat a thwart removes from its scheme is removed again from another, once", () =>
        {
            var s = Start(); var side = Side(s, 5); var watch = Hand(s, Overwatch);
            s = Play(s, watch, side, pay: [Hand(s, Energy)]);
            Check(s.Cards[watch].AttachedTo == side, "Attached to the side scheme");
            var main = s.MainScheme.CardId; var before = Threat(s, main);
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: side)), main);
            Check(Threat(s, side) == 3 && Threat(s, main) == before - 2 && s.Cards[watch].Zone == Zone.PlayerDiscard, $"2 more from the main scheme, Overwatch discarded: {Threat(s, main)}: " + Log(s));
            var t = Start(); var side2 = Side(t, 8); var watch2 = Ready(t, Overwatch, Zone.Upgrades); t.Cards[watch2].AttachedTo = side2; var hog = Hand(t, Hogwashed); SetToons(t, 1);
            var m2 = Threat(t, t.MainScheme.CardId);
            t = Play(t, hog, take: "Remove 5", pay: [Hand(t, Energy)]);
            Check(Threat(t, t.MainScheme.CardId) == m2 && t.Cards[watch2].Zone == Zone.Upgrades, "Hogwashed's removal is no thwart: " + Log(t));
        });
        Test("Scarlet Spider names a card type before a reveal: right, 1 damage to her and a card drawn", () =>
        {
            var s = Start(); var scarlet = Ready(s, Scarlet, Zone.Allies); var feast = k.Put(s, Feast, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), feast), "treachery");
            Check(s.Cards[scarlet].Damage == 1 && s.Zones[Zone.Hand].Count == 1, "Named treachery: 1 damage, 1 card: " + Log(s));
            var t = Start(); Ready(t, Scarlet, Zone.Allies); var feast2 = k.Put(t, Feast, Zone.EncounterDeck);
            t = Settle(e.RevealEncounter(Fresh(t), feast2), "minion");
            Check(t.Zones[Zone.Hand].Count == 0 && t.Player.Status.Confused > 0, "Named wrong: nothing; the card still resolves");
            var a = Start(hero: false); var sc = Hand(a, Scarlet);
            Check(!e.CanPlay(a, sc, out _), "Play only if you control a Web-Warrior card");
        });
        Test("SP//dr returns to hand only when excess consequential damage defeats her (FFG ruling, January 2025)", () =>
        {
            var s = Start(); var spdr = Ready(s, SpdrAlly, Zone.Allies); s.Cards[spdr].Damage = 1;
            s = Settle(k.Apply(Fresh(s), new(CommandKind.AllyThwart, s.Player.Id, spdr, s.MainScheme.CardId)));
            Check(s.Cards[spdr].Zone == Zone.Hand, "2 consequential damage with 1 hit point left: back to hand: " + Log(s));
            var t = Start(); var spdr2 = Ready(t, SpdrAlly, Zone.Allies);
            t = Settle(k.Apply(Fresh(t), new(CommandKind.AllyThwart, t.Player.Id, spdr2, t.MainScheme.CardId)));
            Check(t.Cards[spdr2].Zone == Zone.PlayerDiscard, "Exactly her remaining hit points: discarded");
        });
        Test("Warrior of the Great Web: the Web-Warrior trait, and +1 ATK after a Web-Warrior ally leaves play", () =>
        {
            var s = Start(Setup(identity: "spider-man")); var warrior = Hand(s, Warrior);
            Check(!e.HasTrait(s, s.Player.IdentityId, "Web-Warrior"), "Spider-Man (Peter Parker) is no Web-Warrior");
            s = Play(s, warrior, s.Player.IdentityId, pay: [Hand(s, Energy)]);
            Check(e.HasTrait(s, s.Player.IdentityId, "Web-Warrior"), "Attached: a Web-Warrior");
            var lady = Ready(s, LadySpider, Zone.Allies); var attack = e.Value(s, s.Player.IdentityId, Stat.Attack);
            s.Cards[lady].Damage = 3; s = Settle(k.Apply(Fresh(s), new(CommandKind.AllyThwart, s.Player.Id, lady, s.MainScheme.CardId)));
            Check(!s.Zones[Zone.Allies].Contains(lady) && e.Value(s, s.Player.IdentityId, Stat.Attack) == attack + 1, "Lady Spider defeated: +1 ATK: " + Log(s));
            var a = Start(hero: false); var w2 = Hand(a, Warrior);
            Check(!e.PlayTargets(a, w2).Contains(a.Player.IdentityId), "Peter Porker has no \"Spider\" in his title");
        });
        Test("the nemesis set: Nefarious Trap brings The Green Gobbler, who discards your counters; Glider; Feast on This!", () =>
        {
            var s = Start(); SetToons(s, 2); var shooter = Ready(s, WebShooter, Zone.Upgrades); s.Cards[shooter].Counters["web"] = 3;
            var trap = Side(s, 1); s.Cards[trap] = s.Cards[trap] with { DefinitionId = Trap };
            var gobbler = k.Put(s, Gobbler, Zone.EncounterDeck);
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: trap)));
            Check(s.Zones[Zone.Minions].Contains(gobbler) && Toons(s) == 0 && s.Cards[shooter].Zone == Zone.PlayerDiscard, "Gobbler engaged; toon counters gone; Web-Shooter without uses discarded: " + Log(s));
            var glider = k.Put(s, Glider, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), glider));
            Check(s.Cards[glider].AttachedTo == gobbler && e.HasTrait(s, gobbler, "Aerial"), "Gobbler Glider: attached, Aerial");
            var f = Start(); var feast = k.Put(f, Feast, Zone.EncounterDeck); var hp = f.Player.Health; f.Player.Status.Confused = 1;
            f = Pass(e.RevealEncounter(Fresh(f), feast));
            Check(f.Player.Health <= hp - 2 && f.Events.Any(x => x.Message.Contains("gains surge")), "2 damage; already confused: surge: " + Log(f));
        });
        Test("The Inheritors: stacking keywords and stats, When Revealed only with a Web-Warrior, Hunting the Spider-Totems", () =>
        {
            var s = Start(Setup(identity: "spider-man"), hero: false);
            var morlun = k.Put(s, Morlun, Zone.EncounterDeck); var main = s.MainScheme.CardId; var hp = s.Player.Health;
            s = Pass(e.RevealEncounter(Fresh(s), morlun));
            Check(s.Player.Health == hp, "No Web-Warrior: Morlun's When Revealed does nothing");
            var acceleration = e.Acceleration(s); var brix = k.Put(s, Brix, Zone.Minions); var jennix = k.Put(s, Jennix, Zone.Minions); var verna = k.Put(s, Verna, Zone.Minions);
            var daemos = k.Put(s, Daemos, Zone.Minions); var karn = k.Put(s, Karn, Zone.Minions); var solus = k.Put(s, Solus, Zone.Minions); var bora = k.Put(s, Bora, Zone.Minions);
            Check(e.Value(s, brix, Stat.Attack) == 3 && e.HasKeyword(s, brix, Keyword.Patrol) && e.HasKeyword(s, brix, Keyword.Guard) && e.KeywordValue(s, brix, Keyword.Retaliate) == 1
                && e.HasKeyword(s, brix, Keyword.Stalwart) && e.HasKeyword(s, brix, Keyword.Overkill) && e.HasKeyword(s, brix, Keyword.Piercing) && e.HasKeyword(s, brix, Keyword.Villainous), "Every Inheritor gains each one's keyword and Morlun's +1 ATK");
            Check(e.Acceleration(s) == acceleration + 8, $"Bora: an acceleration icon on each of the 8 Inheritors: {e.Acceleration(s) - acceleration}");
            var w = Start();
            var brix2 = k.Put(w, Brix, Zone.EncounterDeck); var before = Threat(w, w.MainScheme.CardId);
            w = Pass(e.RevealEncounter(Fresh(w), brix2));
            Check(Threat(w, w.MainScheme.CardId) == before + 2, "Spider-Ham is a Web-Warrior: Brix places 2 threat");
            var solus2 = k.Put(w, Solus, Zone.EncounterDeck); w = Pass(e.RevealEncounter(Fresh(w), solus2));
            var held = w.Zones[Zone.Boost].FirstOrDefault(b => w.Cards[b].AttachedTo == solus2);
            Check(held is not null, "Solus holds a facedown boost card");
            w = Pass(e.ActivateEnemy(Fresh(w), solus2, attack: true));
            Check(w.Cards[held!].Zone == Zone.EncounterDiscard && !w.Zones[Zone.Boost].Any(), "Turned faceup with his attack, with his villainous one: " + Log(w));
            var h = Start(); var hunt = k.Put(h, Hunting, Zone.SideSchemes); h.Cards[hunt].Counters["threat"] = 6;
            var verna2 = k.Top(h, Zone.EncounterDeck, Verna);
            h = k.EndTurn(Fresh(h));
            Check(h.Events.Any(x => x.Message.Contains("Hunting the Spider-Totems: Verna enters play")), "Hunting the Spider-Totems puts the discarded Inheritor into play: " + Log(h));
        });
        Test("the pack's aspect and basic cards with Spider-Ham and Ironheart (imported stress decks, fuzz)", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            foreach (var hero in new[] { "spider-ham", "ironheart" }) foreach (var aspect in DeckRules.Aspects)
            {
                var cards = DeckRules.Signature(c, hero);
                var pack = c.Definitions.Values.Where(d => d.PackCode == "spiderham" && (d.Aspect == aspect || d.Aspect == "basic") && d.Type is not ("hero" or "alter_ego")).OrderBy(d => d.Id).ToList();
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
                var setup = k.Setup(hero, "ultron") with { Deck = "2000000301", DeckList = new("Spider-Ham pack stress", aspect, cards, "test") };
                foreach (var seed in Enumerable.Range(1, 4).Select(i => (uint)i))
                { var result = fuzzer.Play(setup, seed, coverage, failureDirectory: ".local/evidence/c13.3-import-failures"); Check(result.Passed, hero + " " + aspect + " seed " + seed + ": " + result.Failure); }
            }
        });
        Test("fuzz: Spider-Ham against several scenarios and The Inheritors, in multiplayer", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            var inheritors = c.Setups.First(x => x.Identity == "ghost-spider" && x.Scenario == "klaw" && x.Difficulty == "standard" && x.Modules.SequenceEqual(["inheritors"]));
            foreach (var setup in new[] { Setup(), Setup("klaw"), Setup("venom-goblin"), inheritors, Setup("rhino") with { Seats = [new SeatSetup("spider-man-miles-morales", "spider-man-miles-morales-justice")] } })
                foreach (var seed in Enumerable.Range(1, 6).Select(i => (uint)i))
                { var result = fuzzer.Play(setup, seed, coverage, failureDirectory: ".local/evidence/c13.3-fuzz-failures"); Check(result.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {result.Failure}"); }
        });
    }
}
