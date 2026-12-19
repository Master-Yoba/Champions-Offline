using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C13.1: Nova, his obligation and nemesis set, the pack's aspect and basic cards, and the Armadillo modular set. Rules: the
// printed cards, the Nova rulesheet (stacked tough status cards), RR v1.8 and the FFG rulings in docs/rules/rulings.md.
static class NovaChecks
{
    const string Hero = "28001a", MsMarvel = "28002", Forcefield = "28003", Lightspeed = "28004", PotShot = "28005", Unleash = "28006",
        Connection = "28007", Jesse = "28008", Helmet = "28009", Locust = "28010", Pitchback = "28012", NoQuarter = "28013", OneByOne = "28014",
        Fluid = "28016", Honed = "28017", MoonGirl = "28018", Everyday = "28019", Bunker = "28020", Weight = "28021", BringTheWar = "28022",
        Warbringer = "28023", WarDelivery = "28024", WarsBeenBrought = "28025", YawAndRoll = "28026", Height = "28027", ArmoredAssault = "28028",
        Armadillo = "28029", Rollin = "28030", ToughAndTumble = "28031", ToughItOut = "28032",
        Energy = "01088", Genius = "01089", Strength = "01090";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C13.1 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Setup(string scenario = "rhino", string identity = "nova") => c.Setups.First(x => x.Identity == identity && x.Scenario == scenario && x.Difficulty == "standard");
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        string Log(GameState s) => string.Join(" | ", s.Events.TakeLast(12).Select(x => x.Message));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7)
        {
            var s = k.Start(setup ?? Setup(), seed, hero); k.ClearHand(s);
            foreach (var m in GameEngine.MainSchemes(s)) { m.Limit = 100; m.Threat = 5; }
            return s;
        }
        GameState Settle(GameState s, string? take = null) => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value);
        GameState Play(GameState s, string card, string? target = null, string? take = null, string[]? abilities = null, params string[] pay)
        {
            s = k.Apply(Fresh(s), new(CommandKind.InitiatePlay, s.Player.Id, card, target));
            if (s.Payment is not null) s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, target, CardIds: [.. pay], ResourceAbilityIds: abilities is null ? null : [.. abilities]));
            return Settle(s, take);
        }
        string Hand(GameState s, string code) => k.Put(s, code, Zone.Hand);
        string Ready(GameState s, string code, Zone zone) { var id = k.Put(s, code, zone); s.Cards[id].Ready = true; return id; }
        string Minion(GameState s) => k.Put(s, c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "minion").Id, Zone.Minions);
        bool Offered(GameState s, string card) => s.Window is not null && e.WindowOptions(s).Any(o => o.CardId == card);
        GameState UntilOffered(GameState s, string card)
        {
            for (var n = 0; n < 80 && !Offered(s, card) && s.Phase != Phase.GameOver; n++)
            {
                if (s.Acknowledgment is not null) s = k.Ack(s);
                else if (s.Decision is { } d) s = k.Choose(s, d.Options.FirstOrDefault(o => o.Value == "pass")?.Value ?? d.Options[0].Value);
                else if (s.Activation?.AwaitingDefender == true) s = k.Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: "none", DecisionId: s.Activation.Id));
                else if (s.Window is { } w) s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: w.Id));
                else if (s.Phase == Phase.Discard) s = k.Apply(s, new(CommandKind.ConfirmDiscard, s.Player.Id));
                else break;
            }
            return s;
        }
        GameState Answer(GameState s, string card, params string[] pay) => k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, SourceId: card, DecisionId: s.Window!.Id, CardIds: [.. pay]));

        Test("the precon, the identity, and Armadillo in every pool", () =>
        {
            var deck = c.Decks["nova-aggression"];
            Check(deck.MarvelCdbDeckId == 19672 && DeckRules.Validate(c, "nova", "aggression", deck.Cards) is { IsValid: true, Count: 40 }, "MarvelCDB's published precon (19672) is legal (40 cards)");
            Check(c.Setups.Any(x => x.Identity == "nova" && x.Scenario == "venom-goblin"), "Nova is offered");
            Check(c.Setups.Any(x => x.Scenario == "rhino" && x.Modules.SequenceEqual(["armadillo"])) && c.Setups.Any(x => x.Scenario == "sandman" && x.Modules.Contains("armadillo")), "Armadillo joins the modular pool");
        });
        Test("Supernova Helmet: a wild resource and the Aerial trait in hero form only; Nova readies it after a basic power", () =>
        {
            var s = Start(); var helmet = Ready(s, Helmet, Zone.Upgrades);
            Check(e.ResourceAbilities(s).Any(a => a.Id == helmet && a.Symbol == "Wild") && e.HasTrait(s, s.Player.IdentityId, "Aerial"), "Hero form: [wild] and Aerial");
            Exhaust(s, helmet);
            s = UntilOffered(k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: s.MainScheme.CardId)), s.Player.IdentityId);
            Check(Offered(s, s.Player.IdentityId), "Nova's response after the basic thwart");
            s = Settle(k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, SourceId: s.Player.IdentityId, DecisionId: s.Window!.Id)));
            Check(s.Cards[helmet].Ready, "Supernova Helmet readied: " + Log(s));
            var t = Start(hero: false); var h2 = Ready(t, Helmet, Zone.Upgrades);
            Check(!e.ResourceAbilities(t).Any(a => a.Id == h2) && !e.HasTrait(t, t.Player.IdentityId, "Aerial"), "Alter-ego form: neither");
        });
        Test("Weight of the World: Supernova Helmet cannot ready; Sam Alexander exhausts to remove it", () =>
        {
            var s = Start(); var helmet = Ready(s, Helmet, Zone.Upgrades); var weight = k.Put(s, Weight, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), weight), "stay");
            Check(s.Cards[weight].Zone == Zone.Supports, "It stays in play: " + Log(s));
            Exhaust(s, helmet);
            s = UntilOffered(k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: s.MainScheme.CardId)), s.Player.IdentityId);
            Check(!Offered(s, s.Player.IdentityId) && !s.Cards[helmet].Ready, "Nova's response is not offered: the Helmet cannot ready");
            var t = Start(hero: false); var w2 = k.Put(t, Weight, Zone.Supports); t.Cards[w2].Ready = true;
            t = Settle(k.Apply(Fresh(t), new(CommandKind.UseAbility, t.Player.Id, w2)));
            Check(t.Cards[w2].Zone == Zone.Removed && !t.Cards[t.Player.IdentityId].Ready, "Removed from the game; Sam Alexander exhausted");
        });
        Test("Lightspeed Flight and Pot Shot count each [wild] twice while paid for", () =>
        {
            var s = Start(); var shot = Hand(s, PotShot); var conn = Hand(s, Connection); var vh = s.Villain.Health;
            Check(e.CanPlay(s, shot, out _), "Pot Shot (cost 2) is affordable with one printed [wild]");
            s = Play(s, shot, s.Villain.CardId, null, null, conn);
            Check(vh - s.Villain.Health == 4, "Paid with one card, 4 damage: " + Log(s));
            var t = Start(); var flight = Hand(t, Lightspeed); var helmet = Ready(t, Helmet, Zone.Upgrades); var threat = t.MainScheme.Threat;
            t = Play(t, flight, null, "scheme", [helmet]);
            Check(t.MainScheme.Threat == threat - 3 && !t.Cards[helmet].Ready, "Paid with the Helmet's [wild] alone: 3 threat removed");
            var u = Start(); var shot2 = Hand(u, PotShot); Hand(u, MsMarvel);
            Check(!e.CanPlay(u, shot2, out _), "A single [physical] does not pay it");
        });
        Test("Forcefield Projection prevents 3 of an attack's damage and, paid with a [wild], deals 3 damage", () =>
        {
            var s = Start(); var shield = Hand(s, Forcefield); var conn = Hand(s, Connection); k.ClearHand(s); Move(s, shield, Zone.Hand); Move(s, conn, Zone.Hand);
            s = UntilOffered(k.EndTurn(Fresh(s)), shield);
            Check(Offered(s, shield), "Offered against the villain's attack: " + Log(s));
            var vh = s.Villain.Health; var amount = s.Window!.Amount;
            s = Settle(Answer(s, shield, conn));
            Check(s.Events.Any(x => x.Message == $"Forcefield Projection prevents {Math.Min(3, amount)} damage.") && vh - s.Villain.Health == 3, $"Prevented 3 of {amount}; 3 damage to the villain: " + Log(s));
        });
        Test("Unleash Nova Force: each enemy Nova defeats readies him and draws 1, once per round", () =>
        {
            var s = Start(); var unleash = Hand(s, Unleash); var pay = Hand(s, Energy); var minion = Minion(s); s.Cards[minion].Damage = e.HitPoints(s, minion) - 1;
            s = Play(s, unleash, null, null, null, pay);
            var hand = s.Zones[Zone.Hand].Count;
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: minion)));
            Check(s.Cards[minion].Zone != Zone.Minions && s.Cards[s.Player.IdentityId].Ready && s.Zones[Zone.Hand].Count == hand + 1, "Defeated: Nova readies and draws 1: " + Log(s));
            var side = k.Put(s, c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "side_scheme").Id, Zone.SideSchemes); s.Cards[side].Counters["threat"] = 1;
            var hand2 = s.Zones[Zone.Hand].Count;
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: side)));
            Check(s.Cards[s.Player.IdentityId].Ready && s.Zones[Zone.Hand].Count == hand2 + 1, "Its last threat removed: ready, draw 1");
            var again = Hand(s, Unleash); Hand(s, Energy);
            Check(!e.CanPlay(s, again, out _), "Max 1 per round");
        });
        Test("Connection to the Worldmind does not count toward hand size, drawing or discarding", () =>
        {
            var s = Start(); for (var i = 0; i < 5; i++) Hand(s, Energy); var a = Hand(s, Connection);
            s = k.Apply(Fresh(s), new(CommandKind.EndTurn, s.Player.Id));
            if (s.Phase == Phase.Discard) s = k.Apply(s, new(CommandKind.ConfirmDiscard, s.Player.Id));
            Check(s.Cards[a].Zone == Zone.Hand, "Six cards in hand, five counted: no discard");
            var t = Start(); k.ClearHand(t); var top = k.Top(t, Zone.PlayerDeck, Connection);
            t = k.Apply(Fresh(t), new(CommandKind.EndTurn, t.Player.Id));
            if (t.Phase == Phase.Discard) t = k.Apply(t, new(CommandKind.ConfirmDiscard, t.Player.Id));
            Check(t.Cards[top].Zone == Zone.Hand && t.Zones[Zone.Hand].Count == e.HandSize(t) + 1, "Drawing up to hand size draws past it: " + t.Zones[Zone.Hand].Count);
        });
        Test("Sam Alexander finds Supernova Helmet, into play when paid with a [wild]; Jesse Alexander", () =>
        {
            var s = Start(hero: false); var helmet = k.Put(s, Helmet, Zone.PlayerDeck); var conn = Hand(s, Connection);
            s = k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, s.Player.IdentityId));
            s = Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, s.Player.IdentityId, CardIds: [conn])));
            Check(s.Zones[Zone.Upgrades].Any(x => s.Cards[x].DefinitionId == Helmet), "Paid with a [wild]: into play: " + Log(s));
            var t = Start(hero: false); var h2 = k.Put(t, Helmet, Zone.PlayerDiscard); var energy = Hand(t, Energy);
            t = k.Apply(Fresh(t), new(CommandKind.UseAbility, t.Player.Id, t.Player.IdentityId));
            t = Settle(k.Apply(t, new(CommandKind.PlayCard, t.Player.Id, t.Player.IdentityId, CardIds: [energy])));
            Check(t.Cards[h2].Zone == Zone.Hand, "Paid with [energy]: to hand");
            var u = Start(hero: false); var jesse = Ready(u, Jesse, Zone.Supports); var c2 = k.Put(u, Connection, Zone.PlayerDiscard); var hand = u.Zones[Zone.Hand].Count;
            u = Settle(k.Apply(Fresh(u), new(CommandKind.UseAbility, u.Player.Id, jesse)));
            Check(u.Cards[c2].Zone is Zone.PlayerDeck or Zone.Hand && u.Zones[Zone.Hand].Count == hand + 1 && !u.Cards[jesse].Ready, "Shuffled back, 1 drawn, exhausted");
        });
        Test("Ms. Marvel returns the event you played, exhausted and damaged", () =>
        {
            var s = Start(); var kamala = Ready(s, MsMarvel, Zone.Allies); var shot = Hand(s, PotShot); var conn = Hand(s, Connection);
            s = k.Apply(Fresh(s), new(CommandKind.InitiatePlay, s.Player.Id, shot, s.Villain.CardId));
            s = UntilOffered(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, shot, s.Villain.CardId, CardIds: [conn])), kamala);
            Check(Offered(s, kamala), "Offered after the event: " + Log(s));
            s = Settle(k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, SourceId: kamala, DecisionId: s.Window!.Id)));
            Check(s.Cards[shot].Zone == Zone.Hand && !s.Cards[kamala].Ready && s.Cards[kamala].Damage == 1, "Pot Shot back in hand; Ms. Marvel exhausted with 1 damage");
        });
        Test("No Quarter: Requirement [physical]; each point of excess damage discards a card, keeping the Aggression ones", () =>
        {
            var s = Start(); var nq = Hand(s, NoQuarter); var e1 = Hand(s, Energy); var e2 = Hand(s, Energy);
            Check(!e.CanPlay(s, nq, out _), "Requirement [physical]: not playable with two [energy]");
            var t = Start(); var nq2 = Hand(t, NoQuarter); var str = Hand(t, Strength); var en = Hand(t, Energy); var minion = Minion(t); t.Cards[minion].Damage = e.HitPoints(t, minion) - 1;
            k.ClearHand(t); Move(t, nq2, Zone.Hand); Move(t, str, Zone.Hand); Move(t, en, Zone.Hand);
            var aggro = k.Top(t, Zone.PlayerDeck, OneByOne); var other = k.Top(t, Zone.PlayerDeck, Jesse); var third = k.Top(t, Zone.PlayerDeck, Fluid);
            t = Play(t, nq2, minion, null, null, str, en);
            Check(t.Cards[minion].Zone != Zone.Minions && t.Cards[aggro].Zone == Zone.Hand && t.Cards[third].Zone == Zone.Hand && t.Cards[other].Zone == Zone.PlayerDiscard, "3 excess: 3 cards discarded, the 2 Aggression ones to hand: " + Log(t));
        });
        Test("One by One deals 2 more after defeating; Honed Technique adds the printed cost to an Aggression attack paid with [mental]", () =>
        {
            var s = Start(); var obo = Hand(s, OneByOne); var pay = Hand(s, Energy); var minion = Minion(s); s.Cards[minion].Damage = e.HitPoints(s, minion) - 2; var vh = s.Villain.Health;
            s = Play(s, obo, minion, s.Villain.CardId, null, pay);
            Check(s.Cards[minion].Zone != Zone.Minions && vh - s.Villain.Health == 2, "Defeated, then 2 to the villain: " + Log(s));
            var t = Start(); var honed = Ready(t, Honed, Zone.Upgrades); var shot = Hand(t, OneByOne); var g1 = Hand(t, Genius); var vh2 = t.Villain.Health;
            t = k.Apply(Fresh(t), new(CommandKind.InitiatePlay, t.Player.Id, shot, t.Villain.CardId));
            t = UntilOffered(k.Apply(t, new(CommandKind.PlayCard, t.Player.Id, shot, t.Villain.CardId, CardIds: [g1])), honed);
            Check(Offered(t, honed), "Honed Technique offered as the event is played");
            t = Settle(k.Apply(t, new(CommandKind.Interrupt, t.Player.Id, SourceId: honed, DecisionId: t.Window!.Id)));
            Check(vh2 - t.Villain.Health == 3, "One by One's 2 + its printed cost 1: " + (vh2 - t.Villain.Health));
        });
        Test("Fluid Motion, Pitchback and Yaw and Roll after the hero's attack or thwart; The Locust; Moon Girl", () =>
        {
            var s = Start(); var helmet = Ready(s, Helmet, Zone.Upgrades); var pitch = Hand(s, Pitchback); var pay = Hand(s, Energy); var vh = s.Villain.Health;
            s = UntilOffered(k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)), pitch);
            Check(Offered(s, pitch), "Pitchback offered after the basic attack (Aerial from the Helmet)");
            var before = s.Villain.Health; s = Settle(Answer(s, pitch, pay));
            Check(before - s.Villain.Health == 4, "4 damage: " + Log(s));
            var t = Start(); Ready(t, Helmet, Zone.Upgrades); var yaw = Hand(t, YawAndRoll); var p2 = Hand(t, Energy); var threat = t.MainScheme.Threat;
            t = UntilOffered(k.Apply(Fresh(t), new(CommandKind.Thwart, t.Player.Id, TargetId: t.MainScheme.CardId)), yaw);
            Check(Offered(t, yaw), "Yaw and Roll offered after the basic thwart");
            t = Settle(Answer(t, yaw, p2), "scheme");
            Check(t.MainScheme.Threat < threat - e.Value(t, t.Player.IdentityId, Stat.Thwart), "3 more threat removed");
            var u = Start(); var fluid = Ready(u, Fluid, Zone.Upgrades); var shot = Hand(u, PotShot); var conn = Hand(u, Connection); var atk = e.Value(u, u.Player.IdentityId, Stat.Attack);
            u = k.Apply(Fresh(u), new(CommandKind.InitiatePlay, u.Player.Id, shot, u.Villain.CardId));
            u = UntilOffered(k.Apply(u, new(CommandKind.PlayCard, u.Player.Id, shot, u.Villain.CardId, CardIds: [conn])), fluid);
            u = e.Restore(e.Checkpoint(u));
            Check(u.Window?.PaidTypes is ["Wild"], "Doubled wild remains one resource type after restore");
            u = Settle(k.Apply(u, new(CommandKind.Interrupt, u.Player.Id, SourceId: fluid, DecisionId: u.Window!.Id)));
            Check(e.Value(u, u.Player.IdentityId, Stat.Attack) == atk + 1 && !u.Cards[fluid].Ready, "Fluid Motion: +1 ATK this phase");
            var w = Start(); var locust = Hand(w, Locust); var back = k.Put(w, NoQuarter, Zone.PlayerDiscard); var l1 = Hand(w, Energy); var l2 = Hand(w, Energy);
            w = Play(w, locust, null, "No Quarter", null, l1, l2);
            Check(w.Cards[back].Zone == Zone.Hand, "The Locust returns an Aggression event: " + Log(w));
            // The Core Genius card prints two [mental]; Ms. Marvel's one [physical] makes 3.
            var x = Start(); var moon = Hand(x, MoonGirl); var m1 = Hand(x, Genius); var m3 = Hand(x, MsMarvel); var hand = x.Zones[Zone.Hand].Count;
            x = k.Apply(Fresh(x), new(CommandKind.InitiatePlay, x.Player.Id, moon));
            x = UntilOffered(k.Apply(x, new(CommandKind.PlayCard, x.Player.Id, moon, CardIds: [m1, m3])), moon);
            x = Settle(k.Apply(x, new(CommandKind.Interrupt, x.Player.Id, SourceId: moon, DecisionId: x.Window!.Id)));
            Check(x.Zones[Zone.Hand].Count == hand - 3 + 2, "Two [mental] paid: 2 cards drawn");
        });
        Test("Everyday Hero heals a Civilian's identity and pays another player's card; Champions Mobile Bunker; Height Advantage", () =>
        {
            var s = Start(hero: false); var helmet = k.Put(s, Helmet, Zone.PlayerDeck); var hero = Hand(s, Everyday); s.Player.Health -= 2; var hp = s.Player.Health;
            s = k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, s.Player.IdentityId));
            s = Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, s.Player.IdentityId, CardIds: [hero])));
            Check(s.Player.Health == hp + 1 && s.Zones[Zone.Upgrades].Any(x => s.Cards[x].DefinitionId == Helmet), $"Spent as a Civilian: 1 healed (and a [wild]): {hp} -> {s.Player.Health}: " + Log(s));
            // Ghost-Spider plays George Stacy (cost 1); Nova's player, in alter-ego form (Sam Alexander is a Civilian), holds an
            // Everyday Hero from his own deck, which pays it.
            var two = e.Create("mp", 7, setup: Setup("rhino", "ghost-spider") with { Seats = [new SeatSetup("nova", "nova-aggression")] });
            for (var i = 0; i < 4 && two.Phase == Phase.Mulligan; i++) two = k.Apply(two, new(CommandKind.Mulligan, two.Player.Id, CardIds: []));
            two = k.Settle(two); two = k.Settle(k.Apply(two, new(CommandKind.ChangeForm, two.Player.Id))); k.ClearHand(two);
            var shared = AsPlayer(two, 1, () => { k.ClearHand(two); return k.Put(two, Everyday, Zone.Hand); });
            var shot = Hand(two, "27007");
            Check(two.Cards[shared].OwnerId == two.Players[1].Id && e.CanPlay(two, shot, out _), "Another player's Everyday Hero pays for George Stacy");
            two = k.Apply(Fresh(two), new(CommandKind.InitiatePlay, two.Player.Id, shot));
            two = Settle(k.Apply(two, new(CommandKind.PlayCard, two.Player.Id, shot, CardIds: [shared])));
            Check(two.Cards[shot].Zone == Zone.Supports && two.Cards[shared].Zone == Zone.PlayerDiscard && AsPlayer(two, 1, () => two.Zones[Zone.PlayerDiscard].Contains(shared)), "Paid with it; it goes to its owner's discard pile: " + Log(two));
            var bunker = Start(); var b = Ready(bunker, Bunker, Zone.Supports); for (var i = 0; i < 3; i++) Hand(bunker, Energy); var count = bunker.Zones[Zone.Hand].Count;
            bunker = Settle(k.Apply(Fresh(bunker), new(CommandKind.UseAbility, bunker.Player.Id, b)), "draw");
            Check(bunker.Zones[Zone.Hand].Count == count && !bunker.Cards[b].Ready, "Drew 2, discarded 2: " + Log(bunker));
            var h = Start(); Ready(h, Helmet, Zone.Upgrades); var adv = Ready(h, Height, Zone.Upgrades);
            h = UntilOffered(k.EndTurn(Fresh(h)), "none");
            Check(h.Phase == Phase.GameOver || h.Cards[adv].Zone == Zone.PlayerDiscard, "Discarded as the next turn begins: " + Log(h));
        });
        Test("the nemesis set: \"Bring the War!\", Warbringer, War Delivery, \"The War's Been Brought\"", () =>
        {
            var s = Start(); var wild = Ready(s, c.Definitions.Values.First(d => d.Type == "support" && d.Resources.Any(r => r.Symbol == "Wild") && d.Aspect == "basic").Id, Zone.Supports);
            var war = k.Put(s, BringTheWar, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), war));
            Check(s.Cards[wild].Zone == Zone.PlayerDiscard && s.Cards[war].Counters.GetValueOrDefault("threat") >= 3, "The card with a printed [wild] discarded, 1 threat added: " + Log(s));
            var t = Start(hero: false); var delivery = k.Put(t, WarDelivery, Zone.EncounterDeck); var hp = t.Player.Health;
            t = Settle(e.RevealEncounter(Fresh(t), delivery));
            Check(t.Player.Health < hp, "No [wild] to spend: the villain attacks, even in alter-ego form: " + Log(t));
            var u = Start(); var d2 = k.Put(u, WarDelivery, Zone.EncounterDeck); var conn = Hand(u, Connection); var hp2 = u.Player.Health;
            u = Settle(e.RevealEncounter(Fresh(u), d2), "Spend");
            Check(u.Cards[conn].Zone == Zone.PlayerDiscard && u.Player.Health == hp2, "Spent a [wild]: no attack");
            var w = Start(); Hand(w, Connection); k.Put(w, Everyday, Zone.PlayerDiscard); var brought = k.Put(w, WarsBeenBrought, Zone.EncounterDeck); var discard = w.Zones[Zone.EncounterDiscard].Count;
            w = Settle(e.RevealEncounter(Fresh(w), brought));
            Check(w.Events.Any(x => x.Message.Contains("2 encounter card(s) discarded")), "X = 2 printed [wild]: " + Log(w));
            // Warbringer's attack: +1 ATK per card with a printed [wild] in hand. War Delivery, revealed in alter-ego form with the
            // spend refused, makes the villain and Warbringer attack; the same game without those cards takes 2 less.
            int Taken(bool wilds)
            {
                var x = Start(hero: false); k.Put(x, Warbringer, Zone.Minions); if (wilds) { Hand(x, Connection); Hand(x, Everyday); }
                var d = k.Put(x, WarDelivery, Zone.EncounterDeck); var before = x.Player.Health;
                x = Settle(e.RevealEncounter(Fresh(x), d), "attacks");
                return before - x.Player.Health;
            }
            Check(Taken(true) - Taken(false) == 2, $"Two cards with a printed [wild] in hand: +2 ATK ({Taken(true)} against {Taken(false)})");
        });
        Test("Armadillo: any number of tough status cards, one discarded per damage; Tough It Out; Armored Assault; Rollin' Rollin'", () =>
        {
            var s = Start(); var dillo = k.Put(s, Armadillo, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), dillo));
            Check(s.Cards[dillo].Zone == Zone.Minions && s.Cards[dillo].Status.Tough == 1, "Toughness: one tough status card");
            var tio = k.Put(s, ToughItOut, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), tio));
            Check(s.Cards[dillo].Status.Tough == 2 && s.Villain.Status.Tough == 1, "Tough It Out: a second one on Armadillo, one on the villain: " + Log(s));
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: dillo)));
            Check(s.Cards[dillo].Status.Tough == 1 && s.Cards[dillo].Damage == 0, "One attack discards only one");
            var assault = k.Put(s, ArmoredAssault, Zone.SideSchemes); s.Cards[assault].Counters["threat"] = 3;
            Check(e.Value(s, dillo, Stat.Attack) == c.Definitions[Armadillo].Attack + 3, "Armored Assault: +3 ATK while tough");
            var t = Start(); var rollin = k.Put(t, Rollin, Zone.EncounterDeck); k.Put(t, Armadillo, Zone.EncounterDeck);
            t = Settle(e.RevealEncounter(Fresh(t), rollin));
            var found = t.Zones[Zone.Minions].FirstOrDefault(m => t.Cards[m].DefinitionId == Armadillo);
            Check(found is not null && t.Cards[rollin].AttachedTo == found, "Rollin' Rollin' finds Armadillo and attaches: " + Log(t));
            var u = Start(); var tat = k.Put(u, ToughAndTumble, Zone.EncounterDeck);
            u = Settle(e.RevealEncounter(Fresh(u), tat));
            Check(u.Events.Any(x => x.Message.Contains("surge", StringComparison.OrdinalIgnoreCase)), "Tough and Tumble with no tough enemy: surge");
        });
        Test("the pack's aspect and basic cards with Nova and Ghost-Spider (imported stress decks, fuzz)", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            foreach (var hero in new[] { "nova", "ghost-spider" }) foreach (var aspect in DeckRules.Aspects)
            {
                var cards = DeckRules.Signature(c, hero);
                var pack = c.Definitions.Values.Where(d => d.PackCode == "nova" && (d.Aspect == aspect || d.Aspect == "basic") && d.Type is not ("hero" or "alter_ego")).OrderBy(d => d.Id).ToList();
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
                var setup = k.Setup(hero, "ultron") with { Deck = "2000000281", DeckList = new("Nova pack stress", aspect, cards, "test") };
                foreach (var seed in Enumerable.Range(1, 4).Select(i => (uint)i))
                { var result = fuzzer.Play(setup, seed, coverage, failureDirectory: ".local/evidence/c13.1-import-failures"); Check(result.Passed, hero + " " + aspect + " seed " + seed + ": " + result.Failure); }
            }
        });
        Test("fuzz: Nova against several scenarios and Armadillo, and in multiplayer", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            var armadillo = c.Setups.First(x => x.Identity == "spider-man" && x.Scenario == "klaw" && x.Difficulty == "standard" && x.Modules.SequenceEqual(["armadillo"]));
            foreach (var setup in new[] { Setup(), Setup("klaw"), Setup("venom-goblin"), armadillo, Setup("rhino") with { Seats = [new SeatSetup("ghost-spider", "ghost-spider-protection")] } })
                foreach (var seed in Enumerable.Range(1, 6).Select(i => (uint)i))
                { var result = fuzzer.Play(setup, seed, coverage); Check(result.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {result.Failure}"); }
        });
    }
}
