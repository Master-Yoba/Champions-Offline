namespace MarvelChampions.Local.Engine.Content.Deadpool;

internal static class Icons
{
    public static int Count(GameEngine e,GameState s) => e.AccelerationSources(s).Sum(a => a.Count) +
        e.CrisisSources(s).Sum(c => e.Definition(s,c).Crisis) + e.AmplifyIcons(s) + e.HazardIcons(s);
}
