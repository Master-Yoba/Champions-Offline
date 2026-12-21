using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C12.3: Mysterio, Personal Nightmare and Whispers of Paranoia. Rules: the Sinister Motives rulebook (encounter cards in your
// player deck; its FAQ: drawn together, dealt after the draw; backs not hidden), the printed cards, RR v1.8 (Peril, Guard),
// and the FFG rulings in docs/rules/rulings.md (Maze of Mirrors' draw and discard, Masterful Mirage, Manipulated Mind's
// erratum, Analysis Paralysis).
static class MysterioChecks
{
    const string Maze = "27087b", Edge = "27088b", Humongous = "27089", Mirage = "27090", Apparition = "27091", DejaVu = "27092", Fearmonger = "27093",
        Panic = "27153", Doppel = "27154", Paradise = "27155", Weakness = "27156", Fears = "27157", Delusion = "27170", Manipulated = "27171", Grudge = "27172", Paralysis = "27173";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C12.3 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Mysterio(string difficulty = "standard", string identity = "spider-man", string module = "whispers_of_paranoia", string scenario = "mysterio") =>
            c.Setups.First(x => x.Identity == identity && x.Scenario == scenario && x.Difficulty == difficulty && x.Modules.SequenceEqual([module]));
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7) { var s = k.Start(setup ?? Mysterio(), seed, hero); k.ClearHand(s); s.MainScheme.Limit = 100; return s; }
        GameState Settle(GameState s, string? take = null, string defender = "none") => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value, defender: defender);
        GameState Run(GameState s, params Effect[] effects) { s.Queue.InsertRange(0, effects); s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []); return k.Ack(s); }
        GameState Reveal(GameState s, string code, string? take = null) { var id = k.Put(s, code, Zone.EncounterDeck); return Settle(e.RevealEncounter(Fresh(s), id), take); }
        GameState RevealNow(GameState s, string code) { var id = k.Put(s, code, Zone.EncounterDeck); return e.RevealEncounter(Fresh(s), id); }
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
        // An encounter card on top of the player's deck, owned by the encounter as the scenario puts them there.
        string InDeck(GameState s, string code, int at = 0) { var id = k.Put(s, code, Zone.EncounterDiscard); Move(s, id, Zone.PlayerDeck); s.Zones[Zone.PlayerDeck].Remove(id); s.Zones[Zone.PlayerDeck].Insert(at, id); return id; }
        int Dealt(GameState s) => s.Zones[Zone.DealtEncounter].Count(x => s.Cards[x].AssignedTo == s.Player.Id);
        int EncounterInDeck(GameState s) => s.Zones[Zone.PlayerDeck].Count(x => s.Cards[x].OwnerId == "encounter");
        string Mine(GameState s, string code, Zone zone) { var id = k.Put(s, code, zone); s.Cards[id] = s.Cards[id] with { ControllerId = s.Player.Id }; s.Cards[id].Ready = true; return id; }
        string Minion(GameState s, string code) { var id = k.Put(s, code, Zone.Minions); s.Cards[id] = s.Cards[id] with { AssignedTo = s.Player.Id }; return id; }
        string Stage(GameState s, string code) { Move(s, s.Villain.CardId, Zone.SetAside); var v = k.Put(s, code, Zone.Villain); s.Villains[0].CardId = v; return v; }

        Test("catalog and setup: Personal Nightmare required, Whispers of Paranoia recommended; a Shifting Apparition engaged with each player", () =>
        {
            Check(c.ScenarioModules["mysterio"][0].SequenceEqual(["whispers_of_paranoia"]) && c.Scenarios["mysterio"].ClientFixedModules!.SequenceEqual(["personal_nightmare"]), "Sets");
            Check(c.Setups.Any(x => x.Scenario == "rhino" && x.Modules.SequenceEqual(["personal_nightmare"])) && c.Setups.Any(x => x.Scenario == "klaw" && x.Modules.SequenceEqual(["whispers_of_paranoia"])), "Both join the pool");
            var setup = Mysterio() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core")] };
            var m = e.Create("mp", 7, setup: setup); for (var i = 0; i < 4 && m.Phase == Phase.Mulligan; i++) m = k.Apply(m, new(CommandKind.Mulligan, m.Player.Id, CardIds: []));
            m = k.Settle(m);
            Check(m.Players.All(p => m.Cards.Values.Count(x => x.DefinitionId == Apparition && x.Zone == Zone.Minions && x.AssignedTo == p.Id) == 1), "One Shifting Apparition engaged with each player");
            var x2 = k.Start(Mysterio("expert"), 7);
            Check(e.Definition(x2, x2.Villain.CardId).Id == "27085" && EncounterInDeck(x2) + Dealt(x2) == 1 && x2.Zones[Zone.Hand].All(h => x2.Cards[h].OwnerId != "encounter"), "Expert: Mysterio (II) shuffles 1 encounter card into the deck at setup; never in the opening hand");
        });
        Test("Maze of Mirrors reserves each draw once while Aerial Recon interrupts", () =>
        {
            var s=Start();
            var recon=k.Put(s,"53009",Zone.Upgrades);
            s.Cards[recon].Counters["recon"]=1;
            var card=InDeck(s,"01186",0);
            s=Run(s,new Effect(EffectKind.Draw,s.Player.IdentityId,Amount:2));
            var pass=Settle(s);
            Check(pass.Cards[card].Zone==Zone.DealtEncounter && pass.Zones[Zone.Hand].Count==2,"Pass replaces the draw once");
            s=Settle(s,recon);
            Check(s.Cards[card].Zone==Zone.EncounterDiscard && s.Zones[Zone.Hand].Count==2 && Dealt(s)==0,"Prevention finishes the draw");
        });
        Test("Maze of Mirrors: an encounter card you would draw is dealt to you facedown and replaced; cards drawn together end at the same hand size", () =>
        {
            var s = Start(); var a = InDeck(s, "01186", 0); var b = InDeck(s, "01187", 2);
            s = Run(s, new Effect(EffectKind.Draw, s.Player.IdentityId, Amount: 4));
            Check(s.Zones[Zone.Hand].Count == 4 && s.Zones[Zone.Hand].All(h => s.Cards[h].OwnerId != "encounter"), "4 player cards in hand");
            Check(s.Cards[a].Zone == Zone.DealtEncounter && s.Cards[b].Zone == Zone.DealtEncounter && Dealt(s) == 2, "Both encounter cards dealt facedown");
        });
        Test("Maze of Mirrors: an encounter card you would discard from your deck is dealt instead, and you draw 1 for it", () =>
        {
            var s = Start(); var a = InDeck(s, "01186", 1); var discard = s.Zones[Zone.PlayerDiscard].Count; var v = Stage(s, "27086");
            s.Queue.Add(new Effect(EffectKind.StageSetup, v)); s.Acknowledgment = new(NextId(s), "Test", "Staged", []); s = k.Settle(k.Ack(s));
            Check(s.Zones[Zone.PlayerDiscard].Count == discard + 4 && s.Cards[a].Zone == Zone.DealtEncounter && s.Zones[Zone.Hand].Count == 1, "Mysterio (III)'s top 5: 4 discarded, 1 dealt, 1 drawn");
        });
        Test("Masterful Mirage: damage you would deal Mysterio discards your top 4 instead (encounter cards among them dealt, then replaced); its boost", () =>
        {
            var s = Start(); foreach (var m in s.Zones[Zone.Minions].ToList()) Move(s, m, Zone.EncounterDiscard);
            var mirage = k.Put(s, Mirage, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), mirage));
            var hp = s.Villain.Health; var enc = InDeck(s, "01188", 2); var discard = s.Zones[Zone.PlayerDiscard].Count;
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)));
            Check(s.Villain.Health == hp && s.Cards[mirage].Zone == Zone.EncounterDiscard, "Damage replaced; Mirage discarded");
            Check(s.Zones[Zone.PlayerDiscard].Count == discard + 3 && s.Cards[enc].Zone == Zone.DealtEncounter && s.Zones[Zone.Hand].Count == 1, "3 discarded, the encounter card dealt, 1 drawn");
            Check(e.Catalog.Definitions[Mirage].Scheme == 1, "+1 SCH (printed)");
        });
        Test("Seeds of Fear (I), Creeping Fear (II), Bound by Fear (III): an Illusion boost card goes to your discard pile, the bottom or the top of your deck", () =>
        {
            foreach (var (code, where) in new[] { ("27084", "discard"), ("27085", "bottom"), ("27086", "top") })
            {
                var s = Start(); Stage(s, code); var boost = k.Top(s, Zone.EncounterDeck, Apparition);
                s = Until(Fresh(e.ActivateEnemy(s, s.Villain.CardId, true)), x => x.Activation is null && x.Decision is null && x.Window is null && x.Acknowledgment is null);
                var card = s.Cards[boost];
                Check(where switch { "discard" => card.Zone == Zone.PlayerDiscard, "bottom" => card.Zone == Zone.PlayerDeck && s.Zones[Zone.PlayerDeck][^1] == boost, _ => card.Zone == Zone.PlayerDeck && s.Zones[Zone.PlayerDeck][0] == boost }, $"{code}: the Illusion boost card goes to {where}");
                Check(card.OwnerId == "encounter", "It stays an encounter card");
            }
            var n = Start(); var plain = k.Top(n, Zone.EncounterDeck, "01186");
            n = Until(Fresh(e.ActivateEnemy(n, n.Villain.CardId, true)), x => x.Activation is null && x.Decision is null && x.Window is null && x.Acknowledgment is null);
            Check(n.Cards[plain].Zone == Zone.EncounterDiscard, "A boost card without the Illusion trait is discarded as usual");
        });
        Test("Edge of Reality 2A shuffles 2 encounter cards into each player's deck; Mysterio (III) discards each player's top 5", () =>
        {
            var s = Start(); var before = EncounterInDeck(s) + Dealt(s);
            s = k.Settle(Run(s, new Effect(EffectKind.CompleteScheme, s.MainScheme.CardId)));
            Check(e.Definition(s, s.MainScheme.CardId).Id == Edge && EncounterInDeck(s) + Dealt(s) == before + 2, "Edge of Reality: 2 encounter cards into the deck");
            var three = Start(); var deck = three.Zones[Zone.PlayerDeck].Count; var v = Stage(three, "27086");
            three.Queue.Add(new Effect(EffectKind.StageSetup, v)); three.Acknowledgment = new(NextId(three), "Test", "Staged", []); three = k.Settle(k.Ack(three));
            Check(three.Zones[Zone.PlayerDeck].Count == deck - 5, "Mysterio (III): 5 discarded from the deck");
        });
        Test("Humongous Hallucination (+3 ATK): spend 1 resource and shuffle 2 encounter cards into your deck to discard it", () =>
        {
            var s = Start(); var h = k.Put(s, Humongous, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), h));
            Check(e.Value(s, s.Villain.CardId, Stat.Attack) == e.Catalog.Definitions[s.Cards[s.Villain.CardId].DefinitionId].Attack + 3, "+3 ATK");
            var r = k.Put(s, "01088", Zone.Hand); var before = EncounterInDeck(s);
            s = k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, h)); s = Settle(k.Apply(Fresh(s), new(CommandKind.PlayCard, s.Player.Id, h, CardIds: [r])));
            Check(s.Cards[h].Zone == Zone.EncounterDiscard && EncounterInDeck(s) == before + 2, "Discarded; 2 encounter cards in the deck");
        });
        Test("Shifting Apparition: defeated with excess damage, the defeating player shuffles an encounter card into their deck; without, nothing", () =>
        {
            var s = Start(); var ap = s.Zones[Zone.Minions].First(x => s.Cards[x].DefinitionId == Apparition); var before = EncounterInDeck(s);
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: ap)));
            Check(s.Cards[ap].Zone == Zone.EncounterDiscard && EncounterInDeck(s) == before + 1, "2 ATK on 1 hit point: excess, 1 card shuffled in");
            var t = Start(); var ap2 = t.Zones[Zone.Minions].First(x => t.Cards[x].DefinitionId == Apparition); var b2 = EncounterInDeck(t); var maria = Mine(t, "01067", Zone.Allies);
            t = Settle(k.Apply(Fresh(t), new(CommandKind.AllyAttack, t.Player.Id, maria, ap2)));
            Check(t.Cards[ap2].Zone == Zone.EncounterDiscard && EncounterInDeck(t) == b2, "1 ATK on 1: no excess, nothing");
        });
        Test("Déjà Vu (peril): take 1 damage or 1 threat, then it is shuffled into a player's deck; Fearmonger: a new hand; its boost", () =>
        {
            var s = Start(); var hp = s.Player.Health; var dv = k.Put(s, DejaVu, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), dv), "damage");
            Check(s.Player.Health == hp - 1 && s.Cards[dv].Zone == Zone.PlayerDeck && s.Cards[dv].OwnerId == "encounter", "1 damage; Déjà Vu in your deck");
            var t = Start(); var threat = t.MainScheme.Threat; t = Reveal(t, DejaVu, "threat"); Check(t.MainScheme.Threat == threat + 1, "Or 1 threat");
            var f = Start(); var old = Enumerable.Range(0, 3).Select(_ => k.Put(f, "01088", Zone.Hand)).ToList(); k.Top(f, Zone.EncounterDeck, "01186"); f = Reveal(f, Fearmonger);
            Check(f.Zones[Zone.Hand].Count == e.HandSize(f) && old.All(x => f.Cards[x].Zone == Zone.PlayerDiscard), "Fearmonger: the hand discarded, a new one up to hand size");
            var b = Start(); k.Top(b, Zone.EncounterDeck, Fearmonger);
            b = Until(Fresh(e.ActivateEnemy(b, b.Villain.CardId, true)), x => x.Decision is { } d && d.Options.Any(o => o.Value == "alternative") || x.Activation is null);
            Check(b.Decision is { } dd && dd.Options.Any(o => o.Value == "alternative"), "Fearmonger's boost asks: [mental][mental] or be dealt it");
            b = Settle(b, "alternative"); Check(b.Cards.Values.Any(x => x.DefinitionId == Fearmonger && x.Zone == Zone.DealtEncounter), "Dealt facedown");
        });
        Test("Induced Panic: your hero's printed triggered abilities cannot resolve (Spider-Sense); alter-ego action", () =>
        {
            var s = Start(); var ip = k.Put(s, Panic, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), ip));
            Check(s.Cards[ip].AttachedTo == s.Player.IdentityId, "On your identity");
            var hand = s.Zones[Zone.Hand].Count;
            s = Until(Fresh(e.ActivateEnemy(s, s.Villain.CardId, true)), x => x.Activation is null && x.Decision is null && x.Window is null && x.Acknowledgment is null);
            Check(!s.Events.Any(x => x.Message.Contains("Spider-Sense")), "Spider-Sense is not offered");
            var control = Start(); control = Until(Fresh(e.ActivateEnemy(control, control.Villain.CardId, true)), x => x.Activation is null && x.Decision is null && x.Window is null && x.Acknowledgment is null);
            Check(control.Events.Any(x => x.Message.Contains("Spider-Sense")), "Control: without Induced Panic, Spider-Sense is offered");
            var a = Start(hero: false); var ip2 = k.Put(a, Panic, Zone.EncounterDeck); a = Settle(e.RevealEncounter(Fresh(a), ip2));
            var kick = k.Put(a, "01005", Zone.Hand); Check(e.CanUseAbility(a, ip2), "Alter-Ego Action with an identity-specific card");
            a = Settle(k.Apply(Fresh(a), new(CommandKind.UseAbility, a.Player.Id, ip2)));
            Check(a.Cards[ip2].Zone == Zone.EncounterDiscard && a.Cards[kick].Zone == Zone.PlayerDiscard, "Both discarded");
        });
        Test("Evil Doppelgänger (+X from identity-specific cards in hand), Fool's Paradise (+2 hand size), Weakness from Within, Deepest Fears", () =>
        {
            var s = Start(); var dop = Minion(s, Doppel); var atk = e.Value(s, dop, Stat.Attack);
            k.Put(s, "01005", Zone.Hand); k.Put(s, "01003", Zone.Hand); k.Put(s, "01088", Zone.Hand);
            Check(e.Value(s, dop, Stat.Attack) == atk + 2 && e.Value(s, dop, Stat.Scheme) == 1 + 2, "+2 SCH and ATK");
            var hs = e.HandSize(s); var fp = k.Put(s, Paradise, Zone.SideSchemes); s.Cards[fp].Counters["threat"] = 6; Check(e.HandSize(s) == hs + 2, "+2 hand size");
            var w = Start(); for (var i = 0; i < 4; i++) k.Put(w, "01088", Zone.Hand); var ws = k.Put(w, Weakness, Zone.EncounterDeck); w = Settle(e.RevealEncounter(Fresh(w), ws));
            Check(w.Cards[ws].Counters["threat"] == 1 + 4, "1 + 4 threat");
            var d = Start(); k.Top(d, Zone.PlayerDeck, "01005"); k.Put(d, "01088", Zone.Hand); var threat = d.MainScheme.Threat; d = Reveal(d, Fears);
            Check(d.MainScheme.Threat == threat + 1, "An identity-specific card discarded: 1 threat");
            var n = Start(); k.Top(n, Zone.PlayerDeck, "01088"); k.Put(n, "01088", Zone.Hand); var hp = n.Player.Health; n = Reveal(n, Fears);
            Check(n.Player.Health == hp - 1, "None: 1 damage");
        });
        Test("Delusion of Collusion: your allies and Persona supports cannot ready; alter-ego action discards one with it", () =>
        {
            var s = Start(); var maria = Mine(s, "01067", Zone.Allies); s.Cards[maria].Ready = false; var dc = k.Put(s, Delusion, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), dc));
            Check(!CanReady(s, maria) && CanReady(s, s.Player.IdentityId), "The ally cannot ready; the identity can");
            var a = Fresh(s); a.Player.Form = Form.AlterEgo; a.Cards[a.Player.IdentityId] = a.Cards[a.Player.IdentityId] with { DefinitionId = e.Identity(a).AlterEgoFace };
            Check(e.CanUseAbility(a, dc), "Alter-Ego Action");
            a = Settle(k.Apply(a, new(CommandKind.UseAbility, a.Player.Id, dc)), maria);
            Check(a.Cards[dc].Zone == Zone.EncounterDiscard && a.Cards[maria].Zone == Zone.PlayerDiscard, "Both discarded");
        });
        Test("Manipulated Mind: your lowest-cost ally becomes a minion engaged with you, SCH from its THW, no text; defeated, it goes to your discard pile; no ally: surge", () =>
        {
            var s = Start(); var maria = Mine(s, "01067", Zone.Allies); var fury = Mine(s, "01084", Zone.Allies);
            var mm = k.Put(s, Manipulated, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), mm));
            Check(s.Cards[maria].Zone == Zone.Minions && s.Cards[maria].AssignedTo == s.Player.Id && s.Cards[mm].AttachedTo == maria && s.Cards[fury].Zone == Zone.Allies, "Maria Hill (cost 2) is a minion engaged with you");
            Check(e.Definition(s, maria) is { Type: "minion", Scheme: 2, Text: "" }, "Minion, SCH 2 (her THW), blank text");
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: maria)));
            Check(s.Cards[maria].Zone == Zone.PlayerDiscard && s.Cards[maria].OwnerId == s.Player.Id && s.Cards[mm].Zone == Zone.EncounterDiscard, "Defeated: back to her owner's discard pile");
            var n = Start(); n = Reveal(n, Manipulated); Check(n.Events.Any(x => x.Message.StartsWith("Manipulated Mind: you control no ally")), "No ally: surge");
        });
        Test("Old Grudge: your nemesis minion is revealed with +1 hit point; Analysis Paralysis adds the revealed nemesis side scheme's threat, 0 if already in play", () =>
        {
            var s = Start(); s = Reveal(s, Grudge);
            var vulture = s.Zones[Zone.Minions].FirstOrDefault(x => e.Definition(s, x).SetCode == e.Identity(s).NemesisSet);
            Check(vulture is not null && s.Zones[Zone.Attachments].Any(x => s.Cards[x].DefinitionId == Grudge && s.Cards[x].AttachedTo == vulture) && e.HitPoints(s, vulture) == e.Catalog.Definitions[s.Cards[vulture].DefinitionId].Health + 1, "Vulture with Old Grudge, +1 hit point");
            var p = Start(); var ap = k.Put(p, Paralysis, Zone.EncounterDeck); p = Settle(e.RevealEncounter(Fresh(p), ap));
            var nemesis = p.Zones[Zone.SideSchemes].FirstOrDefault(x => e.Definition(p, x).SetCode == e.Identity(p).NemesisSet);
            Check(nemesis is not null && p.Cards[ap].Counters["threat"] == 1 + p.Cards[nemesis].Counters["threat"], "Analysis Paralysis: 1 + the nemesis scheme's threat");
            var q = Start(); var set = e.Identity(q).NemesisSet;
            var inPlay = q.Cards.Values.First(x => e.Definition(q, x.Id) is { Type: "side_scheme" } d && d.SetCode == set).Id; Move(q, inPlay, Zone.SideSchemes); q.Cards[inPlay].Counters["threat"] = 4;
            var ap2 = k.Put(q, Paralysis, Zone.EncounterDeck); q = Settle(e.RevealEncounter(Fresh(q), ap2));
            Check(q.Cards[ap2].Counters["threat"] == 1, "The nemesis side scheme already in play: no additional threat (ruling, January 2025)");
        });
        Test("checkpoint: Déjà Vu's choice restores to the same outcome", () =>
        {
            var s = Start(); s = RevealNow(s, DejaVu); s = Until(s, x => x.Decision is not null);
            Check(e.Checkpoint(Settle(s, "threat")) == e.Checkpoint(Settle(e.Restore(e.Checkpoint(s)), "threat")), "Restores");
        });
        Test("fuzz: both modes, three players, and the two sets against other villains", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            var setups = new List<GameSetup> { Mysterio(), Mysterio("expert", "thor"),
                Mysterio() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core"), new SeatSetup("captain-marvel", "captain-marvel-leadership-core")] },
                Mysterio("expert", "iron-man") with { Seats = [new SeatSetup("black-panther", "black-panther-protection-core"), new SeatSetup("hulk", "hulk-aggression")] },
                Mysterio(scenario: "rhino", module: "personal_nightmare"), Mysterio("expert", scenario: "venom", module: "whispers_of_paranoia") };
            foreach (var setup in setups) for (uint seed = 1; seed <= 6; seed++) { var r = fuzzer.Play(setup, seed, coverage); Check(r.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {r.Failure}"); }
        });
    }
}
