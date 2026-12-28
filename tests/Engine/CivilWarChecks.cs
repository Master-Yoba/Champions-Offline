using MarvelChampions.Local.Engine;
using System.Text.Json.Nodes;

static class CivilWarChecks
{
    public static void Register(GameEngine engine, List<(string Name, Func<Task> Run)> tests, string root)
    {
        tests.Add(("C24.1 cooperative leader scheme choices and checkpoints", Run));
        tests.Add(("C24.1 Energy Channel counts hero and ally attacks and returns overkill", Channel));
        foreach (var deck in new[] { "hulkling-protection", "tigra-aggression" })
            tests.Add(("C24 deck imports, campaign and stress games for " + deck, () =>
            {
                HulklingChecks.Decks(engine.Catalog, root, deck);
                return Task.CompletedTask;
            }));
        Task Channel()
        {
            var kit = new Kit(engine);
            var scenario = engine.Catalog.Scenarios["captain-marvel-villain"];
            foreach (var ally in new[] { false, true })
            {
                var s = kit.Start(GameSetup.Default with { Scenario = scenario.Id, Modules = scenario.DefaultModules }, 24, true);
                var channel = kit.Find(s, "56098");
                Kit.Check(s.Cards[channel].AttachedTo == s.Villain.CardId, "Setup attaches Energy Channel");
                var attacker = ally ? kit.Put(s, "01002", Zone.Allies) : s.Player.IdentityId;
                s.Cards[channel].Counters["energy"] = ally ? 4 : 3;
                s = kit.Apply(s, ally ? new(CommandKind.AllyAttack, s.Player.Id, attacker, s.Villain.CardId)
                    : new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId));
                Kit.Check(!s.Cards[channel].Counters.ContainsKey("energy") && s.Activation is { Attack: true, Overkill: true } &&
                    s.Activation.TargetId == attacker, "Counter removal and directed overkill attack");
                var checkpoint = engine.Checkpoint(s);
                Kit.Check(engine.Checkpoint(engine.Restore(checkpoint)) == checkpoint, "Directed attack restore");
            }
            return Task.CompletedTask;
        }
        tests.Add(("C24.1 Shapeshift replacement and Hunted guard suppression", Shapes));
        Task Shapes()
        {
            var kit = new Kit(engine);
            var s = kit.Start(seed: 24, hero: true);
            var hero = s.Player.IdentityId;
            s.Cards[hero] = s.Cards[hero] with { DefinitionId = "56029a" };
            var wing = kit.Put(s, "56032", Zone.Upgrades);
            Kit.Check(engine.HasTrait(s, hero, "Aerial") && engine.Value(s, hero, Stat.Thwart) == 2, "Winged Shape");
            s.Cards[hero].Ready = false;
            kit.ClearHand(s);
            var shape = kit.Put(s, "56033", Zone.Hand);
            var pay = kit.Put(s, "01088", Zone.Hand);
            s = kit.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, shape));
            var before = engine.Checkpoint(s);
            GameState Switch() => kit.Apply(engine.Restore(before), new(CommandKind.PlayCard, s.Player.Id, shape, CardIds: [pay]));
            s = Switch();
            Kit.Check(s.Cards[hero].Ready && s.Cards[wing].Zone == Zone.PlayerDiscard &&
                !engine.HasTrait(s, hero, "Aerial") && engine.Value(s, hero, Stat.Attack) == 3, "Replace shape and ready");
            Kit.Check(engine.Checkpoint(s) == engine.Checkpoint(Switch()), "Replay shape payment");
            s.Player.Form = Form.AlterEgo;
            s.Cards[hero] = s.Cards[hero] with { DefinitionId = "56029b" };
            var inDeck = kit.Put(s, "56035", Zone.PlayerDeck);
            s = kit.Apply(s, new(CommandKind.UseAbility, s.Player.Id, hero));
            var search = engine.Checkpoint(s);
            Kit.Check(kit.Choose(engine.Restore(search), inDeck).Cards[inDeck].Zone == Zone.Hand, "Deck branch");
            s = kit.Choose(engine.Restore(search), wing);
            Kit.Check(s.Cards[wing].Zone == Zone.Hand && !engine.CanUseAbility(s, hero), "Discard branch and limit");
            var next = kit.Put(s, "56034", Zone.Hand);
            kit.Put(s, "01089", Zone.Hand);
            Kit.Check(!engine.CanPlay(s, next, out _), "Teddy cannot replace an existing shape");

            s = kit.Start(seed: 24, hero: true);
            hero = s.Player.IdentityId;
            s.Cards[hero] = s.Cards[hero] with { DefinitionId = "56001a" };
            var guard = kit.Put(s, "01101", Zone.Minions);
            Kit.Check(!engine.EnemyTargets(s, true).Contains(s.Villain.CardId), "Guard blocks attacks");
            s.Cards[kit.Put(s, "56007", Zone.Upgrades)].AttachedTo = guard;
            Kit.Check(engine.EnemyTargets(s, true).Contains(s.Villain.CardId), "Hunted removes guard");
            s.Cards[hero] = s.Cards[hero] with { DefinitionId = "56001b" };
            Kit.Check(!engine.EnemyTargets(s, true).Contains(s.Villain.CardId), "Guard returns in alter ego");
            s = kit.Start(seed: 24, hero: true);
            hero = s.Player.IdentityId;
            s.Cards[hero] = s.Cards[hero] with { DefinitionId = "56001a" };
            var hunted = kit.Put(s, "56007", Zone.Hand);
            s = kit.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, hunted));
            s = kit.Apply(s, new(CommandKind.PlayCard, s.Player.Id, hunted, CardIds: []));
            Kit.Check(s.Cards[hunted].Zone == Zone.Resolving && s.Decision != null, "Pay engagement before entry");
            var choice = s.Decision!.Options.Single(o => s.Cards[o.Value].DefinitionId == "01101").Value;
            var saved = engine.Checkpoint(s);
            s = kit.Choose(engine.Restore(saved), choice);
            Kit.Check(s.Cards[hunted].AttachedTo == choice && s.Cards[choice].Status.Stunned > 0 &&
                engine.EnemyTargets(s, true).Contains(s.Villain.CardId), "Engage, attach and stun");
            Kit.Check(engine.Checkpoint(s) == engine.Checkpoint(kit.Choose(engine.Restore(saved), choice)), "Replay engagement");
            s.Cards[choice].Damage = 1;
            s = kit.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: choice));
            s = kit.Choose(engine.Restore(engine.Checkpoint(s)), "ready");
            Kit.Check(s.Cards[hero].Ready && s.Cards[hunted].Zone == Zone.PlayerDiscard, "Ready after defeat");
            return Task.CompletedTask;
        }
        tests.Add(("C24.1 rule-checked module counts, sides and scheme name round trip", ModuleRules));
        Task ModuleRules()
        {
            // Exercise the real support loader while the new content is staged.
            var temp = Directory.CreateTempSubdirectory("custom-schemes-");
            try
            {
                var content = Directory.CreateDirectory(Path.Combine(temp.FullName, "content")).FullName;
                var source = Path.Combine(root, "content");
                Directory.CreateDirectory(Path.Combine(content, "cards"));
                foreach (var file in new[] { "card-corrections.json", "identities.json", "scenarios.json", "decks.json" }
                    .Concat(engine.Catalog.Packs.Keys.Select(x => $"cards/{x}.json")))
                    File.Copy(Path.Combine(source, file), Path.Combine(content, file));
                var support = JsonNode.Parse(File.ReadAllText(Path.Combine(source, "supported.json")))!;
                var customs = engine.Catalog.Scenarios.Values.Where(x => x.MainSchemeStage1Options != null).ToList();
                var pool = support["modularSets"]!.AsArray();
                var offered = support["scenarios"]!.AsArray();
                foreach (var sc in customs)
                {
                    if (offered.Any(x => (string?)x!["scenario"] == sc.Id)) continue;
                    foreach (var m in sc.DefaultModules)
                        if (!pool.Any(x => (string?)x == m)) pool.Add(m);
                    offered.Add(new JsonObject { ["scenario"] = sc.Id, ["difficulties"] = new JsonArray("standard", "expert"),
                        ["moduleCount"] = 3, ["maxModuleCount"] = 4, ["modulesByRule"] = true });
                }
                File.WriteAllText(Path.Combine(content, "supported.json"), support.ToJsonString());
                var c = new Catalog(temp.FullName);
                RegistrationChecks.Games(c, "iron-man-villain");
                RegistrationChecks.Games(c, "captain-marvel-villain");
                RegistrationChecks.Games(c, "captain-america-villain");
                RegistrationChecks.Games(c, "spider-woman-villain");

                foreach (var sc in customs)
                {
                    Kit.Check(c.ScenarioModules[sc.Id].Count == 1, "Only the recommended combination is listed");
                    var first = sc.MainSchemeStage1Options!.Keys.Last();
                    var second = sc.MainSchemeStage2Options!.Keys.First();
                    var setup = GameSetup.Default with { Scenario = sc.Id, Modules = sc.DefaultModules,
                        MainSchemeStage1 = first, MainSchemeStage2 = second };
                    Kit.Check(c.Offers(setup), "Four recommended modules");
                    var three = c.WithChoices(setup, [..sc.DefaultModules.Take(2), "bomb_scare"], []);
                    Kit.Check(three != null && Kit.Name(Kit.FromName(c, Kit.Name(three))!) == Kit.Name(three),
                        "Other products are legal and the focused setup id round trips");
                    Kit.Check(!c.Offers(setup with { Modules = sc.DefaultModules.Take(2).ToList() }) &&
                        !c.Offers(setup with { Modules = [..sc.DefaultModules, "bomb_scare"] }), "Two and five are illegal");
                    foreach (var other in sc.ExcludedModules!)
                        Kit.Check(c.WithChoices(setup, [..sc.DefaultModules.Take(2), other], []) == null, "Opposite side excluded");
                    Kit.Check(!c.Offers(setup with { MainSchemeStage2 = first }), "Check non-default stages on listed modules");
                }
            }
            finally { temp.Delete(true); }
            return Task.CompletedTask;
        }
        Task Run()
        {
            var c = engine.Catalog;
            Kit.Check(!c.Offers(GameSetup.Default with { MainSchemeStage1 = "Cut Off Support" }), "Fixed scheme rejects selection");
            foreach (var name in new[] { "iron-man", "captain-marvel", "she-hulk", "captain-america", "spider-woman", "vision" })
            {
                var sc = c.Scenarios[name + "-villain"];
                var stages = name switch
                {
                    "iron-man" => new[] { "56059", "56060", "56061", "56062" },
                    "captain-marvel" => ["56092", "56093", "56094", "56095"],
                    "she-hulk" => ["57001", "57002", "57003", "57004"],
                    "captain-america" => ["56137", "56138", "56139", "56140"],
                    "spider-woman" => ["56168", "56169", "56170", "56171"],
                    _ => ["57040", "57041", "57042", "57043"]
                };
                Kit.Check(sc.VillainStages!["standard"].Concat(sc.VillainStages["expert"]).SequenceEqual(stages),
                    "Leader decks must use I and II for Standard, III and IV for Expert");
                var first = sc.MainSchemeStage1Options!;
                var second = sc.MainSchemeStage2Options!;
                var registration = name is "iron-man" or "captain-marvel" or "she-hulk";
                string[] references = registration
                    ? ["56063a", "56096a", "56121a", "56122a", "57005a", "56064a", "56097a", "56123a", "56124a", "57006a"]
                    : ["56141a", "56172a", "56199a", "56200a", "57044a", "56142a", "56173a", "56201a", "56202a", "57045a"];
                foreach (var (reference, index) in references.Select((code, index) => (code, index)))
                {
                    var choices = index < 5 ? first : second;
                    var face = reference[..^1] + "b";
                    var match = choices.Single(pair => string.Equals(pair.Key, c.Definitions[face].Name, StringComparison.OrdinalIgnoreCase));
                    Kit.Check(c.Definitions[reference].Type == "main_scheme" && choices.Count == 5 &&
                        match.Value == face, "Scheme reference and playable title " + reference);
                }
                var opposing = registration ? "Protect Secret Identities" : "Enforce The Law";
                Kit.Check(!sc.AcceptsStages(first.Keys.First(), null) && !sc.AcceptsStages(null, second.Keys.First()) &&
                      !sc.AcceptsStages(second.Keys.First(), first.Keys.First()) &&
                      !sc.AcceptsStages(opposing, second.Keys.First()), "Reject partial, reversed or opposing-side selections");
                foreach (var difficulty in new[] { "standard", "expert" })
                foreach (var (a, one) in first)
                foreach (var (b, two) in second)
                {
                    var setup = GameSetup.Default with { Scenario = sc.Id, Modules = sc.DefaultModules, Difficulty = difficulty,
                        MainSchemeStage1 = a, MainSchemeStage2 = b };
                    var s = engine.Create("custom", 24, setup: setup);
                    Kit.Check(engine.Definition(s, s.Villain.CardId).Type == "leader" &&
                          engine.Definition(s, s.Villain.CardId).Stage == (difficulty == "standard" ? "I" : "III"), "Opening leader");
                    Kit.Check(engine.MainSchemeStageNumber(s) == 1 && engine.Definition(s, s.MainScheme.CardId).Id == one &&
                          engine.Definition(s, s.Zones[Zone.MainSchemeDeck].Single()).Id == two, "Chosen scheme deck");
                    var checkpoint = engine.Checkpoint(s);
                    var restored = engine.Restore(checkpoint);
                    Kit.Check(restored.Setup.MainSchemeStage1 == a && restored.Setup.MainSchemeStage2 == b &&
                          checkpoint == engine.Checkpoint(restored), "Restore chosen titles");
                    Kit.Check(engine.Checkpoint(engine.Create("custom", 24, setup: restored.Setup)) == checkpoint, "Deterministic setup");
                }
            }
            return Task.CompletedTask;
        }
    }
}
