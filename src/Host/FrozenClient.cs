using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.StaticFiles;

namespace MarvelChampions.Local.Host;

internal sealed class FrozenClient
{
    private readonly string rootDir;
    private readonly Dictionary<string, string> files = new(StringComparer.Ordinal);
    private readonly FileExtensionContentTypeProvider types = new();
    public string SnapshotId { get; }
    public string IndexFile { get; }
    public string ManifestId { get; }
    public const string ContentSecurityPolicy = "default-src 'self'; script-src 'self' 'unsafe-inline' 'unsafe-eval' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self' data:; media-src 'self' data: blob:; connect-src 'self'; worker-src 'none'; frame-src 'none'; object-src 'none'; base-uri 'self'";

    public FrozenClient(string root, bool rebuilt = false)
    {
        rootDir = root;
        using var current = Read(root, "vendor/client/current.json");
        SnapshotId = current.RootElement.GetProperty("snapshotId").GetString()!;
        var snapshotPath = $"vendor/client/{SnapshotId}/snapshot.json";
        using var snapshot = Read(root, snapshotPath);
        using var assets = Read(root, "assets/mvp/asset-map.json");
        using var prepared = Read(root, ".local/host-client/prepared.json");
        using var content = Read(root, "content/mvp-manifest.json");
        ManifestId = content.RootElement.GetProperty("manifestId").GetString()!;
        var preparation = prepared.RootElement;
        if (preparation.GetProperty("schemaVersion").GetInt32() != 1 || preparation.GetProperty("snapshotId").GetString() != SnapshotId)
            throw new InvalidDataException("Prepared client snapshot is stale; run scripts/build-host.sh");
        Verify(root, snapshotPath, preparation.GetProperty("snapshotManifestSha256").GetString()!);
        Verify(root, "assets/mvp/asset-map.json", preparation.GetProperty("assetMapSha256").GetString()!);
        Verify(root, "client-patches/bootstrap.mjs", preparation.GetProperty("patchSourceSha256").GetString()!);
        Verify(root, ".local/host-client/index.html", preparation.GetProperty("indexSha256").GetString()!);
        Verify(root, ".local/host-client/local-bootstrap.js", preparation.GetProperty("bootstrapSha256").GetString()!);
        Verify(root, "client-patches/board-demo.js", preparation.GetProperty("demoPatchSha256").GetString()!);
        Verify(root, ".local/host-client/demo-bootstrap.js", preparation.GetProperty("demoBootstrapSha256").GetString()!);
        Verify(root, "client-patches/continuity.js", preparation.GetProperty("continuityPatchSha256").GetString()!);
        Verify(root, "client-patches/i18n.js", preparation.GetProperty("i18nPatchSha256").GetString()!);
        Verify(root, ".local/host-client/engine-bootstrap.js", preparation.GetProperty("engineBootstrapSha256").GetString()!);
        foreach (var row in snapshot.RootElement.GetProperty("resources").EnumerateArray())
        {
            var relative = row.GetProperty("path").GetString()!;
            var physical = $"vendor/client/{SnapshotId}/{relative}";
            Verify(root, physical, row.GetProperty("sha256").GetString()!);
            files.Add('/' + relative, Within(root, physical));
        }
        foreach (var row in assets.RootElement.GetProperty("resources").EnumerateArray())
        {
            var physical = row.GetProperty("path").GetString()!;
            var full = Within(root, physical);
            if (!File.Exists(full))
            {
                if (Environment.GetEnvironmentVariable("MC_ALLOW_MISSING_ART") == "1") continue;
                throw new FileNotFoundException($"Card art missing ({physical}). Extract card-assets.zip into assets/ or run scripts/fetch-assets.py.", full);
            }
            Verify(root, physical, row.GetProperty("sha256").GetString()!);
            files.Add(row.GetProperty("localUrl").GetString()!, full);
        }
        if (rebuilt)
        {
            using var build = Read(root, ".local/rebuilt-client/build.json");
            var manifest = build.RootElement;
            if (manifest.GetProperty("schemaVersion").GetInt32() != 1 || manifest.GetProperty("snapshotId").GetString() != SnapshotId)
                throw new InvalidDataException("Rebuilt client snapshot is stale; run npm run build:client");
            Verify(root, snapshotPath, manifest.GetProperty("snapshotManifestSha256").GetString()!);
            foreach (var row in manifest.GetProperty("resources").EnumerateArray())
            {
                var relative = row.GetProperty("path").GetString()!;
                var replaces = '/' + row.GetProperty("replaces").GetString()!;
                if (!relative.StartsWith("_framework/", StringComparison.Ordinal) || !files.ContainsKey(replaces))
                    throw new InvalidDataException("Invalid rebuilt client resource");
                var physical = ".local/rebuilt-client/" + relative;
                Verify(root, physical, row.GetProperty("sha256").GetString()!);
                files.Remove(replaces);
                files.Add('/' + relative, Within(root, physical));
            }
        }
        IndexFile = Within(root, ".local/host-client/index.html");
        files["/index.html"] = IndexFile;
        files["/local-bootstrap.js"] = Within(root, ".local/host-client/local-bootstrap.js");
        files.Remove("/service-worker.js");
        var i18nRoot = Within(root, "content/i18n");
        if (Directory.Exists(i18nRoot))
        {
            foreach (var file in Directory.EnumerateFiles(i18nRoot, "*.json", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(i18nRoot, file).Replace('\\', '/');
                files["/i18n/" + rel] = Within(root, "content/i18n/" + rel);
            }
        }
        types.Mappings[".wasm"] = "application/wasm";
        types.Mappings[".dll"] = types.Mappings[".dat"] = types.Mappings[".pdb"] = "application/octet-stream";
        types.Mappings[".webmanifest"] = "application/manifest+json";
    }

    public string? PhysicalPath(string path) => files.TryGetValue(path, out var physical) ? physical : null;

    public IResult? FileResult(string path)
    {
        if (!files.TryGetValue(path, out var physical)) return null;
        return Results.File(physical, types.TryGetContentType(physical, out var type) ? type : "application/octet-stream");
    }

    // Localized card art: /images/cards/<lang>/<code>.<ext> serves assets/mvp/cards-<lang>/<code>.<ext>
    // when installed locally, falling back transparently to the pinned English card art.
    public IResult? LocalizedCardArt(string path)
    {
        const string prefix = "/images/cards/";
        if (!path.StartsWith(prefix, StringComparison.Ordinal)) return null;
        var rest = path[prefix.Length..];
        var slash = rest.IndexOf('/');
        if (slash <= 0 || slash != rest.LastIndexOf('/')) return null;
        var lang = rest[..slash].ToLowerInvariant();
        var file = rest[(slash + 1)..];
        if (lang == "alt" || lang == "en" || lang.Length < 2 || lang.Length > 8 || !lang.All(c => (c >= 'a' && c <= 'z') || c == '-'))
            return null;
        var dot = file.LastIndexOf('.');
        if (dot <= 0) return null;
        var code = file[..dot].ToLowerInvariant();
        if (code.Length == 0 || code.Length > 24 || !code.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'z')))
            return null;

        foreach (var ext in new[] { ".jpg", ".webp", ".png" })
        {
            var physical = Within(rootDir, $"assets/mvp/cards-{lang}/{code}{ext}");
            if (File.Exists(physical))
                return Results.File(physical, types.TryGetContentType(physical, out var type) ? type : "image/jpeg");
        }
        return FileResult($"/images/cards/{code}.jpg");
    }

    // VillainArt requests /images/cards/<CODE>.webp (uppercase); local card art is stored as lowercase .jpg.
    public IResult? CardArtWebpFallback(string path)
    {
        if (!path.StartsWith("/images/cards/", StringComparison.Ordinal) || !path.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
            return null;
        var code = path["/images/cards/".Length..^".webp".Length];
        return FileResult($"/images/cards/{code.ToLowerInvariant()}.jpg")
            ?? FileResult($"/images/cards/{code}.jpg");
    }

    private static JsonDocument Read(string root, string path) => JsonDocument.Parse(File.ReadAllBytes(Within(root, path)));
    private static void Verify(string root, string path, string expected)
    {
        using var stream = File.OpenRead(Within(root, path));
        if (!Convert.ToHexStringLower(SHA256.HashData(stream)).Equals(expected, StringComparison.Ordinal))
            throw new InvalidDataException($"Pinned file hash mismatch: {path}");
    }
    private static string Within(string root, string relative)
    {
        if (Path.IsPathRooted(relative) || relative.Split('/', '\\').Contains("..")) throw new InvalidDataException("Unsafe asset path");
        var rootFull = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) + Path.DirectorySeparatorChar;
        var result = Path.GetFullPath(Path.Combine(root, relative));
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!result.StartsWith(rootFull, comparison)) throw new InvalidDataException("Asset outside project");
        return result;
    }
}
