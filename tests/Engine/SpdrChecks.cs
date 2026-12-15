using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C13.4: SP//dr, her identity split over two cards, obligation and nemesis set, the pack's aspect and basic cards, and Iron
// Spider's Sinister Six. Rules: the printed cards, the SP//dr rulesheet (separated identity card), RR v1.8 (errata on the SP//dr
// Suit and M.O.R.B.I.U.S., Permanent, Steady, Uses, Status Cards) and the FFG rulings in docs/rules/rulings.md.
static class SpdrChecks
{
    const string Active = "31001a", Inactive = "31001b", Peni = "31002a", Pilot = "31002b", Venm = "31003", AllSystems = "31004",
        Rapid = "31005", WebTrap = "31006", AuntMay = "31007", Eject = "31008", Command = "31009", HostSpider = "31010", PsychicLink = "31011",
        SpeedMetal = "31012", Compressor = "31013", Daredevil = "31014", Noir = "31015", Repurpose = "31016", Thwip = "31017",
        Forcefield = "31019", Tingle = "31020", HamAlly = "31021", SpiderManAlly = "31022", Stamina = "31023", Unshakable = "31024",
        Burden = "31025", Giant = "31026", Morbius = "31027", Drain = "31028", Clarity = "31029", Larceny = "31030", Bombshell = "31031",
        Electro = "31032", Hobgoblin = "31033", IronSpider = "31034", Sandman = "31035", Spot = "31036", SurgeInCrime = "31037",
        Feast = "30028", Energy = "01088", Genius = "01089", Strength = "01090";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C13.4 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Setup(string scenario = "rhino", string identity = "spdr") => c.Setups.First(x => x.Identity == identity && x.Scenario == scenario && x.Difficulty == "standard");
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        string Log(GameState s) => string.Join(" | ", s.Events.TakeLast(12).Select(x => x.Message));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7)
        {
            var s = k.Start(setup ?? Setup(), seed, hero); k.ClearHand(s);
            foreach (var m in GameEngine.MainSchemes(s)) { m.Limit = 100; m.Threat = 5; }
            return s;
        }
        GameState Settle(GameState s, string? take = null) => k.Settle(Fresh(s), choose: x => (take is null ? null : x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value)
            ?? x.Decision!.Options.FirstOrDefault(o => o.Value != "pass")?.Value);
        GameState Pass(GameState s) => k.Settle(Fresh(s));
        GameState Play(GameState s, string card, string? target = null, string? take = null, string[]? abilities = null, params string[] pay)
        {
            s = k.Apply(Fresh(s), new(CommandKind.InitiatePlay, s.Player.Id, card, target));
            if (s.Payment is not null) s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, target, CardIds: [.. pay], ResourceAbilityIds: abilities is null ? null : [.. abilities]));
            return Settle(s, take);
        }
        GameState Use(GameState s, string card, string? take = null, int? index = null) => Settle(k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, card, AbilityIndex: index)), take);
        string Hand(GameState s, string code) => k.Put(s, code, Zone.Hand);
        string Ready(GameState s, string code, Zone zone) { var id = k.Put(s, code, zone); s.Cards[id].Ready = true; return id; }
        string Minion(GameState s, string? code = null) => k.Put(s, code ?? c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "minion" && !d.Text.Contains("Guard")).Id, Zone.Minions);
        string Face(GameState s) => s.Cards[s.Player.IdentityId].DefinitionId;
        string Other(GameState s) => s.Zones[Zone.Supports].Concat(s.Zones[Zone.Upgrades]).Single(x => s.Cards[x].DefinitionId is Inactive or Pilot);
        string OneEnergy() => c.Definitions.Values.Where(d => d.Type == "event" && d.Aspect == "basic" && c.Supported.Contains(d.Id) && d.Resources is [{ Symbol: "Energy", Amount: 1 }]).OrderBy(d => d.Id).First().Id;
        GameState Flip(GameState s) { s.TurnUses.Clear(); return Settle(k.Apply(Fresh(s), new(CommandKind.ChangeForm, s.Player.Id))); }
        int Threat(GameState s, string scheme) => GameEngine.MainSchemeOf(s, scheme) is { } main ? main.Threat : s.Cards[scheme].Counters.GetValueOrDefault("threat");

        Test("the precon, the separated identity at setup, and Iron Spider's Sinister Six in every pool", () =>
        {
            var deck = c.Decks["spdr-protection"];
            Check(deck.MarvelCdbDeckId == 21004 && DeckRules.Validate(c, "spdr", "protection", deck.Cards) is { IsValid: true, Count: 40 }, "MarvelCDB's published precon (21004) is legal (40 cards): " + string.Join("; ", DeckRules.Validate(c, "spdr", "protection", deck.Cards).Errors));
            Check(!DeckRules.Signature(c, "spdr").ContainsKey(Inactive) && !DeckRules.Signature(c, "spdr").ContainsKey(Pilot), "The Suit's support and upgrade sides are not deck cards");
            Check(c.Setups.Any(x => x.Identity == "spdr" && x.Scenario == "venom-goblin"), "SP//dr is offered");
            Check(c.Setups.Any(x => x.Scenario == "rhino" && x.Modules.SequenceEqual(["ironspider_sinister"])), "Iron Spider's Sinister Six joins the pool");
            var s = Start(hero: false);
            Check(Face(s) == Peni && s.Cards[Other(s)].DefinitionId == Inactive && s.Zones[Zone.Supports].Contains(Other(s)) && e.HandSize(s) == 4 && s.Player.MaxHealth == 14,
                "Peni Parker, the Inactive Suit in play as a support, hand size 4, 14 hit points");
        });
        Test("Suit Up! and Return to Base: both cards flip, each keeps its ready state, the identity keeps damage, status and attachments", () =>
        {
            var s = Start(hero: false); var suit = Other(s);
            s = Use(s, s.Player.IdentityId);
            Check(!s.Cards[suit].Ready && s.Zones[Zone.Hand].Count == 2, "Maintenance: the Suit is exhausted, 2 cards drawn: " + Log(s));
            s.Player.Health -= 3; s.Player.Status.Tough = 1;
            var setback = k.Put(s, c.Definitions.Values.First(d => d.Type == "attachment" && d.SetCode == "rhino").Id, Zone.Attachments); s.Cards[setback].AttachedTo = s.Player.IdentityId;
            s = Flip(s);
            var pilot = Other(s);
            Check(Face(s) == Active && s.Player.Form == Form.Hero && !s.Cards[s.Player.IdentityId].Ready && s.Cards[pilot].DefinitionId == Pilot && s.Cards[pilot].Ready
                && s.Cards[pilot].AttachedTo == s.Player.IdentityId && s.Zones[Zone.Upgrades].Contains(pilot), "Hero form: the Active Suit is the identity, exhausted (Maintenance); SP//dr attached to it, ready: " + Log(s));
            Check(s.Player.Health == 11 && s.Player.Status.Tough == 1 && s.Cards[setback].AttachedTo == s.Player.IdentityId && e.HandSize(s) == 3, "Damage, tough and the attachment stay with the identity; hand size 3");
            Check(Fresh(s).Cards[pilot].DefinitionId == Pilot && e.Identity(Fresh(s)).HeroFace == Active, "Survives a checkpoint");
            Exhaust(s, pilot); s.Cards[s.Player.IdentityId].Ready = true;
            s = Flip(s);
            Check(Face(s) == Peni && !s.Cards[s.Player.IdentityId].Ready && s.Cards[Other(s)].DefinitionId == Inactive && s.Cards[Other(s)].Ready && s.Zones[Zone.Supports].Contains(Other(s)),
                "Back: Peni takes the SP//dr card's state (exhausted), the Suit support the Suit's (ready)");
            var h = Start(); var karn = k.Put(h, "30035", Zone.EncounterDeck);
            h = Pass(e.RevealEncounter(Fresh(h), karn));
            Check(h.Zones[Zone.Upgrades].Contains(Other(h)) && h.Decision is null, "Permanent: Karn's discard does not offer SP//dr");
        });
        Test("Sync Ratio: each ready Interface upgrade is a resource in hero form, several in one payment", () =>
        {
            var s = Start(); var host = Ready(s, HostSpider, Zone.Upgrades); var pilot = Other(s);
            Check(e.ResourceAbilities(s).Count(a => a.Id == host || a.Id == pilot) == 2, "Host Spider's and SP//dr's [wild]");
            var trap = Hand(s, WebTrap); var minion = Minion(s); s.Cards[minion].Damage = -10;
            s = Play(s, trap, minion, abilities: [host, pilot]);
            Check(s.Cards[minion].Damage == -5 && s.Cards[minion].Status.Stunned > 0 && !s.Cards[host].Ready && !s.Cards[pilot].Ready, "Web-Trap paid by Sync Ratio: 5 damage and stunned: " + Log(s));
            var t = Start(); var trap2 = Hand(t, WebTrap); var m2 = Minion(t); t.Cards[m2].Damage = -10;
            t = Play(t, trap2, m2, pay: [Hand(t, Energy)]);
            Check(t.Cards[m2].Status.Stunned == 0 && t.Cards[m2].Damage == -5, "Paid from hand: no stun");
            var a = Start(hero: false); var host2 = Ready(a, HostSpider, Zone.Upgrades);
            Check(!e.ResourceAbilities(a).Any(x => x.Id == host2), "Not as Peni Parker");
            var r = Start(); var rapid = Hand(r, Rapid); var main = r.MainScheme.CardId; GameEngine.MainSchemeOf(r, main)!.Threat = 9; var before = Threat(r, main);
            r = Play(r, rapid, abilities: [Other(r), Ready(r, HostSpider, Zone.Upgrades)]);
            Check(Threat(r, main) == before - 6, "Rapid Deployment paid by Sync Ratio: 3 threat twice: " + Log(r));
            var v = Start(); var venm = Hand(v, Venm); var h3 = Ready(v, HostSpider, Zone.Upgrades); var link = Ready(v, PsychicLink, Zone.Upgrades);
            v = Play(v, venm, abilities: [Other(v), h3, link], pay: [Hand(v, Energy)]);
            Check(v.Cards[venm].Counters.GetValueOrDefault("sym") == 3 && e.Value(v, venm, Stat.Attack) == 4, $"VEN#m: 3 sym counters, ATK 4: {v.Cards[venm].Counters.GetValueOrDefault("sym")}: " + Log(v));
        });
        Test("All Systems Go!, Aunt May & Uncle Ben, SP//dr Command, Host Spider and the Suit's Interface boosts", () =>
        {
            var s = Start(); var host = Ready(s, HostSpider, Zone.Upgrades); Exhaust(s, host); Exhaust(s, Other(s));
            s = Play(s, Hand(s, AllSystems), take: "ready", pay: [Hand(s, Energy)]);
            Check(s.Cards[host].Ready && s.Cards[Other(s)].Ready, "Each Interface readied");
            var t = Start(); var link = k.Top(t, Zone.PlayerDeck, PsychicLink);
            t = Play(t, Hand(t, AllSystems), take: "search", pay: [Hand(t, Energy)]);
            Check(t.Zones[Zone.Hand].Contains(link), "Search: Psychic Link to hand");
            var a = Start(hero: false); var may = Ready(a, AuntMay, Zone.Supports); k.Top(a, Zone.PlayerDeck, Rapid); k.Top(a, Zone.PlayerDeck, Energy); var trap = k.Top(a, Zone.PlayerDeck, WebTrap);
            a = Use(a, may);
            Check(a.Zones[Zone.Hand].Contains(trap) && a.Zones[Zone.Hand].Count == 2, "3 discarded in alter-ego form; the SP//dr cards to hand: " + Log(a));
            var cmd = Start(); var command = Ready(cmd, Command, Zone.Supports); var h2 = Ready(cmd, HostSpider, Zone.Upgrades);
            cmd = Use(cmd, command, h2, 0);
            Check(cmd.Zones[Zone.Hand].Count == 1 && !cmd.Cards[h2].Ready, "Exhaust an Interface: draw 1");
            cmd.Cards[command].Ready = true; cmd = Use(cmd, command, null, 1);
            Check(cmd.Cards[h2].Ready && cmd.Zones[Zone.Hand].Count == 0, "Discard a card: ready an Interface");
            var hs = Start(); var host3 = Ready(hs, HostSpider, Zone.Upgrades); Exhaust(hs, hs.Player.IdentityId);
            hs = Use(hs, host3);
            Check(hs.Cards[hs.Player.IdentityId].Ready && !hs.Cards[host3].Ready, "Host Spider readies the Suit");
            var w = Start(); var comp = Ready(w, Compressor, Zone.Upgrades); var minion = Minion(w); w.Cards[minion].Damage = -10;
            w = k.Apply(Fresh(w), new(CommandKind.Attack, w.Player.Id, TargetId: minion));
            Check(w.Window is not null && e.WindowOptions(w).Any(o => o.CardId == comp), "Web-Fluid Compressor offered on the basic attack");
            w = Pass(k.Apply(w, new(CommandKind.Interrupt, w.Player.Id, SourceId: comp, DecisionId: w.Window!.Id)));
            Check(w.Cards[minion].Damage == -6, $"Web-Fluid Compressor: +2 ATK (4): {w.Cards[minion].Damage}: " + Log(w));
        });
        Test("Ejection Protocol: Interfaces exhausted, 6 hit points, tough, Peni Parker exhausted", () =>
        {
            var s = Start(); var eject = Ready(s, Eject, Zone.Supports); var host = Ready(s, HostSpider, Zone.Upgrades); s.Player.Health = 2;
            s = Use(s, eject);
            Check(Face(s) == Peni && s.Player.Health == 6 && s.Player.Status.Tough == 1 && !s.Cards[host].Ready && !s.Cards[s.Player.IdentityId].Ready && s.Zones[Zone.PlayerDiscard].Contains(eject),
                "Alter-ego form, 6 hit points, tough, Peni exhausted (SP//dr was): " + Log(s));
        });
        Test("Inherited Burden: exhaust Peni Parker to remove it, or discard an Interface upgrade", () =>
        {
            var s = Start(hero: false); var burden = k.Put(s, Burden, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), burden), "remove");
            Check(s.Cards[burden].Zone == Zone.Removed && !s.Cards[s.Player.IdentityId].Ready, "Removed");
            var t = Start(); var host = Ready(t, HostSpider, Zone.Upgrades); var burden2 = k.Put(t, Burden, Zone.EncounterDeck);
            t = Settle(e.RevealEncounter(Fresh(t), burden2), "stay");
            Check(t.Zones[Zone.PlayerDiscard].Contains(host) && t.Zones[Zone.Upgrades].Contains(Other(t)), "Host Spider discarded; the permanent SP//dr is not offered: " + Log(t));
        });
        Test("Daredevil, Spider-Man Noir, Repurpose and Thwip Thwip!", () =>
        {
            var s = Start(); var dd = Ready(s, Daredevil, Zone.Allies); var spot = Minion(s, Spot);
            s = k.Settle(e.ActivateEnemy(Fresh(s), spot, attack: true), defender: dd, choose: x => x.Decision!.Options.FirstOrDefault(o => o.Value != "pass")?.Value);
            Check(s.Zones[Zone.Allies].Contains(dd) && s.Cards[dd].Damage == 0 && s.Cards[spot].Damage == 1, "Daredevil moves Spot's 1 damage to Spot: " + Log(s));
            var n = Start(); var noir = Ready(n, Noir, Zone.Allies); var feast = k.Put(n, Feast, Zone.EncounterDeck);
            Check(e.Value(n, noir, Stat.Attack) == 0, "X = 0 with nothing attached");
            n = Settle(e.RevealEncounter(Fresh(n), feast));
            Check(n.Cards[feast].Zone == Zone.Captured && n.Cards[feast].AttachedTo == noir && e.Value(n, noir, Stat.Attack) == 1 && e.Value(n, noir, Stat.Thwart) == 1, "The resolved treachery attached facedown: X = 1: " + Log(n));
            n.Cards[noir].Damage = 2;
            n = k.Settle(e.ActivateEnemy(Fresh(n), n.Villain.CardId, attack: true), defender: noir);
            Check(!n.Zones[Zone.Allies].Contains(noir) && n.Cards[feast].Zone == Zone.EncounterDiscard, "Defeated: the treachery goes to the encounter discard pile");
            var r = Start(); var tech = Ready(r, Forcefield, Zone.Upgrades); Exhaust(r, r.Player.IdentityId); var rep = Hand(r, Repurpose);
            r = Play(r, rep, tech, "atk", pay: [Hand(r, Energy)]);
            Check(r.Zones[Zone.PlayerDiscard].Contains(tech) && r.Cards[r.Player.IdentityId].Ready && e.Value(r, r.Player.IdentityId, Stat.Attack) == 5, "Forcefield Generator (cost 3) discarded: ready, +3 ATK: " + Log(r));
            var t = Start(); var thwip = Hand(t, Thwip); var m1 = Minion(t); var hp = t.Player.Health;
            var genius = Hand(t, Genius);
            t = k.Apply(Fresh(t), new(CommandKind.InitiatePlay, t.Player.Id, thwip, t.Player.IdentityId));
            t = k.Apply(t, new(CommandKind.PlayCard, t.Player.Id, thwip, t.Player.IdentityId, CardIds: [genius]));
            t = k.Settle(t, choose: x => x.Decision!.Options.FirstOrDefault(o => o.Value != "pass" && x.Cards.ContainsKey(o.Value) && (x.Cards[o.Value].Zone == Zone.Minions ? x.Cards[o.Value].Status.Stunned == 0 : x.Villain.Status.Stunned == 0))?.Value ?? "pass");
            Check(t.Player.Health == hp - 1 && t.Cards[m1].Status.Stunned > 0 && t.Villain.Status.Stunned > 0, "1 damage to the Suit; two enemies stunned: " + Log(t));
        });
        Test("Forcefield Generator prevents what it can after tough; Spider-Tingle cancels a treachery's When Revealed", () =>
        {
            var s = Start(); var ff = Hand(s, Forcefield);
            s = Play(s, ff, pay: [Hand(s, Energy), Hand(s, Genius)]);
            Check(s.Cards[ff].Counters.GetValueOrDefault("energy") == 6, "6 energy counters");
            var hp = s.Player.Health; s = Pass(e.ActivateEnemy(Fresh(s), s.Villain.CardId, attack: true));
            Check(s.Player.Health == hp && s.Cards[ff].Counters.GetValueOrDefault("energy") < 6, "Rhino's attack prevented by counters: " + Log(s));
            s.Player.Status.Tough = 1; var left = s.Cards[ff].Counters.GetValueOrDefault("energy");
            s = Pass(e.ActivateEnemy(Fresh(s), s.Villain.CardId, attack: true));
            Check(s.Cards[ff].Counters.GetValueOrDefault("energy") == left, "Tough first: no counter spent");
            var t = Start(); var tingle = Ready(t, Tingle, Zone.Upgrades); var feast = k.Put(t, Feast, Zone.EncounterDeck); var hp2 = t.Player.Health;
            t = Settle(e.RevealEncounter(Fresh(t), feast));
            Check(t.Player.Health == hp2 - 1 && t.Player.Status.Confused == 0 && t.Zones[Zone.PlayerDiscard].Contains(tingle), "1 damage paid; Feast on This! cancelled; Tingle discarded: " + Log(t));
            var u = Start(hero: false); Ready(u, Tingle, Zone.Upgrades); var f2 = k.Put(u, Feast, Zone.EncounterDeck);
            u = Settle(e.RevealEncounter(Fresh(u), f2));
            Check(u.Player.Status.Confused > 0, "Peni Parker is no Web-Warrior: not offered");
        });
        Test("the basic allies, Limitless Stamina, Unshakable and Clarity of Purpose", () =>
        {
            var s = Start(); var ham = Ready(s, HamAlly, Zone.Allies); var top = k.Top(s, Zone.EncounterDeck, Feast);
            s = Settle(k.Apply(Fresh(s), new(CommandKind.AllyThwart, s.Player.Id, ham, s.MainScheme.CardId)));
            Check(s.Zones[Zone.EncounterDiscard].Contains(top) && s.Cards[ham].Damage >= e.Definition(s, top).Boost, "Spider-Ham discards the top encounter card and takes its boost icons: " + Log(s));
            var m = Start(); var host = Ready(m, HostSpider, Zone.Upgrades); Exhaust(m, host); var sm = Hand(m, SpiderManAlly);
            m = Play(m, sm, pay: [Hand(m, Energy)]);
            Check(m.Cards[host].Ready, "Spider-Man readies Host Spider");
            var p = Start(Setup(identity: "spider-man"));
            Check(!e.CanPlay(p, Hand(p, Stamina), out _) && !e.CanPlay(p, Hand(p, Unshakable), out _), "Peter Parker's 10 hit points: not playable");
            var u = Start(); var un = Hand(u, Unshakable); u = Play(u, un, pay: [Hand(u, Strength)]);
            Check(e.HasKeyword(u, u.Player.IdentityId, Keyword.Steady), "Unshakable: steady");
            Exhaust(u, u.Player.IdentityId); u = Play(u, Hand(u, Stamina), pay: [Hand(u, Strength)]);
            Check(u.Cards[u.Player.IdentityId].Ready, "Limitless Stamina readies the Suit");
            var cl = Start(); var clarity = Hand(cl, Clarity); cl = Play(cl, clarity, cl.Player.IdentityId, pay: [Hand(cl, Genius)]);
            var hp = cl.Player.Health;
            Check(e.ResourceAbilities(cl).Any(a => a.Id == clarity && a.Symbol == "Wild"), "A [wild] resource");
            cl = Play(cl, Hand(cl, Repurpose), Ready(cl, Forcefield, Zone.Upgrades), "def", abilities: [clarity]);
            Check(cl.Player.Health == hp - 1 && !cl.Cards[clarity].Ready, "Clarity of Purpose deals 1 damage to the attached Suit: " + Log(cl));
        });
        Test("the nemesis set: Giant Monster Attack's [energy] to thwart, M.O.R.B.I.U.S., Energy Drain", () =>
        {
            var s = Start(); var giant = k.Put(s, Giant, Zone.SideSchemes); s.Cards[giant].Counters["threat"] = 4; Exhaust(s, Other(s));
            Check(!e.SchemeTargets(s, s.Player.IdentityId).Contains(giant), "No [energy] to spend: not a thwart target");
            var energy = Hand(s, OneEnergy());
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: giant)));
            Check(Threat(s, giant) == 2 && s.Zones[Zone.PlayerDiscard].Contains(energy), "Thwarted; the [energy] spent: " + Log(s));
            var m = Start(); Minion(m, Morbius); var hp = m.Player.Health;
            m = Play(m, Hand(m, Rapid), pay: [Hand(m, Genius)]);
            Check(m.Player.Health == hp - 2, $"M.O.R.B.I.U.S.: 2 resources generated, 2 damage: {hp - m.Player.Health}: " + Log(m));
            var d = Start(); var drain = k.Put(d, Drain, Zone.EncounterDeck); var hp2 = d.Player.Health;
            d = Settle(e.RevealEncounter(Fresh(d), drain));
            Check(d.Player.Health == hp2 - 3, "No [energy]: take 3 damage");
            var d2 = Start(hero: false); Hand(d2, Energy); var drain2 = k.Put(d2, Drain, Zone.EncounterDeck);
            d2 = Settle(e.RevealEncounter(Fresh(d2), drain2), "spend");
            Check(d2.Zones[Zone.Hand].Count == 0 && d2.Cards[d2.Player.IdentityId].Ready, "Spend the Energy card ([energy][energy]); Peni stays ready");
        });
        Test("Iron Spider's Sinister Six: Grand Larceny, Bombshell, Electro, Hobgoblin, Iron Spider, Sandman, Spot, Surge in Crime", () =>
        {
            var s = Start(); var larceny = k.Put(s, Larceny, Zone.SideSchemes); s.Cards[larceny].Counters["threat"] = 4; var spot = Minion(s, Spot);
            Check(!e.SchemeTargets(s, s.Player.IdentityId).Contains(larceny), "Grand Larceny: no threat removal while a Criminal minion is in play");
            s.Cards[spot].Damage = 2; s = Settle(k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: spot)));
            Check(s.Zones[Zone.EncounterDeck].Contains(spot), "Spot defeated without excess damage: shuffled back: " + Log(s));
            Check(e.SchemeTargets(s, s.Player.IdentityId).Contains(larceny), "No Criminal left: thwartable");
            var b = Start(); var bomb = Minion(b, Bombshell); var ally = Ready(b, Daredevil, Zone.Allies); var hp = b.Player.Health;
            b = Pass(e.ActivateEnemy(Fresh(b), bomb, attack: true));
            Check(hp - b.Player.Health == 2 && b.Cards[ally].Damage == 1, $"3 damage divided: 2 to the identity, 1 to Daredevil: {hp - b.Player.Health}/{b.Cards[ally].Damage}: " + Log(b));
            var el = Start(); var charge = Hand(el, WebTrap); Hand(el, Genius); var electro = k.Put(el, Electro, Zone.EncounterDeck);
            el = Settle(e.RevealEncounter(Fresh(el), electro));
            Check(el.Cards[charge].Zone == Zone.Captured && el.Cards[charge].AttachedTo == electro && e.HitPoints(el, electro) == 4, "Electro takes Web-Trap ([energy]): 4 hit points: " + Log(el));
            var h = Start(); var hob = Minion(h, Hobgoblin); var hp3 = h.Player.Health; var count = h.Zones[Zone.EncounterDiscard].Count;
            h = Pass(e.ActivateEnemy(Fresh(h), hob, attack: true));
            Check(h.Zones[Zone.EncounterDiscard].Count >= count + 2 && h.Events.Any(x => x.Message.Contains("instead of his attack")), "Hobgoblin discards 2 instead of attacking: " + Log(h));
            var i = Start(); var iron = Minion(i, IronSpider);
            Check(new[] { Keyword.Overkill, Keyword.Guard, Keyword.Patrol, Keyword.Toughness }.All(x => e.HasKeyword(i, iron, x)) && e.KeywordValue(i, iron, Keyword.Retaliate) == 1, "Iron Spider: overkill, guard, patrol, toughness, retaliate 1");
            var sa = Start(); var sand = Minion(sa, Sandman); var deck = sa.Zones[Zone.EncounterDeck].Count; sa.Cards[sand].Damage = -10;
            sa = Settle(k.Apply(Fresh(sa), new(CommandKind.Attack, sa.Player.Id, TargetId: sand)));
            Check(sa.Events.Any(x => x.Message.Contains("Sandman: 7 encounter card(s) discarded")), "Sandman damaged by an attack: 7 discarded: " + Log(sa));
            var g = Start(); var surge = k.Put(g, SurgeInCrime, Zone.Environments);
            Check(c.Definitions[SurgeInCrime].Rules.Has(Keyword.Surge) && e.HasKeyword(g, Minion(g, Spot), Keyword.Surge), "Surge in Crime: Criminal minions gain surge");
            var g2 = Start(); var surge2 = k.Put(g2, SurgeInCrime, Zone.Environments); var pay = Hand(g2, Energy);
            g2 = k.Apply(Fresh(g2), new(CommandKind.UseAbility, g2.Player.Id, surge2));
            g2 = Settle(k.Apply(g2, new(CommandKind.PlayCard, g2.Player.Id, surge2, CardIds: [pay])));
            Check(g2.Zones[Zone.EncounterDiscard].Contains(surge2), "No Criminal minion: 2 resources discard it: " + Log(g2));
        });
        Test("the pack's aspect and basic cards with SP//dr and Spider-Ham (imported stress decks, fuzz)", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            foreach (var hero in new[] { "spdr", "spider-ham" }) foreach (var aspect in DeckRules.Aspects)
            {
                var cards = DeckRules.Signature(c, hero);
                // An ally sharing the hero's name (the Spider-Ham ally for Spider-Ham) cannot be included.
                var pack = c.Definitions.Values.Where(d => d.PackCode == "spdr" && (d.Aspect == aspect || d.Aspect == "basic") && d.Type is not ("hero" or "alter_ego")
                    && d.Name != c.Definitions[c.Identities[hero].HeroFace].Name).OrderBy(d => d.Id).ToList();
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
                var setup = k.Setup(hero, "ultron") with { Deck = "2000000311", DeckList = new("SP//dr pack stress", aspect, cards, "test") };
                foreach (var seed in Enumerable.Range(1, 4).Select(i => (uint)i))
                { var result = fuzzer.Play(setup, seed, coverage, failureDirectory: ".local/evidence/c13.4-import-failures"); Check(result.Passed, hero + " " + aspect + " seed " + seed + ": " + result.Failure); }
            }
        });
        Test("fuzz: SP//dr against several scenarios (Mysterio's encounter cards in the deck), Iron Spider's Sinister Six, in multiplayer", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            var six = c.Setups.First(x => x.Identity == "spider-man" && x.Scenario == "klaw" && x.Difficulty == "standard" && x.Modules.SequenceEqual(["ironspider_sinister"]));
            foreach (var setup in new[] { Setup(), Setup("mysterio"), Setup("venom-goblin"), Setup("sinister-six"), six, Setup("rhino") with { Seats = [new SeatSetup("spider-ham", "spider-ham-justice")] } })
                foreach (var seed in Enumerable.Range(1, 6).Select(i => (uint)i))
                {
                    Fuzzer.Result result;
                    try { result = fuzzer.Play(setup, seed, coverage, failureDirectory: ".local/evidence/c13.4-fuzz-failures"); }
                    catch (Exception x) { throw new Exception($"{Kit.Name(setup)} seed {seed}: {x.Message}", x); }
                    Check(result.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {result.Failure}");
                }
        });
    }
}
