using MarvelChampions.Local.Engine;

// Guards for the card-registry architecture (docs/architecture.md, D031).
static class RefactorChecks
{
    // Supported definitions whose printed text is handled outside a card script, and where.
    static readonly Dictionary<string, string> Unscripted = new()
    {
        ["56020"] = "Energy: DeckRules enforces one copy per deck",
        ["56021"] = "Genius: DeckRules enforces one copy per deck",
        ["56022"] = "Strength: DeckRules enforces one copy per deck",
        ["56142b"] = "CivilWarLeader.ActivationAttackBonus reads the active Secret Avengers scheme",
        ["57006b"] = "CivilWarLeader.ActivationAttackBonus reads the active Mighty Avengers scheme",
        ["45005"] = "Bishop.cs offers the Uniform response after Energy Absorption",
        ["45022"] = "DeckRules enforces one copy per deck",
        ["45023"] = "DeckRules enforces one copy per deck",
        ["45024"] = "DeckRules enforces one copy per deck",
        ["52025"] = "DeckRules enforces one Energy per deck",
        ["52026"] = "DeckRules enforces one Genius per deck",
        ["52027"] = "DeckRules enforces one Strength per deck",
        ["53025"] = "DeckRules enforces one Energy per deck",
        ["53026"] = "DeckRules enforces one Genius per deck",
        ["53027"] = "DeckRules enforces one Strength per deck",
        ["54031"] = "Printed Guard enforced by EnemyTargets",
        ["54024"] = "DeckRules enforces one Energy per deck",
        ["54025"] = "DeckRules enforces one Genius per deck",
        ["54026"] = "DeckRules enforces one Strength per deck",
        ["51027"] = "DeckRules enforces one Energy per deck",
        ["51028"] = "DeckRules enforces one Genius per deck",
        ["51029"] = "DeckRules enforces one Strength per deck",
        ["50025"] = "DeckRules enforces one Energy per deck",
        ["50026"] = "DeckRules enforces one Genius per deck",
        ["50027"] = "DeckRules enforces one Strength per deck",
        ["50072"] = "Quickstrike and Widow.InterruptIncomingAttack",
        ["50073"] = "Guard and Widow.InterruptIncomingAttack",
        ["50074"] = "Hinder and Widow.InterruptIncomingAttack",
        ["50089a"] = "Embassy.MainSchemeRevealed resolves extraction on entry",
        ["48023"] = "DeckRules enforces one Energy per deck",
        ["48024"] = "DeckRules enforces one Genius per deck",
        ["48025"] = "DeckRules enforces one Strength per deck",
        ["49024"] = "DeckRules enforces one Energy per deck",
        ["49025"] = "DeckRules enforces one Genius per deck",
        ["49026"] = "DeckRules enforces one Strength per deck",
        ["45030b"] = "Magik.cs handles the Spell interrupt on the new hero face",
        ["45121b"] = "EncounterLoop resolves the last main scheme as a loss",
        ["45148a"] = "EnSabahNur.cs resolves the reveal on entry to 45148b",
        ["45166a"] = "Campaign.cs sets up the mission and MissionTeam.cs resolves attempts",
        ["45166b"] = "MissionTeam.cs resolves the reverse face in Finish and Outcome",
        ["45167a"] = "Campaign.cs sets up the mission and MissionTeam.cs resolves attempts",
        ["45167b"] = "MissionTeam.cs resolves the reverse face in Finish and Outcome",
        ["45168a"] = "Campaign.cs sets up the mission and MissionTeam.cs resolves attempts",
        ["45168b"] = "MissionTeam.cs resolves the reverse face in Finish and Outcome",
        ["45169a"] = "Campaign.cs sets up the mission and MissionTeam.cs resolves attempts",
        ["45169b"] = "MissionTeam.cs resolves the reverse face in Finish and Outcome",
        ["45170a"] = "Campaign.cs sets up the mission and MissionTeam.cs resolves attempts",
        ["45170b"] = "MissionTeam.cs resolves the reverse face in Finish and Outcome",
        ["45179a"] = "MissionTeam.cs resolves the overseer in Begin, Assign and damage allocation",
        ["45180a"] = "MissionTeam.cs resolves the overseer in Begin, Assign and damage allocation",
        ["45181a"] = "MissionTeam.cs resolves the overseer in Begin, Assign and damage allocation",
        ["45182a"] = "MissionTeam.cs resolves the overseer in Begin, Assign and damage allocation",
        ["45183a"] = "MissionTeam.cs resolves the overseer in Begin, Assign and damage allocation",
        ["21100a"] = "Avengers Tower: TowerDefense.cs tracks damage, permits duplicate Towers and flips the stronghold",
        ["27116b"] = "Skies Over New York: MainSchemes.cs and EncounterLoop.cs route threat and the glider counter",
        ["34025"]="Energy", ["34026"]="Genius", ["34027"]="Strength",
        ["35024"]="Energy", ["35025"]="Genius", ["35026"]="Strength",
        ["36027"]="Energy", ["36028"]="Genius", ["36029"]="Strength",
        ["37022"]="Energy", ["37023"]="Genius", ["37024"]="Strength",
        ["38021"]="Energy", ["38022"]="Genius", ["38023"]="Strength",
        ["40061"]="Energy", ["40062"]="Genius", ["40063"]="Strength",
        ["43022"]="Energy: deckbuilding limit only", ["43023"]="Genius: deckbuilding limit only", ["43024"]="Strength: deckbuilding limit only",
        ["33013"] = "Rockslide: printed Retaliate 1",
        ["33024"] = "Energy: deckbuilding limit only", ["33025"] = "Genius: deckbuilding limit only", ["33026"] = "Strength: deckbuilding limit only",
        ["01088"] = "Energy: deckbuilding limit only", ["01089"] = "Genius: deckbuilding limit only", ["01090"] = "Strength: deckbuilding limit only",
        ["21023"] = "Energy: deckbuilding limit only", ["21024"] = "Genius: deckbuilding limit only", ["21025"] = "Strength: deckbuilding limit only",
        ["22024"] = "Energy (Nebula reprint): deckbuilding limit only", ["22025"] = "Genius (Nebula reprint): deckbuilding limit only", ["22026"] = "Strength (Nebula reprint): deckbuilding limit only",
        ["23025"] = "Energy (War Machine reprint): deckbuilding limit only", ["23026"] = "Genius (War Machine reprint): deckbuilding limit only", ["23027"] = "Strength (War Machine reprint): deckbuilding limit only",
        ["21059"] = "Charlie-27: keywords only (Retaliate 1, Toughness)",
        ["21193"] = "Volstagg: keywords only (Retaliate 1, Toughness)",
        ["12021"] = "Energy (Ant-Man reprint): deckbuilding limit only", ["12022"] = "Genius (Ant-Man reprint): deckbuilding limit only", ["12023"] = "Strength (Ant-Man reprint): deckbuilding limit only",
        ["13021"] = "Energy (Wasp reprint): deckbuilding limit only", ["13022"] = "Genius (Wasp reprint): deckbuilding limit only", ["13023"] = "Strength (Wasp reprint): deckbuilding limit only",
        ["14019"] = "Energy (Quicksilver reprint): deckbuilding limit only", ["14020"] = "Genius (Quicksilver reprint): deckbuilding limit only", ["14021"] = "Strength (Quicksilver reprint): deckbuilding limit only",
        ["15020"] = "Energy (Scarlet Witch reprint): deckbuilding limit only", ["15021"] = "Genius (Scarlet Witch reprint): deckbuilding limit only", ["15022"] = "Strength (Scarlet Witch reprint): deckbuilding limit only",
        ["16021"] = "Energy (Groot reprint): deckbuilding limit only", ["16022"] = "Genius (Groot reprint): deckbuilding limit only", ["16023"] = "Strength (Groot reprint): deckbuilding limit only",
        ["16049"] = "Energy (Rocket Raccoon reprint): deckbuilding limit only", ["16050"] = "Genius (Rocket Raccoon reprint): deckbuilding limit only", ["16051"] = "Strength (Rocket Raccoon reprint): deckbuilding limit only",
        ["18021"] = "Energy (Gamora reprint): deckbuilding limit only", ["18022"] = "Genius (Gamora reprint): deckbuilding limit only", ["18023"] = "Strength (Gamora reprint): deckbuilding limit only",
        ["19022"] = "Energy (Drax reprint): deckbuilding limit only", ["19023"] = "Genius (Drax reprint): deckbuilding limit only", ["19024"] = "Strength (Drax reprint): deckbuilding limit only",
        ["20017"] = "Energy (Venom reprint): deckbuilding limit only", ["20018"] = "Genius (Venom reprint): deckbuilding limit only", ["20019"] = "Strength (Venom reprint): deckbuilding limit only",
        ["19027"] = "Yotat the Destroyer: Guard and Retaliate keywords in core",
        ["01101"] = "Hydra Mercenary: Guard keyword in core targeting",
        ["16055"] = "Blackjack O'Hare: Quickstrike and Villainous keywords in core activation",
        ["17025"] = "Budding Crime Syndicate: Hinder keyword in core",
        ["16182a"] = "Kree Supremacy (A): Hinder and Victory keywords in core", ["16182b"] = "Kree Supremacy (B): Hinder and Victory keywords in core",
        ["16186"] = "Headhunter's Henchman: Surge and Patrol keywords in core", ["16187"] = "Fugitive Recovery: Surge and Hinder keywords in core",
        ["08028"] = "Hydra Mercenary (Black Widow nemesis set): Guard keyword in core targeting",
        ["01102"] = "Sandman: Toughness keyword applied as it enters play",
        ["24041"] = "Armored Guard: Guard and Toughness keywords in core", ["24067"] = "Piledriver (Wrecking Crew modular): Retaliate and Villainous keywords in core",
        ["01108"] = "Crowd Control: crisis icon in core scheme targeting",
        ["01097a"] = "The Break-In! 1A: setup text; scenario script",
        ["01097b"] = "The Break-In! 1B: stage completion loss in core threat placement",
        ["01117b"] = "Secret Rendezvous 2B: stage completion loss in core threat placement",
        ["21074a"] = "Attack on Knowhere 1A: contents only, read from content/scenarios.json",
        ["21075b"] = "The Power Stone 2B: stage completion loss in core threat placement",
        ["21099a"] = "The Armies of Thanos 2A: resolved by Under Siege 1A's setup (two main schemes at once)",
        ["21114a"] = "The Infinity Stones 1A: its contents text only (the setup is the scenario's and the Infinity Gauntlet's)",
        ["21115a"] = "Balance the Scales 2A: stage completion loss in core threat placement",
        ["01120"] = "Armored Guard: Guard in core targeting, Toughness applied as it enters play",
        ["01040a"] = "Black Panther: Retaliate keyword after enemy attacks",
        ["01076"] = "Luke Cage: Toughness on entry",
        ["01172"] = "Whiplash: Retaliate keyword in core attack resolution",
    };

    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests, string root)
    {
        void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
        tests.Add(("Refactor keyword parser reads keyword lines, values and limits but not ability text", () =>
        {
            string Show(PrintedRules r) => string.Join(",", r.Keywords.Select(k => k.Kind + (k.Value > 0 ? " " + k.Value : "") + (k.Detail is null ? "" : ":" + k.Detail))) + $"|max{r.MaxPerPlayer}|hero{r.HeroFormOnly}";
            var cases = new Dictionary<string, string>
            {
                ["Guard. <i>(While this minion is engaged with you, you cannot attack the villain.)</i>"] = "Guard|max0|heroFalse",
                ["Uses (3 web counters). <i>(Enters play with 3 counters.)</i>\n<b>Hero Resource</b>: Exhaust this."] = "Uses 3:web|max0|heroFalse",
                ["Retaliate 1. Piercing.\nIncite 2."] = "Retaliate 1,Piercing,Incite 2|max0|heroFalse",
                ["Linked (Hydra Soldier). Victory 1. Team-Up (Spider-Man and Ms. Marvel)."] = "Linked:Hydra Soldier,Victory 1,TeamUp:Spider-Man and Ms. Marvel|max0|heroFalse",
                ["Max 1 per player.\n<b>Action</b>: Exhaust Avengers Mansion → draw 1 card."] = "|max1|heroFalse",
                ["Hero form only. Attach to an enemy. Max 1 per enemy.\n<b>Forced Interrupt</b>: ..."] = "|max0|heroTrue",
                ["Attach to Rhino.\n[star] <b>Forced Interrupt</b>: When Rhino attacks, the attack gains overkill."] = "|max0|heroFalse",
                ["<b>When Revealed</b>: This card gains surge."] = "|max0|heroFalse",
                ["Surge."] = "Surge|max0|heroFalse",
                ["Incite 1. (When this card is revealed, place 1 threat on the main scheme.)"] = "Incite 1|max0|heroFalse",
            };
            foreach (var (text, expected) in cases)
            {
                var actual = Show(KeywordParser.Parse(text));
                Check(actual == expected, $"Parse({text}) = {actual}, expected {expected}");
            }
            return Task.CompletedTask;
        }));
        tests.Add(("Refactor every keyword is a Rules Reference glossary term", () =>
        {
            var glossaryPath = Path.Combine(root, "docs/rules/rules-reference-v1.8.glossary.json");
            if (!File.Exists(glossaryPath)) return Task.CompletedTask;
            using var glossary = System.Text.Json.JsonDocument.Parse(File.ReadAllText(glossaryPath));
            var terms = glossary.RootElement.GetProperty("entries").EnumerateArray().Select(x => x.GetProperty("term").GetString()!.Replace("-", "").Replace(" ", "")).ToList();
            var missing = Enum.GetValues<Keyword>().Where(k => !terms.Any(t => t.StartsWith(k.ToString().ToUpperInvariant(), StringComparison.Ordinal))).ToList();
            Check(missing.Count == 0, "Keywords missing from the glossary: " + string.Join(", ", missing));
            return Task.CompletedTask;
        }));
        tests.Add(("Refactor supported cards expose printed keywords, limits and hero-form restrictions", () =>
        {
            string K(string id) => string.Join(",", e.Catalog.Definitions[id].Rules.Keywords.Select(k => k.Kind + (k.Detail is null ? "" : ":" + k.Detail + k.Value)));
            Check(K("01101") == "Guard" && K("01102") == "Toughness" && K("01167") == "Quickstrike", "Minion keywords");
            Check(K("01008") == "Uses:web3" && K("01064") == "Uses:snoop3" && K("01099") == "", "Uses counters or ability text misread");
            Check(new[] { "01063", "01065", "01091", "01092" }.All(id => e.Catalog.Definitions[id].Rules.MaxPerPlayer == 1), "Max 1 per player");
            Check(e.Catalog.Definitions["01009"].Rules.HeroFormOnly, "Webbed Up hero form only");
            return Task.CompletedTask;
        }));
        tests.Add(("Refactor data-driven setup reproduces the frozen manifest and refuses schema-5 checkpoints", () =>
        {
            using var manifest = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "content/mvp-manifest.json")));
            Dictionary<string, int> Recipe(System.Text.Json.JsonElement x) => x.EnumerateArray().ToDictionary(c => c.GetProperty("definitionId").GetString()!, c => c.GetProperty("quantity").GetInt32());
            var m = manifest.RootElement; var (player, encounter, nemesis) = e.Catalog.Recipes(GameSetup.Default);
            bool Same(Dictionary<string, int> a, Dictionary<string, int> b) => a.Count == b.Count && a.All(p => b.GetValueOrDefault(p.Key) == p.Value);
            Check(Same(player, Recipe(m.GetProperty("player").GetProperty("initialDeck"))), "Player deck differs from the manifest");
            Check(Same(encounter, Recipe(m.GetProperty("scenario").GetProperty("initialEncounterDeck"))), "Encounter deck differs from the manifest");
            Check(Same(nemesis, Recipe(m.GetProperty("scenario").GetProperty("setAside"))), "Nemesis set differs from the manifest");
            var s = e.Create("setup", 5);
            Check(s.Cards[s.Villain.CardId].DefinitionId == "01094" && s.Cards[s.MainScheme.CardId].DefinitionId == "01097b" && s.Cards[s.Player.IdentityId].DefinitionId == "01001b", "Setup cards");
            Check(s.Player.MaxHealth == 10 && s.Villain.MaxHealth == 14 && s.MainScheme.Limit == 7 && s.Zones[Zone.Hand].Count == 6, "Setup values");
            var old = System.Text.Json.Nodes.JsonNode.Parse(e.Checkpoint(s))!; old["SchemaVersion"] = 5;
            try { e.Restore(old.ToJsonString()); throw new Exception("Schema-5 checkpoint accepted"); } catch (InvalidDataException) { }
            return Task.CompletedTask;
        }));
        tests.Add(("Refactor pinned MarvelCDB snapshot matches the frozen MVP card evidence; every supported card has art", () =>
        {
            using var manifest = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "content/mvp-manifest.json")));
            var frozen = manifest.RootElement.GetProperty("definitions").EnumerateArray().Select(x => x.GetProperty("definitionId").GetString()!).ToHashSet();
            Check(frozen.IsSubsetOf(e.Catalog.Supported), "MVP cards no longer supported: " + string.Join(",", frozen.Except(e.Catalog.Supported)));
            var evidenceFiles = new[] { "research/evidence/core-player-cards.json", "research/evidence/core-encounter-cards.json" }
                .Select(f => Path.Combine(root, f)).ToArray();
            if (evidenceFiles.All(File.Exists))
            {
                var evidence = evidenceFiles
                    .SelectMany(f => System.Text.Json.JsonDocument.Parse(File.ReadAllText(f)).RootElement.EnumerateArray().ToArray())
                    .ToDictionary(c => c.GetProperty("code").GetString()!);
                string Str(System.Text.Json.JsonElement c, string k) => c.TryGetProperty(k, out var v) && v.ValueKind == System.Text.Json.JsonValueKind.String ? v.GetString()! : "";
                int Num(System.Text.Json.JsonElement c, string k) => c.TryGetProperty(k, out var v) && v.ValueKind == System.Text.Json.JsonValueKind.Number ? v.GetInt32() : 0;
                foreach (var id in frozen)
                {
                    var d = e.Catalog.Definitions[id]; var c = evidence[id];
                    var same = d.Name == Str(c, "name") && d.Text == Str(c, "text") && d.Type == Str(c, "type_code") && d.Cost == Num(c, "cost") && d.Health == Num(c, "health")
                        && d.Attack == Num(c, "attack") && d.Thwart == Num(c, "thwart") && d.Defense == Num(c, "defense") && d.Recovery == Num(c, "recover") && d.HandSize == Num(c, "hand_size")
                        && d.Scheme == Num(c, "scheme") && d.Boost == Num(c, "boost") && d.BaseThreat == Num(c, "base_threat") && d.SetCode == Str(c, "set_code") && d.Quantity == Math.Max(1, Num(c, "quantity"))
                        && d.Resources.Sum(r => r.Amount) == new[] { "energy", "mental", "physical", "wild" }.Sum(r => Num(c, "resource_" + r));
                    Check(same, "Snapshot differs from frozen evidence for " + id);
                }
            }
            var artMapPath = Path.Combine(root, "assets/mvp/asset-map.json");
            if (File.Exists(artMapPath) && Environment.GetEnvironmentVariable("MC_NO_ART") != "1")
            {
                using var art = System.Text.Json.JsonDocument.Parse(File.ReadAllText(artMapPath));
                var pinned = art.RootElement.GetProperty("resources").EnumerateArray().Select(r => r.GetProperty("definitionId").GetString()!).ToHashSet();
                Check(e.Catalog.Supported.All(pinned.Contains), "Supported card without pinned art");
            }
            return Task.CompletedTask;
        }));
        // Several-set scenarios run a slice of their combinations covering every set (testing policy). The slice is split
        // into interleaved parts so the gate's engine shards can run them side by side (the whole slice takes minutes).
        const int KitParts = 8;
        for (var part = 0; part < KitParts; part++)
        {
            var kitPart = part;
            tests.Add(($"Kit stages cards from any loaded pack and resolves pauses for any supported setup (part {part + 1}/{KitParts})", () =>
            {
                var kit = new Kit(e);
                foreach (var setup in Kit.OneRoundSlice(e.Catalog).Where((_, i) => i % KitParts == kitPart))
                {
                    var s = kit.Start(setup, 3, hero: true);
                    var outside = kit.Put(s, "01021", Zone.Hand);            // Gamma Slam: not in this deck
                    var top = kit.Top(s, Zone.EncounterDeck, "01106");     // Stampede on top of the encounter deck
                    Check(s.Cards[outside].OwnerId == s.Player.Id && s.Zones[Zone.EncounterDeck][0] == top, "Kit placement");
                    e.Validate(s);
                    s = kit.Settle(kit.EndTurn(s));
                    Check(s.Phase is Phase.Player or Phase.GameOver && s.Decision is null && s.Window is null, "Kit did not settle the villain phase");
                }
                return Task.CompletedTask;
            }));
        }
        tests.Add(("Refactor every supported definition with rules text has a card script or a documented core owner", () =>
        {
            var scripted = GameEngine.ScriptedDefinitionIds.ToHashSet();
            var missing = e.Catalog.Supported.Select(id => e.Catalog.Definitions[id])
                .Where(d => d.Text.Length > 0 && !scripted.Contains(d.Id) && !Unscripted.ContainsKey(d.Id))
                .Select(d => d.Id + " " + d.Name).ToList();
            if (missing.Count > 0) throw new Exception("Unscripted card text: " + string.Join(", ", missing));
            var stale = Unscripted.Keys.Where(id => scripted.Contains(id) || !e.Catalog.Supported.Contains(id)).ToList();
            if (stale.Count > 0) throw new Exception("Stale unscripted entries: " + string.Join(", ", stale));
            return Task.CompletedTask;
        }));
    }
}
