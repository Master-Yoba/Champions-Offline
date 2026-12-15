using MarvelChampions.Local.Engine;

// Q3.6: the pinned corpus of public MarvelCDB decklists (fixtures/decklists, scripts/fetch-decklists.py). Every deck imports
// and is legal; the decks play to a result against a rotation of the supported scenarios. The engine suite plays each
// identity's first deck once; MC_DECKLISTS=all plays every deck with two seeds (MC_DECKLIST_SEEDS=n for more).
static class DecklistChecks
{
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests, string root)
    {
        var c = e.Catalog;
        void Test(string name, Action run) => tests.Add(("Q3.6 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var folder = Path.Combine(root, "fixtures/decklists");
        List<(string Id, string Identity, string File)> Corpus()
        {
            using var index = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "index.json")));
            return index.RootElement.GetProperty("decks").EnumerateArray()
                .Select(d => (d.GetProperty("id").GetRawText(), d.GetProperty("identity").GetString()!, d.GetProperty("file").GetString()!)).ToList();
        }
        ImportedDeck? Import(string file, out string errors)
        {
            var r = DeckImport.FromMarvelCdbJson(c, File.ReadAllText(Path.Combine(folder, file)));
            errors = string.Join("; ", r.AllErrors); return r.Deck;
        }
        // Decks the Rules Reference forbids though MarvelCDB accepts them, with the reason each must fail with.
        Dictionary<string, string> Rejected()
        {
            using var file = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "rejected.json")));
            return file.RootElement.GetProperty("decks").EnumerateObject().ToDictionary(d => d.Name, d => d.Value.GetProperty("reason").GetString()!);
        }
        Test("every pinned decklist imports and is legal, except the ones the Rules Reference forbids (with their reason)", () =>
        {
            var corpus = Corpus(); var rejected = Rejected(); var failures = new List<string>();
            foreach (var (id, identity, file) in corpus)
            {
                var deck = Import(file, out var errors);
                if (rejected.TryGetValue(id, out var reason)) { if (errors != reason) failures.Add($"{id} ({identity}) should fail with \"{reason}\": {errors}"); }
                else if (deck is null || errors.Length > 0 || deck.Identity != identity) failures.Add($"{id} ({identity}): {errors}");
            }
            Check(failures.Count == 0, string.Join(" | ", failures));
            var identities = c.Setups.Select(s => s.Identity).ToHashSet();
            Check(identities.All(i => corpus.Count(d => d.Identity == i) == 3), "Three decks per supported identity: " + string.Join(", ", identities.Where(i => corpus.Count(d => d.Identity == i) != 3)));
        });
        Test("the pinned decklists play to a result against a rotation of scenarios (fuzz)", () =>
        {
            var all = Environment.GetEnvironmentVariable("MC_DECKLISTS") == "all";
            var seeds = int.TryParse(Environment.GetEnvironmentVariable("MC_DECKLIST_SEEDS"), out var n) && n > 0 ? n : 2;
            var rejected = Rejected(); var corpus = Corpus().Where(d => !rejected.ContainsKey(d.Id)).ToList();
            var decks = all ? corpus : corpus.GroupBy(d => d.Identity).Select(g => g.First()).ToList();
            var scenarios = c.SupportedScenarios.Keys.Order(StringComparer.Ordinal).ToList();
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage(); var failures = new List<string>();
            for (var i = 0; i < decks.Count; i++)
            {
                var deck = Import(decks[i].File, out _)!; var scenario = scenarios[i % scenarios.Count];
                var setup = new GameSetup(deck.Identity, "marvelcdb-" + decks[i].Id, scenario, "standard", c.ScenarioModules[scenario].FirstOrDefault() ?? [],
                    DeckList: new(deck.Name, deck.Aspect, deck.Cards, "marvelcdb"));
                foreach (var seed in Enumerable.Range(1, all ? seeds : 1).Select(n => (uint)n))
                    if (fuzzer.Play(setup, seed, coverage, failureDirectory: ".local/evidence/q3.6-fuzz-failures") is { Passed: false } r) failures.Add($"{decks[i].Id} vs {scenario} seed {seed}: {r.Failure}");
            }
            Check(failures.Count == 0, string.Join(" | ", failures));
        });
    }
}
