using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Kang;

// Master of Time modular set (pack toafk). Works with every villain; with Kang, the Kang (Master of Time) minion is a
// different character from each Kang villain and can be in play with him (The Once and Future Kang rulebook).
internal static class MasterOfTime
{
    public const string Kang = "11047";
    // Fear of Kang: the title "Kang" (each Kang villain and Kang (Master of Time)).
    public static bool IsKang(GameEngine e, GameState s, string id) => e.Definition(s, id).Name is var n && (n == "Kang" || n.StartsWith("Kang (", StringComparison.Ordinal));
}
// Toughness. Villainous. Kang (Master of Time) gets +1 SCH and +1 ATK for each obligation in your play area (the player he
// activates against, FFG ruling 270; solo, yours).
[Card("11047")]
internal sealed class KangMasterOfTime : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat is Stat.Attack or Stat.Scheme && s.Zones[Zone.Minions].Contains(source) ? GameEngine.AsEngagedPlayer(s, source, () => KangScenario.Obligations(e, s)) : 0; // "your play area": his engaged player's
}
// Incite 1. Surge. Boost: deal yourself 1 facedown encounter card.
[Card("11048")]
internal sealed class TimeDisplacedSoldier : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    { e.DealEncounter(s); Emit(s, "Boost", "Time-Displaced Soldier: you are dealt an encounter card.", id); }
}
// You cannot attack Kang (your identity only; allies can, FFG rulings 65 and 270).
// Alter-Ego Action: discard a random card from your hand → discard this obligation.
[Card("11049")]
internal sealed class FearOfKang : KangObligation
{
    protected override bool Pays(GameEngine e, GameState s, string card) => true;
    protected override bool RandomCost => true;
    protected override string CostText => "a random card";
    public override bool PreventsIdentityAttack(GameEngine e, GameState s, string source, string target) =>
        s.Zones[Zone.Supports].Contains(source) && MasterOfTime.IsKang(e, s, target);
}
// When Defeated: discard cards from the top of the encounter deck until a minion is discarded; put that minion into play
// engaged with the player who defeated this scheme.
[Card("11050")]
internal sealed class LightOfCenturiesSphere : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (e.DiscardUntil(s, d => d.Type == "minion") is { } minion) e.PutMinionIntoPlay(s, minion);
                else Emit(s, "WhenDefeated", "Light of Centuries Sphere: no minion was discarded.", id);
            });
    }
}
// When Revealed: Kang (Master of Time) activates against you. If he is not in play, search the encounter deck and discard
// pile for him and put him into play engaged with you. Shuffle the encounter deck.
[Card("11051")]
internal sealed class AncientGrudge : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.Minions].FirstOrDefault(c => s.Cards[c].DefinitionId == MasterOfTime.Kang) is { } kang)
        { e.Prepend(s, new Effect(EffectKind.Activate, kang, id, Detail: "normal")); return; }
        var found = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == MasterOfTime.Kang);
        if (found is not null) e.PutMinionIntoPlay(s, found);
        else Emit(s, "Fizzle", "Ancient Grudge: Kang (Master of Time) was not found.", id);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
