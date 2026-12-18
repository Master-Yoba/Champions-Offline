using MarvelChampions.Local.Engine;


static class ColossusChecks
{
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C14.6 " + name, () => { run(); return Task.CompletedTask; }));
        var setup = new GameSetup("colossus", "colossus-protection", "rhino", "standard", ["bomb_scare"]);
        GameState Start()
        {
            var s = k.Start(setup, hero: true);
            k.ClearHand(s);
            return s;
        }
        GameState Interrupt(GameState s, string id, params string[] cards) =>
            k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.Interrupt, s.Player.Id, SourceId: id, DecisionId: s.Window!.Id, CardIds: [..cards]));
        Test("Protection starter, setup, Steel Skin and Perseverance", () =>
        {
            var deck = e.Catalog.Decks[setup.Deck];
            var validation = DeckRules.Validate(e.Catalog, setup.Identity, deck.Aspect, deck.Cards);
            Kit.Check(validation.IsValid && validation.Count == 40, string.Join("; ", validation.Errors));
            var s = k.Start(setup);
            Kit.Check(s.Zones[Zone.Hand].Any(c => s.Cards[c].DefinitionId == "32006"), "Organic Steel missing");
            k.ClearHand(s);
            var card = k.Put(s, "32016", Zone.Hand);
            var payment = k.Put(s, "32022", Zone.Hand);
            s = k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
            s = Interrupt(s, s.Player.IdentityId);
            s = Interrupt(s, card, payment);
            Kit.Check(s.Player.Status.Tough == 2, "Two tough cards");
        });
        Test("Tough absorbs one hit, Iron Will draws and Organic Steel replenishes", () =>
        {
            var s = Start();
            s.Player.Status.Tough = 2;
            k.Put(s, "32004", Zone.Upgrades);
            var steel = k.Put(s, "32006", Zone.Upgrades);
            s.Cards[steel].Ready = true;
            s.Cards[steel].Counters["steel"] = 2;
            var hp = s.Player.Health;
            s = k.Settle(e.BeginAttack(s, s.Villain.CardId, 4), choose: x => x.Decision!.Options.First(o => o.Value != "pass").Value);
            Kit.Check(s.Player.Health == hp && s.Player.Status.Tough == 2 && s.Zones[Zone.Hand].Count == 1 && s.Cards[steel].Counters["steel"] == 1, "Tough responses");
        });
        Test("Mutant Protectors puts an exhausted ally into play as defender", () =>
        {
            var s = Start();
            var card = k.Put(s, "32017", Zone.Hand);
            var ally = k.Put(s, "32012", Zone.Hand);
            var payment = k.Put(s, "32022", Zone.Hand);
            var hp = s.Player.Health;
            s = e.ActivateEnemy(s, s.Villain.CardId, true);
            s = Interrupt(s, card, payment);
            s = k.Choose(s, ally);
            Kit.Check(s.Activation?.DefenderId == ally && !s.Cards[ally].Ready && s.Cards[ally].Zone == Zone.Allies, "Ally defends");
            s = k.Settle(e.Restore(e.Checkpoint(s)));
            Kit.Check(s.Player.Health == hp, "Hero takes no damage");
        });
        Test("Mutant Protectors still declares the defender when an attachment exhausts it on entry", () =>
        {
            var s = Start();
            var attachment = k.Put(s, "40171", Zone.Attachments);
            s.Cards[attachment].AttachedTo = s.Player.IdentityId;
            var card = k.Put(s, "32017", Zone.Hand);
            var ally = k.Put(s, "32012", Zone.Hand);
            var payment = k.Put(s, "32022", Zone.Hand);
            s = Interrupt(e.ActivateEnemy(s, s.Villain.CardId, true), card, payment);
            s = k.Choose(s, ally);
            Kit.Check(s.Activation?.DefenderId == ally && !s.Cards[ally].Ready, "already exhausted by the forced response");
        });
        Test("Rampaging Juggernaut counts each tough card", () =>
        {
            var s = Start();
            s.Player.Status.Tough = 2;
            var ally = k.Put(s, "32012", Zone.Allies);
            s.Cards[ally].Status.Tough = 1;
            var scheme = k.Put(s, "32027", Zone.EncounterDeck);
            s = k.Settle(e.RevealEncounter(s, scheme));
            Kit.Check(s.Player.Status.Tough == 0 && s.Cards[ally].Status.Tough == 0 && s.Cards[scheme].Counters["threat"] == 6 + e.Catalog.Definitions["32027"].BaseThreat, "Three discards add six threat");
        });
        GameState Play(GameState s, string card, string? target = null, params string[] payment)
        {
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, card, target));
            if (s.Payment != null) s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, target, CardIds: [..payment]));
            return k.Settle(s, choose: x => x.Decision!.Options.First(o => o.Value != "pass").Value);
        }
        Test("Armor Up changes form before activation and Steel Skin protects Colossus", () =>
        {
            var s = k.Start(setup);
            k.ClearHand(s);
            var card = k.Put(s, "32010", Zone.Hand);
            Kit.Check(!e.CanPlay(s, card, out _), "Only an interrupt");
            s = e.ActivateEnemy(s, s.Villain.CardId, true);
            s = Interrupt(s, card);
            s = Interrupt(s, s.Player.IdentityId);
            s = k.Settle(s);
            Kit.Check(s.Player.Form == Form.Hero && s.Player.Health == s.Player.MaxHealth && s.Player.Status.Tough == 0, "Steel Skin absorbed attack");
        });
        Test("Piotr discards the extra tough card and Aspiring Artist recycles a signature", () =>
        {
            var s = Start();
            s.TurnUses.Clear();
            s.Player.Status.Tough = 2;
            var card = k.Put(s, "32009", Zone.PlayerDiscard);
            s = k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
            s = k.Settle(Interrupt(s, s.Player.IdentityId), choose: _ => card);
            Kit.Check(s.Player.Status.Tough == 1 && s.Zones[Zone.PlayerDeck].Contains(card), "Flip to Piotr");
        });
        Test("Titanium Muscles, Iron Will and Made of Rage modify one basic attack", () =>
        {
            var s = Start();
            s.Player.Status.Tough = 2;
            var muscles = k.Put(s, "32005", Zone.Upgrades);
            s.Cards[muscles].Ready = true;
            k.Put(s, "32004", Zone.Upgrades);
            var rage = k.Put(s, "32007", Zone.Hand);
            Kit.Check(e.ResourceAbilities(s).Count(x => x.Id == muscles && x.Symbol == "Physical") == 2, "Two resources");
            Kit.Check(e.Value(s, s.Player.IdentityId, Stat.Thwart) == 2, "Iron Will");
            var hp = s.Villain.Health;
            s = k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId));
            s = k.Settle(Interrupt(s, rage));
            Kit.Check(s.Player.Status.Tough == 1 && s.Villain.Health == hp - 9 && e.Value(s, s.Player.IdentityId, Stat.Attack) == 3, "Attack bonus lasts for one attack");
        });
        Test("Bulletproof Protector and Steel Fist with Aggressive Energy", () =>
        {
            var s = Start();
            s.Player.Status.Tough = 1;
            s = Play(s, k.Put(s, "32009", Zone.Hand));
            Kit.Check(s.Player.Status.Tough == 2, "Two tough");
            var hp = s.Villain.Health;
            s = Play(s, k.Put(s, "32008", Zone.Hand), null, k.Put(s, "32047", Zone.Hand), k.Put(s, "32004", Zone.Hand));
            Kit.Check(s.Player.Status.Tough == 1 && s.Villain.Health == hp - 6 && s.Villain.Status is { Stunned: 1, Confused: 1 }, "Extra damage and status cards");
        });
        Test("Training upgrades share a limit and Team Strike uses modified ATK", () =>
        {
            var s = Start();
            var ally = k.Put(s, "32041", Zone.Allies);
            s.Cards[ally].Ready = true;
            s = Play(s, k.Put(s, "32043", Zone.Hand), ally, k.Put(s, "32004", Zone.Hand));
            var other = k.Put(s, "32013", Zone.Hand);
            Kit.Check(!e.PlayTargets(s, other).Contains(ally), "Only one training");
            var hp = s.Villain.Health;
            s = Play(s, k.Put(s, "32045", Zone.Hand), null, other);
            Kit.Check(!s.Cards[ally].Ready && !s.Cards[s.Player.IdentityId].Ready && s.Villain.Health == hp - 6, "Exhausted team attacks");
        });
        Test("Nightcrawler returns to hand for an energy resource and prevents attack damage", () =>
        {
            var s = Start();
            var ally = k.Put(s, "32011", Zone.Allies);
            var energy = k.Put(s, "32022", Zone.Hand);
            s = k.Settle(Interrupt(e.BeginAttack(s, s.Villain.CardId, 5), ally, energy));
            Kit.Check(s.Player.Health == s.Player.MaxHealth && s.Zones[Zone.Hand].Contains(ally), "Nightcrawler prevented damage");
        });
        Test("Unstoppable gives piercing and overkill to one attack", () =>
        {
            var s = Start();
            s.Player.Status.Tough = 2;
            var attachment = k.Put(s, "32028", Zone.EncounterDeck);
            s = k.Settle(e.RevealEncounter(s, attachment));
            s = e.ActivateEnemy(s, s.Villain.CardId, true);
            Kit.Check(s.Activation is { Piercing: true, Overkill: true }, "Attack gains both keywords");
            s = k.Settle(s);
            Kit.Check(s.Player.Status.Tough == 0 && s.Player.Health < s.Player.MaxHealth && s.Cards[attachment].Zone == Zone.EncounterDiscard, "Piercing removes both and attachment leaves");
        });
        Test("Gatekeeper gives patrol and two hit points, then removes threat on defeat", () =>
        {
            var s = Start();
            s.MainScheme.Threat = 5;
            var minion = k.Put(s, "01102", Zone.Minions);
            var hp = e.HitPoints(s, minion);
            s = Play(s, k.Put(s, "32044", Zone.Hand), minion);
            Kit.Check(e.HitPoints(s, minion) == hp + 2 && e.HasKeyword(s, minion, Keyword.Patrol), "Minion upgraded");
            s.Cards[minion].Damage = hp;
            s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: minion)), choose: x => x.Decision!.Options[0].Value);
            Kit.Check(s.Cards[minion].Zone == Zone.EncounterDiscard && s.MainScheme.Threat == 1, "Gatekeeper removes four threat");
        });
        Test("Magik spends mental to shuffle an engaged minion into the encounter deck", () =>
        {
            var s = Start();
            var minion = k.Put(s, "01101", Zone.Minions);
            k.Put(s, "32023", Zone.Hand);
            s = Play(s, k.Put(s, "32042", Zone.Hand), null, k.Put(s, "32022", Zone.Hand), k.Put(s, "32004", Zone.Hand));
            Kit.Check(s.Cards[minion].Zone == Zone.EncounterDeck, "Magik shuffles the minion. " + string.Join(" ", s.Events.TakeLast(8).Select(x => x.Message)));
        });
        Test("Powerful Punch with Defensive Energy defends before the defender selection", () =>
        {
            var s = Start();
            var punch = k.Put(s, "32014", Zone.Hand);
            var energy = k.Put(s, "32018", Zone.Hand);
            var other = k.Put(s, "32004", Zone.Hand);
            var hp = s.Villain.Health;
            s = Interrupt(e.ActivateEnemy(s, s.Villain.CardId, true), punch, energy, other);
            s = k.Choose(e.Restore(e.Checkpoint(s)), "use");
            Kit.Check(s.Zones[Zone.Hand].Count == 1 && s.Villain.Health == hp - 4, "Drew one and dealt four");
            Kit.Check(s.Activation?.DefenderId == s.Player.IdentityId && s.Activation.DefenderSelected, "Hero defends");
        });
        Test("Blanking Colossus restores the ordinary tough limit", () =>
        {
            var s = Start();
            s.Player.Status.Tough = 2;
            s.RoundUses["blanked:" + s.Player.IdentityId] = 1;
            s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)));
            Kit.Check(s.Player.Status.Tough == 1, "Excess tough discarded when the ability is lost");
        });
        Test("Two Mutant Protectors exhaust both allies and keep the first defender", () =>
        {
            var s = Start();
            var first = k.Put(s, "32017", Zone.Hand);
            var second = k.Put(s, "32017", Zone.Hand);
            var ally = k.Put(s, "32002", Zone.Hand);
            var other = k.Put(s, "32011", Zone.Hand);
            var energy = k.Put(s, "32022", Zone.Hand);
            var genius = k.Put(s, "32023", Zone.Hand);
            s = k.Choose(Interrupt(e.ActivateEnemy(s, s.Villain.CardId, true), first, energy), ally);
            s = k.Choose(Interrupt(s, second, genius), other);
            Kit.Check(s.Activation?.DefenderId == ally && !s.Cards[ally].Ready && !s.Cards[other].Ready,
                "The first ally remains the defender");
        });
        Test("fuzz across Mutant Genesis, Rhino, Klaw and three players", () =>
        {
            var fuzzer = new Fuzzer(e);
            var coverage = new Fuzzer.Coverage();
            var setups = new List<GameSetup> { setup, setup with { Scenario = "klaw", Difficulty = "expert" },
                setup with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core"), new SeatSetup("captain-marvel", "captain-marvel-leadership-core")] } };
            foreach (var scenario in new[] { "sabretooth", "project-wideawake", "master-mold", "mansion-attack", "magneto" })
                setups.Add(setup with { Scenario = scenario, Modules = e.Catalog.ScenarioModules[scenario][0] });
            var seeds = uint.Parse(Environment.GetEnvironmentVariable("MC_C146_SEEDS") ?? "6");
            foreach (var game in setups)
                for (uint seed = 1; seed <= seeds; seed++)
                {
                    var r = fuzzer.Play(game, seed, coverage);
                    Kit.Check(r.Passed, $"{Kit.Name(game)} seats {game.Seats?.Count ?? 0} seed {seed}: {r.Failure}");
                }
        });
    }
}
