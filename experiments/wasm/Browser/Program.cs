using System.Runtime.InteropServices.JavaScript;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]

public static partial class Program
{
    private static Probe probe = null!;
    public static void Main() { }

    [JSExport]
    public static string Load()
    {
        // Preserve the exact catalog bytes and paths in the worker's temporary filesystem.
        const string root = "/probe";
        Directory.CreateDirectory(root + "/content/cards");
        var assembly = typeof(Program).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("content/", StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var file = File.Create(Path.Combine(root, name));
            stream.CopyTo(file);
        }
        probe = new Probe(root);
        return probe.CatalogInfo();
    }

    [JSExport] public static string Oracle() => probe.Oracle();
    [JSExport] public static string Start(string save) => probe.Start(save);
    [JSExport] public static string Act(int index) => probe.Act(index);
}
