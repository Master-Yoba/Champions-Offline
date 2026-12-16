using System.IO.Compression;

namespace MarvelChampions.Offline.Launcher;

internal static class AssetArchive
{
    public static void Extract(string zipPath, string packageRoot, Action<int, int>? onProgress = null)
    {
        var rootFull = Path.TrimEndingDirectorySeparator(Path.GetFullPath(packageRoot)) + Path.DirectorySeparatorChar;
        var existingMapPath = Path.Combine(packageRoot, "assets", "mvp", "asset-map.json");
        var keepExistingMap = File.Exists(existingMapPath);

        using var archive = ZipFile.OpenRead(zipPath);
        var entries = archive.Entries.Where(e => !string.IsNullOrEmpty(e.Name)).ToList();
        int total = entries.Count;
        int done = 0;

        foreach (var entry in entries)
        {
            var normalized = entry.FullName.Replace('\\', '/');
            if (!normalized.StartsWith("assets/mvp/", StringComparison.Ordinal) || normalized.Contains(".."))
                throw new InvalidDataException($"Unexpected archive path: {entry.FullName}");

            // Never overwrite the release's pinned asset-map.json with an older/different one from an art archive.
            if (keepExistingMap && normalized.Equals("assets/mvp/asset-map.json", StringComparison.OrdinalIgnoreCase))
            {
                done++;
                onProgress?.Invoke(done, total);
                continue;
            }

            var dest = Path.GetFullPath(Path.Combine(packageRoot, normalized));
            var cmp = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!dest.StartsWith(rootFull, cmp))
                throw new InvalidDataException($"Path escapes package root: {entry.FullName}");

            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            entry.ExtractToFile(dest, overwrite: true);

            done++;
            if (done % 50 == 0 || done == total)
                onProgress?.Invoke(done, total);
        }
    }

    public static int ExtractLocalized(string zipPath, string packageRoot, string lang, Action<int, int>? onProgress = null)
    {
        var codeLang = (lang ?? "").Trim().ToLowerInvariant();
        if (codeLang.Length < 2 || codeLang.Length > 8 || codeLang == "en" || codeLang == "alt"
            || !codeLang.All(c => (c >= 'a' && c <= 'z') || c == '-'))
            throw new InvalidDataException($"Invalid card language code: {lang}");

        var targetDir = Path.GetFullPath(Path.Combine(packageRoot, "assets", "mvp", "cards-" + codeLang));
        var targetRoot = Path.TrimEndingDirectorySeparator(targetDir) + Path.DirectorySeparatorChar;
        Directory.CreateDirectory(targetDir);

        using var archive = ZipFile.OpenRead(zipPath);
        var entries = archive.Entries.Where(e => !string.IsNullOrEmpty(e.Name)).ToList();
        int total = entries.Count;
        int done = 0;
        int extracted = 0;
        var cmp = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        foreach (var entry in entries)
        {
            var normalized = entry.FullName.Replace('\\', '/');
            if (normalized.Contains("..") || normalized.StartsWith('/'))
                throw new InvalidDataException($"Unexpected localized archive path: {entry.FullName}");

            var ext = Path.GetExtension(entry.Name).ToLowerInvariant();
            if (ext is ".jpg" or ".jpeg" or ".webp" or ".png")
            {
                var stem = Path.GetFileNameWithoutExtension(entry.Name).ToLowerInvariant();
                if (stem.Length > 0 && stem.Length <= 24 && stem.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'z')))
                {
                    var dest = Path.GetFullPath(Path.Combine(targetDir, stem + (ext == ".jpeg" ? ".jpg" : ext)));
                    if (!dest.StartsWith(targetRoot, cmp))
                        throw new InvalidDataException($"Path escapes localized card folder: {entry.FullName}");
                    entry.ExtractToFile(dest, overwrite: true);
                    extracted++;
                }
            }

            done++;
            if (done % 50 == 0 || done == total)
                onProgress?.Invoke(done, total);
        }

        return extracted;
    }

    public static int RunSelfTest()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "champions-offline-launcher-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var root = Path.Combine(tmp, "pkg");
            var mapPath = Path.Combine(root, "assets", "mvp", "asset-map.json");
            Directory.CreateDirectory(Path.GetDirectoryName(mapPath)!);
            const string pinnedMap = "{\"pinned\":true,\"resources\":[]}\n";
            File.WriteAllText(mapPath, pinnedMap);

            // 1. Valid art zip with a conflicting asset-map.json must NOT overwrite the pinned asset-map.json
            var goodZip = Path.Combine(tmp, "good.zip");
            using (var zf = ZipFile.Open(goodZip, ZipArchiveMode.Create))
            {
                var mapEntry = zf.CreateEntry("assets/mvp/asset-map.json");
                using (var w = new StreamWriter(mapEntry.Open())) w.Write("{\"poisoned\":true}");
                var cardEntry = zf.CreateEntry("assets/mvp/cards/01001a.webp");
                using (var w = new StreamWriter(cardEntry.Open())) w.Write("RIFF0000WEBP");
            }
            Extract(goodZip, root);
            if (File.ReadAllText(mapPath) != pinnedMap)
                throw new Exception("FAIL: pinned asset-map.json was overwritten during extraction!");
            if (!File.Exists(Path.Combine(root, "assets", "mvp", "cards", "01001a.webp")))
                throw new Exception("FAIL: card asset was not extracted!");

            // 2. Zip with path traversal must be rejected
            var badZip = Path.Combine(tmp, "bad.zip");
            using (var zf = ZipFile.Open(badZip, ZipArchiveMode.Create))
            {
                var evil = zf.CreateEntry("assets/mvp/../../evil.txt");
                using (var w = new StreamWriter(evil.Open())) w.Write("nope");
            }
            var rejected = false;
            try { Extract(badZip, root); } catch (InvalidDataException) { rejected = true; }
            if (!rejected)
                throw new Exception("FAIL: path traversal archive was not rejected!");

            // 3. Zip with entry outside assets/mvp/ must be rejected
            var outsideZip = Path.Combine(tmp, "outside.zip");
            using (var zf = ZipFile.Open(outsideZip, ZipArchiveMode.Create))
            {
                var evil = zf.CreateEntry("app/Host.dll");
                using (var w = new StreamWriter(evil.Open())) w.Write("nope");
            }
            rejected = false;
            try { Extract(outsideZip, root); } catch (InvalidDataException) { rejected = true; }
            if (!rejected)
                throw new Exception("FAIL: outside-assets archive was not rejected!");

            // 4. Localized partial card-art ZIP extracts into assets/mvp/cards-ru/ without touching English art or asset-map.json
            var ruZip = Path.Combine(tmp, "cards-ru.zip");
            using (var zf = ZipFile.Open(ruZip, ZipArchiveMode.Create))
            {
                var cardEntry = zf.CreateEntry("cards-ru/01001A.jpg");
                using (var w = new StreamWriter(cardEntry.Open())) w.Write("RU-FAKE-JPG");
            }
            var ruCount = ExtractLocalized(ruZip, root, "ru");
            if (ruCount != 1)
                throw new Exception($"FAIL: expected 1 localized card extracted, got {ruCount}");
            var ruDest = Path.Combine(root, "assets", "mvp", "cards-ru", "01001a.jpg");
            if (!File.Exists(ruDest) || File.ReadAllText(ruDest) != "RU-FAKE-JPG")
                throw new Exception("FAIL: localized card asset was not extracted to lowercase path!");
            if (File.ReadAllText(mapPath) != pinnedMap)
                throw new Exception("FAIL: localized extraction altered pinned asset-map.json!");

            Console.WriteLine("Launcher self-test passed (asset-map preservation + archive safety + localized art).");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
        finally
        {
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, recursive: true); } catch { }
        }
    }
}
