using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Vision;

// Vision's nemesis set: Ultron with his own Ultron Drones environment (26031), which gives facedown Drone minions made from a
// player's deck the same base values as the core set's (01140). Against the Ultron scenario both may be in play: a Drone is
// made through the core set's, which Upgraded Drones attaches to.
internal static class NemesisDrones
{
    public const string Environment = "26031";
    public static string? InPlay(GameState s) => s.Zones[Zone.Environments].Where(c => s.Cards[c].DefinitionId is CoreSet.Drones.Environment or Environment)
        .OrderBy(c => s.Cards[c].DefinitionId == CoreSet.Drones.Environment ? 0 : 1).FirstOrDefault();
    // "Put the top card of your deck into play facedown, engaged with you as a Drone minion", when Ultron Drones is in play.
    public static void Put(GameEngine e, GameState s, int count = 1)
    {
        for (var i = 0; i < count && InPlay(s) is { } environment; i++) e.PutFacedownMinion(s, environment);
    }
}
// Ultron (nemesis minion). Toughness. [star] Forced Interrupt: when Ultron attacks you, if Ultron Drones is in play, put the top
// card of your deck into play facedown, engaged with you as a Drone minion.
[Card("26029")]
internal sealed class UltronNemesis : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackInitiated && ev.SourceId == id && !ev.AtAlly && NemesisDrones.InPlay(s) is not null)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => NemesisDrones.Put(e, s));
    }
}
// Ultron Unleashed (nemesis side scheme). When Revealed: search the encounter deck, discard pile, and set-aside area for Ultron
// Drones and put it into play. Shuffle the encounter deck. Each player puts the top card of their deck into play facedown,
// engaged with them as a Drone minion.
[Card("26030")]
internal sealed class UltronUnleashed : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var drones = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.SetAside])
            .FirstOrDefault(c => s.Cards[c].DefinitionId is NemesisDrones.Environment or CoreSet.Drones.Environment);
        if (drones is not null)
        {
            Move(s, drones, Zone.Environments); s.Cards[drones].Pile = null; e.EntersPlay(s, drones);
            Emit(s, "Environment", "Ultron Unleashed puts Ultron Drones into play.", drones);
        }
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        GameEngine.EachPlayer(s, id, () => NemesisDrones.Put(e, s));
    }
}
// Relentless Android. When Revealed: if Ultron Drones is in play, put the top 2 cards of your deck into play facedown, engaged
// with you as Drone minions. Otherwise, discard 2 random cards from your hand.
[Card("26032")]
internal sealed class RelentlessAndroid : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (NemesisDrones.InPlay(s) is not null) { NemesisDrones.Put(e, s, 2); return; }
        e.RandomDiscard(s); e.RandomDiscard(s);
    }
}
