using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C12.7: Spider-Man (Miles Morales), his obligation and nemesis set. Rules: the printed cards, the rulebook's starter deck
// (p. 20), RR v1.8 (Acceleration Token, Special abilities) and the FFG rulings in docs/rules/rulings.md.
static class MilesMoralesChecks
{
    const string Hero = "27030a", AlterEgo = "27030b", Arachnobatics = "27031", DoubleLife = "27032", SwingIn = "27033", WebShot = "27034",
        Ganke = "27035", Jefferson = "27036", PowerWithin = "27037", DefenseMechanism = "27038", WebShooter = "27039", Keeping = "27056",
        TrackingPrey = "27057", Prowler = "27058", RazorClaws = "27059", SliceAndDice = "27060", Energy = "01088", Genius = "01089", Strength = "01090";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C12.7 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        const string Miles = "spider-man-miles-morales";
        GameSetup Setup(string scenario = "rhino", string identity = Miles) => c.Setups.First(x => x.Identity == identity && x.Scenario == scenario && x.Difficulty == "standard");
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        string Log(GameState s) => string.Join(" | ", s.Events.TakeLast(12).Select(x => x.Message));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7)
        {
            var s = k.Start(setup ?? Setup(), seed, hero); k.ClearHand(s);
            foreach (var m in GameEngine.MainSchemes(s)) { m.Limit = 100; m.Threat = 5; }
            return s;
        }
        GameState Settle(GameState s, string? take = null, string defender = "none") => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value, defender: defender);
        GameState Play(GameState s, string card, string? target = null, string? take = null, params string[] pay)
        {
            s = k.Apply(Fresh(s), new(CommandKind.InitiatePlay, s.Player.Id, card, target));
            if (s.Payment is not null) s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, target, CardIds: [.. pay]));
            return Settle(s, take);
        }
        GameState Use(GameState s, string card, string? take = null) => Settle(k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, card)), take);
        string Hand(GameState s, string code) => k.Put(s, code, Zone.Hand);
        string Support(GameState s, string code) { var id = k.Put(s, code, Zone.Supports); s.Cards[id].Ready = true; return id; }
        string Upgrade(GameState s, string code) { var id = k.Put(s, code, Zone.Upgrades); s.Cards[id].Ready = true; return id; }
        string Villain(GameState s) => s.Villain.CardId;
        bool Offered(GameState s, string card) => s.Window is not null && e.WindowOptions(s).Any(o => o.CardId == card);
        GameState UntilOffered(GameState s, string card)
        {
            for (var n = 0; n < 60 && !Offered(s, card) && s.Phase != Phase.GameOver; n++)
            {
                if (s.Acknowledgment is not null) s = k.Ack(s);
                else if (s.Decision is { } d) s = k.Choose(s, d.Options.FirstOrDefault(o => o.Value == "pass")?.Value ?? d.Options[0].Value);
                else if (s.Activation?.AwaitingDefender == true) s = k.Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: "none", DecisionId: s.Activation.Id));
                else if (s.Window is { } w) s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: w.Id));
                else break;
            }
            return s;
        }

        Test("the precon and the identity", () =>
        {
            var deck = c.Decks["spider-man-miles-morales-justice"];
            Check(DeckRules.Validate(c, Miles, "justice", deck.Cards) is { IsValid: true, Count: 40 }, "The rulebook's starter deck is legal (40 cards)");
            Check(DeckRules.Validate(c, Miles, "protection", new Dictionary<string, int>(DeckRules.Signature(c, Miles)) { ["27011"] = 1 }).Errors.Any(x => x.Contains("matches the identity")), "The Spider-Man (Miles Morales) ally cannot join his deck");
            Check(c.Setups.Any(x => x.Identity == Miles && x.Scenario == "venom-goblin"), "Offered");
        });
        Test("Web-Shot resolves Venom Blast when paid with [energy]; Swing In resolves Spider Camouflage when paid with [mental]", () =>
        {
            var s = Start(); var shot = Hand(s, WebShot); var energy = Hand(s, Energy); var vh = s.Villain.Health;
            s = Play(s, shot, Villain(s), null, energy);
            Check(vh - s.Villain.Health == 6 && s.Villain.Status.Stunned > 0, "4 damage, then Venom Blast: 2 more and stunned: " + Log(s));
            var t = Start(); var shot2 = Hand(t, WebShot); var genius = Hand(t, Genius); var vh2 = t.Villain.Health;
            t = Play(t, shot2, Villain(t), null, genius);
            Check(vh2 - t.Villain.Health == 4 && t.Villain.Status.Stunned == 0, "Paid with [mental]: no Venom Blast");
            var u = Start(); var swing = Hand(u, SwingIn); var g = Hand(u, Genius); var threat = u.MainScheme.Threat;
            u = Play(u, swing, null, "scheme", g);
            u = Settle(u);
            Check(u.Player.Status.Tough > 0 && u.Villain.Status.Confused > 0 && u.MainScheme.Threat == threat - 4, "4 threat removed; Spider Camouflage: tough, the villain confused: " + Log(u));
        });
        Test("Arachnobatics: 2 damage, 3 more for each of stun and confuse", () =>
        {
            var s = Start(); var a = Hand(s, Arachnobatics); var p = Hand(s, Genius); s.Villain.Status.Stunned = 1; s.Villain.Status.Confused = 1; var vh = s.Villain.Health;
            s = Play(s, a, Villain(s), null, p);
            Check(vh - s.Villain.Health == 8, "2 + 3 + 3 damage: " + (vh - s.Villain.Health));
            var t = Start(); var b = Hand(t, Arachnobatics); var q = Hand(t, Genius); var vh2 = t.Villain.Health;
            t = Play(t, b, Villain(t), null, q);
            Check(vh2 - t.Villain.Health == 2, "No status: 2 damage");
        });
        Test("Double Life changes form, readies the identity when paid with [physical], once per round; Miles Morales' response shuffles a card back", () =>
        {
            var s = Start(); var life = Hand(s, DoubleLife); var str = Hand(s, Strength); k.Put(s, WebShot, Zone.PlayerDiscard); Exhaust(s, s.Player.IdentityId);
            s = k.Apply(Fresh(s), new(CommandKind.InitiatePlay, s.Player.Id, life));
            if (s.Payment is not null) s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, life, CardIds: [str]));
            s = UntilOffered(s, s.Player.IdentityId);
            Check(Offered(s, s.Player.IdentityId), "Miles Morales' response offered after the change: " + Log(s));
            s = Settle(k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, SourceId: s.Player.IdentityId, DecisionId: s.Window!.Id)), "Web-Shot");
            Check(s.Player.Form == Form.AlterEgo && s.Cards[s.Player.IdentityId].Ready, "To alter-ego and readied: " + Log(s));
            Check(s.Zones[Zone.PlayerDiscard].All(x => s.Cards[x].DefinitionId != WebShot), "Miles Morales shuffles Web-Shot back into the deck");
            var other = Hand(s, DoubleLife); Hand(s, Energy);
            Check(!e.CanPlay(s, other, out _), "Max 1 per round");
        });
        Test("Power Within and Defense Mechanism after a basic power; Ganke Lee; Jefferson Davis", () =>
        {
            var s = Start(); var power = Upgrade(s, PowerWithin); var vh = s.Villain.Health;
            s = UntilOffered(k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: s.MainScheme.CardId)), power);
            Check(Offered(s, power), "Power Within offered after the basic thwart");
            s = Settle(k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, SourceId: power, DecisionId: s.Window!.Id)));
            Check(vh - s.Villain.Health == 2 && s.Villain.Status.Stunned > 0 && s.Cards[power].Zone == Zone.PlayerDiscard, "Discarded: Venom Blast");
            var t = Start(); var mech = Upgrade(t, DefenseMechanism);
            t = UntilOffered(k.Apply(Fresh(t), new(CommandKind.Thwart, t.Player.Id, TargetId: t.MainScheme.CardId)), mech);
            t = Settle(k.Apply(t, new(CommandKind.Interrupt, t.Player.Id, SourceId: mech, DecisionId: t.Window!.Id)));
            Check(t.Player.Status.Tough > 0 && t.Villain.Status.Confused > 0, "Discarded: Spider Camouflage");
            var u = Start(); var ganke = Support(u, Ganke); Hand(u, Energy);
            u = Use(u, ganke, "Energy");
            Check(u.Zones[Zone.Hand].Count == 1 && u.Zones[Zone.PlayerDiscard].Count == 1 && !u.Cards[ganke].Ready, "Hero form: draw 1, then discard 1");
            var w = Start(hero: false); var jeff = Support(w, Jefferson); var side = k.Put(w, c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "side_scheme").Id, Zone.SideSchemes); w.Cards[side].Counters["threat"] = 2;
            w = Use(w, jeff);
            Check(w.Cards[side].Counters["threat"] == 1, "Alter-Ego Action: 1 threat from the scheme with the least threat");
        });
        Test("Web-Shooter (Uses 3) generates a wild resource", () =>
        {
            var s = Start(); var shooter = Upgrade(s, WebShooter); s.Cards[shooter].Counters["web"] = 3;
            Check(e.ResourceAbilities(s).Any(a => a.Id == shooter && a.Symbol == "Wild"), "A wild resource ability");
        });
        Test("Keeping Secrets: exhaust Miles to remove it, or discard Ganke Lee and Jefferson Davis (surge if neither)", () =>
        {
            var s = Start(hero: false); var ganke = Support(s, Ganke); var jeff = Support(s, Jefferson); var obligation = k.Put(s, Keeping, Zone.EncounterDeck);
            s = Settle(e.RevealEncounter(Fresh(s), obligation), "Discard Ganke");
            Check(s.Cards[ganke].Zone == Zone.PlayerDiscard && s.Cards[jeff].Zone == Zone.PlayerDiscard, "Both friends discarded: " + Log(s));
            var t = Start(hero: false); var o2 = k.Put(t, Keeping, Zone.EncounterDeck);
            t = Settle(e.RevealEncounter(Fresh(t), o2), "Exhaust");
            Check(t.Cards[o2].Zone == Zone.Removed && !t.Cards[t.Player.IdentityId].Ready, "Exhaust Miles: removed from the game");
        });
        Test("the nemesis set: Tracking Prey's token, Prowler, Razor Claws, Slice and Dice", () =>
        {
            var s = Start(hero: false); var prey = k.Put(s, TrackingPrey, Zone.EncounterDeck); var before = e.Acceleration(s);
            s = Settle(e.RevealEncounter(Fresh(s), prey));
            Check(e.Acceleration(s) == before + 2, "Alter-ego form: its acceleration icon and 1 token placed on it, both counted in step one");
            var h = Start(); var prey2 = k.Put(h, TrackingPrey, Zone.EncounterDeck); var before2 = e.Acceleration(h);
            h = Settle(e.RevealEncounter(Fresh(h), prey2));
            Check(e.Acceleration(h) == before2 + 1 && !h.Cards[prey2].Counters.ContainsKey("acceleration"), "Hero form: the icon only");
            var t = Start(hero: false); var prowler = k.Put(t, Prowler, Zone.EncounterDeck);
            t = Settle(e.RevealEncounter(Fresh(t), prowler));
            Check(t.Cards[prowler].Status.Tough > 0 && e.HasKeyword(t, prowler, Keyword.Stalwart), "Prowler: tough in alter-ego form; stalwart");
            var claws = k.Put(t, RazorClaws, Zone.EncounterDeck); t = Settle(e.RevealEncounter(Fresh(t), claws));
            Check(t.Cards[claws].AttachedTo == prowler && e.HasKeyword(t, prowler, Keyword.Piercing), "Razor Claws on Prowler: piercing");
            var u = Start(hero: false); var p2 = k.Put(u, Prowler, Zone.Minions); var slice = k.Put(u, SliceAndDice, Zone.EncounterDeck); var hp = u.Player.Health;
            u = Settle(e.RevealEncounter(Fresh(u), slice));
            Check(u.Player.Health < hp, "Slice and Dice: Prowler attacks even in alter-ego form: " + Log(u));
            var w = Start(); var slice2 = k.Put(w, SliceAndDice, Zone.EncounterDeck);
            w = Settle(e.RevealEncounter(Fresh(w), slice2));
            Check(w.Events.Any(x => x.Message.Contains("surge", StringComparison.OrdinalIgnoreCase)), "No Prowler in play: surge: " + Log(w));
        });
        Test("checkpoint restore at Venom Blast's choice", () =>
        {
            var s = Start(); var minion = k.Put(s, c.Definitions.Values.First(d => d.SetCode == "rhino" && d.Type == "minion").Id, Zone.Minions);
            var power = Upgrade(s, PowerWithin);
            s = UntilOffered(k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: s.MainScheme.CardId)), power);
            s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, SourceId: power, DecisionId: s.Window!.Id));
            for (var n = 0; n < 10 && s.Decision is null && s.Acknowledgment is not null; n++) s = k.Ack(s);
            Check(s.Decision is not null, "Venom Blast's target choice pending");
            var r = Fresh(s); r = k.Choose(r, minion); r = Settle(r);
            Check(r.Cards[minion].Damage == 2 || r.Cards[minion].Zone != Zone.Minions, "Resolves after restore");
        });
        Test("fuzz: Miles against several scenarios, in multiplayer with Ghost-Spider", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            foreach (var setup in new[] { Setup(), Setup("klaw"), Setup("venom-goblin"), Setup("rhino") with { Seats = [new SeatSetup("ghost-spider", "ghost-spider-protection")] } })
                foreach (var seed in Enumerable.Range(1, 6).Select(i => (uint)i))
                { var result = fuzzer.Play(setup, seed, coverage); Check(result.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {result.Failure}"); }
        });
    }
}
