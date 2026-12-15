using System.Globalization;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Compatibility;

// Card Library browser (/cards): read-only catalog of supported heroes, villains, modular/difficulty sets, and aspect/basic pools.
public sealed partial class EngineAdapter
{
    private static string CardArtUrl(string code) => $"/images/cards/{code}.jpg";
    private static string CardTypeLabel(string type) => type switch
    {
        "alter_ego" => "Alter-Ego",
        "main_scheme" => "Main Scheme",
        "side_scheme" => "Side Scheme",
        "player_side_scheme" => "Player Side Scheme",
        _ => string.IsNullOrEmpty(type) ? "" : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(type.Replace('_', ' ')),
    };

    private object LibraryCard(CardDefinition d, int? qtyOverride = null) => new
    {
        id = d.Id,
        name = d.Name,
        type = CardTypeLabel(d.Type),
        imageUrl = CardArtUrl(d.Id),
        quantity = qtyOverride ?? Math.Max(1, d.Quantity),
    };

    private CompatibilityReply? HandleLibrary(CompatibilityRequest request)
    {
        if (request.Method != "GET" || !(request.Path == "/api/library" || request.Path.StartsWith("/api/library/", StringComparison.Ordinal)))
            return null;
        if (request.Path == "/api/library/encounter")
            return null; // Handled as null preview in EngineAdapter.cs

        if (request.Path == "/api/library")
            return Reply(200, BuildLibraryIndex());

        if (request.Path == "/api/library/hero")
        {
            var name = request.Query.GetValueOrDefault("name") ?? "";
            var detail = BuildHeroLibraryDetail(name);
            return detail is null ? Reject(404, "Hero not found in library.") : Reply(200, detail);
        }

        if (request.Path.StartsWith("/api/library/villain/", StringComparison.Ordinal))
        {
            var id = Uri.UnescapeDataString(request.Path["/api/library/villain/".Length..]);
            var detail = BuildVillainLibraryDetail(id);
            return detail is null ? Reject(404, "Villain not found in library.") : Reply(200, detail);
        }

        if (request.Path.StartsWith("/api/library/set/", StringComparison.Ordinal))
        {
            var code = Uri.UnescapeDataString(request.Path["/api/library/set/".Length..]);
            var detail = BuildSetLibraryDetail(code);
            return detail is null ? Reject(404, "Set not found in library.") : Reply(200, detail);
        }

        return null;
    }

    private object BuildLibraryIndex()
    {
        var heroes = catalog.SupportedIdentityList.Select(entry =>
        {
            var id = catalog.Identities[entry.Identity];
            var heroCard = catalog.Definitions[id.HeroFace];
            var alterCard = catalog.Definitions[id.AlterEgoFace];
            var heroSet = heroCard.SetCode;
            var cardCount = catalog.Definitions.Values.Where(d => catalog.Supported.Contains(d.Id) && (d.SetCode == heroSet || d.SetCode == id.NemesisSet || d.Id == id.Obligation || (id.InvocationSet is not null && d.SetCode == id.InvocationSet))).Sum(d => Math.Max(1, d.Quantity));
            var displayName = HeroName(entry.Identity);
            return new
            {
                id = displayName,
                name = displayName,
                subtitle = alterCard.Name,
                imageUrl = CardArtUrl(id.HeroFace),
                isCustom = false,
                cardCount,
            };
        }).OrderBy(h => h.name, StringComparer.OrdinalIgnoreCase).ToArray();

        var villains = catalog.SupportedScenarioList.Select(entry =>
        {
            var scenario = catalog.Scenarios[entry.Scenario];
            var firstStage = scenario.VillainList[0].Stages.Values.First()[0];
            var scenarioName = catalog.Definitions[firstStage].Name;
            var setCodes = scenario.EncounterSets.Concat(scenario.VillainList.SelectMany(v => v.EncounterSets ?? [])).ToHashSet(StringComparer.Ordinal);
            var cardCount = scenario.VillainList.SelectMany(v => v.Stages.Values.SelectMany(s => s)).Distinct().Count()
                + scenario.MainSchemeStages.Count
                + catalog.Definitions.Values.Where(d => catalog.Supported.Contains(d.Id) && setCodes.Contains(d.SetCode)).Sum(d => Math.Max(1, d.Quantity));
            return new
            {
                id = scenario.Id,
                name = scenarioName,
                subtitle = string.Join(" · ", entry.Difficulties.Select(Title)),
                imageUrl = CardArtUrl(firstStage),
                isCustom = false,
                cardCount,
            };
        }).OrderBy(v => v.name, StringComparer.OrdinalIgnoreCase).ToArray();

        var sets = new List<object>();
        foreach (var mod in catalog.ModularSets)
        {
            var cards = catalog.Definitions.Values.Where(d => catalog.Supported.Contains(d.Id) && d.SetCode == mod).OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
            if (cards.Count == 0) continue;
            sets.Add(new
            {
                id = mod,
                name = catalog.SetNames.GetValueOrDefault(mod, Title(mod.Replace('_', ' '))),
                subtitle = "Modular set",
                imageUrl = CardArtUrl(cards[0].Id),
                isCustom = false,
                cardCount = cards.Sum(c => Math.Max(1, c.Quantity)),
            });
        }
        foreach (var diffSet in new[] { "standard", "expert" }.Concat(catalog.AlternativeSets.Select(a => a.Set)).Distinct())
        {
            var cards = catalog.Definitions.Values.Where(d => catalog.Supported.Contains(d.Id) && d.SetCode == diffSet).OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
            if (cards.Count == 0) continue;
            sets.Add(new
            {
                id = diffSet,
                name = catalog.SetNames.GetValueOrDefault(diffSet, Title(diffSet.Replace('_', ' '))),
                subtitle = "Difficulty set",
                imageUrl = CardArtUrl(cards[0].Id),
                isCustom = false,
                cardCount = cards.Sum(c => Math.Max(1, c.Quantity)),
            });
        }
        var heroSets = catalog.Identities.Values.Select(i => catalog.Definitions[i.HeroFace].SetCode).ToHashSet(StringComparer.Ordinal);
        foreach (var faction in new[] { "aggression", "justice", "leadership", "protection", "basic" })
        {
            var cards = catalog.Definitions.Values
                .Where(d => catalog.Supported.Contains(d.Id) && d.Aspect == faction && !heroSets.Contains(d.SetCode) && d.Type is "ally" or "event" or "resource" or "support" or "upgrade" or "player_side_scheme")
                .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase).ToList();
            if (cards.Count == 0) continue;
            sets.Add(new
            {
                id = "aspect:" + faction,
                name = Title(faction) + " cards",
                subtitle = faction == "basic" ? "Basic player cards" : "Aspect player cards",
                imageUrl = CardArtUrl(cards[0].Id),
                isCustom = false,
                cardCount = cards.Count,
            });
        }

        return new { heroes, villains, sets };
    }

    private object? BuildHeroLibraryDetail(string name)
    {
        var entry = catalog.SupportedIdentityList.FirstOrDefault(e =>
            string.Equals(HeroName(e.Identity), name, StringComparison.OrdinalIgnoreCase)
            || string.Equals(e.Identity, name, StringComparison.OrdinalIgnoreCase));
        if (entry is null) return null;

        var id = catalog.Identities[entry.Identity];
        var heroCard = catalog.Definitions[id.HeroFace];
        var alterCard = catalog.Definitions[id.AlterEgoFace];
        var heroSet = heroCard.SetCode;
        var faceSet = id.AllFaces.ToHashSet(StringComparer.Ordinal);

        var sections = new List<object>
        {
            new
            {
                title = "Identity",
                fixedOrder = true,
                cards = id.AllFaces.Distinct().Where(catalog.Definitions.ContainsKey).Select(c => LibraryCard(catalog.Definitions[c], 1)).ToArray(),
            }
        };

        var signatures = catalog.Definitions.Values
            .Where(d => catalog.Supported.Contains(d.Id) && d.SetCode == heroSet && !faceSet.Contains(d.Id) && d.Id != id.Obligation)
            .OrderBy(d => d.Id, StringComparer.Ordinal)
            .Select(d => LibraryCard(d))
            .ToArray();
        if (signatures.Length > 0)
            sections.Add(new { title = "Signature cards", fixedOrder = false, cards = signatures });

        if (id.InvocationSet is not null)
        {
            var invocations = catalog.Definitions.Values
                .Where(d => catalog.Supported.Contains(d.Id) && d.SetCode == id.InvocationSet)
                .OrderBy(d => d.Id, StringComparer.Ordinal)
                .Select(d => LibraryCard(d))
                .ToArray();
            if (invocations.Length > 0)
                sections.Add(new { title = "Invocation deck", fixedOrder = false, cards = invocations });
        }

        var obligationAndNemesis = new List<object>();
        if (catalog.Definitions.TryGetValue(id.Obligation, out var ob))
            obligationAndNemesis.Add(LibraryCard(ob));
        obligationAndNemesis.AddRange(catalog.Definitions.Values
            .Where(d => catalog.Supported.Contains(d.Id) && d.SetCode == id.NemesisSet && d.Id != id.Obligation)
            .OrderBy(d => d.Id, StringComparer.Ordinal)
            .Select(d => LibraryCard(d)));
        if (obligationAndNemesis.Count > 0)
            sections.Add(new { title = "Obligation & Nemesis", fixedOrder = false, cards = obligationAndNemesis.ToArray() });

        return new
        {
            kind = "heroes",
            id = HeroName(entry.Identity),
            name = HeroName(entry.Identity),
            subtitle = alterCard.Name,
            isCustom = false,
            sections,
            related = Array.Empty<object>(),
            rules = Array.Empty<object>(),
        };
    }

    private object? BuildVillainLibraryDetail(string scenarioId)
    {
        var entry = catalog.SupportedScenarioList.FirstOrDefault(e =>
            string.Equals(e.Scenario, scenarioId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(catalog.Definitions[catalog.Scenarios[e.Scenario].VillainList[0].Stages.Values.First()[0]].Name, scenarioId, StringComparison.OrdinalIgnoreCase));
        if (entry is null) return null;

        var scenario = catalog.Scenarios[entry.Scenario];
        var villainCodes = scenario.VillainList.SelectMany(v => v.Stages.Values.SelectMany(s => s)).Distinct().Where(catalog.Definitions.ContainsKey).ToList();
        var schemeCodes = new List<string>();
        foreach (var stage in scenario.MainSchemeStages)
        {
            if (stage.EndsWith("b", StringComparison.Ordinal) && catalog.Definitions.ContainsKey(stage[..^1] + "a"))
                schemeCodes.Add(stage[..^1] + "a");
            if (catalog.Definitions.ContainsKey(stage))
                schemeCodes.Add(stage);
        }
        var excluded = villainCodes.Concat(schemeCodes).ToHashSet(StringComparer.Ordinal);
        var setCodes = scenario.EncounterSets.Concat(scenario.VillainList.SelectMany(v => v.EncounterSets ?? [])).ToHashSet(StringComparer.Ordinal);
        var encounterCards = catalog.Definitions.Values
            .Where(d => catalog.Supported.Contains(d.Id) && !excluded.Contains(d.Id) && (setCodes.Contains(d.SetCode) || (scenario.SetAside?.Contains(d.Id) ?? false)))
            .OrderBy(d => d.Id, StringComparer.Ordinal)
            .Select(d => LibraryCard(d))
            .ToArray();

        var sections = new List<object>
        {
            new { title = "Villain stages", fixedOrder = true, cards = villainCodes.Select(c => LibraryCard(catalog.Definitions[c], 1)).ToArray() },
            new { title = "Main scheme", fixedOrder = true, cards = schemeCodes.Distinct().Select(c => LibraryCard(catalog.Definitions[c], 1)).ToArray() },
        };
        if (encounterCards.Length > 0)
            sections.Add(new { title = "Encounter set", fixedOrder = false, cards = encounterCards });

        var related = (scenario.DefaultModules ?? [])
            .Select(mod =>
            {
                var first = catalog.Definitions.Values.Where(d => catalog.Supported.Contains(d.Id) && d.SetCode == mod).OrderBy(d => d.Id, StringComparer.Ordinal).FirstOrDefault();
                return new
                {
                    kind = "sets",
                    id = mod,
                    name = catalog.SetNames.GetValueOrDefault(mod, Title(mod.Replace('_', ' '))),
                    imageUrl = first is null ? null : CardArtUrl(first.Id),
                    role = "Recommended modular",
                };
            }).ToArray();

        var firstStage = villainCodes[0];
        return new
        {
            kind = "villains",
            id = scenario.Id,
            name = catalog.Definitions[firstStage].Name,
            subtitle = string.Join(" · ", entry.Difficulties.Select(Title)),
            isCustom = false,
            sections,
            related,
            rules = Array.Empty<object>(),
        };
    }

    private object? BuildSetLibraryDetail(string code)
    {
        if (code.StartsWith("aspect:", StringComparison.OrdinalIgnoreCase))
        {
            var faction = code["aspect:".Length..].ToLowerInvariant();
            var heroSets = catalog.Identities.Values.Select(i => catalog.Definitions[i.HeroFace].SetCode).ToHashSet(StringComparer.Ordinal);
            var cards = catalog.Definitions.Values
                .Where(d => catalog.Supported.Contains(d.Id) && d.Aspect == faction && !heroSets.Contains(d.SetCode) && d.Type is "ally" or "event" or "resource" or "support" or "upgrade" or "player_side_scheme")
                .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                .Select(d => LibraryCard(d, 1))
                .ToArray();
            if (cards.Length == 0) return null;
            return new
            {
                kind = "sets",
                id = "aspect:" + faction,
                name = Title(faction) + " cards",
                subtitle = faction == "basic" ? "Basic player cards" : "Aspect player cards",
                isCustom = false,
                sections = new[] { new { title = "Cards", fixedOrder = false, cards } },
                related = Array.Empty<object>(),
                rules = Array.Empty<object>(),
            };
        }

        var setCards = catalog.Definitions.Values
            .Where(d => catalog.Supported.Contains(d.Id) && string.Equals(d.SetCode, code, StringComparison.OrdinalIgnoreCase))
            .OrderBy(d => d.Id, StringComparer.Ordinal)
            .Select(d => LibraryCard(d))
            .ToArray();
        if (setCards.Length == 0) return null;

        return new
        {
            kind = "sets",
            id = code,
            name = catalog.SetNames.GetValueOrDefault(code, Title(code.Replace('_', ' '))),
            subtitle = catalog.ModularSets.Contains(code) ? "Modular set" : "Difficulty set",
            isCustom = false,
            sections = new[] { new { title = "Cards", fixedOrder = false, cards = setCards } },
            related = Array.Empty<object>(),
            rules = Array.Empty<object>(),
        };
    }
}
