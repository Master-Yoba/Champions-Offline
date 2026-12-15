using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Compatibility;

// One imported deck. Ref is the ID the client uses: a MarvelCDB ID for fetched decks
// (cached so they validate offline later) or a local ID (DeckReference.LocalDeckOffset + n)
// for imported files. Cards exclude the identity. Owners are profile owner keys or, while signed
// out, browser keys (G1); a deck saved before profiles has none and is visible to everyone until
// the first profile adopts it. A deck built in the client's deck builder (G4, Source "builder") may be illegal while it
// is being built; every deck is checked when it is used. ModifiedAt: the builder's last save.
public sealed record StoredDeck(long Ref, string Name, string Identity, string Aspect, Dictionary<string, int> Cards, string Source, DateTime ImportedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] List<string>? Owners = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTime? ModifiedAt = null)
{
    public const string BuilderSource = "builder";
    public bool Legacy => Owners is not { Count: > 0 };
    public bool VisibleTo(string? owner) => Legacy || owner is not null && Owners!.Contains(owner);
}

// Imported decks beside the saves (<data>/decks/<ref>.json). A MarvelCDB deck is stored once and
// can belong to several owners. A deck whose hero is no longer known is skipped; one that no longer validates
// (for example after a content change) is kept and shown as illegal.
public sealed class LocalDeckStore
{
    public const long LocalOffset = 2_000_000_000L;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly string directory;
    private readonly Catalog catalog;
    private readonly ConcurrentDictionary<long, StoredDeck> decks = new();
    private readonly SemaphoreSlim writing = new(1, 1);

    public LocalDeckStore(string directory, Catalog catalog)
    {
        this.directory = Path.GetFullPath(directory); this.catalog = catalog;
        Directory.CreateDirectory(this.directory);
        foreach (var path in Directory.GetFiles(this.directory, "*.json").Order(StringComparer.Ordinal))
        {
            try
            {
                var deck = JsonSerializer.Deserialize<StoredDeck>(File.ReadAllText(path), Json) ?? throw new InvalidDataException("Empty deck");
                if (Path.GetFileNameWithoutExtension(path) != deck.Ref.ToString(System.Globalization.CultureInfo.InvariantCulture)) throw new InvalidDataException("Deck file name does not match its reference");
                if (!catalog.Identities.ContainsKey(deck.Identity)) throw new InvalidDataException("Unknown hero " + deck.Identity);
                decks[deck.Ref] = deck;
            }
            catch (Exception error) when (error is JsonException or InvalidDataException or NotSupportedException or KeyNotFoundException)
            { Console.Error.WriteLine($"Skipped imported deck {Path.GetFileName(path)}: {error.Message}"); }
        }
    }

    public IReadOnlyList<StoredDeck> All => decks.Values.OrderByDescending(d => d.ImportedAt).ThenBy(d => d.Ref).ToList();
    public IReadOnlyList<StoredDeck> VisibleTo(string? owner) => All.Where(d => d.VisibleTo(owner)).ToList();
    public StoredDeck? Find(long reference) => decks.GetValueOrDefault(reference);
    public StoredDeck? Find(long reference, string? owner) => Find(reference) is { } deck && deck.VisibleTo(owner) ? deck : null;
    public DeckCheck Check(StoredDeck deck) => DeckRules.Validate(catalog, deck.Identity, deck.Aspect, deck.Cards);

    // Stores a valid deck for `owner` under `reference`, or under the next local ID when it is null.
    // A MarvelCDB deck saved again keeps its other owners.
    public async Task<StoredDeck> SaveAsync(ImportedDeck imported, string source, long? reference, string? owner, CancellationToken cancellationToken)
    {
        if (!imported.Check.IsValid) throw new InvalidOperationException("Only legal decks are stored");
        await writing.WaitAsync(cancellationToken);
        try
        {
            var id = reference ?? Math.Max(LocalOffset, decks.Keys.Where(k => k > LocalOffset).DefaultIfEmpty(LocalOffset).Max()) + 1;
            var owners = (decks.GetValueOrDefault(id)?.Owners ?? []).Append(owner).OfType<string>().Distinct().ToList();
            var deck = new StoredDeck(id, imported.Name, imported.Identity, imported.Aspect, imported.Cards, source, DateTime.UtcNow, owners.Count > 0 ? owners : null);
            await WriteAsync(deck, cancellationToken);
            return deck;
        }
        finally { writing.Release(); }
    }

    // The deck builder's save (G4): an owner's own builder or file deck is updated in place; any other deck it edits
    // (a MarvelCDB deck, which other owners may share) becomes a new local deck and leaves the owner's list.
    public async Task<StoredDeck> SaveDraftAsync(long? reference, string name, string identity, string aspect, Dictionary<string, int> cards, string owner, CancellationToken cancellationToken)
    {
        await writing.WaitAsync(cancellationToken);
        try
        {
            var now = DateTime.UtcNow;
            var existing = reference is { } r ? Find(r, owner) : null;
            if (existing is not null && existing.Ref > LocalOffset && existing.Owners is [var only] && only == owner)
            {
                var updated = existing with { Name = name, Identity = identity, Aspect = aspect, Cards = cards, ModifiedAt = now };
                await WriteAsync(updated, cancellationToken);
                return updated;
            }
            var id = Math.Max(LocalOffset, decks.Keys.Where(k => k > LocalOffset).DefaultIfEmpty(LocalOffset).Max()) + 1;
            var deck = new StoredDeck(id, name, identity, aspect, cards, StoredDeck.BuilderSource, now, [owner], now);
            await WriteAsync(deck, cancellationToken);
            // A legacy deck (shared by everyone until a profile adopts it) stays as it was.
            if (existing is { Legacy: false })
            {
                var remaining = existing.Owners!.Where(o => o != owner).ToList();
                if (remaining.Count > 0) await WriteAsync(existing with { Owners = remaining }, cancellationToken);
                else { decks.TryRemove(existing.Ref, out _); File.Delete(PathFor(existing.Ref)); }
            }
            return deck;
        }
        finally { writing.Release(); }
    }

    // Adds `owner` to a deck it may already use (a cached MarvelCDB deck while offline).
    public async Task<StoredDeck?> AddOwnerAsync(long reference, string? owner, CancellationToken cancellationToken)
    {
        await writing.WaitAsync(cancellationToken);
        try
        {
            if (Find(reference) is not { } deck) return null;
            if (owner is null || deck.Legacy || deck.Owners!.Contains(owner)) return deck;
            var updated = deck with { Owners = [.. deck.Owners, owner] };
            await WriteAsync(updated, cancellationToken);
            return updated;
        }
        finally { writing.Release(); }
    }

    // Removes the deck from `owner`'s decks; the file goes when no owner remains.
    public async Task<bool> DeleteAsync(long reference, string? owner, CancellationToken cancellationToken)
    {
        await writing.WaitAsync(cancellationToken);
        try
        {
            if (Find(reference, owner) is not { } deck) return false;
            var remaining = deck.Legacy ? [] : deck.Owners!.Where(o => o != owner).ToList();
            if (remaining.Count > 0) { await WriteAsync(deck with { Owners = remaining }, cancellationToken); return true; }
            decks.TryRemove(reference, out _);
            File.Delete(PathFor(reference));
            return true;
        }
        finally { writing.Release(); }
    }

    // Signing in (G1): the browser's decks become the profile's; with `legacy`, so do the decks
    // saved before profiles existed. Returns the number of decks changed.
    public async Task<int> AdoptAsync(string from, string to, bool legacy, CancellationToken cancellationToken)
    {
        await writing.WaitAsync(cancellationToken);
        try
        {
            var changed = 0;
            foreach (var deck in decks.Values.ToList())
            {
                if (!(legacy && deck.Legacy) && deck.Owners?.Contains(from) != true) continue;
                var owners = (deck.Owners ?? []).Where(o => o != from).Append(to).Distinct().ToList();
                await WriteAsync(deck with { Owners = owners }, cancellationToken);
                changed++;
            }
            return changed;
        }
        finally { writing.Release(); }
    }

    private string PathFor(long reference) => Path.Combine(directory, reference.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".json");
    private async Task WriteAsync(StoredDeck deck, CancellationToken cancellationToken)
    {
        var path = PathFor(deck.Ref);
        var temporary = path + ".tmp";
        await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(deck, Json), cancellationToken);
        File.Move(temporary, path, overwrite: true);
        decks[deck.Ref] = deck;
    }
}
