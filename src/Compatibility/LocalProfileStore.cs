using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MarvelChampions.Local.Compatibility;

// A local player profile (roadmap G1). No email: a profile is a name, optionally protected by a
// password. Games and imported decks belong to the owner key "profile:<Id>" while signed in.
public sealed record LocalProfile(string Id, string Name, DateTime CreatedAt, string? PasswordHash = null, string? Bio = null,
    string StandardDifficulty = "Standard I", string? ExpertDifficulty = null)
{
    public string OwnerKey => LocalProfileStore.OwnerPrefix + Id;
    public bool HasPassword => PasswordHash is not null;
}
// A signed-in browser. Only a hash of the cookie token is stored.
public sealed record ProfileSession(string TokenHash, string ProfileId, DateTime CreatedAt);

// Profiles and sessions beside the saves (<data>/profiles/): one <id>.json per profile and
// sessions.json. The marker adopted-legacy records that the first profile took over the decks
// imported before profiles existed.
public sealed class LocalProfileStore
{
    public const string OwnerPrefix = "profile:";
    public const int MaxNameLength = 40, MinPasswordLength = 6;
    private const int Iterations = 100_000;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly string directory;
    private readonly ConcurrentDictionary<string, LocalProfile> profiles = new();
    private readonly ConcurrentDictionary<string, ProfileSession> sessions = new();
    private readonly SemaphoreSlim writing = new(1, 1);

    public LocalProfileStore(string directory)
    {
        this.directory = Path.GetFullPath(directory);
        Directory.CreateDirectory(this.directory);
        foreach (var path in Directory.GetFiles(this.directory, "*.json").Where(p => Path.GetFileName(p) != "sessions.json").Order(StringComparer.Ordinal))
        {
            var profile = JsonSerializer.Deserialize<LocalProfile>(File.ReadAllText(path), Json) ?? throw new InvalidDataException("Empty profile: " + path);
            if (Path.GetFileNameWithoutExtension(path) != profile.Id || !ValidId(profile.Id)) throw new InvalidDataException("Profile file name does not match its identity: " + path);
            profiles[profile.Id] = profile;
        }
        var sessionPath = Path.Combine(this.directory, "sessions.json");
        if (File.Exists(sessionPath))
            foreach (var session in JsonSerializer.Deserialize<List<ProfileSession>>(File.ReadAllText(sessionPath), Json) ?? [])
                if (profiles.ContainsKey(session.ProfileId)) sessions[session.TokenHash] = session;
    }

    public IReadOnlyList<LocalProfile> All => profiles.Values.OrderBy(p => p.CreatedAt).ThenBy(p => p.Id, StringComparer.Ordinal).ToList();
    public LocalProfile? Find(string id) => profiles.GetValueOrDefault(id);
    public LocalProfile? FindByName(string? name) => Normalize(name) is { } n ? profiles.Values.FirstOrDefault(p => string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase)) : null;
    public static bool IsProfileOwner(string? owner) => owner?.StartsWith(OwnerPrefix, StringComparison.Ordinal) == true;
    public bool LegacyAdopted => File.Exists(Path.Combine(directory, "adopted-legacy"));

    // A name is required (trimmed, single-spaced, up to 40 characters); a password is optional.
    public async Task<(LocalProfile? Profile, string? Error)> CreateAsync(string? name, string? password, CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(name);
        if (normalized is null) return (null, "Enter a profile name.");
        if (normalized.Length > MaxNameLength) return (null, $"A profile name has at most {MaxNameLength} characters.");
        if (PasswordError(password) is { } error) return (null, error);
        await writing.WaitAsync(cancellationToken);
        try
        {
            if (FindByName(normalized) is not null) return (null, "A profile with that name already exists on this computer. Sign in instead.");
            var profile = new LocalProfile(Guid.NewGuid().ToString("N"), normalized, DateTime.UtcNow, string.IsNullOrEmpty(password) ? null : Hash(password));
            await WriteProfileAsync(profile, cancellationToken);
            return (profile, null);
        }
        finally { writing.Release(); }
    }

    // A profile without a password is signed into by name alone.
    public LocalProfile? Verify(string? name, string? password) =>
        FindByName(name) is { } profile && (profile.PasswordHash is null || password is not null && Matches(profile.PasswordHash, password)) ? profile : null;

    public async Task<string?> ChangePasswordAsync(string profileId, string? current, string? replacement, CancellationToken cancellationToken = default)
    {
        await writing.WaitAsync(cancellationToken);
        try
        {
            if (Find(profileId) is not { } profile) return "Profile not found.";
            if (profile.PasswordHash is { } hash && (current is null || !Matches(hash, current))) return "The current password is not correct.";
            if (string.IsNullOrEmpty(replacement)) return $"A new password has at least {MinPasswordLength} characters.";
            if (PasswordError(replacement) is { } error) return error;
            await WriteProfileAsync(profile with { PasswordHash = Hash(replacement) }, cancellationToken);
            return null;
        }
        finally { writing.Release(); }
    }

    public async Task<(LocalProfile? Profile, string? Error)> UpdateAsync(string profileId, string? displayName, string? bio, CancellationToken cancellationToken = default)
    {
        await writing.WaitAsync(cancellationToken);
        try
        {
            if (Find(profileId) is not { } profile) return (null, "Profile not found.");
            var name = displayName is null ? profile.Name : Normalize(displayName);
            if (name is null) return (null, "Enter a profile name.");
            if (name.Length > MaxNameLength) return (null, $"A profile name has at most {MaxNameLength} characters.");
            if (FindByName(name) is { } other && other.Id != profileId) return (null, "Another profile already uses that name.");
            var updated = profile with { Name = name, Bio = string.IsNullOrWhiteSpace(bio) ? null : bio.Trim() };
            await WriteProfileAsync(updated, cancellationToken);
            return (updated, null);
        }
        finally { writing.Release(); }
    }

    public async Task<LocalProfile?> SetDifficultyAsync(string profileId, string standard, string? expert, CancellationToken cancellationToken = default)
    {
        await writing.WaitAsync(cancellationToken);
        try
        {
            if (Find(profileId) is not { } profile) return null;
            var updated = profile with { StandardDifficulty = standard, ExpertDifficulty = expert };
            await WriteProfileAsync(updated, cancellationToken);
            return updated;
        }
        finally { writing.Release(); }
    }

    // Returns the cookie token; only its hash is kept.
    public async Task<string> StartSessionAsync(string profileId, CancellationToken cancellationToken = default)
    {
        var token = Base64Url(RandomNumberGenerator.GetBytes(32));
        await writing.WaitAsync(cancellationToken);
        try
        {
            if (!profiles.ContainsKey(profileId)) throw new InvalidOperationException("Profile not found");
            sessions[TokenHash(token)] = new(TokenHash(token), profileId, DateTime.UtcNow);
            await WriteSessionsAsync(cancellationToken);
            return token;
        }
        finally { writing.Release(); }
    }

    public LocalProfile? Resolve(string? token) =>
        !string.IsNullOrEmpty(token) && token.Length <= 64 && sessions.TryGetValue(TokenHash(token), out var session) ? Find(session.ProfileId) : null;

    public async Task EndSessionAsync(string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(token)) return;
        await writing.WaitAsync(cancellationToken);
        try { if (sessions.TryRemove(TokenHash(token), out _)) await WriteSessionsAsync(cancellationToken); }
        finally { writing.Release(); }
    }

    // True once: the first profile created on this host takes over the decks imported before profiles.
    public async Task<bool> ClaimLegacyAsync(CancellationToken cancellationToken = default)
    {
        await writing.WaitAsync(cancellationToken);
        try
        {
            var marker = Path.Combine(directory, "adopted-legacy");
            if (File.Exists(marker)) return false;
            await File.WriteAllTextAsync(marker, DateTime.UtcNow.ToString("O") + "\n", cancellationToken);
            return true;
        }
        finally { writing.Release(); }
    }

    public static string? PasswordError(string? password) =>
        string.IsNullOrEmpty(password) || password.Length >= MinPasswordLength ? null : $"A password has at least {MinPasswordLength} characters, or leave it empty.";
    private static string? Normalize(string? name) => string.IsNullOrWhiteSpace(name) ? null : string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    private static bool ValidId(string id) => id.Length == 32 && id.All(Uri.IsHexDigit);
    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private static string TokenHash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    private static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2-sha256${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
    }
    private static bool Matches(string stored, string password)
    {
        var parts = stored.Split('$');
        if (parts.Length != 4 || parts[0] != "pbkdf2-sha256" || !int.TryParse(parts[1], out var iterations)) return false;
        var key = Convert.FromBase64String(parts[3]);
        return CryptographicOperations.FixedTimeEquals(key, Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(parts[2]), iterations, HashAlgorithmName.SHA256, key.Length));
    }
    private async Task WriteProfileAsync(LocalProfile profile, CancellationToken cancellationToken)
    {
        await WriteAtomicAsync(Path.Combine(directory, profile.Id + ".json"), JsonSerializer.Serialize(profile, Json), cancellationToken);
        profiles[profile.Id] = profile;
    }
    private Task WriteSessionsAsync(CancellationToken cancellationToken) =>
        WriteAtomicAsync(Path.Combine(directory, "sessions.json"), JsonSerializer.Serialize(sessions.Values.OrderBy(s => s.CreatedAt).ToList(), Json), cancellationToken);
    private static async Task WriteAtomicAsync(string path, string content, CancellationToken cancellationToken)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { await File.WriteAllTextAsync(temporary, content, cancellationToken); File.Move(temporary, path, overwrite: true); }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
