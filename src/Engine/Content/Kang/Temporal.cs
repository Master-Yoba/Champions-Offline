using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Kang;

// Temporal modular set (pack toafk; Kang's recommended set, difficulty 4). Works with every villain.

// Quickstrike (keyword). Boost: you are stunned.
[Card("11030")]
internal sealed class AncientWarrior : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    { s.Player.Status.Stunned = 1; Emit(s, "Status", "Ancient Warrior: you are stunned.", id); }
}
// Forced Interrupt: when Chitauri Soldier attacks you, discard the top card of the encounter deck → take indirect damage
// equal to the number of boost icons on that card.
[Card("11031")]
internal sealed class ChitauriSoldier : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AttackInitiated || ev.SourceId != id || ev.AtAlly) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            var icons = e.DiscardEncounterCards(s, 1).Sum(c => e.BoostIcons(s, c));
            Emit(s, "ForcedInterrupt", $"Chitauri Soldier: {icons} boost icon(s) discarded; {icons} indirect damage.", id);
            if (icons > 0) e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: icons));
        });
    }
}
// Toughness (keyword). Tyrannosaurus Rex's attacks gain piercing.
[Card("11032")]
internal sealed class TyrannosaurusRex : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Piercing && source == target ? 1 : 0;
}
// Forced Interrupt: when this scheme is defeated, shuffle it into the encounter deck instead of discarding it.
[Card("11033")]
internal sealed class TimePortal : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (!s.Zones[Zone.EncounterDiscard].Contains(id)) return;
                // Into the encounter deck, even from Red Skull's side-scheme deck (FFG ruling 40, July 2023).
                s.Cards[id].Pile = null; Move(s, id, Zone.EncounterDeck); Shuffle(s, Zone.EncounterDeck, e.Rng);
                Emit(s, "Shuffle", "Time Portal is shuffled into the encounter deck instead of being discarded.", id);
            });
    }
}
