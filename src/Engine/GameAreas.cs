using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

// Separate game areas (M1.5, the Kang insert's "Create separate game areas"): a player's own main scheme, villain, side
// schemes, minions, attachments and environments. GameState.MainScheme, Villain(s) and the area zones are the views of the
// player acting now, so cards in one game area cannot affect another; the encounter deck and discard pile stay shared.
public sealed partial class GameEngine
{
    // A game area of its own for a player, with its main scheme and villain from the set-aside area.
    internal void CreateGameArea(GameState s, int player, string scheme, string villain, int villainStage)
    {
        s.Areas ??= []; s.Areas.Add(new GameArea()); var index = s.Areas.Count - 1;
        AsPlayer(s, player, () =>
        {
            s.Player.Area = index;
            Move(s, scheme, Zone.MainScheme);
            var d = Definition(s, scheme);
            s.MainScheme = new SchemeState { CardId = scheme, Limit = d.TargetThreat * PlayerCount(s), Threat = StartingThreat(s, d) };
            Move(s, villain, Zone.Villain);
            var enemy = new EnemyState { CardId = villain, Stage = villainStage };
            s.Villains.Add(enemy); s.ActiveVillain = 0;
            enemy.MaxHealth = enemy.Health = VillainHitPoints(s, villain);
            EntersPlay(s, villain);
            Emit(s, "GameArea", $"{Definition(s, s.Player.IdentityId).Name} faces {Definition(s, villain).Name} in {d.Name}.", scheme);
        });
    }
    // The other game areas with players still in the game.
    internal static List<int> OpenGameAreas(GameState s, int except) =>
        s.Players.Where(p => !p.Eliminated && p.Area is { } a && a != except).Select(p => p.Area!.Value).Distinct().ToList();
    // Join another game area (null: the central one): this area's main scheme and villain leave the game (with their
    // attachments); its other cards and its players move to the joined area; minions stay engaged with their players.
    internal void JoinGameArea(GameState s, int from, int? to)
    {
        var area = s.Areas![from];
        var leaving = area.Zones[Zone.Villain].Concat(area.Zones[Zone.MainScheme]).ToList();
        foreach (var attached in area.Zones[Zone.Attachments].Where(c => s.Cards[c].AttachedTo is { } host && leaving.Contains(host)).ToList()) Discard(s, attached);
        foreach (var card in leaving) { s.Cards[card].Counters.Clear(); Move(s, card, Zone.Removed); }
        var destination = s.AreaStorage(to);
        foreach (var (zone, ids) in area.Zones)
            foreach (var id in ids.ToList()) { ids.Remove(id); s.Cards[id] = s.Cards[id] with { Area = to }; destination[zone].Add(id); }
        var players = s.Players.Where(p => p.Area == from).ToList();
        foreach (var player in players) player.Area = to;
        area.Closed = true; area.Villains.Clear(); area.MainScheme = new();
        if (s.Players.All(p => p.Area is null)) s.Areas = null;
        var joined = to is { } index ? Definition(s, s.Areas![index].MainScheme.CardId).Name : Definition(s, s.StoredMainScheme.CardId).Name;
        Emit(s, "GameArea", string.Join(" and ", players.Where(p => !p.Eliminated).Select(p => Definition(s, p.IdentityId).Name)) + " join the game area of " + joined + ".");
    }
}
