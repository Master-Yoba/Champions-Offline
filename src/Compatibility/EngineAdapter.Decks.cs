using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Compatibility;

// G4: the client's deck builder (Decks tab; docs/progress/g4.md). The catalog is the heroes and player cards the
// engine can play; drafts are saved in the local deck store, may be illegal while being built, and are checked when
// used. A draft's slots exclude the identity kit, which is added here.
public sealed partial class EngineAdapter
{
    private object? deckCatalog;
    private Dictionary<string, List<string>>? printings;
    // Reprints of one card (the same title, subtitle, type and aspect in several packs) are one catalog entry, under
    // its lowest code with every code in allIds, as live; slots use that code.
    private Dictionary<string, List<string>> Printings => printings ??= catalog.Definitions.Values.Where(d => CardTypes.ContainsKey(d.Type) && catalog.Supported.Contains(d.Id))
        .GroupBy(d => (d.Name, d.Subname, d.Type, d.Aspect, d.SetCode.Length > 0 && catalog.Definitions.Values.Any(h => h.Type == "hero" && h.SetCode == d.SetCode) ? d.SetCode : ""))
        .SelectMany(g => { var codes = g.Select(d => d.Id).Order(StringComparer.Ordinal).ToList(); return codes.Select(c => (c, codes)); }).ToDictionary(x => x.c, x => x.codes);
    private string Canonical(string code) => Printings.TryGetValue(code, out var codes) ? codes[0] : code;
    private Dictionary<string, int> CanonicalSlots(IEnumerable<KeyValuePair<string, int>> cards) => cards.GroupBy(c => Canonical(c.Key)).ToDictionary(g => g.Key, g => g.Sum(c => c.Value));
    private static readonly Dictionary<string, string> CardTypes = new() { ["ally"] = "Ally", ["event"] = "Event", ["upgrade"] = "Upgrade", ["support"] = "Support", ["resource"] = "Resource", ["player_side_scheme"] = "Player Side Scheme" };
    private static Guid DeckGuid(long reference) => new(SHA256.HashData(BitConverter.GetBytes(reference)).AsSpan(0, 16));
    private IEnumerable<string> BuilderIdentities => SupportedIdentities;
    private string? IdentityNamed(string? hero) => BuilderIdentities.FirstOrDefault(i => string.Equals(HeroName(i), hero, StringComparison.OrdinalIgnoreCase));

    private async ValueTask<CompatibilityReply?> HandleDeckBuilderAsync(string method, string path, JsonElement? body, string? owner, CancellationToken cancellationToken)
    {
        if (!path.StartsWith("/api/deck-builder/", StringComparison.Ordinal)) return null;
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries)[2..];
        try
        {
            switch (method, parts)
            {
                case ("GET", ["catalog"]): return Reply(200, DeckCatalog());
                case ("POST", ["validate"]):
                    return Reply(200, Legality(Body<DeckDraftRequest>(body) ?? throw new RuleViolation("Missing deck.")));
                case ("GET", ["decks"]): return Reply(200, (decks?.VisibleTo(owner) ?? []).Select(SavedDeck));
                case ("POST", ["decks"]):
                    if (decks is null || owner is null) return Reject(503, "This host does not store decks.");
                    return await SaveDraftAsync(Body<SaveDraftRequest>(body) ?? throw new RuleViolation("Missing deck."), owner, cancellationToken);
                case ("DELETE", ["decks", var id]):
                    return Guid.TryParse(id, out var guid) && decks?.VisibleTo(owner).FirstOrDefault(d => DeckGuid(d.Ref) == guid) is { } gone && await decks.DeleteAsync(gone.Ref, owner, cancellationToken)
                        ? Reply(200, new { deleted = true }) : Reject(404, "That deck is not among your decks.");
                case ("POST", ["import"]):
                    return Reply(200, await BuilderImportAsync((Body<BuilderImportRequest>(body) ?? throw new RuleViolation("Missing deck ID.")).DeckId, cancellationToken));
            }
        }
        catch (Exception error) when (error is JsonException or RuleViolation) { return Reject(400, error.Message); }
        return Reject(400, "Sharing decks is online-only; the local host keeps decks on this computer.");
    }

    // --- Catalog (DeckCatalogDto) -------------------------------------------------------------------------------
    private object DeckCatalog() => deckCatalog ??= BuildCatalog();
    private IEnumerable<CardDefinition> BuilderCards()
    {
        var heroSets = catalog.Definitions.Values.Where(d => d.Type == "hero" && d.SetCode.Length > 0).Select(d => d.SetCode).ToHashSet();
        return catalog.Definitions.Values.Where(d => catalog.Supported.Contains(d.Id) && CardTypes.ContainsKey(d.Type)
            && !d.Rules.Has(Keyword.Linked) && !heroSets.Contains(d.SetCode) && (d.Aspect == "basic" || DeckRules.Aspects.Contains(d.Aspect)) && Canonical(d.Id) == d.Id);
    }
    private object BuildCatalog(Journey? journey = null)
    {
        var cards = BuilderCards().Where(d => journey == null || journey.Cards.Contains(d.Id))
            .OrderBy(d => d.Name, StringComparer.Ordinal).ThenBy(d => d.Id, StringComparer.Ordinal).Select(d => CatalogCard(d, 0)).ToArray();
        var heroes = BuilderIdentities.Where(i => journey == null || journey.Heroes.Contains(HeroName(i))).Select(i => catalog.Identities[i]).Select(i => new
        {
            name = HeroName(i.Id), alterEgo = catalog.Definitions[i.AlterEgoFace].Name, availability = 0, imageUrl = "/images/cards/" + i.HeroFace + ".jpg",
            signatureCards = DeckRules.Signature(catalog, i.Id).OrderBy(c => c.Key, StringComparer.Ordinal).Select(c => CatalogCard(catalog.Definitions[c.Key], c.Value)).ToArray(),
            faces = new[] { new { name = catalog.Definitions[i.HeroFace].Name, imageUrl = "/images/cards/" + i.HeroFace + ".jpg", kind = "Hero" }, new { name = catalog.Definitions[i.AlterEgoFace].Name, imageUrl = "/images/cards/" + i.AlterEgoFace + ".jpg", kind = "Alter-Ego" } },
        }).OrderBy(h => h.name, StringComparer.Ordinal).ToArray();
        return new { cards, heroes };
    }
    // The live catalog's cycles: The Rise of Red Skull box (with Hawkeye and Spider-Woman) is cycle 2.
    private object CatalogCard(CardDefinition d, int signatureQuantity) => new
    {
        id = d.Id, allIds = Printings.TryGetValue(d.Id, out var all) ? all.ToArray() : [d.Id], name = d.Name, type = CardTypes.GetValueOrDefault(d.Type, Title(d.Type)), aspect = d.Aspect == "hero" ? "Hero" : Title(d.Aspect), cost = Math.Max(0, d.Cost),
        isUnique = d.Unique, maxPerDeck = d.DeckLimit, isPermanent = d.Permanent, traits = d.Traits, resources = Resources(d).ToArray(), eventTypes = Array.Empty<string>(),
        cycle = d.PackCode == "trors" ? 2 : 1, cycleName = d.PackCode == "trors" ? "The Rise of Red Skull" : "Core Set & Wave 1 heroes", imageUrl = "/images/cards/" + d.Id + ".jpg",
        signatureQuantity, campaignBox = (string?)null, isUnreleased = false,
    };
    private static IEnumerable<string> Resources(CardDefinition d) => d.Resources.SelectMany(r => Enumerable.Repeat(Title(r.Symbol), Math.Max(1, r.Amount)));

    // --- Drafts --------------------------------------------------------------------------------------------------
    private (string Identity, string Aspect, Dictionary<string, int> Cards) Draft(DeckDraftRequest draft)
    {
        if (draft.DraftSlots is { Count: > 0 }) throw new RuleViolation("Remove draft-only cards before validating or saving a local deck.");
        var identity = IdentityNamed(draft.HeroName) ?? throw new RuleViolation("Choose a hero first.");
        var signature = DeckRules.Signature(catalog, identity);
        var cards = new Dictionary<string, int>(signature);
        foreach (var (code, quantity) in draft.Slots ?? []) if (quantity > 0 && !signature.ContainsKey(code)) cards[code] = quantity;
        var aspects = (draft.Aspects is { Count: > 0 } list ? list : [draft.Aspect ?? ""]).Select(a => a.ToLowerInvariant()).Where(DeckRules.Aspects.Contains).ToList();
        var aspect = catalog.Identities[identity].AspectCount == 2 && aspects.Count == 2 ? aspects[0] + "/" + aspects[1] : aspects.FirstOrDefault() ?? "";
        return (identity, aspect, cards);
    }
    private object Legality(DeckDraftRequest request, Journey? journey = null)
    {
        var (identity, aspect, cards) = Draft(request);
        var locked = journey == null ? null : Locked(journey, identity, cards.Keys);
        var check = DeckRules.Validate(catalog, identity, aspect.Length == 0 ? null : aspect, cards);
        var signature = DeckRules.Signature(catalog, identity);
        var known = cards.Where(c => catalog.Definitions.ContainsKey(c.Key)).Select(c => (Card: catalog.Definitions[c.Key], Quantity: c.Value)).ToList();
        var counted = known.Where(c => !c.Card.Permanent).ToList();
        return new
        {
            isLegal = check.IsValid && locked == null,
            problems = check.Errors.Concat(locked == null ? [] : new[]{locked}).Select(e => Problem(0, e)).Concat(check.Warnings.Select(w => Problem(1, w))).ToArray(),
            countedCards = check.Count, signatureCards = signature.Values.Sum(), slotCards = check.Count - counted.Where(c => signature.ContainsKey(c.Card.Id)).Sum(c => c.Quantity),
            permanentCards = known.Where(c => c.Card.Permanent).Sum(c => c.Quantity), minDeckSize = DeckRules.MinimumSize, maxDeckSize = DeckRules.MaximumSize,
            resourceCounts = known.SelectMany(c => Resources(c.Card).Select(r => (r, c.Quantity))).GroupBy(x => x.r).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity)),
            costCurve = counted.GroupBy(c => Math.Max(0, c.Card.Cost)).OrderBy(g => g.Key).ToDictionary(g => g.Key.ToString(CultureInfo.InvariantCulture), g => g.Sum(c => c.Quantity)),
            typeCounts = counted.GroupBy(c => CardTypes.GetValueOrDefault(c.Card.Type, Title(c.Card.Type))).ToDictionary(g => g.Key, g => g.Sum(c => c.Quantity)),
            averageCost = check.Count == 0 ? 0 : Math.Round(counted.Sum(c => Math.Max(0, c.Card.Cost) * c.Quantity) / (double)check.Count, 2),
        };
    }
    // Problem codes group the deck rules' messages (DeckProblemDto: severity 0 error, 1 warning).
    private static object Problem(int severity, string message) => new
    {
        severity, message, cardIds = Array.Empty<string>(),
        code = message switch
        {
            var m when m.StartsWith("A deck has", StringComparison.Ordinal) => "size",
            var m when m.StartsWith("The deck must include exactly", StringComparison.Ordinal) => "signature",
            var m when m.Contains("aspect", StringComparison.OrdinalIgnoreCase) => "aspect",
            var m when m.StartsWith("At most", StringComparison.Ordinal) => "copies",
            var m when m.Contains("unique", StringComparison.Ordinal) => "unique",
            _ => "card",
        },
    };
    private async Task<CompatibilityReply> SaveDraftAsync(SaveDraftRequest request, string owner, CancellationToken cancellationToken)
    {
        var draft = request.Draft ?? throw new RuleViolation("Missing deck.");
        var (identity, aspect, cards) = Draft(draft);
        var name = string.IsNullOrWhiteSpace(draft.Name) ? HeroName(identity) + " deck" : draft.Name.Trim();
        if (name.Length > 100) throw new RuleViolation("Keep the deck name to 100 characters.");
        long? reference = request.Id is { } id ? decks!.VisibleTo(owner).FirstOrDefault(d => DeckGuid(d.Ref) == id)?.Ref ?? throw new RuleViolation("That deck is not among your decks.") : null;
        // A two-aspect deck stores its first aspect; the deck rules find the pair.
        var saved = await decks!.SaveDraftAsync(reference, name, identity, aspect.Split('/')[0], cards, owner, cancellationToken);
        return Reply(200, SavedDeck(saved));
    }
    // SavedDraftDto. Slots leave out the identity kit, like the live builder's.
    private object SavedDeck(StoredDeck d)
    {
        var check = decks!.Check(d); var signature = DeckRules.Signature(catalog, d.Identity);
        var aspects = new[] { Title(DeckAspect(d.Aspect.Split('/')[0])), Title(check.Aspect2) }.Where(a => a.Length > 0).ToArray();
        return new
        {
            id = DeckGuid(d.Ref), deckRef = d.Ref, name = d.Name, heroName = HeroName(d.Identity), aspect = aspects[0], aspects, countedCards = check.Count, isLegal = check.IsValid,
            createdAt = d.ImportedAt, modifiedAt = d.ModifiedAt ?? d.ImportedAt, slots = CanonicalSlots(d.Cards.Where(c => !signature.ContainsKey(c.Key))),
            heroImageUrl = "/images/cards/" + catalog.Identities[d.Identity].HeroFace + ".jpg", isPublic = false, shareCode = (string?)null,
        };
    }

    // --- Import (BuilderImportDto) --------------------------------------------------------------------------------
    // A starter deck, a MarvelCDB deck this host already holds, or one fetched from MarvelCDB (the only network use).
    // The draft opens in the builder unsaved; cards the engine cannot play yet are listed as skipped.
    private async Task<object> BuilderImportAsync(long deckId, CancellationToken cancellationToken)
    {
        object Failed(string error) => new { draft = (object?)null, skipped = Array.Empty<object>(), sourceName = "", error };
        string identity, aspect, name; Dictionary<string, int> cards;
        if (deckId <= 0) return Failed("Enter a MarvelCDB deck ID or URL.");
        if (Precons.FirstOrDefault(d => d.Answers(deckId)) is { } precon) (identity, aspect, name, cards) = (precon.Identity, precon.Aspect, precon.PreconName.Length > 0 ? precon.PreconName : precon.Name, precon.Cards);
        else if (decks?.Find(deckId) is { } held && deckId < LocalDeckStore.LocalOffset) (identity, aspect, name, cards) = (held.Identity, held.Aspect, held.Name, held.Cards);
        else if (MarvelCdbDecks.IsMc4db(deckId)) return Failed("MC4DB decks cannot be fetched by this host. Download the deck file and import it instead.");
        else
        {
            var fetched = await marvelCdb.FetchAsync(deckId, cancellationToken);
            if (fetched.Json is null) return Failed(fetched.Error!);
            var parsed = DeckImport.FromMarvelCdbJson(catalog, fetched.Json);
            if (parsed.Deck is not { } deck) return Failed(string.Join("; ", parsed.Errors));
            (identity, aspect, name, cards) = (deck.Identity, deck.Aspect, deck.Name, deck.Cards);
        }
        if (!BuilderIdentities.Contains(identity)) return Failed(HeroName(identity) + " cannot be played locally yet.");
        var signature = DeckRules.Signature(catalog, identity);
        bool Playable(string code) => catalog.Supported.Contains(code) && catalog.Definitions.ContainsKey(code);
        var skipped = cards.Where(c => !signature.ContainsKey(c.Key) && !Playable(c.Key)).Select(c => new
        {
            code = c.Key, copies = c.Value, name = catalog.Definitions.TryGetValue(c.Key, out var d) ? d.Name : c.Key, reason = "Not playable locally yet", url = "https://marvelcdb.com/card/" + c.Key,
        }).ToArray();
        var check = DeckRules.Validate(catalog, identity, aspect.Length == 0 ? null : aspect, cards);
        var aspects = new[] { Title(DeckAspect(check.Aspect.Length > 0 ? check.Aspect : aspect)), Title(check.Aspect2) }.Where(a => a.Length > 0).ToArray();
        return new
        {
            draft = new { heroName = HeroName(identity), aspect = aspects[0], aspects, name, slots = CanonicalSlots(cards.Where(c => !signature.ContainsKey(c.Key) && Playable(c.Key))) },
            skipped, sourceName = "MarvelCDB #" + deckId.ToString(CultureInfo.InvariantCulture), error = (string?)null,
        };
    }
}
