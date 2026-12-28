using MarvelChampions.Local.Engine;

// C4: Rules Reference Appendix I deck validation and MarvelCDB import (fixtures/decks/).
static class DeckChecks
{
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests, string root)
    {
        var c = e.Catalog;
        void Check(bool ok, string why) => Kit.Check(ok, why);
        void Test(string name, Action run) => tests.Add(("C4 " + name, () => { run(); return Task.CompletedTask; }));
        string Fixture(string file) => File.ReadAllText(Path.Combine(root, "fixtures/decks", file));
        Dictionary<string, int> Starter(string identity) => new(c.Decks.Values.First(d => d.Identity == identity).Cards);
        bool Same(Dictionary<string, int> a, Dictionary<string, int> b) => a.Count == b.Count && a.All(x => b.GetValueOrDefault(x.Key) == x.Value);
        Dictionary<string,int> Canonical(Dictionary<string,int> cards)=>cards.GroupBy(x=>c.Definitions[x.Key].Name+"|"+c.Definitions[x.Key].Subname).ToDictionary(g=>g.Key,g=>g.Sum(x=>x.Value));
        // A text export names each card and its pack: copies printed twice in one pack (The Galaxy's Most Wanted's Flora and
        // Fauna and basic resources, one set for each hero) read back as either code.
        Dictionary<string,int> ByPack(Dictionary<string,int> cards)=>cards.GroupBy(x=>c.Definitions[x.Key].Name+"|"+c.Definitions[x.Key].PackCode).ToDictionary(g=>g.Key,g=>g.Sum(x=>x.Value));
        string Text(string identity, Dictionary<string, int> cards, string pack = "Core Set") =>
            $"My deck\n\n{c.Definitions[c.Identities[identity].HeroFace].Name}\nPacks: {pack}\n\nCards\n" +
            string.Join("\n", cards.GroupBy(x => Title(cards, x.Key)).Select(g => $"{g.Sum(x => x.Value)}x {g.Key} ({c.Packs[c.Definitions[g.First().Key].PackCode].Name})"));
        // Two unique cards sharing a title in one deck (Ghost-Spider's Spider-Man allies) are written with their subtitles.
        string Title(Dictionary<string, int> cards, string code) => c.Definitions[code] is var d && d.Subname.Length > 0 && cards.Keys.Count(k => c.Definitions[k].Name == d.Name) > 1 ? $"{d.Name} ({d.Subname})" : c.Definitions[code].Name;
        string Octgn(string identity, Dictionary<string, int> cards) =>
            "<?xml version=\"1.0\" encoding=\"utf-8\"?><deck game=\"055c536f-adba-4bc2-acbf-9aefb9756046\"><section name=\"Cards\" shared=\"False\">" +
            $"<card qty=\"1\" id=\"{c.Definitions[c.Identities[identity].HeroFace].OctgnId}\">Hero</card>" +
            string.Join("", cards.Select(x => $"<card qty=\"{x.Value}\" id=\"{c.Definitions[x.Key].OctgnId}\">{System.Security.SecurityElement.Escape(c.Definitions[x.Key].Name)}</card>")) + "</section></deck>";
        List<string> Errors(string identity, Dictionary<string, int> cards, string? aspect = null) => DeckRules.Validate(c, identity, aspect, cards).Errors;
        bool Mentions(List<string> errors, string text) => errors.Any(x => x.Contains(text, StringComparison.Ordinal));

        Test("MarvelCDB API JSON, text and OCTGN exports of one decklist import identically", () =>
        {
            var expected = Starter("spider-man");
            foreach (var (file, name) in new[] { ("marvelcdb-31300.json", "Spider-Man Precon (Core Set)"), ("marvelcdb-31300.txt", "Spider-Man Precon (Core Set)"), ("marvelcdb-31300.o8d", "spider-man.o8d") })
            {
                var result = DeckImport.Parse(c, Fixture(file), "spider-man.o8d");
                Check(result.IsValid, file + ": " + string.Join("; ", result.AllErrors));
                var deck = result.Deck!;
                Check(deck.Identity == "spider-man" && deck.Aspect == "justice" && deck.Name == name && deck.Check.Count == 40, file + " identity, aspect, name and size");
                Check(Same(deck.Cards, expected), file + " resolves exactly the Core starter's cards");
            }
        });
        Test("Captain America published precon import matches the offered deck",()=>
        {
            var imported=DeckImport.Parse(c,Fixture("marvelcdb-51373.json"));
            Check(imported.IsValid&&imported.Deck!.Identity=="captain-america"&&Same(imported.Deck.Cards,c.Decks["captain-america-leadership"].Cards),"Published precon round trip");
        });
        Test("Every catalog deck satisfies Appendix I and round-trips through text and OCTGN exports", () =>
        {
            foreach (var deck in c.Decks.Values)
            {
                Check(DeckRules.Validate(c, deck.Identity, deck.Aspect, deck.Cards) is { IsValid: true } check && check.Count==(deck.Identity=="rogue"?41:40) && check.Aspect == deck.Aspect, deck.Id + " is legal");
                foreach (var (label, content) in new[] { ("text", Text(deck.Identity, deck.Cards)), ("octgn", Octgn(deck.Identity, deck.Cards)) })
                {
                    var result = DeckImport.Parse(c, content);
                    Check(result.IsValid && result.Deck!.Identity == deck.Identity && result.Deck.Aspect == deck.Aspect && (label=="octgn"?Same(Canonical(result.Deck.Cards),Canonical(deck.Cards)):Same(ByPack(result.Deck.Cards),ByPack(deck.Cards))), $"{deck.Id} {label}: {string.Join("; ", result.AllErrors)}");
                }
            }
        });
        Test("Card corrections replace MarvelCDB fields the printed cards contradict (content/card-corrections.json)", () =>
        {
            Check(c.Definitions["01153"].Attack == 1, "Concussion Blasters prints +1 ATK");
            Check(c.Definitions["04062a"].Name == "The Infinity Stone", "The Infinity Stone without MarvelCDB's trailing period");
            // The Galaxy's Most Wanted (C8.0): printed modifiers, Collector's unscaled hit points, Nebula's +X acceleration, a name.
            Check(c.Definitions["16149"] is { Scheme: 1, Thwart: 1, Attack: 1 }, "Power Stone prints +1 SCH/THW and +1 ATK");
            Check(c.Definitions["16056"].Attack == 2 && c.Definitions["16064"].Attack == 1 && c.Definitions["16122"].Attack == 3, "Blackjack's Bazooka +2, Drang's Spear +1 and Cloak of Hercules +3 ATK");
            Check(c.Definitions["16109"] is { Scheme: 1, Attack: 1 }, "Universal Weapon prints +1 SCH and +1 ATK");
            Check(!c.Definitions["16080b"].HealthPerHero && !c.Definitions["16081b"].HealthPerHero, "Collector A2 and B2 print ∞ hit points, not per player");
            Check(c.Definitions["16091b"].EscalationThreat == 0 && c.Definitions["16092b"].EscalationThreat == 0, "Nebula's main schemes print +X acceleration, not MarvelCDB's -1");
            Check(c.Definitions["16126"].Name == "Vandarian Power Wand", "Vandarian Power Wand as printed");
            // Drax (C9.0): his pack's encounter cards print boost icons MarvelCDB lacks, and Challenge Accepted a +2 ATK.
            Check(c.Definitions["19025"].Boost == 2 && c.Definitions["19026"].Boost == 2 && c.Definitions["19027"].Boost == 3 && c.Definitions["19029"].Boost == 2, "Drax's nemesis and obligation boost icons");
            Check(c.Definitions["19028"] is { Boost: 1, Attack: 2 }, "Challenge Accepted prints 1 boost icon and +2 ATK");
            // The Mad Titan's Shadow (C10.0): Corvus's Glaive prints +1 ATK.
            Check(c.Definitions["21104"].Attack == 1, "Corvus's Glaive prints +1 ATK");
            // Sinister Motives (C12.0): Mysterio's Illusion attachments print modifiers MarvelCDB lacks.
            Check(c.Definitions["27089"].Attack == 3 && c.Definitions["27090"].Scheme == 1, "Humongous Hallucination prints +3 ATK and Masterful Mirage +1 SCH");
            // Cycle 5 (C13.0): "Bring the War!" prints a When Revealed MarvelCDB has no text for; Cyborg Tech prints +1 ATK.
            Check(c.Definitions["28022"].Text.Contains("discards 1 card they control with a printed [wild] resource"), "\"Bring the War!\" has its When Revealed");
            Check(c.Definitions["29031"].Attack == 1, "Cyborg Tech prints +1 ATK");
            // Mutant Genesis (C14.0): Electromagnetic Blast's magnet counter, and Surprise Attack's back as printed.
            Check(c.Definitions["32153"].Text.Contains("Place 1 magnet counter on the main scheme"), "Electromagnetic Blast places a magnet counter");
            Check(c.Definitions["32174b"].Name == "Reactivate Defenses", "Reactivate Defenses as printed");
            Check(c.Definitions["34028"].Text.Contains("Dark Phoenix") && c.Definitions["34028"].Text.Contains("gains surge"), "Burning Hunger has both printed branches");
            // Rules Reference v1.8, Rogue Hero Pack errata.
            Check(new[] { "38001a", "38007" }.All(id => c.Definitions[id].Text.Contains("Find Touched")), "Find Touched before moving it");
            Check(c.Definitions["38001b"].Text.Contains("Find your Touched upgrade") && c.Definitions["38001b"].Text.Contains("form, find Touched"), "Setup and Withdrawn find Touched");
            Check(c.Definitions["38026"].Text.Contains("The defeating player") && c.Definitions["38026"].Traits.Length == 0, "Mystique's Manipulations uses the defeating player and has no trait");
        });
        Test("MarvelCDB's stale real_traits are not used: the shown traits are kept (scripts/fetch-cards.py)", () =>
        {
            Check(new[] { "01099", "05013", "05025", "12024" }.All(code => c.Definitions[code].Traits.Length == 0), "Charge, Get Behind Me!, Home by Dawn and Team-Building Exercise print no trait");
            Check(c.Definitions["09021"].Traits.Length == 0, "Warning has no Defense trait (RR v1.8 errata)");
        });
        Test("C16.7 MojoMania supports every encounter face without enabling player imports", () =>
        {
            var pack = c.Definitions.Values.Where(d => d.PackCode == "mojo").ToArray();
            Check(pack.Length == 81 && !c.Packs["mojo"].PlayerCards, "MC39 encounter-only snapshot");
            Check(pack.All(d => c.Supported.Contains(d.Id)), "Missing faces: " + string.Join(",", pack.Where(d => !c.Supported.Contains(d.Id)).Select(d => d.Id)));
            Check(c.Definitions["39071"] is { Type: "ally", Aspect: "encounter" }, "Longshot is an encounter ally");
        });
        Test("Every player card of a loaded pack is supported, so deck import can reach it", () =>
        {
            var heroSets = c.SupportedIdentityList.Select(s => c.Definitions[c.Identities[s.Identity].HeroFace].SetCode).ToHashSet();
            // The basic cards in a leader set belong to competitive play, outside the cooperative deck pool.
            var leaders = c.Definitions.Values.Where(d => d.Type == "leader").Select(d => d.SetCode).ToHashSet();
            var competitive = c.Definitions.Values.Where(d => d.Aspect == "basic" && leaders.Contains(d.SetCode)).ToList();
            Check(competitive.Count == 24 && competitive.All(d => !c.Supported.Contains(d.Id)),
                "All twenty-four leader basics must stay out of cooperative decks");
            var otherHeroSets = c.Definitions.Values.Where(d => d.Type == "hero" && !heroSets.Contains(d.SetCode)).Select(d => d.SetCode).ToHashSet();
            var player = c.Definitions.Values.Where(d => d.Type is not ("hero" or "alter_ego") && c.Packs[d.PackCode].PlayerCards && !otherHeroSets.Contains(d.SetCode) && (d.Aspect == "basic" || DeckRules.Aspects.Contains(d.Aspect) || d.Aspect == "hero" && heroSets.Contains(d.SetCode))).ToList();
            var missing = player.Except(competitive).Where(d => !c.Supported.Contains(d.Id)).Select(d => d.Id + " " + d.Name).ToList();
            Check(player.Count > 0 && missing.Count == 0, "Unreachable player cards: " + string.Join(", ", missing));
        });
        Test("Encounter-only packs allow only Linked allies in play and refuse them in deck import (C6.0); a hero set's aspect cards stay with that hero (C6.6)", () =>
        {
            var encounterOnly = c.Packs.Values.Where(p => !p.PlayerCards).Select(p => p.Code).ToHashSet();
            var cards = c.Definitions.Values.Where(d => encounterOnly.Contains(d.PackCode) && (d.Aspect == "basic" || DeckRules.Aspects.Contains(d.Aspect))).ToList();
            var linked = cards.Where(d => c.Supported.Contains(d.Id)).ToList();
            Check(linked.Select(d => d.Id).ToHashSet().SetEquals(["55063","55064","55065","55066"]),
                "Only the four Trickster Magic allies can enter play from encounter-only packs");
            foreach (var ally in linked)
            {
                var imported = new Dictionary<string, int>(c.Decks["hulk-aggression"].Cards) { [ally.Id] = 1 };
                Check(DeckRules.Validate(c, "hulk", "aggression", imported).Errors.Any(error => error.Contains(ally.Name + " is linked")),
                    "Deck import must reject " + ally.Name);
            }
            // The Rise of Red Skull's player cards unlocked with Hawkeye (C6.6); Spider-Woman's aspect events wait for her.
            var venom = c.Definitions["04035"];
            Check(!c.Supported.Contains(venom.Id) || c.Setups.Any(s => s.Identity == "spider-woman"), "Venom Blast waits for Spider-Woman");
            var deck = new Dictionary<string, int>(c.Decks["hulk-aggression"].Cards) { ["04035"] = 1 };
            Check(DeckRules.Validate(c, "hulk", "aggression", deck).Errors.Any(e => e.Contains("Venom Blast (04035)")), "Import refuses another hero's signature card");
            // Cycle 2 (C7.0): the hero packs load encounter-only until their hero steps (Ant-Man C7.3, Wasp C7.4, Quicksilver C7.5, Scarlet Witch C7.6).
            // Every Cycle 2 hero pack is playable since C7.6; only the scenario pack stays encounter-only.
            // The Galaxy's Most Wanted's player cards unlocked with Groot (C8.6); Rocket Raccoon's signature cards stay his (C8.7).
            // The cycle 3 hero packs load encounter-only until their steps: Star-Lord's since C9.1, Gamora's since C9.2, Drax's since C9.3, Venom's since C9.4.
            // The Mad Titan's Shadow loaded encounter-only until its first hero step (C10.6, Spectrum).
            // The cycle 4 packs load encounter-only until their steps: Nebula's since C11.1, War Machine's since C11.2, Valkyrie's
            // since C11.5, Vision's since C11.6.
            // Sinister Motives loaded encounter-only until its first hero step (C12.6, Ghost-Spider).
            // The cycle 5 hero packs loaded encounter-only until their steps: Nova's since C13.1, Ironheart's since C13.2,
            // Spider-Ham's since C13.3, SP//dr's since C13.4.
            // Mutant Genesis loaded encounter-only until its first hero step (C14.6, Colossus).
            // Civil War (C24.0) loads encounter-only until its first hero step (C24.2, Hulkling).
            Check(encounterOnly.SetEquals(["toafk", "hood", "mojo", "tt", "synthezoid"]), "Encounter-only packs: " + string.Join(", ", encounterOnly));
            // SP//dr's Peni Parker is hidden from MarvelCDB's pack list on both faces; fetch-cards takes her from the full list.
            Check(c.Definitions["31002a"] is { Name: "Peni Parker", Type: "alter_ego" } && c.Definitions["31002b"] is { Name: "SP//dr", Type: "upgrade" }, "Peni Parker and her SP//dr upgrade side are pinned");
            // Vision's mass form: MarvelCDB lists one row (26002) with the Dense side in its back fields; fetch-cards adds both faces.
            Check(c.Definitions["26002a"].Name == "Intangible" && c.Definitions["26002b"].Name == "Dense" && c.Definitions["26002b"].Text.Contains("+2 ATK"), "Vision's mass form faces: Intangible and Dense");
            var swarm = new Dictionary<string, int>(c.Decks["hulk-aggression"].Cards) { ["12020"] = 1 };
            Check(DeckRules.Validate(c, "hulk", "aggression", swarm).Errors.Any(e => e.Contains("Swarm Tactics needs a Ant-Man or Wasp identity")), "Swarm Tactics is refused for Hulk (Team-Up)");
            var pistol = new Dictionary<string, int>(c.Decks["hulk-aggression"].Cards) { ["16038"] = 1 };
            Check(DeckRules.Validate(c, "hulk", "aggression", pistol).Errors.Any(e => e.Contains("Rocket's Pistol (16038)")), "Import refuses Rocket Raccoon's signature Rocket's Pistol for Hulk");
        });
        Test("Setups computed from their index are the listed setups in order; FirstSetup finds the first match (C14.0)", () =>
        {
            var n = 0; var same = true;
            foreach (var s in c.Setups) { same &= c.Setups[n] == s && ReferenceEquals(c.Setups[n].Modules, s.Modules); n++; }
            Check(same && n == c.Setups.Count, $"{n} enumerated, {c.Setups.Count} counted, each the same by index");
            Check(c.Setups[0] == c.Setups.First() && c.Setups[^1] == c.Setups.Last(), "First and last");
            var threw = false; try { _ = c.Setups[c.Setups.Count]; } catch (ArgumentOutOfRangeException) { threw = true; }
            Check(threw, "An index past the end throws");
            Check(c.FirstSetup((i, _) => i == "ironheart", "venom-goblin", d => d == "expert") == c.Setups.First(x => x.Identity == "ironheart" && x.Scenario == "venom-goblin" && x.Difficulty == "expert"), "FirstSetup by identity, scenario and difficulty");
            Check(c.FirstSetup((i, _) => i == "spdr") == c.Setups.First(x => x.Identity == "spdr"), "FirstSetup by identity alone");
            Check(c.FirstSetup((i, _) => i == "spdr", "no-such-scenario") is null, "No match");
        });
        Test("A scenario can be played without a modular set (C5 prep for The Wrecking Crew)", () =>
        {
            var with = c.Setups.First(s => s.Identity == "spider-man" && s.Scenario == "rhino" && s.Difficulty == "standard");
            var none = with with { Modules = [] };
            var sets = c.Recipes(none).Encounter.Keys.Select(k => c.Definitions[k].SetCode).ToHashSet();
            Check(!sets.Overlaps(c.Setups.SelectMany(s => s.Modules)) && sets.Contains("rhino") && sets.Contains("standard"), "Only scenario, difficulty and obligation cards");
            Check(Kit.Name(none).EndsWith("/rhino/standard/none", StringComparison.Ordinal), "Named 'none', like tools/Observe/setups.mjs");
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            var failed = Enumerable.Range(1, 5).Select(seed => fuzzer.Play(none, (uint)seed, coverage)).Where(r => !r.Passed).Select(r => r.Failure).ToList();
            Check(failed.Count == 0, string.Join("; ", failed));
        });
        Test("A module count offers every distinct combination from the pool without the scenario's own sets, its default first (C6.0)", () =>
        {
            var copy = Directory.CreateTempSubdirectory("mc-modules-").FullName;
            try
            {
                foreach (var file in Directory.GetFiles(Path.Combine(root, "content"), "*", SearchOption.AllDirectories))
                {
                    var target = Path.Combine(copy, Path.GetRelativePath(root, file));
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!); File.Copy(file, target);
                }
                // Rhino takes any two sets; its own set in the pool is excluded; its default is reordered.
                var supported = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(copy, "content/supported.json")))!;
                supported["modularSets"]!.AsArray().Add("rhino");
                foreach (var sc in supported["scenarios"]!.AsArray()) if ((string?)sc!["scenario"] == "rhino") sc["moduleCount"] = 2;
                File.WriteAllText(Path.Combine(copy, "content/supported.json"), supported.ToJsonString());
                var scenarios = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(copy, "content/scenarios.json")))!;
                foreach (var sc in scenarios["scenarios"]!.AsArray()) if ((string?)sc!["id"] == "rhino") sc["defaultModules"] = new System.Text.Json.Nodes.JsonArray("masters_of_evil", "bomb_scare");
                File.WriteAllText(Path.Combine(copy, "content/scenarios.json"), scenarios.ToJsonString());
                var modified = new Catalog(copy);
                var choices = modified.ScenarioModules["rhino"];
                var pool = c.ModularSets.Count;
                Check(choices.Count == pool * (pool - 1) / 2 && choices.All(m => m.Count == 2 && m.Distinct().Count() == 2 && !m.Contains("rhino")), "Every pair of distinct pool sets, never Rhino's own set");
                Check(choices.Select(m => string.Join("+", m.Order(StringComparer.Ordinal))).Distinct().Count() == choices.Count, "Each combination once");
                Check(choices[0].Order(StringComparer.Ordinal).SequenceEqual(["bomb_scare", "masters_of_evil"]), "The default combination is offered first");
                Check(modified.Setups.Count(s => s.Scenario == "rhino") == choices.Count * c.Setups.Count(s => s.Scenario == "rhino") / c.ScenarioModules["rhino"].Count, "Setups multiply by the combinations");
                Check(modified.ScenarioModules["klaw"].SequenceEqual(c.ScenarioModules["klaw"].Append(["rhino"]), new ListComparer()), "Other scenarios keep their one-set choices, plus the added pool set last");
                Check(c.ScenarioModules["wrecking-crew"] is [[]], "A count of zero is one choice without modular sets");
            }
            finally { Directory.Delete(copy, true); }
        });
        Test("Precon deck IDs and legacy aliases are unique and outside other deck ID ranges", () =>
        {
            var ids = c.Decks.Values.SelectMany(d => (d.LegacyDeckIds ?? []).Prepend(d.MarvelCdbDeckId)).ToList();
            Check(ids.Distinct().Count() == ids.Count, "Duplicate precon deck IDs");
            Check(ids.All(id => id is > 0 and < 500_000_000), "Precon IDs use the MarvelCDB decklist range");
            Check(c.Decks.Values.All(d => d.Answers(d.MarvelCdbDeckId) && (d.LegacyDeckIds ?? []).All(x => d.Answers(x))), "Every ID resolves to its deck");
        });
        Test("Same-title identity variants are normalized to their printed quantities", () =>
        {
            // The text export can only say "5x Wakanda Forever!"; four codes share that title.
            var deck = Starter("black-panther");
            var lumped = new Dictionary<string, int>(deck.Where(x => !x.Key.StartsWith("01043", StringComparison.Ordinal))) { ["01043a"] = 5 };
            var result = DeckImport.Parse(c, $$"""{"name":"BP","hero_code":"01040a","slots":{{System.Text.Json.JsonSerializer.Serialize(lumped)}},"meta":"{\"aspect\":\"protection\"}"}""");
            Check(result.IsValid && Same(result.Deck!.Cards, deck), "Variant codes restored: " + string.Join("; ", result.AllErrors));
            Check(Mentions(Errors("black-panther", lumped.Where(x => x.Key != "01043a").ToDictionary(), "protection"), "exactly 5x Wakanda Forever!"), "Missing variants reported by title");
        });
        Test("Appendix I violations are each reported", () =>
        {
            var deck = Starter("spider-man");
            var missing = new Dictionary<string, int>(deck); missing.Remove("01006");
            Check(Mentions(Errors("spider-man", missing), "exactly 1x Aunt May") && Mentions(Errors("spider-man", missing), "40 to 50 cards (found 39)"), "Missing signature and size");
            var extra = new Dictionary<string, int>(deck) { ["01065"] = 4 };
            Check(Mentions(Errors("spider-man", extra), "At most 3x"), "Copy limit by title");
            var energy = new Dictionary<string, int>(deck) { ["01088"] = 2 };
            Check(Mentions(Errors("spider-man", energy), "At most 1x Energy"), "Max 1 per deck");
            var mixed = new Dictionary<string, int>(deck) { ["01053"] = 1 };
            Check(Mentions(Errors("spider-man", mixed), "exactly one aspect; found aggression, justice"), "Two aspects");
            Check(Mentions(Errors("spider-man", deck, "aggression"), "The deck is aggression but includes justice cards"), "Chosen aspect conflicts");
            var unique = new Dictionary<string, int>(deck) { ["01083"] = 2 };
            Check(Mentions(Errors("spider-man", unique), "Mockingbird is unique"), "Unique twice");
            var foreign = new Dictionary<string, int>(deck) { ["01041"] = 1 };
            Check(Mentions(Errors("spider-man", foreign), "Shuri (01041) cannot be included in a Spider-Man deck"), "Another hero's signature card");
            var encounter = new Dictionary<string, int>(deck) { ["01100"] = 1 };
            Check(Mentions(Errors("spider-man", encounter), "cannot be included"), "Encounter card");
            var unknown = new Dictionary<string, int>(deck) { ["99999"] = 1, ["01088"] = 0 };
            Check(Mentions(Errors("spider-man", unknown), "Unknown card 99999") && Mentions(Errors("spider-man", unknown), "quantity 0"), "Unknown code and zero quantity");
            var large = new Dictionary<string, int>(deck) { ["01063"] = 3, ["01064"] = 3, ["01060"] = 3, ["01061"] = 3, ["01065"] = 3 };
            Check(DeckRules.Validate(c, "spider-man", null, large) is { IsValid: true, Count: 45 }, "Up to 50 cards is legal");
            var basicOnly = deck.Where(x => c.Definitions[x.Key].Aspect != "justice").ToDictionary();
            Check(DeckRules.Validate(c, "spider-man", null, basicOnly) is { Aspect: "", Warnings.Count: 1 }, "No aspect cards warns rather than guessing an aspect");
        });
        Test("Malformed, foreign and unsafe imports fail with a reason", () =>
        {
            bool Fails(string content, string reason) => DeckImport.Parse(c, content) is var r && !r.IsValid && r.AllErrors.Any(x => x.Contains(reason, StringComparison.Ordinal));
            Check(Fails("{not json", "not valid MarvelCDB JSON") && Fails("{\"slots\":{}}", "hero_code"), "Broken JSON");
            Check(Fails("{\"hero_code\":\"99001a\",\"slots\":{}}", "Hero 99001a is not supported"), "Unsupported hero");
            Check(Fails("{\"hero_code\":\"01001a\",\"slots\":{},\"meta\":\"{\\\"aspect\\\":\\\"justice\\\",\\\"aspect2\\\":\\\"aggression\\\"}\"}", "has one aspect"), "A second aspect for a one-aspect hero (Q3.6: two-aspect identities import theirs)");
            Check(Fails("Deck\n\nMoon Knight\nPacks: Moon Knight\n\n1x Moon Knight (Moon Knight)", "Hero Moon Knight is not supported"), "Unsupported text hero");
            var text = Text("spider-man", Starter("spider-man")) + "\n1x Moon Knight (Moon Knight)";
            Check(Fails(text, "Unknown card: Moon Knight (Moon Knight)"), "Unknown text pack names the card and pack");
            Check(Fails("Just some notes", "Not a MarvelCDB text deck"), "Plain text");
            Check(Fails("<deck><section>", "not a valid OCTGN"), "Broken XML");
            Check(Fails("<?xml version=\"1.0\"?><!DOCTYPE d [<!ENTITY x SYSTEM \"file:///etc/passwd\">]><deck><card qty=\"1\" id=\"x\">&x;</card></deck>", "not a valid OCTGN"), "DTDs and external entities are refused");
            Check(Fails(new string(' ', DeckImport.MaximumBytes + 1), "too large"), "Size limit");
        });
        Test("Imported 50-card decks with maximum copies play to a result for every hero (fuzz)", () =>
        {
            // Starters hold at most two copies of most cards; imports may hold three and 50 cards.
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage(); var failures = new List<string>();
            foreach (var deck in c.Decks.Values.Where(d => c.FirstSetup((identity, _) => identity == d.Identity)!.Deck == d.Id)) // each printed starter
            {
                var cards = new Dictionary<string, int>(deck.Cards); var signature = DeckRules.Signature(c, deck.Identity);
                // Permanent cards (Spectrum's energy forms) do not count toward the deck size.
                int Size() => cards.Where(p => !c.Definitions[p.Key].Permanent).Sum(p => p.Value);
                // Adam Warlock (four aspects): one copy of each card, the aspects kept equal; new titles two per aspect, then basics.
                if (c.Identities[deck.Identity].AspectCount == 4)
                {
                    bool New(CardDefinition d) => c.Supported.Contains(d.Id) && !d.Unique && !cards.Keys.Any(code => c.Definitions[code].Name == d.Name);
                    foreach (var aspect in DeckRules.Aspects.Where(a => deck.Cards.Keys.Any(code => c.Definitions[code].Aspect == a))) foreach (var d in c.Definitions.Values.Where(d => d.Aspect == aspect && New(d)).OrderBy(d => d.Id, StringComparer.Ordinal).Take(2).ToList()) cards[d.Id] = 1;
                    foreach (var d in c.Definitions.Values.Where(d => d.Aspect == "basic" && New(d)).OrderBy(d => d.Id, StringComparer.Ordinal).Take(DeckRules.MaximumSize - Size()).ToList()) cards[d.Id] = 1;
                }
                else
                foreach (var code in cards.Keys.Where(k => !signature.ContainsKey(k)).Order(StringComparer.Ordinal).ToList())
                    while (Size() < DeckRules.MaximumSize && cards[code] < c.Definitions[code].DeckLimit) cards[code]++;
                // Some later precons already maximize their non-unique cards. Fill remaining
                // slots with legal cards of the same aspect instead of assuming duplicates suffice.
                foreach(var d in c.Definitions.Values.Where(d=>d.Aspect==deck.Aspect||d.Aspect=="basic").OrderBy(d=>d.Id,StringComparer.Ordinal))
                {
                    if(Size()==50)break;
                    if(cards.Keys.Any(code=>c.Definitions[code].Name==d.Name))continue;
                    cards[d.Id]=Math.Min(d.Unique?1:d.DeckLimit,50-Size());
                    if(!DeckRules.Validate(c,deck.Identity,deck.Aspect,cards).IsValid)cards.Remove(d.Id);
                }
                Check(DeckRules.Validate(c, deck.Identity, deck.Aspect, cards) is { IsValid: true, Count: 50 }, deck.Identity + " stress deck is legal and full");
                var setup = c.FirstSetup((identity, _) => identity == deck.Identity, "klaw", difficulty => difficulty == "standard")! with { Deck = "2000000100", DeckList = new("Stress", deck.Aspect, cards, "test") };
                foreach (var seed in Enumerable.Range(1, 10).Select(x => (uint)x))
                    if (fuzzer.Play(setup, seed, coverage) is { Passed: false } r) failures.Add($"{deck.Identity} seed {seed}: {r.Failure}");
            }
            Check(failures.Count == 0, string.Join("; ", failures));
        });
        Test("An imported deck plays, survives checkpoints and is revalidated on restore", () =>
        {
            var imported = DeckImport.Parse(c, Text("iron-man", Starter("iron-man"))).Deck!;
            var setup = new GameSetup("iron-man", "2000000001", "rhino", "standard", ["bomb_scare"], new("Imported", imported.Aspect, imported.Cards, "text"));
            var s = e.Create("imported", 7, setup: setup);
            var dealt = s.Cards.Values.Where(x => x.OwnerId == s.Player.Id && x.Id != s.Player.IdentityId).GroupBy(x => x.DefinitionId).ToDictionary(g => g.Key, g => g.Count());
            Check(Same(dealt, imported.Cards), "Game uses the imported cards");
            var json = e.Checkpoint(s);
            Check(e.Checkpoint(e.Restore(json)) == json, "Imported setup round-trips");
            var tampered = json.Replace("\"01031\":3", "\"01031\":4", StringComparison.Ordinal);
            var tamperedOk = true; try { e.Restore(tampered); } catch (InvalidDataException) { tamperedOk = false; }
            Check(tampered != json && !tamperedOk, "A deck list edited into an illegal deck is refused");
        });
    }
}

sealed class ListComparer : IEqualityComparer<List<string>>
{
    public bool Equals(List<string>? x, List<string>? y) => x is not null && y is not null && x.SequenceEqual(y);
    public int GetHashCode(List<string> obj) => string.Join("+", obj).GetHashCode();
}
