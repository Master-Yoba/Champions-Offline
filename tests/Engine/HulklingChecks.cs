using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class HulklingChecks
{
    internal static void Decks(Catalog catalog, string root, string starterId = "hulkling-protection")
    {
        var starter = catalog.Decks[starterId];
        var tigra = starter.Identity == "tigra";
        var check = DeckRules.Validate(catalog, starter.Identity, starter.Aspect, starter.Cards);
        Kit.Check(check.IsValid, string.Join("; ", check.Errors));
        Kit.Check(!catalog.Supported.Contains("56129") && !catalog.Supported.Contains("56214"), "Competitive rewards unavailable");
        var duplicate = new Dictionary<string, int>(starter.Cards) { [tigra ? "56018" : "56051"] = 2 };
        Kit.Check(!DeckRules.Validate(catalog, starter.Identity, starter.Aspect, duplicate).IsValid, "Printed resource limit");
        var roundTrip = DeckImport.Parse(catalog, System.Text.Json.JsonSerializer.Serialize(new
        {
            name = starter.Name, hero_code = catalog.Identities[starter.Identity].HeroFace, slots = starter.Cards, meta = System.Text.Json.JsonSerializer.Serialize(new { aspect = starter.Aspect })
        }));
        Kit.Check(roundTrip.IsValid && roundTrip.Deck!.Cards.OrderBy(x => x.Key).SequenceEqual(starter.Cards.OrderBy(x => x.Key)),
            "Starter slot export and import");
        var campaign = CampaignPlay.Load(root).Single(x => x.Id == "rise-of-red-skull");
        var run = CampaignPlay.Start(catalog, campaign, 1, starter.Identity, false, 1, 0, DateTime.UnixEpoch);
        var chapter = CampaignPlay.Launch(catalog, campaign, run, starter.Identity, starter.Id, starter.Aspect, null, new Random(56));
        var engine = new GameEngine(catalog);
        var opening = engine.Create("campaign", 56, setup: chapter);
        Kit.Check(opening.Setup.Campaign != null && opening.Player.Health == (tigra ? 10 : 13), "Campaign opening");
        var fuzzer = new Fuzzer(engine);
        var coverage = new Fuzzer.Coverage();
        foreach (var identity in new[] { starter.Identity, "spider-man" })
        foreach (var aspect in DeckRules.Aspects)
        {
            var cards = DeckRules.Signature(catalog, identity);
            var pool = catalog.Definitions.Values.Where(d => catalog.Supported.Contains(d.Id) &&
                (d.Aspect == aspect || d.Aspect == "basic") && !d.Rules.Has(Keyword.Linked))
                .OrderByDescending(d => d.PackCode == "cw").ThenByDescending(d => d.Aspect == aspect)
                .ThenBy(d => d.Id, StringComparer.Ordinal);
            foreach (var card in pool)
            {
                var count = DeckRules.Validate(catalog, identity, aspect, cards).Count;
                if (count >= 50) break;
                if (cards.Keys.Any(c => catalog.Definitions[c].Name == card.Name)) continue;
                cards[card.Id] = Math.Min(50 - count, card.Unique ? 1 : Math.Min(card.Quantity, card.DeckLimit));
                if (DeckRules.Validate(catalog, identity, aspect, cards).Errors.Any(x => !x.StartsWith("A deck has ")))
                    cards.Remove(card.Id);
            }
            var validation = DeckRules.Validate(catalog, identity, aspect, cards);
            Kit.Check(validation.IsValid && validation.Count == 50 &&
                pool.Where(d => d.PackCode == "cw").All(d => cards.ContainsKey(d.Id)),
                $"{identity} {aspect} stress deck: " + string.Join("; ", validation.Errors));
            var custom = catalog.FirstSetup((h, _) => h == identity, "klaw")! with
                { Deck = "2000000560", DeckList = new("Civil War stress", aspect, cards, "test") };
            var result = fuzzer.Play(custom, 56, coverage, failureDirectory: ".local/evidence/c24-failures");
            Kit.Check(result.Passed, $"{identity} {aspect}: {result.Failure}");
        }
        foreach (var id in tigra ? new[] { "68301", "68236", "67570" } : new[] { "68110", "67682", "65114" })
        {
            var json = File.ReadAllText(Path.Combine(root, "fixtures/decklists", $"marvelcdb-{id}.json"));
            var imported = DeckImport.FromMarvelCdbJson(catalog, json);
            Kit.Check(imported.IsValid && imported.Deck!.Identity == starter.Identity, id + ": " + string.Join("; ", imported.AllErrors));
            var deck = imported.Deck!;
            var setup = GameSetup.Default with { Identity = deck.Identity, Deck = "marvelcdb-" + id,
                DeckList = new(deck.Name, deck.Aspect, deck.Cards, "marvelcdb") };
            var game = fuzzer.Play(setup, 56, coverage, failureDirectory: ".local/evidence/c24-failures");
            Kit.Check(game.Passed, id + ": " + game.Failure);
        }
    }

    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C24.2 " + name, () => { run(); return Task.CompletedTask; }));
        var setup = GameSetup.Default with { Identity = "hulkling", Deck = "hulkling-protection" };
        GameState Stage(bool hero = true) => k.Start(setup, 56, hero);
        GameState Play(GameState s, string id, string? target = null, string? ability = null, string? pay = null)
        {
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, id, target));
            return k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.PlayCard, s.Player.Id, id, target,
                CardIds: pay == null ? [] : [pay], ResourceAbilityIds: ability == null ? [] : [ability]));
        }

        Test("printed starter, Teddy search and Altman Residence", () =>
        {
            var recipe = e.Catalog.Recipes(setup);
            Kit.Check(recipe.Player.Values.Sum() == 40 && recipe.Nemesis.Values.Sum() == 5 && recipe.Encounter["56054"] == 1, "Starter");
            var s = Stage(false);
            var house = k.Put(s, "56031", Zone.Supports);
            var wing = k.Put(s, "56032", Zone.PlayerDiscard);
            s.Player.Health -= 3;
            s = k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, house));
            s = k.Choose(e.Restore(e.Checkpoint(s)), wing);
            Kit.Check(s.Player.Health == 12 && !s.Cards[house].Ready && s.Cards[wing].Zone == Zone.PlayerDeck, "Heal and recycle");
            Kit.Check(!e.CanUseAbility(s, house), "An exhausted Residence is not an available action");
            s = k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, s.Player.IdentityId));
            s = k.Choose(e.Restore(e.Checkpoint(s)), wing);
            Kit.Check(s.Cards[wing].Zone == Zone.Hand && !e.CanUseAbility(s, s.Player.IdentityId), "Teddy retrieves the recycled shape only once");
        });

        Test("Shapeshifter Strike readies a shape before its event response", () =>
        {
            var s = Stage();
            k.ClearHand(s);
            var shape = k.Put(s, "56033", Zone.Upgrades);
            s.Cards[shape].Ready = false;
            var alien = k.Put(s, "56036", Zone.Upgrades);
            var hit = k.Put(s, "56037", Zone.Hand);
            var hp = s.Villain.Health;
            s = Play(s, hit, s.Villain.CardId, alien);
            Kit.Check(!s.Cards[alien].Ready && s.Cards[shape].Ready && hp - s.Villain.Health == 5 &&
                s.Window?.Kind == WindowKind.EventPlayed && e.InterruptOptions(s).Contains(shape), "Double wild, strike and ready");
            s = k.Settle(k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.Interrupt, s.Player.Id, shape, DecisionId: s.Window!.Id)));
            Kit.Check(!s.Cards[shape].Ready && hp - s.Villain.Health == 7, "Shape response");
        });

        Test("Impersonation keeps Turn the Tide available after changing form", () =>
        {
            var s = Stage();
            k.ClearHand(s);
            var tide = k.Put(s, "15015", Zone.Hand);
            s.MainScheme.Threat = 4;
            s = Play(s, k.Put(s, "56039", Zone.Hand), s.MainScheme.CardId, pay: k.Put(s, "01088", Zone.Hand));
            s = k.Choose(e.Restore(e.Checkpoint(s)), "flip");
            Kit.Check(s.Player.Form == Form.AlterEgo && s.MainScheme.Threat == 0 &&
                s.Window?.Kind == WindowKind.SchemeCleared && e.InterruptOptions(s).Contains(tide), "After thwart window");
        });

        Test("Armored Defense still gives tough when the attacker is defeated", () =>
        {
            var s = Stage();
            var defense = k.Put(s, "56038", Zone.Hand);
            var pay = k.Put(s, "56037", Zone.Hand);
            var enemy = k.Put(s, "01101", Zone.Minions);
            s.Cards[enemy].Damage = e.Definition(s, enemy).Health - 1;
            s.Queue.Insert(0, new(EffectKind.Activate, enemy, Detail: "attack"));
            s.Acknowledgment = new(NextId(s), "Test", "Attack", []);
            while (s.Acknowledgment != null) s = k.Ack(s);
            Kit.Check(e.InterruptOptions(s).Contains(defense), "Defense offered");
            s = k.Settle(k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.Interrupt, s.Player.Id, defense,
                DecisionId: s.Window!.Id, CardIds: [pay])));
            Kit.Check(s.Cards[enemy].Zone == Zone.EncounterDiscard && s.Player.Status.Tough == 1 && s.Player.Health == 13,
                "Defeat before damage and gain tough");
        });
        Test("Taunt blocks other heroes and Armored Defense redirects an ordinary attack", () =>
        {
            var s = e.Create("defense", 56, setup: setup with { Seats = [new("hulk", "hulk-aggression")] });
            while (s.Phase == Phase.Mulligan)
                s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            s = k.Settle(s);
            k.ClearHand(s);
            var hero = s.Player.IdentityId;
            var defense = k.Put(s, "56038", Zone.Hand);
            var declare = k.Put(s, "56047", Zone.Hand);
            var cuts = k.Put(s, "56050", Zone.Hand);
            var pay = k.Put(s, "56037", Zone.Hand);
            s = k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
            s = k.Settle(k.Apply(s, new(CommandKind.EndTurn, s.Player.Id)));
            s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
            k.ClearHand(s);
            var attacked = s.Player.IdentityId;
            var hp = s.Player.Health;
            GameState Attack(string detail)
            {
                var game = e.Restore(e.Checkpoint(s));
                game.Queue.Insert(0, new(EffectKind.Activate, game.Villain.CardId, Detail: detail));
                game.Acknowledgment = new(NextId(game), "Test", "Attack", []);
                while (game.Acknowledgment != null) game = k.Ack(game);
                return game;
            }
            var taunt = Attack("attack-self");
            Kit.Check(taunt.Window == null && taunt.Activation is { AwaitingDefender: true, OnlyTargetDefends: true } &&
                taunt.Player.IdentityId == attacked, "No other hero can interrupt to defend Taunt");
            s = Attack("attack-noboost");
            Kit.Check(new[] { defense, declare, cuts }.All(e.InterruptOptions(s).Contains), "All three available normally");
            s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, defense, DecisionId: s.Window!.Id, CardIds: [pay]));
            while (s.Window != null)
                s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: s.Window.Id));
            s = e.Restore(e.Checkpoint(s));
            Kit.Check(s.Player.IdentityId == hero && s.Activation is { AwaitingDefender: true, Defense: 0 } a &&
                a.DefenderId == hero && a.TargetId == hero && e.Defenders(s).SequenceEqual([hero, "none"]),
                "Hulkling owns the optional basic defense");
            s = k.Settle(k.Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: "none", DecisionId: s.Activation!.Id)));
            Kit.Check(s.Player.IdentityId == attacked && s.Player.Health == hp && s.Players[0].Health < 13 &&
                s.Players[0].Status.Tough == 1 && s.Cards[hero].Ready, "Hulkling takes damage, gains tough and returns control");
        });
        Test("Hulkling and an existing hero cannot both control Wiccan", () =>
        {
            var s = e.Create("unique", 56, setup: setup with { Seats = [new("spider-man", "spider-man-justice-core")] });
            while (s.Phase == Phase.Mulligan)
                s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            s = k.Settle(s);
            var first = k.Put(s, "56030", Zone.Hand);
            var second = k.Put(s, "15011", Zone.Allies);
            s.Zones[Zone.Allies].Remove(second);
            s.ZonesOf(1)[Zone.Allies].Add(second);
            s.Cards[second].ControllerId = s.Players[1].Id;
            Kit.Check(!e.CanPlay(s, first, out _, ignorePayment: true), "Same title and subtitle across seats");
        });

        Test("Wiccan searches identity events in deck and discard", () =>
        {
            var s = Stage();
            var card = k.Put(s, "56030", Zone.Hand);
            var discarded = k.Put(s, "56040", Zone.PlayerDiscard);
            s = Play(s, card, pay: k.Put(s, "01088", Zone.Hand));
            s = k.Choose(s, "search");
            Kit.Check(s.Decision!.Options.All(o => e.Definition(s, o.Value) is { SetCode: "hulkling", Type: "event" }), "Identity events only");
            s = k.Choose(e.Restore(e.Checkpoint(s)), discarded);
            Kit.Check(s.Cards[discarded].Zone == Zone.Hand, "Returns the discarded event");
        });

        Test("Yellowjacket searches only the first five and respects upgrade type", () =>
        {
            var s = Stage();
            var card = k.Put(s, "56019", Zone.Hand);
            var outside = k.Top(s, Zone.PlayerDeck, "56035");
            foreach (var code in new[] { "56037", "56038", "56039", "56031" }) k.Top(s, Zone.PlayerDeck, code);
            var wing = k.Top(s, Zone.PlayerDeck, "56032");
            var pay = new List<string> { k.Put(s, "01088", Zone.Hand), k.Put(s, "01089", Zone.Hand) };
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, card));
            s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, CardIds: pay));
            s = k.Choose(s, "search");
            Kit.Check(e.Definition(s, card).Name == "Yellowjacket" && s.Decision!.Options.Single().Value == wing, "RRG v1.8");
            s = k.Choose(e.Restore(e.Checkpoint(s)), wing);
            Kit.Check(s.Cards[wing].Zone == Zone.Hand && s.Cards[outside].Zone == Zone.PlayerDeck, "Only the chosen card moves");
        });

        Test("Skrull Business holds discarded cards and releases them to their owner", () =>
        {
            var s = Stage();
            var business = k.Put(s, "56056", Zone.SideSchemes);
            s.Cards[business].Counters["threat"] = 1;
            var treachery = k.Put(s, "56058", Zone.Resolving);
            var cards = new[] { "01088", "01089", "01090" }.Select(code => k.Top(s, Zone.PlayerDeck, code)).ToList();
            s.Queue.Add(new(EffectKind.WhenRevealed, treachery));
            s.Acknowledgment = new(NextId(s), "Test", "Reveal", []);
            s = k.Settle(k.Ack(s));
            Kit.Check(s.Player.Health == 10 && cards.All(c => s.Cards[c].Zone == Zone.Captured &&
                s.Cards[c].AttachedTo == business), "Three icons and three captured cards");
            s = k.Settle(k.Apply(s, new(CommandKind.Thwart, s.Player.Id, TargetId: business)));
            Kit.Check(cards.All(c => s.Cards[c].Zone == Zone.PlayerDiscard), "Released into discard");
        });
    }
}
