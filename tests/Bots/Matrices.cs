using System.Text.Json;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.BotHarness;

public sealed record BotMatchEntry(string Id, string Group, GameSetup Setup);

public static class BotMatrices
{
    public static List<BotMatchEntry> SetupMatrix()
    {
        SeatSetup Seat(string hero, string deck) => new(hero, deck);
        return
        [
            new("core-2p-rhino", "setup", new("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"],
                Seats: [Seat("captain-marvel", "captain-marvel-leadership-core")])),
            new("core-2p-klaw", "setup", new("iron-man", "iron-man-aggression-core", "klaw", "standard", ["masters_of_evil"],
                Seats: [Seat("black-panther", "black-panther-protection-core")])),
            new("core-2p-ultron", "setup", new("spider-man", "spider-man-justice-core", "ultron", "standard", ["under_attack"],
                Seats: [Seat("she-hulk", "she-hulk-aggression-core")])),
            new("solo-rhino", "setup", new("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"])),
            new("3p-klaw", "setup", new("spider-man", "spider-man-justice-core", "klaw", "standard", ["masters_of_evil"],
                Seats: [Seat("captain-marvel", "captain-marvel-leadership-core"), Seat("she-hulk", "she-hulk-aggression-core")])),
            new("4p-rhino", "setup", new("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"],
                Seats: [Seat("captain-marvel", "captain-marvel-leadership-core"), Seat("she-hulk", "she-hulk-aggression-core"), Seat("black-panther", "black-panther-protection-core")])),
            new("expert-2p-rhino", "setup", new("spider-man", "spider-man-justice-core", "rhino", "expert", ["bomb_scare"],
                Seats: [Seat("captain-marvel", "captain-marvel-leadership-core")])),
            new("2p-wrecking-crew", "setup", new("spider-man", "spider-man-justice-core", "wrecking-crew", "standard", [],
                Seats: [Seat("captain-marvel", "captain-marvel-leadership-core")])),
            new("2p-kang", "setup", new("spider-man", "spider-man-justice-core", "kang", "standard", ["temporal"],
                Seats: [Seat("captain-marvel", "captain-marvel-leadership-core")])),
            new("2p-tower-defense", "setup", new("spider-man", "spider-man-justice-core", "tower-defense", "standard", ["under_attack"],
                Seats: [Seat("captain-marvel", "captain-marvel-leadership-core")])),
        ];
    }

    public static List<BotMatchEntry> PerHeroMatrix(Catalog catalog, string root, int importedSampleCount = 10)
    {
        var entries = new List<BotMatchEntry>();
        foreach (var deck in catalog.Decks.Values.OrderBy(d => d.Identity, StringComparer.Ordinal).ThenBy(d => d.Id, StringComparer.Ordinal))
        {
            var partner = deck.Identity == "spider-man"
                ? new SeatSetup("captain-marvel", "captain-marvel-leadership-core")
                : new SeatSetup("spider-man", "spider-man-justice-core");
            var setup = new GameSetup(deck.Identity, deck.Id, "rhino", "standard", ["bomb_scare"], Seats: [partner]);
            entries.Add(new($"hero:{deck.Identity}/{deck.Id}", "per-hero", setup));
        }

        // Sample of imported decks from the Q3.6 corpus (fixtures/decklists).
        var folder = Path.Combine(root, "fixtures/decklists");
        var indexPath = Path.Combine(folder, "index.json");
        var rejectedPath = Path.Combine(folder, "rejected.json");
        if (File.Exists(indexPath) && importedSampleCount > 0)
        {
            var rejected = new HashSet<string>(StringComparer.Ordinal);
            if (File.Exists(rejectedPath))
            {
                using var rejDoc = JsonDocument.Parse(File.ReadAllText(rejectedPath));
                foreach (var prop in rejDoc.RootElement.GetProperty("decks").EnumerateObject())
                    rejected.Add(prop.Name);
            }
            using var idxDoc = JsonDocument.Parse(File.ReadAllText(indexPath));
            var pickedIdentities = new HashSet<string>(StringComparer.Ordinal);
            var added = 0;
            foreach (var item in idxDoc.RootElement.GetProperty("decks").EnumerateArray())
            {
                if (added >= importedSampleCount) break;
                var id = item.GetProperty("id").GetRawText();
                var identity = item.GetProperty("identity").GetString()!;
                var file = item.GetProperty("file").GetString()!;
                if (rejected.Contains(id) || !pickedIdentities.Add(identity)) continue;
                var parsed = DeckImport.FromMarvelCdbJson(catalog, File.ReadAllText(Path.Combine(folder, file)));
                if (parsed.Deck is not { } imported) continue;
                var partner = identity == "spider-man"
                    ? new SeatSetup("captain-marvel", "captain-marvel-leadership-core")
                    : new SeatSetup("spider-man", "spider-man-justice-core");
                var setup = new GameSetup(identity, $"imported-{id}", "rhino", "standard", ["bomb_scare"],
                    DeckList: new(imported.Name, imported.Aspect, imported.Cards, "marvelcdb"), Seats: [partner]);
                entries.Add(new($"imported:{identity}/{id}", "per-hero-imported", setup));
                added++;
            }
        }

        return entries;
    }

    public static GameSetup BuildCustomSetup(Catalog catalog, string setupSpec, int seats)
    {
        var matrixMatch = SetupMatrix().FirstOrDefault(x => string.Equals(x.Id, setupSpec, StringComparison.OrdinalIgnoreCase));
        if (matrixMatch is not null) return matrixMatch.Setup;

        // Parse "identity/deck/scenario/difficulty/mod1+mod2" or "identity/scenario".
        var parts = setupSpec.Split('/');
        GameSetup baseSetup;
        if (parts.Length >= 4)
        {
            var mods = parts.Length >= 5 && !string.IsNullOrWhiteSpace(parts[4]) && parts[4] != "-"
                ? parts[4].Split('+', StringSplitOptions.RemoveEmptyEntries).ToList()
                : [];
            baseSetup = new(parts[0], parts[1], parts[2], parts[3], mods);
        }
        else if (parts.Length == 2)
        {
            var found = catalog.Setups.FirstOrDefault(s => s.Identity == parts[0] && s.Scenario == parts[1])
                ?? throw new ArgumentException($"No catalog setup matches '{setupSpec}'");
            baseSetup = found;
        }
        else
        {
            throw new ArgumentException($"Unknown setup specifier '{setupSpec}'. Use a setup matrix ID (e.g. core-2p-rhino), identity/scenario, or identity/deck/scenario/difficulty/mods.");
        }

        if (seats <= 1) return baseSetup with { Seats = null };
        var pool = new SeatSetup[]
        {
            new("captain-marvel", "captain-marvel-leadership-core"),
            new("she-hulk", "she-hulk-aggression-core"),
            new("black-panther", "black-panther-protection-core"),
            new("iron-man", "iron-man-aggression-core"),
            new("spider-man", "spider-man-justice-core"),
        };
        var extra = new List<SeatSetup>();
        foreach (var candidate in pool)
        {
            if (extra.Count + 1 >= seats) break;
            if (candidate.Identity == baseSetup.Identity || extra.Any(x => x.Identity == candidate.Identity)) continue;
            extra.Add(candidate);
        }
        return baseSetup with { Seats = extra };
    }
}
