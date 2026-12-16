namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine
{
    internal int VictorySchemes(GameState s) => s.Zones[Zone.VictoryDisplay]
        .Count(c => Definition(s, c).Type is "side_scheme" or "player_side_scheme");

    // RR Player Side Scheme Limit. Only the schemes in this game area compete for slots.
    private List<string> CountedPlayerSchemes(GameState s) => s.Zones[Zone.SideSchemes]
        .Where(id => Definition(s, id).Type == "player_side_scheme" && !Script(s, id).IgnoresPlayerSchemeLimit)
        .ToList();

    private void CheckPlayerSchemeLimit(GameState s, string source)
    {
        if (CountedPlayerSchemes(s).Count <= PlayerSchemeLimit(s)) return;
        var first = s.Players.IndexOf(AreaPlayers(s).First());
        Prepend(s, [.. AsCharacterPlayerOf(s, first, new Effect(EffectKind.PlayerSchemeLimit, source))]);
    }

    private static int PlayerSchemeLimit(GameState s) => PlayerCount(s) <= 2 ? 1 : 2;

    private void ResolvePlayerSchemeLimit(GameState s, Effect effect)
    {
        if (effect.TargetId is { } discard)
        {
            // Discarding over the limit does not defeat the scheme or grant Victory.
            Discard(s, discard);
        }
        var schemes = CountedPlayerSchemes(s);
        var limit = PlayerSchemeLimit(s);
        if (schemes.Count <= limit) return;
        Pause(s, effect.SourceId, $"Choose a player side scheme to discard (limit {limit}).",
            schemes.Select(id => (id, TargetName(s, id), new List<Effect> { effect with { TargetId = id } })).ToList());
    }
}
