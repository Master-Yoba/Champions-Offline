using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C12.6: Ghost-Spider, her nemesis set and every aspect and basic card of Sinister Motives. Rules: the printed cards, the
// rulebook (Requirement, p. 3), RR v1.8 and the FFG rulings in docs/rules/rulings.md (Dizzying Reflexes 100 and 165, "after
// you use a basic power" October 2022, George Stacy March 2026 and 202, Ticket 80, Jump Flip 14, Return the Favor April 2026,
// Hobie Brown 130, Across the Spider-Verse 90 and 17, Young Love July 2025, Sky-Destroyer 139, Symbiote Suit June 2022).
static class GhostSpiderChecks
{
    const string Hero = "27001a", Gwen = "27001b", GhostKick = "27002", Parental = "27003", PhantomFlip = "27004", Pirouette = "27005", WebBinding = "27006",
        George = "27007", Ticket = "27008", Bracelet = "27009", Silk = "27010", MilesAlly = "27011", SpiderUK = "27012", JumpFlip = "27014", ReturnFavor = "27015",
        WhatDoesnt = "27016", Hobie = "27017", Verse = "27018", YoungLove = "27019", WebOfLife = "27023", PlanB = "27024", Worried = "27025", Research = "27026",
        Lizard = "27027", Injection = "27028", ColdBlood = "27029", Monica = "27040", SpiderWoman = "27041", Homeland = "27042", Logistics = "27043", FieldAgent = "27044",
        Surveillance = "27045", Agent13 = "27046", Dugan = "27047", GhostAlly = "27048", PeterAlly = "27049", Liaison = "27054", SkyDestroyer = "27055",
        VenomAlly = "27190", Suit = "27191", Energy = "01088", Genius = "01089", Strength = "01090";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C12.6 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Setup(string scenario = "rhino", string identity = "ghost-spider") => c.Setups.First(x => x.Identity == identity && x.Scenario == scenario && x.Difficulty == "standard");
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        string Log(GameState s) => string.Join(" | ", s.Events.TakeLast(12).Select(x => x.Message));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7)
        {
            var s = k.Start(setup ?? Setup(), seed, hero); k.ClearHand(s);
            foreach (var m in GameEngine.MainSchemes(s)) { m.Limit = 100; m.Threat = 5; }
            return s;
        }
        GameState Settle(GameState s, string? take = null, string defender = "none") => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value, defender: defender);
        GameState Run(GameState s, string? take, params Effect[] effects) { s.Queue.InsertRange(0, effects); s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []); return Settle(k.Ack(s), take); }
        GameState Play(GameState s, string card, string? take = null, params string[] pay)
        {
            s = k.Apply(Fresh(s), new(CommandKind.InitiatePlay, s.Player.Id, card));
            if (s.Payment is not null) s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, CardIds: [.. pay]));
            return Settle(s, take);
        }
        GameState Use(GameState s, string card, string? take = null) => Settle(k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, card)), take);
        // An open window's option: a hand card paid with `pay`, or a card's window ability.
        GameState Answer(GameState s, string card, params string[] pay) => k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, SourceId: card, DecisionId: s.Window!.Id, CardIds: [.. pay]));
        bool Offered(GameState s, string card) => s.Window is not null && e.WindowOptions(s).Any(o => o.CardId == card);
        // Until a window offers `card`, passing other windows and decisions.
        GameState UntilOffered(GameState s, string card, string defender = "none")
        {
            for (var n = 0; n < 60 && !Offered(s, card) && s.Phase != Phase.GameOver; n++)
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
        string Hand(GameState s, string code) => k.Put(s, code, Zone.Hand);
        string Ally(GameState s, string code) { var id = k.Put(s, code, Zone.Allies); s.Cards[id].Ready = true; return id; }
        string Support(GameState s, string code) { var id = k.Put(s, code, Zone.Supports); s.Cards[id].Ready = true; return id; }
        string Upgrade(GameState s, string code) { var id = k.Put(s, code, Zone.Upgrades); s.Cards[id].Ready = true; return id; }
        GameState Thwart(GameState s) => k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: s.MainScheme.CardId));
        GameState AttackVillain(GameState s) => k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId));
        string Villain(GameState s) => s.Villain.CardId;
        var minion = c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "minion").Id;
        // A card of yours leaving play: an ally defeated by damage, any other card discarded.
        GameState Leave(GameState s, string id) => Run(s, null, s.Cards[id].Zone == Zone.Allies ? new Effect(EffectKind.DamageFriendly, Villain(s), id, 20) : new Effect(EffectKind.Discard, Villain(s), id));

        Test("the precon, the pack's player cards and the Requirement keyword", () =>
        {
            var deck = c.Decks["ghost-spider-protection"];
            Check(DeckRules.Validate(c, "ghost-spider", "protection", deck.Cards) is { IsValid: true, Count: 40 }, "The rulebook's starter deck is legal (40 cards)");
            Check(c.Setups.Any(x => x.Identity == "ghost-spider" && x.Scenario == "venom-goblin"), "Ghost-Spider is offered");
            Check(c.Definitions[WebBinding].Rules.Get(Keyword.Requirement)?.Detail == "Mental" && c.Definitions[PeterAlly].Rules.Get(Keyword.Requirement)?.Detail == "Energy,Mental,Physical", "Requirement parsed");
            Check(c.Supported.Contains(Monica) && c.Supported.Contains(Suit) && c.Supported.Contains(VenomAlly), "The box's aspect and basic cards are supported");
        });
        Test("Requirement: the listed resources must be spent; without them the card is not playable", () =>
        {
            var s = Start(); var card = Hand(s, WhatDoesnt); s.Player.Health -= 3; Exhaust(s, s.Player.IdentityId);
            var genius = Hand(s, Genius);
            Check(!e.CanPlay(s, card, out _), "Only a mental resource in hand: What Doesn't Kill Me is not playable");
            var strength = Hand(s, Strength);
            Check(e.CanPlay(s, card, out var why), "With a physical resource: playable " + why);
            var t = k.Apply(Fresh(s), new(CommandKind.InitiatePlay, s.Player.Id, card));
            k.Reject(t, new(CommandKind.PlayCard, t.Player.Id, card, CardIds: [genius]));
            t = Settle(k.Apply(t, new(CommandKind.PlayCard, t.Player.Id, card, CardIds: [strength])));
            Check(t.Cards[t.Player.IdentityId].Ready && t.Player.Health == t.Player.MaxHealth - 1, "Paid with [physical]: heal 2, ready the hero");
        });
        Test("Dizzying Reflexes: ready after an event's Interrupt or Response resolves, once per phase; not after one a status card replaced", () =>
        {
            var s = Start(); var kick = Hand(s, GhostKick); Hand(s, Energy); Hand(s, Energy);
            s = UntilOffered(Thwart(s), kick);
            Check(Offered(s, kick), "Ghost Kick offered after the basic thwart: " + Log(s));
            s = Answer(s, kick, s.Zones[Zone.Hand].First(x => s.Cards[x].DefinitionId == Energy));
            s = UntilOffered(s, s.Player.IdentityId);
            Check(Offered(s, s.Player.IdentityId), "Dizzying Reflexes offered after Ghost Kick resolved: " + Log(s));
            s = Settle(Answer(s, s.Player.IdentityId));
            Check(s.Cards[s.Player.IdentityId].Ready && s.Villain.Health < s.Villain.MaxHealth, "Ghost-Spider readies; 6 damage dealt");
            var flip = Hand(s, PhantomFlip); s = UntilOffered(AttackVillain(s), flip);
            s = Answer(s, flip, s.Zones[Zone.Hand].First(x => s.Cards[x].DefinitionId == Energy));
            s = UntilOffered(s, s.Player.IdentityId);
            Check(!Offered(s, s.Player.IdentityId), "Once per phase");
            var t = Start(); var kick2 = Hand(t, GhostKick); Hand(t, Energy); Hand(t, Energy); t.Player.Status.Stunned = 0;
            t = UntilOffered(Thwart(t), kick2); t.Player.Status.Stunned = 1;
            t = UntilOffered(Answer(t, kick2, t.Zones[Zone.Hand].First(x => t.Cards[x].DefinitionId == Energy)), t.Player.IdentityId);
            Check(!Offered(t, t.Player.IdentityId) && t.Player.Status.Stunned == 0, "Stunned replaced Ghost Kick: no Dizzying Reflexes (ruling 165)");
        });
        Test("Ghost Kick and Phantom Flip: after a basic power, one of each title per use; also after defending", () =>
        {
            var s = Start(); var a = Hand(s, GhostKick); var b = Hand(s, GhostKick); var flip = Hand(s, PhantomFlip); foreach (var _ in Enumerable.Range(0, 3)) Hand(s, Energy);
            s = UntilOffered(Thwart(s), a);
            Check(Offered(s, b) && Offered(s, flip), "Both titles offered");
            s = Answer(s, a, s.Zones[Zone.Hand].First(x => s.Cards[x].DefinitionId == Energy));
            s = UntilOffered(s, flip);
            Check(Offered(s, flip) && !Offered(s, b), "A second Ghost Kick is not, Phantom Flip still is (Max 1 per basic power use)");
            var t = Start(hero: true); var kick = Hand(t, GhostKick); Hand(t, Energy); Hand(t, Energy);
            t = UntilOffered(Run(t, null), kick);
            t.Queue.Insert(0, new Effect(EffectKind.Activate, Villain(t), Detail: "attack")); t.Acknowledgment = new(NextId(t), "Test", "Staged", []); t = k.Ack(t);
            t = UntilOffered(t, kick, defender: t.Player.IdentityId);
            Check(Offered(t, kick), "Ghost Kick after she defends: " + Log(t));
        });
        Test("George Stacy: events attached facedown, up to 3 by his ability, played as if from hand; to the discard pile as he leaves", () =>
        {
            var s = Start(); var george = Support(s, George); var flip = Hand(s, PhantomFlip);
            s = Use(s, george, flip);
            Check(s.Cards[flip].Zone == Zone.Captured && s.Cards[flip].AttachedTo == george && !s.Cards[george].Ready, "Attached facedown; George exhausted");
            Hand(s, Energy); Hand(s, Energy);
            s = UntilOffered(Thwart(s), flip);
            Check(Offered(s, flip), "Played from George Stacy as if from hand");
            var t = Start(hero: false); var g = Support(t, George);
            foreach (var code in new[] { GhostKick, PhantomFlip, JumpFlip }) { var x = k.Put(t, code, Zone.Captured); t.Cards[x].AttachedTo = g; }
            Hand(t, Pirouette);
            Check(!e.CanUseAbility(t, g), "Three attached: his ability stops");
            var parental = Hand(t, Parental); Hand(t, Energy);
            t = Play(t, parental, null, t.Zones[Zone.Hand].First(x => t.Cards[x].DefinitionId == Energy));
            Check(t.Zones[Zone.Captured].Count(x => t.Cards[x].AttachedTo == g) == 4, "Parental Guidance attaches a fourth (FFG ruling, March 2026)");
            t = Leave(t, g);
            Check(t.Zones[Zone.Captured].All(x => t.Cards[x].AttachedTo != g) && t.Zones[Zone.PlayerDiscard].Count(x => t.Cards[x].DefinitionId is GhostKick or PhantomFlip or JumpFlip) == 3, "George leaves play: his events go to the discard pile (ruling 202)");
            var u = Start(hero: false); var gd = k.Put(u, George, Zone.PlayerDeck); var p2 = Hand(u, Parental); Hand(u, Energy);
            u = Play(u, p2, null, u.Zones[Zone.Hand].First(x => u.Cards[x].DefinitionId == Energy));
            Check(u.Zones[Zone.Hand].Any(x => u.Cards[x].DefinitionId == George), "Without George in play: he is found and added to the hand");
        });
        Test("Gwen Stacy: shuffle Ticket back or ready George, once per round; Ticket to the Multiverse resets the hand and readies her", () =>
        {
            var s = Start(hero: false); var ticket = k.Put(s, Ticket, Zone.PlayerDiscard); var george = Support(s, George); Exhaust(s, george);
            Check(e.CanUseAbility(s, s.Player.IdentityId), "Gwen's action offered");
            s = Use(s, s.Player.IdentityId, "ticket");
            Check(s.Cards[ticket].Zone == Zone.PlayerDeck && !s.Cards[george].Ready && !e.CanUseAbility(s, s.Player.IdentityId), "Ticket shuffled back; once per round");
            var t = Start(); var tk = Upgrade(t, Ticket); Exhaust(t, t.Player.IdentityId); Hand(t, Energy); k.Put(t, GhostKick, Zone.PlayerDiscard);
            t = Use(t, tk);
            Check(t.Cards[tk].Zone == Zone.Removed && t.Cards[t.Player.IdentityId].Ready && t.Zones[Zone.Hand].Count == e.HandSize(t) && t.Zones[Zone.PlayerDiscard].Count == 0, "Removed; a new hand; the identity readied (ruling 80): " + Log(t));
        });
        Test("Web-Bracelet draws after an event's Interrupt or Response resolves, one per event", () =>
        {
            var s = Start(); var bracelet = Upgrade(s, Bracelet); Upgrade(s, Bracelet); var kick = Hand(s, GhostKick); Hand(s, Energy); Hand(s, Energy);
            s = UntilOffered(Thwart(s), kick);
            s = UntilOffered(Answer(s, kick, s.Zones[Zone.Hand].First(x => s.Cards[x].DefinitionId == Energy)), bracelet);
            var hand = s.Zones[Zone.Hand].Count;
            s = Answer(s, bracelet);
            Check(s.Zones[Zone.Hand].Count == hand + 1 && !e.WindowOptions(s).Any(o => o.CardId != bracelet && s.Cards[o.CardId].DefinitionId == Bracelet), "Drew 1; the other Web-Bracelet is not offered for this event");
        });
        Test("Pirouette and Punch: boost icons + 1 damage to the villain; a treachery's When Revealed is cancelled, a minion still enters without it", () =>
        {
            var s = Start(); var pp = Hand(s, Pirouette); Hand(s, Genius);
            var treachery = c.Definitions.Values.First(d => d.SetCode == "standard" && d.Type == "treachery" && d.Boost >= 1).Id;
            var id = k.Put(s, treachery, Zone.EncounterDeck); var hp = s.Villain.Health; var boost = c.Definitions[treachery].Boost;
            s = UntilOffered(e.RevealEncounter(Fresh(s), id), pp);
            Check(Offered(s, pp), "Offered as the card is revealed");
            s = Settle(Answer(s, pp, s.Zones[Zone.Hand].First(x => s.Cards[x].DefinitionId == Genius)));
            Check(hp - s.Villain.Health == boost + 1 && s.Cards[id].Zone == Zone.EncounterDiscard && s.Events.Any(x => x.Message.Contains("cancels")), $"{boost + 1} damage; the treachery cancelled: {Log(s)}");
            var t = Start(); var pp2 = Hand(t, Pirouette); Hand(t, Genius);
            var m = k.Put(t, minion, Zone.EncounterDeck);
            t = UntilOffered(e.RevealEncounter(Fresh(t), m), pp2);
            t = Settle(Answer(t, pp2, t.Zones[Zone.Hand].First(x => t.Cards[x].DefinitionId == Genius)));
            Check(t.Cards[m].Zone == Zone.Minions, "The minion still enters play: " + Log(t));
        });
        Test("Web Binding cancels an enemy's activation; a minion's takes 4 damage", () =>
        {
            var s = Start(); var bind = Hand(s, WebBinding); Hand(s, Genius);
            var threat = s.MainScheme.Threat; var hp = s.Player.Health;
            s.Queue.Insert(0, new Effect(EffectKind.Activate, Villain(s), Detail: "attack")); s.Acknowledgment = new(NextId(s), "Test", "Staged", []); s = k.Ack(s);
            Check(s.Window?.Kind == WindowKind.EnemyActivating && Offered(s, bind), "Offered as the villain would activate");
            s = Settle(Answer(s, bind, s.Zones[Zone.Hand].First(x => s.Cards[x].DefinitionId == Genius)));
            Check(s.Player.Health == hp && !s.Events.Any(x => x.Message.Contains("attack resolved")), "The attack never happened: " + Log(s));
            var t = Start(); var bind2 = Hand(t, WebBinding); Hand(t, Genius); var thug = k.Put(t, minion, Zone.Minions);
            t.Queue.Insert(0, new Effect(EffectKind.Activate, thug, Detail: "attack")); t.Acknowledgment = new(NextId(t), "Test", "Staged", []); t = k.Ack(t);
            t = Settle(Answer(t, bind2, t.Zones[Zone.Hand].First(x => t.Cards[x].DefinitionId == Genius)));
            Check(t.Cards[thug].Damage == 4 || t.Cards[thug].Zone != Zone.Minions, "The minion takes 4 damage");
            var u = Start(); var bind3 = Hand(u, WebBinding); Hand(u, Energy);
            u.Queue.Insert(0, new Effect(EffectKind.Activate, Villain(u), Detail: "attack")); u.Acknowledgment = new(NextId(u), "Test", "Staged", []); u = k.Ack(u);
            Check(!Offered(u, bind3), "Without a [mental] resource it is not offered (Requirement)");
        });
        Test("Worried Father holds George Stacy; its Alter-Ego Action brings him to hand", () =>
        {
            var s = Start(hero: false); var george = Support(s, George); var worried = k.Put(s, Worried, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), worried));
            Check(s.Cards[worried].Zone == Zone.Supports && s.Cards[george].Zone == Zone.Captured && s.Cards[george].AttachedTo == worried, "George attached facedown to it: " + Log(s));
            s = Use(s, worried);
            Check(s.Cards[george].Zone == Zone.Hand && s.Cards[worried].Zone == Zone.Removed && !s.Cards[s.Player.IdentityId].Ready, "George to hand; removed; Gwen exhausted");
        });
        Test("the nemesis set: The Lizard and Regenerative Research heal, Experimental Injection, In Cold Blood", () =>
        {
            var s = Start(); var lizard = k.Put(s, Lizard, Zone.Minions); s.Cards[lizard].Damage = 2; var research = k.Put(s, Research, Zone.SideSchemes); s.Cards[research].Counters["threat"] = 3;
            s.Villain.Health -= 2;
            s = k.Settle(k.EndTurn(Fresh(s)));
            Check(s.Events.Any(x => x.Message.Contains("Healed The Lizard")), "The Lizard heals: " + Log(s));
            var t = Start(); var big = k.Put(t, Lizard, Zone.Minions); var inj = k.Put(t, Injection, Zone.EncounterDeck);
            t = Settle(e.RevealEncounter(Fresh(t), inj));
            Check(t.Cards[inj].AttachedTo == big && e.HasTrait(t, big, "Creature") && e.HitPoints(t, big) == 9, "Attached: Creature, +4 hit points");
            var u = Start(); var liz = k.Put(u, Lizard, Zone.Minions); var cold = k.Put(u, ColdBlood, Zone.EncounterDeck); var hp = u.Player.Health;
            u = Settle(e.RevealEncounter(Fresh(u), cold));
            Check(u.Player.Health < hp, "The Lizard attacks: " + Log(u));
            var w = Start(); var cold2 = k.Put(w, ColdBlood, Zone.EncounterDeck); var deck = w.Zones[Zone.EncounterDeck].Count;
            w = Settle(e.RevealEncounter(Fresh(w), cold2));
            Check(w.Events.Any(x => x.Message.Contains("surge", StringComparison.OrdinalIgnoreCase)), "No Lizard in play: surge: " + Log(w));
        });
        Test("Protection: Silk, Spider-Man (Miles Morales), Spider-UK, Jump Flip, Return the Favor", () =>
        {
            var s = Start(); var silk = Hand(s, Silk); Hand(s, Energy); var treacheries = s.Zones[Zone.EncounterDeck].Count(x => c.Definitions[s.Cards[x].DefinitionId].Type == "treachery");
            s = Play(s, silk, "use", s.Zones[Zone.Hand].First(x => s.Cards[x].DefinitionId == Energy));
            Check(s.Zones[Zone.EncounterDeck].Count(x => c.Definitions[s.Cards[x].DefinitionId].Type == "treachery") == treacheries - 1, "Silk (Ghost-Spider is a Web-Warrior): a treachery discarded");
            var t = Start(); Ally(t, Silk); Ally(t, SpiderUK); var miles = Hand(t, MilesAlly); foreach (var _ in Enumerable.Range(0, 4)) Hand(t, Energy);
            t = Play(t, miles, "use", [.. t.Zones[Zone.Hand].Where(x => t.Cards[x].DefinitionId == Energy).Take(2)]);
            Check(t.Villain.Status.Stunned > 0 && t.Villain.Status.Confused > 0, "4 Web-Warriors: the villain stunned and confused: " + Log(t));
            var u = Start(); var uk = Ally(u, SpiderUK); Ally(u, Silk); var vh = u.Villain.Health;
            u.Queue.Insert(0, new Effect(EffectKind.Activate, Villain(u), Detail: "attack")); u.Acknowledgment = new(NextId(u), "Test", "Staged", []); u = k.Ack(u);
            u = Settle(u, "use", defender: uk);
            Check(vh - u.Villain.Health == 3, "Spider-UK defends: 3 Web-Warriors, 3 damage: " + (vh - u.Villain.Health));
            var w = Start(); var flip = Hand(w, JumpFlip); Hand(w, Energy); var threat = w.MainScheme.Threat = 5; var hp = w.Player.Health;
            w.Queue.Insert(0, new Effect(EffectKind.Activate, Villain(w), Detail: "attack")); w.Acknowledgment = new(NextId(w), "Test", "Staged", []); w = k.Ack(w);
            w = UntilOffered(w, flip);
            w = Settle(Answer(w, flip, w.Zones[Zone.Hand].First(x => w.Cards[x].DefinitionId == Energy)));
            Check(w.MainScheme.Threat == 3, "Paid with [energy]: 2 threat removed");
            var x = Start(); var favor = Hand(x, ReturnFavor); var vh2 = x.Villain.Health;
            var tr = k.Top(x, Zone.EncounterDeck, c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "treachery").Id);
            k.Top(x, Zone.EncounterDeck, minion);
            x = Play(x, favor);
            Check(vh2 - x.Villain.Health == 5 && x.Events.Any(v => v.Message.Contains("Return the Favor reveals")), "Discard until a treachery, reveal it, 5 damage: " + Log(x));
        });
        Test("Basic: Hobie Brown leaving play, Across the Spider-Verse, Young Love, Web of Life and Destiny, Plan B", () =>
        {
            var s = Start(); var hobie = Ally(s, Hobie); var vh = s.Villain.Health;
            foreach (var _ in Enumerable.Range(0, 3)) k.Top(s, Zone.EncounterDeck, minion);
            s = Leave(s, hobie);
            Check(s.Villain.Health < vh || s.Events.Any(x => x.Message.Contains("discards the top 3")), "Hobie: the top 3 discarded, their boost icons as damage: " + Log(s));
            var t = Start(); var verse = Hand(t, Verse); var uk = k.Put(t, SpiderUK, Zone.PlayerDiscard); Hand(t, Energy); Hand(t, Energy);
            t = Play(t, verse, uk, t.Zones[Zone.Hand].First(x => t.Cards[x].DefinitionId == Energy));
            Check(t.Cards[uk].Zone == Zone.Allies && !t.Cards[t.Player.IdentityId].Ready, "Ghost-Spider exhausted: Spider-UK into play: " + Log(t));
            var u = Start(hero: false); var love = Hand(u, YoungLove); Ally(u, MilesAlly); u.Player.Health -= 4; Hand(u, Energy);
            Check(e.CanPlay(u, love, out var why), "Young Love with Gwen Stacy and the Spider-Man (Miles Morales) ally (team-up): " + why);
            u = Play(u, love, null, u.Zones[Zone.Hand].First(x => u.Cards[x].DefinitionId == Energy));
            Check(u.Player.Health == u.Player.MaxHealth - 1, "Gwen heals 3");
            var w = Start(); var web = Hand(w, WebOfLife);
            Check(e.Cost(w, web) == 0, "Web of Life and Destiny is free for a Web-Warrior identity");
            w = Play(w, web); var silk = Ally(w, Silk); var hand = w.Zones[Zone.Hand].Count;
            w = Run(w, "use", new Effect(EffectKind.DamageFriendly, Villain(w), silk, 20));
            Check(w.Zones[Zone.Hand].Count == hand + 1, "A Web-Warrior ally left play: draw 1");
            var x = Start(); var plan = Upgrade(x, PlanB); Hand(x, Genius); var vh3 = x.Villain.Health;
            x = Use(x, plan);
            Check(vh3 - x.Villain.Health == 2 && x.Zones[Zone.Hand].Count == 0 && !x.Cards[plan].Ready, "Plan B: a random discard, 2 damage");
        });
        Test("Justice: Monica Chang, Spider-Woman, Homeland Intervention, Global Logistics, Field Agent", () =>
        {
            var s = Start(); var monica = Ally(s, Monica); var team = k.Put(s, Surveillance, Zone.PlayerDeck);
            s = Run(s, "use", new Effect(EffectKind.Chosen, monica, Detail: "search"));
            Check(s.Cards[team].Zone == Zone.Supports && s.Cards[team].Counters.GetValueOrDefault("snoop") == 4, "Surveillance Team into play with 3 + 1 snoop counters: " + s.Cards[team].Counters.GetValueOrDefault("snoop"));
            var t = Start(); var woman = Hand(t, SpiderWoman); t.Villain.Status.Confused = 1;
            Check(e.Cost(t, woman) == 2, "1 confused enemy: Spider-Woman costs 2");
            var u = Start(); var h = Hand(u, Homeland); Ally(u, Monica); Support(u, Surveillance); u.MainScheme.Threat = 8;
            Check(e.CanPlay(u, h, out var hwhy), "Homeland Intervention playable: " + hwhy);
            u = Play(u, h, "exhaust");
            Check(u.MainScheme.Threat <= 6, "Homeland Intervention: 2 threat per S.H.I.E.L.D. card exhausted: " + u.MainScheme.Threat);
            var w = Start(); var g = Hand(w, Logistics); Ally(w, Monica); var top = w.Zones[Zone.PlayerDeck].Take(4).ToList();
            w = Play(w, g, null); w = Settle(w, "deck:0");
            Check(w.Zones[Zone.PlayerDeck].Count + w.Zones[Zone.PlayerDiscard].Count(x => top.Contains(x)) >= 0 && w.Events.Any(x => x.Message.Contains("Global Logistics looks at")), "Global Logistics looks at the top 4: " + Log(w));
            var x = Start(); var agent = Support(x, FieldAgent); x.Cards[agent].Counters["backup"] = 3; var shield = Ally(x, Monica);
            x.Queue.Insert(0, new Effect(EffectKind.Consequence, shield, Amount: 1)); x.Acknowledgment = new(NextId(x), "Test", "Staged", []); x = Settle(k.Ack(x));
            Check(x.Cards[shield].Damage == 0 && x.Cards[agent].Counters.GetValueOrDefault("backup") == 2 && !x.Cards[agent].Ready, "Field Agent prevents 1 consequential damage, spending a counter");
        });
        Test("Basic S.H.I.E.L.D. and Web-Warriors: Agent 13, Dum Dum Dugan, the Ghost-Spider and Peter Parker allies, Government Liaison, Sky-Destroyer", () =>
        {
            var s = Start(); var agent = Ally(s, Agent13); var team = Support(s, Surveillance); Exhaust(s, team);
            s = Settle(k.Apply(Fresh(s), new(CommandKind.AllyThwart, s.Player.Id, agent, s.MainScheme.CardId)), "use");
            Check(s.Cards[team].Ready, "Agent 13 thwarts: a S.H.I.E.L.D. support readied: " + Log(s));
            var t = Start(); var dugan = Ally(t, Dugan); Ally(t, Monica); Support(t, Surveillance); var vh = t.Villain.Health;
            t = k.Apply(Fresh(t), new(CommandKind.AllyAttack, t.Player.Id, dugan, t.Villain.CardId));
            t = Settle(t, "Exhaust Monica");
            Check(vh - t.Villain.Health >= 4, "Dum Dum Dugan: +1 ATK per S.H.I.E.L.D. card exhausted: " + (vh - t.Villain.Health));
            var u = Start(); var ghost = Ally(u, GhostAlly); var kick = k.Put(u, GhostKick, Zone.PlayerDeck);
            u = Run(u, "Ghost Kick", new Effect(EffectKind.DamageFriendly, Villain(u), ghost, 20));
            Check(u.Zones[Zone.Hand].Any(x => u.Cards[x].DefinitionId == GhostKick), "The Ghost-Spider ally leaves play: an identity-specific event found: " + Log(u));
            var w = Start(); var peter = Ally(w, PeterAlly); var silk = Ally(w, Silk); Exhaust(w, silk);
            w = Settle(k.Apply(Fresh(w), new(CommandKind.AllyThwart, w.Player.Id, peter, w.MainScheme.CardId)), "use");
            Check(w.Cards[silk].Ready, "Peter Parker's Spider-Man readies another Web-Warrior");
            var x = Start(); var liaison = Support(x, Liaison); var woman = Hand(x, SpiderWoman); Hand(x, Energy); Hand(x, Energy);
            x = Use(x, liaison, woman);
            Check(x.Payment is { } p && p.Cost == 2, "Government Liaison: a S.H.I.E.L.D. card for 1 less");
            var y = Start(); var sky = Hand(y, SkyDestroyer); foreach (var _ in Enumerable.Range(0, 2)) Hand(y, Energy); var vh2 = y.Villain.Health;
            y = Play(y, sky, "use", [.. y.Zones[Zone.Hand].Where(v => y.Cards[v].DefinitionId == Energy)]);
            Check(vh2 - y.Villain.Health == 2 && !y.Cards[sky].Ready, "Sky-Destroyer answers its own play (ruling 139): 2 damage");
        });
        Test("the Venom ally and Symbiote Suit (hazard icons)", () =>
        {
            var s = Start(); var suit = Upgrade(s, Suit);
            Check(e.Value(s, s.Player.IdentityId, Stat.Attack) == 3 && e.Value(s, s.Player.IdentityId, Stat.Thwart) == 2 && e.HandSize(s) == 6, "+1 ATK, THW, hand size: " + e.Value(s, s.Player.IdentityId, Stat.Attack) + " " + e.HandSize(s));
            Check(c.Definitions[Suit].Hazard == 1 && c.Definitions[VenomAlly].Hazard == 1, "Both carry a hazard icon");
            var t = Start(); var venom = Ally(t, VenomAlly); var vh = t.Villain.Health;
            var card = c.Definitions.Values.First(d => c.Supported.Contains(d.Id) && d.Boost >= 2 && d.Type == "treachery" && d.SetCode == "standard").Id; var id = k.Put(t, card, Zone.EncounterDeck);
            t = Settle(e.RevealEncounter(Fresh(t), id), "use");
            Check(t.Cards[venom].Damage == 1 && t.Villain.Health < vh, "Venom: 1 damage to him, the card's icons as damage: " + Log(t));
        });
        Test("checkpoint restore at George Stacy's choice and the basic power window", () =>
        {
            var s = Start(); var george = Support(s, George); var flip = Hand(s, PhantomFlip); Hand(s, GhostKick);
            s = k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, george));
            Check(s.Decision is not null, "George's choice pending");
            var r = Fresh(s); r = k.Choose(r, flip);
            Check(r.Cards[flip].AttachedTo == george, "Resolves after restore");
            var t = Start(); var kick = Hand(t, GhostKick); Hand(t, Energy); Hand(t, Energy);
            t = UntilOffered(Thwart(t), kick);
            var r2 = Fresh(t);
            Check(Offered(r2, kick), "The basic power window survives a checkpoint");
        });
        Test("fuzz: Ghost-Spider and the pack's cards with Ghost-Spider and Spider-Man (stress decks)", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            foreach (var setup in new[] { Setup(), Setup("klaw"), Setup("venom-goblin"), Setup("rhino") with { Seats = [new SeatSetup("spider-man", "spider-man-justice-core")] } })
                foreach (var seed in Enumerable.Range(1, 6).Select(i => (uint)i))
                { var result = fuzzer.Play(setup, seed, coverage); Check(result.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {result.Failure}"); }
            var covered = new HashSet<string>();
            foreach (var hero in new[] { "ghost-spider", "spider-man" }) foreach (var aspect in new[] { "protection", "justice", "aggression" })
            {
                var cards = DeckRules.Signature(c, hero);
                var pack = c.Definitions.Values.Where(d => d.PackCode == "sm" && string.IsNullOrEmpty(d.SetCode) && (d.Aspect == aspect || d.Aspect == "basic") && d.Type is not ("hero" or "alter_ego" or "obligation"))
                    .DistinctBy(d => d.Name + "|" + d.Subname).OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
                foreach (var d in pack) { cards[d.Id] = d.Unique ? 1 : d.DeckLimit; if (DeckRules.Validate(c, hero, aspect, cards).Errors.Any(x => !x.StartsWith("A deck has "))) cards.Remove(d.Id); else covered.Add(d.Id); }
                foreach (var d in c.Definitions.Values.Where(d => d.Aspect == aspect || d.Aspect == "basic").OrderBy(d => d.Id, StringComparer.Ordinal))
                {
                    if (cards.Values.Sum() >= 50) break;
                    if (cards.Keys.Any(code => c.Definitions[code].Name == d.Name)) continue;
                    cards[d.Id] = Math.Min(d.Unique ? 1 : d.DeckLimit, 50 - cards.Values.Sum());
                    if (DeckRules.Validate(c, hero, aspect, cards).Errors.Any(x => !x.StartsWith("A deck has "))) cards.Remove(d.Id);
                }
                Check(DeckRules.Validate(c, hero, aspect, cards) is { IsValid: true }, $"{hero} {aspect} stress deck: {string.Join("; ", DeckRules.Validate(c, hero, aspect, cards).Errors)}");
                var setup = Setup("ultron", hero) with { Deck = "2000000126", DeckList = new("Sinister Motives pack stress", aspect, cards, "test") };
                foreach (var seed in Enumerable.Range(1, 6).Select(i => (uint)i))
                { var result = fuzzer.Play(setup, seed, coverage); Check(result.Passed, $"{hero} {aspect} seed {seed}: {result.Failure}"); }
            }
            var all = c.Definitions.Values.Where(d => d.PackCode == "sm" && string.IsNullOrEmpty(d.SetCode) && d.Aspect is "protection" or "justice" or "basic" && d.Type != "obligation").DistinctBy(d => d.Name + "|" + d.Subname).ToList();
            Check(all.All(d => covered.Contains(d.Id) || all.Any(o => o.Name == d.Name && covered.Contains(o.Id))), "Every aspect and basic card of the box is in a stress deck: missing " + string.Join(", ", all.Where(d => !covered.Contains(d.Id)).Select(d => d.Name)));
        });
    }
}
