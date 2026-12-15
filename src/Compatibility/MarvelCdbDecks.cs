using System.Net;
using System.Net.Http.Headers;

namespace MarvelChampions.Local.Compatibility;

public sealed record DeckFetch(string? Json, string? Error, bool Unreachable = false);

// The host's only internet access (docs/progress/c4.md): reading a public MarvelCDB deck when
// the player validates a MarvelCDB deck ID or URL. The client encodes the source in the ID
// (the frozen client's DeckReference): below 500,000,000 a published decklist (or a shared
// deck with the same number), +500,000,000 a shared unpublished deck, +1,000,000,000 and
// +1,500,000,000 MC4DB, and +2,000,000,000 a local deck.
public sealed class MarvelCdbDecks(HttpClient? http)
{
    public const string DefaultBaseUrl = "https://marvelcdb.com/";
    public const long DeckOffset = 500_000_000L, Mc4dbOffset = 1_000_000_000L;
    public const int MaximumBytes = Engine.DeckImport.MaximumBytes;
    public bool Enabled => http is not null;

    public static HttpClient CreateClient(string baseUrl) => new(new SocketsHttpHandler { AllowAutoRedirect = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
    { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(10), DefaultRequestHeaders = { Accept = { new MediaTypeWithQualityHeaderValue("application/json") } } };

    public static bool IsMarvelCdb(long deckId) => deckId is > 0 and < Mc4dbOffset;
    public static bool IsMc4db(long deckId) => deckId is >= Mc4dbOffset and < LocalDeckStore.LocalOffset;

    public async Task<DeckFetch> FetchAsync(long deckId, CancellationToken cancellationToken)
    {
        if (!IsMarvelCdb(deckId)) return new(null, "Not a MarvelCDB deck ID");
        if (http is null) return new(null, "MarvelCDB import is turned off on this host. Download the deck's Text or Octgn file from MarvelCDB and import that file instead.", true);
        var shared = deckId >= DeckOffset; var site = shared ? deckId - DeckOffset : deckId;
        var paths = shared ? new[] { $"api/public/deck/{site}.json" } : [$"api/public/decklist/{site}.json", $"api/public/deck/{site}.json"];
        foreach (var path in paths)
        {
            try
            {
                using var response = await http.GetAsync(path, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized || IsRedirect(response.StatusCode)) continue;
                if (!response.IsSuccessStatusCode) return new(null, $"MarvelCDB answered {(int)response.StatusCode}; try again later or import the deck file instead.", true);
                if (response.Content.Headers.ContentLength > MaximumBytes) return new(null, "The MarvelCDB deck is too large");
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                var buffer = new byte[MaximumBytes + 1]; var read = 0;
                while (read < buffer.Length && await stream.ReadAsync(buffer.AsMemory(read), cancellationToken) is var n && n > 0) read += n;
                if (read > MaximumBytes) return new(null, "The MarvelCDB deck is too large");
                var text = System.Text.Encoding.UTF8.GetString(buffer, 0, read);
                // A private deck answers with an HTML page or an empty body rather than JSON.
                if (!text.TrimStart().StartsWith('{')) continue;
                return new(text, null);
            }
            catch (Exception error) when (error is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
            {
                return new(null, "MarvelCDB could not be reached, so this deck cannot be imported by ID right now. Download the deck's Text or Octgn file from MarvelCDB and import that file instead.", true);
            }
        }
        return new(null, shared
            ? "MarvelCDB would not share that deck. It is unpublished, so MarvelCDB only shares it if deck sharing is on in your MarvelCDB profile settings. You can also download its Text or Octgn file and import that."
            : "Deck not found on MarvelCDB. Check the ID; an unpublished deck must be published, or shared from your MarvelCDB profile settings.");
    }
    private static bool IsRedirect(HttpStatusCode code) => (int)code is >= 300 and < 400;
}
