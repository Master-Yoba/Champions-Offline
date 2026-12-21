namespace MarvelChampions.Local.Engine;

// Result of checking a player deck. Aspect is the chosen or inferred aspect ("" when the
// deck has no aspect cards and none was chosen). Count excludes the identity and permanents.
// Aspect2: the second aspect of a two-aspect identity's deck (Spider-Woman), otherwise "".
public sealed record DeckCheck(List<string> Errors, List<string> Warnings, string Aspect, int Count, string Aspect2 = "")
{
    public bool IsValid => Errors.Count == 0;
}

// Rules Reference Appendix I, Player Decks. Cards are the deck without the identity card.
public static class DeckRules
{
    // The sets of every hero identity in the loaded packs.
    static HashSet<string> HeroSets(Catalog catalog) => catalog.Definitions.Values.Where(d => d.Type == "hero" && d.SetCode.Length > 0).Select(d => d.SetCode).ToHashSet();
    public static readonly IReadOnlyList<string> Aspects = ["aggression", "justice", "leadership", "protection", "pool"];
    public const int MinimumSize = 40, MaximumSize = 50;
    // RR Unique Icon: an identity's alter-ego title counts as a subtitle on both faces.
    public static bool MatchesUnique(CardDefinition left,CardDefinition right,string? leftAlterEgo=null,string? rightAlterEgo=null)
    {
        leftAlterEgo = CardRegistry.For(left.Id).UniqueAlterEgo ?? leftAlterEgo;
        rightAlterEgo = CardRegistry.For(right.Id).UniqueAlterEgo ?? rightAlterEgo;
        var l=new[]{left.Subname,leftAlterEgo??""}.Where(n=>n.Length>0).ToArray();
        var r=new[]{right.Subname,rightAlterEgo??""}.Where(n=>n.Length>0).ToArray();
        return l.Length==0&&r.Length==0&&left.Name==right.Name||l.Any(n=>n==right.Name||r.Contains(n))||r.Any(n=>n==left.Name||l.Contains(n));
    }

    // The identity-specific cards that must be included in exactly their printed quantities.
    public static Dictionary<string, int> Signature(Catalog catalog, string identity)
    {
        var set = catalog.Definitions[catalog.Identities[identity].HeroFace].SetCode; var faces = catalog.Identities[identity].AllFaces;
        // Every card of the hero's set, including aspect-coloured ones (Spider-Woman's Venom Blast). A two-sided card listed as one
        // row (Vision's mass form, 26002) counts once: its faces (26002a, 26002b) are not deck cards. An identity's other card
        // (SP//dr's Suit support and upgrade sides) is not one either.
        return catalog.Definitions.Values.Where(d => (d.Aspect == "hero" || Aspects.Contains(d.Aspect)) && d.SetCode == set && d.Type is not ("hero" or "alter_ego") && !Face(catalog, d.Id) && !faces.Contains(d.Id))
            .ToDictionary(d => d.Id, d => d.Quantity);
    }

    // A face of a two-sided card that decklists name by its bare code (fetch-cards adds "a" and "b" for Vision's mass form).
    public static bool Face(Catalog catalog, string code) => code.Length > 1 && code[^1] is 'a' or 'b' && catalog.Definitions.ContainsKey(code[..^1]);

    // The two characters a Team-Up card names ("Team-Up (Ant-Man and Wasp)"), or null.
    public static string[]? TeamUp(CardDefinition d) => d.Rules.Get(Keyword.TeamUp)?.Detail?.Split(" and ", StringSplitOptions.TrimEntries);

    public static DeckCheck Validate(Catalog catalog, string identity, string? aspect, IReadOnlyDictionary<string, int> cards)
    {
        var errors = new List<string>(); var warnings = new List<string>();
        if (!catalog.Identities.TryGetValue(identity, out var id)) return new(["Unknown identity: " + identity], warnings, aspect ?? "", 0);
        var hero = catalog.Definitions[id.HeroFace]; var alterEgo = catalog.Definitions[id.AlterEgoFace];
        var known = new Dictionary<string, int>();
        foreach (var (code, quantity) in cards.OrderBy(c => c.Key, StringComparer.Ordinal))
        {
            if (quantity < 1) { errors.Add($"Card {code} has quantity {quantity}"); continue; }
            if (!catalog.Definitions.TryGetValue(code, out var d)) { errors.Add($"Unknown card {code}: its pack is not supported"); continue; }
            if (d.Type is "hero" or "alter_ego") { errors.Add($"{d.Name} ({code}) is an identity card, not a deck card"); continue; }
            // A hero set's cards belong to that hero, whatever their aspect (Spider-Woman's Venom Blast).
            if (d.Rules.Has(Keyword.Linked)) errors.Add(d.Name + " is linked and cannot be included in a deck.");
            // An identity's separately filed set-aside kit (Iceman's Frostbite) may be listed or left to the setup.
            if (d.Aspect == "hero" || HeroSets(catalog).Contains(d.SetCode) ? d.SetCode != hero.SetCode && d.SetCode != id.SetAsideSet : d.Aspect != "basic" && !Aspects.Contains(d.Aspect))
            { errors.Add($"{d.Name} ({code}) cannot be included in a {hero.Name} deck"); continue; }
            if (!catalog.Supported.Contains(code)) { errors.Add($"{d.Name} ({code}) is not implemented yet"); continue; }
            known[code] = quantity;
        }
        string Title(string code) => catalog.Definitions[code].Name;

        // The identity set, in exactly its printed quantities (same-title art variants are interchangeable).
        var signature = Signature(catalog, identity);
        foreach (var title in signature.Keys.GroupBy(Title).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var required = title.Sum(c => signature[c]); var present = title.Sum(c => known.GetValueOrDefault(c));
            if (present != required) errors.Add($"The deck must include exactly {required}x {title.Key} (found {present})");
        }

        // One aspect, plus basic cards; or two with equal counts for Spider-Woman (Double Agent), whose
        // aspect-coloured signature cards count toward their aspect (FFG ruling 153).
        var (resolved, aspect2) = id.AspectCount switch
        {
            4 => FourAspects(catalog, alterEgo, known, signature, errors),
            2 => TwoAspects(catalog, alterEgo, aspect, known, signature, errors),
            _ => OneAspect(catalog, aspect, known, errors, id.OffAspectCards, hero.Name)
        };
        if (resolved.Length == 0 && id.AspectCount == 1) warnings.Add("The deck has no aspect cards");

        var count = known.Where(c => !catalog.Definitions[c.Key].Permanent).Sum(c => c.Value);
        if (count < MinimumSize || count > MaximumSize) errors.Add($"A deck has {MinimumSize} to {MaximumSize} cards (found {count})");

        // Copy limits by title for other non-unique cards (Max N per deck is MarvelCDB's deck_limit); unique cards are limited
        // by matching below, so two that share a title but not a subtitle may both be included (RR Appendix I; Q3.6).
        foreach (var title in known.Keys.Where(c => !signature.ContainsKey(c) && !catalog.Definitions[c].Unique).GroupBy(Title).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            // Adam Warlock's Avatar of Life: at most 1 copy of any card that is not his.
            var limit = id.AspectCount == 4 ? 1 : title.Min(c => catalog.Definitions[c].DeckLimit); var present = title.Sum(c => known[c]);
            if (present > limit) errors.Add($"At most {limit}x {title.Key} (found {present})");
        }
        // Team-Up: the identity must be one of the two named characters (Cycle 2 rulesheets).
        foreach (var code in known.Keys.Where(c => TeamUp(catalog.Definitions[c]) is { } names && !names.Contains(hero.Name) && !names.Contains(alterEgo.Name) && !names.Contains(hero.Name+"/"+alterEgo.Name)))
            errors.Add($"{Title(code)} needs a {string.Join(" or ", TeamUp(catalog.Definitions[code])!)} identity (team-up)");
        // Uniqueness: no two matching unique cards (RR Unique Icon: title without subtitles, or a subtitle or alter-ego title),
        // including the identity's faces.
        var uniques = known.Keys.Select(c => catalog.Definitions[c]).Where(d => d.Unique).OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
        for (var i = 0; i < uniques.Count; i++)
        {
            var d = uniques[i];
            if (known[d.Id] > 1) errors.Add($"{d.Name} is unique; include it at most once");
            if (id.HeroFaces.Any(face => MatchesUnique(d, catalog.Definitions[face], rightAlterEgo: alterEgo.Name))) errors.Add($"{d.Name} matches the identity and cannot be included");
            foreach (var other in uniques.Skip(i + 1).Where(o => MatchesUnique(d, o)))
                errors.Add(d.Name == other.Name ? $"{d.Name} is unique; include it at most once" : $"{d.Name} and {other.Name} match (unique); include one");
        }
        return new(errors, warnings, resolved, count, aspect2);
    }

    static (string, string) OneAspect(Catalog catalog, string? aspect, Dictionary<string, int> known, List<string> errors, OffAspectCards? offAspect = null, string identity = "")
    {
        // An identity that may take certain cards from other aspects: the deck's aspect is the chosen one, or the one
        // its other aspect cards use (the most cards when only eligible cards have aspects); up to Count of those cards
        // from other aspects are allowed.
        if (offAspect is not null)
        {
            bool Eligible(string c) => catalog.Definitions[c] is var d && d.Type == offAspect.Type && Aspects.Contains(d.Aspect) && (offAspect.Traits.Count == 0 || offAspect.Traits.Any(d.Traits.Contains));
            var main = aspect is { Length: > 0 } ? aspect : known.Keys.Where(c => Aspects.Contains(catalog.Definitions[c].Aspect) && !Eligible(c)).Select(c => catalog.Definitions[c].Aspect).Distinct().Order().FirstOrDefault()
                ?? known.Where(c => Eligible(c.Key)).GroupBy(c => catalog.Definitions[c.Key].Aspect).OrderByDescending(g => g.Sum(c => c.Value)).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key).FirstOrDefault();
            var off = known.Where(c => Eligible(c.Key) && catalog.Definitions[c.Key].Aspect != main).ToList();
            if (offAspect.OptionalFullTitles is int required)
            {
                var titles = off.GroupBy(c => catalog.Definitions[c.Key].Name).ToList();
                if (titles.Count != 0 && titles.Count != required)
                    errors.Add($"{identity} allows zero or exactly {required} distinct {string.Join(" or ", offAspect.Traits)} {offAspect.Type}s from other aspects (found {titles.Count})");
                foreach (var title in titles)
                {
                    var maximum = title.Min(c => catalog.Definitions[c.Key].DeckLimit);
                    if (title.Sum(c => c.Value) != maximum)
                        errors.Add($"{identity} requires the maximum {maximum} copies of {title.Key}");
                }
            }
            var allowed = off.Sum(c => c.Value);
            if (offAspect.Count is int limit && allowed > limit) errors.Add($"{identity} may include up to {offAspect.Count} {string.Join(" and/or ", offAspect.Traits.Select(t => t.ToLowerInvariant()))} {offAspect.Type}s from other aspects (found {allowed})");
            known = known.Where(c => !off.Any(o => o.Key == c.Key)).ToDictionary(c => c.Key, c => c.Value);
        }
        var used = known.Keys.Select(c => catalog.Definitions[c].Aspect).Where(Aspects.Contains).Distinct().Order().ToList();
        if (aspect is { Length: > 0 } && !Aspects.Contains(aspect)) errors.Add("Unknown aspect: " + aspect);
        else if (used.Count > 1) errors.Add("A deck uses exactly one aspect; found " + string.Join(", ", used));
        else if (used.Count == 1 && aspect is { Length: > 0 } && aspect != used[0]) errors.Add($"The deck is {aspect} but includes {used[0]} cards");
        return (aspect is { Length: > 0 } ? aspect : used.Count == 1 ? used[0] : "", "");
    }
    // All four aspects with an equal number of cards each (Adam Warlock's Avatar of Life). The deck's aspect is "all".
    public const string AllAspects = "all";
    static (string, string) FourAspects(Catalog catalog, CardDefinition alterEgo, Dictionary<string, int> known, Dictionary<string, int> signature, List<string> errors)
    {
        int Of(string a) => known.Where(c => !signature.ContainsKey(c.Key) && catalog.Definitions[c.Key].Aspect == a).Sum(c => c.Value);
        var counts = Aspects.Select(Of).Where(n => n > 0).ToList();
        if (counts.Count != 4 || counts.Distinct().Count() != 1)
            errors.Add($"{alterEgo.Name}'s deck needs an equal number of cards from all four aspects (found {string.Join(", ", Aspects.Select(a => a + " " + Of(a)))})");
        return (AllAspects, "");
    }
    // Two aspects with an equal number of cards each (signature cards count by their printed aspect). A chosen
    // aspect ("aggression", or "aggression/justice") narrows the pair; otherwise the first valid pair is used.
    static (string, string) TwoAspects(Catalog catalog, CardDefinition alterEgo, string? aspect, Dictionary<string, int> known, Dictionary<string, int> signature, List<string> errors)
    {
        var chosen = (aspect ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (chosen.Any(a => !Aspects.Contains(a))) { errors.Add("Unknown aspect: " + aspect); return ("", ""); }
        var extra = known.Keys.Where(c => !signature.ContainsKey(c)).Select(c => catalog.Definitions[c].Aspect).Where(Aspects.Contains).Distinct().ToList();
        int Of(string a) => known.Where(c => catalog.Definitions[c.Key].Aspect == a).Sum(c => c.Value);
        var pairs = Aspects.SelectMany((a, i) => Aspects.Skip(i + 1).Select(b => (A: a, B: b)))
            .Where(p => extra.All(x => x == p.A || x == p.B) && chosen.All(x => x == p.A || x == p.B) && Of(p.A) == Of(p.B)).ToList();
        if (pairs.Count == 0)
        {
            errors.Add($"{alterEgo.Name}'s deck needs an equal number of cards from two aspects (found {string.Join(", ", Aspects.Where(a => Of(a) > 0).Select(a => a + " " + Of(a)))})");
            return (chosen.FirstOrDefault() ?? "", "");
        }
        var (first, second) = pairs[0];
        return chosen.Length > 0 && chosen[0] == second ? (second, first) : (first, second);
    }
}