using System.Collections.Concurrent;
using System.Text.Json;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Compatibility;

// One campaign run and its owner (a profile owner key; G2). GameIds lists the run's chapter games, newest last.
public sealed class StoredCampaignRun
{
    public int Version { get; set; } = 1;
    public string Owner { get; set; } = "";
    public CampaignRun Run { get; set; } = new();
    public List<string> GameIds { get; set; } = [];
}

// Campaign runs beside the saves (<data>/campaigns/<id>.json), written whole through a temporary file. A run that
// cannot be read is skipped with a message, like an imported deck, so one bad file does not stop the host.
public sealed class LocalCampaignStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly string directory;
    private readonly ConcurrentDictionary<int, StoredCampaignRun> runs = new();
    private readonly SemaphoreSlim writing = new(1, 1);

    public LocalCampaignStore(string directory)
    {
        this.directory = Path.GetFullPath(directory);
        Directory.CreateDirectory(this.directory);
        foreach (var path in Directory.GetFiles(this.directory, "*.json").Order(StringComparer.Ordinal))
        {
            try
            {
                var stored = JsonSerializer.Deserialize<StoredCampaignRun>(File.ReadAllText(path), Json) ?? throw new InvalidDataException("Empty campaign run");
                if (stored.Version != 1) throw new NotSupportedException("Unsupported campaign run version");
                if (string.IsNullOrEmpty(stored.Owner) || stored.Run.Seats.Count == 0) throw new InvalidDataException("Missing owner or seat");
                if (Path.GetFileNameWithoutExtension(path) != stored.Run.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)) throw new InvalidDataException("Campaign run file name does not match its ID");
                runs[stored.Run.Id] = stored;
            }
            catch (Exception error) when (error is JsonException or InvalidDataException or NotSupportedException)
            { Console.Error.WriteLine($"Skipped campaign run {Path.GetFileName(path)}: {error.Message}"); }
        }
    }

    // Callers hold Lock while they read or change a run, so a run's changes and its write happen together.
    public async Task<IDisposable> LockAsync(CancellationToken cancellationToken) { await writing.WaitAsync(cancellationToken); return new Release(writing); }
    private sealed class Release(SemaphoreSlim gate) : IDisposable { public void Dispose() => gate.Release(); }

    public IReadOnlyList<StoredCampaignRun> For(string? owner) => owner is null ? [] : runs.Values.Where(r => r.Owner == owner).OrderByDescending(r => r.Run.LastPlayedAt ?? r.Run.CreatedAt).ThenByDescending(r => r.Run.Id).ToList();
    public StoredCampaignRun? Find(int id, string? owner) => owner is not null && runs.TryGetValue(id, out var r) && r.Owner == owner ? r : null;
    public StoredCampaignRun? ForGame(string gameId, string? owner) => For(owner).FirstOrDefault(r => r.GameIds.Contains(gameId));
    public int NextId => runs.Count == 0 ? 1 : runs.Keys.Max() + 1;

    public void Save(StoredCampaignRun stored)
    {
        var path = Path.Combine(directory, stored.Run.Id.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".json");
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { JsonSerializer.Serialize(stream, stored, Json); stream.Flush(flushToDisk: true); }
            File.Move(temp, path, overwrite: true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
        runs[stored.Run.Id] = stored;
    }
    public void Delete(StoredCampaignRun stored)
    {
        File.Delete(Path.Combine(directory, stored.Run.Id.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".json"));
        runs.TryRemove(stored.Run.Id, out _);
    }
    // Signing in brings a browser's runs to the profile (like games and decks).
    public int Adopt(string from, string to)
    {
        var moved = 0;
        foreach (var stored in runs.Values.Where(r => r.Owner == from).ToList()) { stored.Owner = to; Save(stored); moved++; }
        return moved;
    }
}
