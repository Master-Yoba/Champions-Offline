using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;

namespace MarvelChampions.Local.Engine;

// A deck read from MarvelCDB data, before or after validation. Cards exclude the identity.
public sealed record ImportedDeck(string Name, string Identity, string Aspect, Dictionary<string, int> Cards, DeckCheck Check);
public sealed record DeckImportResult(ImportedDeck? Deck, List<string> Errors)
{
    public bool IsValid => Deck is { Check.IsValid: true } && Errors.Count == 0;
    public IEnumerable<string> AllErrors => Errors.Concat(Deck?.Check.Errors ?? []);
}

// Reads the three forms a MarvelCDB deck comes in (docs/progress/c4.md): the public API JSON
// (what an ID or URL import fetches), and the website's "Text file" and "Octgn file"
// downloads. Parsing never touches the network or the file system.
public static class DeckImport
{
    public const int MaximumBytes = 256 * 1024;

    public static DeckImportResult Parse(Catalog catalog, string content, string fallbackName = "Imported deck")
    {
        if (content.Length > MaximumBytes) return Fail("The deck file is too large");
        var text = content.TrimStart('﻿', ' ', '\t', '\r', '\n');
        if (text.StartsWith('{')) return FromMarvelCdbJson(catalog, text);
        if (text.StartsWith('<')) return FromOctgn(catalog, text, fallbackName);
        return FromText(catalog, text);
    }

    // `api/public/decklist/{id}.json` or `api/public/deck/{id}.json`.
    public static DeckImportResult FromMarvelCdbJson(Catalog catalog, string json)
    {
        JsonElement root;
        try { using var doc = JsonDocument.Parse(json); root = doc.RootElement.Clone(); }
        catch (JsonException) { return Fail("The deck is not valid MarvelCDB JSON"); }
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("slots", out var slots) || slots.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("hero_code", out var heroCode) || heroCode.ValueKind != JsonValueKind.String)
            return Fail("The deck is missing MarvelCDB hero_code or slots");
        var identity = IdentityOf(catalog, heroCode.GetString()!);
        if (identity is null) return Fail($"Hero {heroCode.GetString()} is not supported");
        var cards = new Dictionary<string, int>(); var errors = new List<string>();
        foreach (var slot in slots.EnumerateObject())
            if (slot.Value.ValueKind == JsonValueKind.Number && slot.Value.TryGetInt32(out var quantity)) cards[slot.Name] = quantity;
            else errors.Add($"Card {slot.Name} has no quantity");
        string? aspect = null;
        if (root.TryGetProperty("meta", out var meta) && meta.ValueKind == JsonValueKind.String && meta.GetString() is { Length: > 0 } metaText)
        {
            try
            {
                using var metaDoc = JsonDocument.Parse(metaText);
                if (metaDoc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    if (metaDoc.RootElement.TryGetProperty("aspect", out var a) && a.ValueKind == JsonValueKind.String) aspect = a.GetString();
                    // A second aspect is checked by deck validation for identities with several (Spider-Woman, Adam
                    // Warlock), which reads the aspects from the cards (Q3.6).
                    if (metaDoc.RootElement.TryGetProperty("aspect2", out var a2) && a2.ValueKind == JsonValueKind.String && a2.GetString() is { Length: > 0 }
                        && catalog.Identities[identity].AspectCount == 1)
                        errors.Add($"A {catalog.Definitions[catalog.Identities[identity].HeroFace].Name} deck has one aspect");
                }
            }
            catch (JsonException) { }
        }
        var name = root.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString()! : "MarvelCDB deck";
        return Resolve(catalog, name, identity, aspect, cards, errors);
    }

    // The "Text file" download: the deck name, the hero's name, "Packs: ...", then sections of
    // "Nx Title (Pack)". Titles are resolved within the named pack.
    public static DeckImportResult FromText(Catalog catalog, string text)
    {
        var lines = text.Replace("\r", "").Split('\n').Select(l => l.Trim()).ToList();
        var packs = lines.FindIndex(l => l.StartsWith("Packs:", StringComparison.Ordinal));
        var heroLine = packs > 0 ? lines.Take(packs).LastOrDefault(l => l.Length > 0) : null;
        if (heroLine is null) return Fail("Not a MarvelCDB text deck: the hero and Packs lines are missing");
        var name = lines.Take(packs).FirstOrDefault(l => l.Length > 0 && l != heroLine) ?? heroLine + " deck";
        var entries = new List<(int Quantity, string Title, string Pack)>(); var errors = new List<string>();
        foreach (var line in lines.Skip(packs + 1).Where(l => l.Length > 0))
        {
            var m = Regex.Match(line, @"^(\d+)x\s+(.+?)\s+\(([^()]+)\)$");
            if (m.Success) entries.Add((int.Parse(m.Groups[1].Value), m.Groups[2].Value, m.Groups[3].Value));
            else if (Regex.IsMatch(line, @"^\d+x\s")) errors.Add("Could not read the line: " + line);
        }
        var candidates = catalog.Identities.Values.Where(i => i.HeroFaces.Any(face => catalog.Definitions[face].Name == heroLine) || catalog.Definitions[i.AlterEgoFace].Name == heroLine).ToList();
        // Several identities can share a hero name (in later packs); their signature cards decide.
        var identity = candidates.Count <= 1 ? candidates.FirstOrDefault()?.Id
            : candidates.OrderByDescending(i => entries.Count(e => DeckRules.Signature(catalog, i.Id).Keys.Any(c => catalog.Definitions[c].Name == e.Title))).First().Id;
        if (identity is null) return Fail($"Hero {heroLine} is not supported");
        var signature = DeckRules.Signature(catalog, identity);
        var cards = new Dictionary<string, int>();
        var resolved = new List<(int Quantity, List<string> Codes)>();
        foreach (var (quantity, title, pack) in entries)
        {
            // A subtitled title ("Title (Subtitle)") names one of several same-titled cards of a pack.
            var codes = catalog.Definitions.Values.Where(d => (d.Name == title || d.Subname.Length > 0 && $"{d.Name} ({d.Subname})" == title) && catalog.Packs.TryGetValue(d.PackCode, out var p) && p.Name == pack && IsDeckCard(d, signature))
                .Select(d => d.Id).Order(StringComparer.Ordinal).ToList();
            if (codes.Count == 0) { errors.Add($"Unknown card: {title} ({pack}); its pack is not supported"); continue; }
            resolved.Add((quantity, codes));
        }
        // Several unique cards of a pack sharing a title (Sinister Motives' allies): the one the identity allows, of the deck's
        // aspect (read from the cards that are not ambiguous) or basic. Same-title variants are normalized below.
        var face = catalog.Definitions[catalog.Identities[identity].HeroFace]; var alterEgo = catalog.Definitions[catalog.Identities[identity].AlterEgoFace].Name;
        var aspects = resolved.Where(r => r.Codes.Count == 1).Select(r => catalog.Definitions[r.Codes[0]].Aspect).Where(a => DeckRules.Aspects.Contains(a)).ToHashSet();
        foreach (var (quantity, codes) in resolved)
        {
            var code = codes.Count == 1 || !codes.All(c => catalog.Definitions[c].Unique) ? codes[0]
                : codes.Where(c => !DeckRules.MatchesUnique(catalog.Definitions[c], face, rightAlterEgo: alterEgo))
                    .OrderBy(c => aspects.Contains(catalog.Definitions[c].Aspect) || catalog.Definitions[c].Aspect == "basic" ? 0 : 1).FirstOrDefault() ?? codes[0];
            cards[code] = cards.GetValueOrDefault(code) + quantity;
        }
        return Resolve(catalog, name, identity, null, cards, errors);
    }

    // The "Octgn file" download: XML <card qty id="OCTGN GUID">Title</card>, identity included.
    public static DeckImportResult FromOctgn(Catalog catalog, string xml, string name)
    {
        var byOctgn = catalog.Definitions.Values.Where(d => d.OctgnId.Length > 0).GroupBy(d => d.OctgnId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderBy(d=>d.Id,StringComparer.Ordinal).First(), StringComparer.OrdinalIgnoreCase);
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaximumBytes };
        var entries = new List<(int Quantity, string Id, string Title)>();
        try
        {
            using var reader = XmlReader.Create(new StringReader(xml), settings);
            // ReadElementContentAsString already advances to the next node; only Read() otherwise,
            // or a <card> directly after another (no whitespace between them) would be skipped.
            reader.MoveToContent();
            while (!reader.EOF)
                if (reader.NodeType == XmlNodeType.Element && reader.Name == "card")
                {
                    var qty = reader.GetAttribute("qty"); var id = reader.GetAttribute("id") ?? "";
                    var title = reader.ReadElementContentAsString().Trim();
                    entries.Add((int.TryParse(qty, out var q) ? q : 0, id, title));
                }
                else reader.Read();
        }
        catch (XmlException) { return Fail("The deck is not a valid OCTGN (.o8d) file"); }
        if (entries.Count == 0) return Fail("The OCTGN file lists no cards");
        var errors = new List<string>(); var cards = new Dictionary<string, int>(); var identities = new List<string>();
        foreach (var (quantity, id, title) in entries)
        {
            if (!byOctgn.TryGetValue(id, out var d)) { errors.Add($"Unknown card: {title}; its pack is not supported"); continue; }
            if (d.Type is "hero" or "alter_ego") { if (IdentityOf(catalog, d.Id) is { } identityId) identities.Add(identityId); else errors.Add($"Hero {d.Name} is not supported"); continue; }
            cards[d.Id] = cards.GetValueOrDefault(d.Id) + quantity;
        }
        if (identities.Distinct().Count() != 1) return new(null, errors.Append(identities.Count == 0 ? "The OCTGN file has no supported identity card" : "The OCTGN file has several identity cards").ToList());
        return Resolve(catalog, name, identities[0], null, cards, errors);
    }

    private static bool IsDeckCard(CardDefinition d, Dictionary<string, int> signature) =>
        d.Aspect == "hero" ? signature.ContainsKey(d.Id) : d.Aspect == "basic" || DeckRules.Aspects.Contains(d.Aspect);

    private static string? IdentityOf(Catalog catalog, string code) =>
        catalog.Identities.Values.FirstOrDefault(i => i.AllFaces.Contains(code))?.Id;

    // Same-title identity cards (art variants with separate codes) are interchangeable; when the
    // title total is right, use the printed quantity of each code.
    private static DeckImportResult Resolve(Catalog catalog, string name, string identity, string? aspect, Dictionary<string, int> cards, List<string> errors)
    {
        var signature = DeckRules.Signature(catalog, identity);
        foreach (var title in signature.Keys.GroupBy(c => catalog.Definitions[c].Name))
            if (title.Sum(c => cards.GetValueOrDefault(c)) == title.Sum(c => signature[c]))
                foreach (var code in title) cards[code] = signature[code];
        var check = DeckRules.Validate(catalog, identity, aspect, cards);
        return new(new(name.Trim().Length > 0 ? name.Trim() : "Imported deck", identity, check.Aspect, cards, check), errors);
    }

    private static DeckImportResult Fail(string error) => new(null, [error]);
}
