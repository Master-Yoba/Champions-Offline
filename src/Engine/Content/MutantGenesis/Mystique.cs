using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

// The Mystique modular set (Mutant Genesis rulebook, "Mystique Modular Set"). Her Shapeshifter treacheries are shuffled into the
// revealing player's deck; drawn, they stay in hand (drawing one counts as drawing a card) and trigger their Forced Response. A
// player may discard one whenever they could discard a player card from hand, and discarded from a hand or deck it goes to the
// encounter discard pile.
internal static class Shapeshifters
{
    public const string Trait = "Shapeshifter", Mystique = "32080";
    // When Revealed: shuffle this card into your deck; it gains surge.
    public static void ShuffleIntoDeck(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].Zone is not (Zone.Resolving or Zone.EncounterDiscard)) return;
        Move(s, id, Zone.PlayerDeck); Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Shuffle", $"{e.Definition(s, id).Name} is shuffled into {e.DisplayName(s, s.Player.IdentityId)}'s deck.", id);
        e.Surge(s, id);
    }
}
internal abstract class ShapeshifterTreachery : CardScript
{
    public override bool DiscardsToEncounterPile => true;
    public override bool RespondsWhenEnteringHand => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id) => Shapeshifters.ShuffleIntoDeck(e, s, id);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != EnteredHandDetail) { base.HandleEffect(e, s, effect); return; }
        if (s.Cards[effect.SourceId].Zone == Zone.Hand) EnteredHand(e, s, effect.SourceId);
    }
}
// Infiltration. When Revealed: shuffle this card into your deck; it gains surge. Forced Response: after this card enters your
// hand, discard an ally or support you control.
[Card("32082")]
internal sealed class Infiltration : ShapeshifterTreachery
{
    public override void EnteredHand(GameEngine e, GameState s, string id)
    {
        var cards = s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Where(c => Controls(s, c) && e.CanLeavePlay(s, c)).ToList();
        if (cards.Count == 0) { Emit(s, "ForcedResponse", "Infiltration: you control no ally or support to discard.", id); return; }
        e.Pause(s, id, "Infiltration: discard an ally or support you control.", cards.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "discard") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "discard" || effect.TargetId is not { } card) { base.HandleEffect(e, s, effect); return; }
        if (s.Cards[card].Zone is Zone.Allies or Zone.Supports) { Emit(s, "Discard", $"Infiltration: {e.TargetName(s, card)} is discarded.", effect.SourceId, card); e.Discard(s, card); }
    }
}
// Shapeshifter Surprise. When Revealed: shuffle this card into your deck; it gains surge. Forced Response: after this card enters
// your hand, Mystique activates against you. Otherwise, search the encounter deck and discard pile for Mystique and reveal her.
[Card("32083")]
internal sealed class ShapeshifterSurprise : ShapeshifterTreachery
{
    public override void EnteredHand(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.Minions].FirstOrDefault(c => s.Cards[c].DefinitionId == Shapeshifters.Mystique) is { } mystique)
        {
            Emit(s, "ForcedResponse", "Shapeshifter Surprise: Mystique activates against you.", id);
            e.Prepend(s, new Effect(EffectKind.Activate, mystique, Detail: "normal"));
            return;
        }
        var found = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == Shapeshifters.Mystique);
        Emit(s, "Search", found is null ? "Shapeshifter Surprise: Mystique is not found." : "Shapeshifter Surprise: Mystique is found and revealed.", id);
        RedSkull.ZolaLab.Reveal(e, s, found);
    }
}
// Mystique (minion). Toughness. Players cannot attack the villain. [star] Mystique's SCH is equal to the villain's SCH, and her
// ATK is equal to the villain's ATK.
[Card(Shapeshifters.Mystique)]
internal sealed class MystiqueMinion : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat is Stat.Attack or Stat.Scheme && s.Zones[Zone.Minions].Contains(source) && GameEngine.VillainOf(s, s.Villain.CardId) is { } v && !v.Defeated
            ? e.Value(s, v.CardId, stat) : 0;
    public override bool PreventsAttack(GameEngine e, GameState s, string source, string target) =>
        s.Zones[Zone.Minions].Contains(source) && GameEngine.IsVillain(s, target);
}
// Metamorphic Mayhem. When Defeated: the player who defeated this scheme shuffles each Shapeshifter card from the encounter discard
// pile into their deck.
[Card("32081")]
internal sealed class MetamorphicMayhem : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                var cards = s.Zones[Zone.EncounterDiscard].Where(c => e.HasTrait(s, c, Shapeshifters.Trait)).ToList();
                foreach (var c in cards) Move(s, c, Zone.PlayerDeck);
                Shuffle(s, Zone.PlayerDeck, e.Rng);
                Emit(s, "Shuffle", $"Metamorphic Mayhem: {cards.Count} Shapeshifter card(s) are shuffled into {e.DisplayName(s, s.Player.IdentityId)}'s deck.", id, amount: cards.Count);
            });
    }
}
