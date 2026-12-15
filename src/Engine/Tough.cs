namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine
{
    public static int FriendlyToughLimit(GameState s, string character) => Script(s, character).FriendlyToughLimit;

    // Losing the ability (including a blank text box) restores the ordinary one-card limit.
    private void ApplyToughLimits(GameState s)
    {
        foreach (var player in s.Players)
        {
            if (player.Eliminated || player.Status.Tough <= 1) continue;
            var extra = player.Status.Tough - FriendlyToughLimit(s, player.IdentityId);
            if (extra > 0) DiscardTough(s, player.IdentityId, extra);
        }
    }

    internal bool CanGainTough(GameState s, string character) =>
        CharacterStatus(s, character).Tough < FriendlyToughLimit(s, character);

    internal void GainTough(GameState s, string character)
    {
        if (CanGainTough(s, character)) CharacterStatus(s, character).Tough++;
    }

    internal int DiscardTough(GameState s, string character, int count = 1)
    {
        var status = CharacterStatus(s, character);
        var removed = Math.Min(status.Tough, count);
        status.Tough -= removed;
        for (int i = 0; i < removed; i++)
            QueueTriggers(s, CollectTriggers(s, new(EventKind.ToughDiscarded, character)), prepend: true);
        return removed;
    }
}
