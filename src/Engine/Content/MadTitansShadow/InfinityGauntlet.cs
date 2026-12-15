using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MadTitansShadow;

// The Infinity Gauntlet modular set (rulebook p. 16, docs/rules/mad-titans-shadow-rules.md). Attaching the Gauntlet to the
// villain at setup sets the six Infinity Stone environments aside, shuffled, as the Infinity Stone deck, which has its own
// discard pile: both are set-aside cards marked by their pile (the deck top first). An empty deck is reshuffled from its
// discard pile at no penalty; Thanos responds to it running out. With Collector in play a stone placed into that discard
// pile goes into The Collection instead (FFG ruling, February 2026).
internal static class InfinityStones
{
    public const string Set = "infinity_gauntlet", DeckPile = "infinity-stones", DiscardPile = "infinity-stones-discard";
    public static bool IsStone(GameEngine e, GameState s, string id) => e.Definition(s, id) is { SetCode: Set, Type: "environment" };
    public static List<string> Deck(GameState s) => s.Zones[Zone.SetAside].Where(c => s.Cards[c].Pile == DeckPile).ToList();
    public static List<string> Discarded(GameState s) => s.Zones[Zone.SetAside].Where(c => s.Cards[c].Pile == DiscardPile).ToList();
    public static List<string> InPlay(GameEngine e, GameState s) => s.Zones[Zone.Environments].Where(c => IsStone(e, s, c)).ToList();
    public static void Build(GameEngine e, GameState s)
    {
        foreach (var id in s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Where(c => IsStone(e, s, c)).ToArray())
        { Move(s, id, Zone.SetAside); s.Cards[id].Pile = DeckPile; }
        ShuffleDeck(e, s);
        Emit(s, "InfinityStones", "The Infinity Stone deck is set aside: " + Deck(s).Count + " stones.");
    }
    // Shuffle the deck's cards among the set-aside positions they occupy.
    static void ShuffleDeck(GameEngine e, GameState s)
    {
        var cards = s.Zones[Zone.SetAside];
        var positions = Enumerable.Range(0, cards.Count).Where(i => s.Cards[cards[i]].Pile == DeckPile).ToList();
        var ids = positions.Select(i => cards[i]).ToList();
        for (var i = ids.Count - 1; i > 0; i--) { var j = e.Rng.Next(s.Random, i + 1); (ids[i], ids[j]) = (ids[j], ids[i]); }
        for (var i = 0; i < positions.Count; i++) cards[positions[i]] = ids[i];
    }
    static void Reshuffle(GameEngine e, GameState s)
    {
        if (Deck(s).Count > 0 || Discarded(s) is not { Count: > 0 } discarded) return;
        foreach (var id in discarded) s.Cards[id].Pile = DeckPile;
        ShuffleDeck(e, s);
        Emit(s, "Shuffle", "The Infinity Stone discard pile is shuffled into the Infinity Stone deck.");
    }
    // "Shuffle the Infinity Stone deck discard pile into the Infinity Stone deck" (Infinite Mischief).
    public static void ShuffleDiscardIntoDeck(GameEngine e, GameState s)
    {
        foreach (var id in Discarded(s)) s.Cards[id].Pile = DeckPile;
        ShuffleDeck(e, s);
        Emit(s, "Shuffle", "The Infinity Stone discard pile is shuffled into the Infinity Stone deck.");
    }
    // After a card leaves the deck: Thanos's "after the Infinity Stone deck runs out" response, then the reshuffle.
    static void Taken(GameEngine e, GameState s, string source)
    {
        if (Deck(s).Count > 0) return;
        Emit(s, "InfinityStones", "The Infinity Stone deck ran out.", source);
        if (GameEngine.VillainsInPlay(s).Any(v => GameEngine.Script(s, v.CardId) is ThanosVillain))
        { e.GiveFacedownBoost(s); Emit(s, "Boost", "Thanos is given 1 facedown boost card.", s.Villain.CardId); }
        Reshuffle(e, s);
    }
    public static void PutTopIntoPlay(GameEngine e, GameState s, string source)
    {
        if (Deck(s).FirstOrDefault() is not { } top) { Emit(s, "InfinityStones", "The Infinity Stone deck is empty.", source); return; }
        s.Cards[top].Pile = null;
        e.PutEnvironmentIntoPlay(s, top);
        Taken(e, s, source);
    }
    // "Discard the top card of the Infinity Stone deck" ("I Am Inevitable"); null when the deck is empty.
    public static string? DiscardTop(GameEngine e, GameState s, string source)
    {
        if (Deck(s).FirstOrDefault() is not { } top) return null;
        Emit(s, "Discard", "Discarded " + e.Definition(s, top).Name + " from the Infinity Stone deck.", top);
        if (e.Collector(s) is not null) { s.Cards[top].Pile = null; e.PutIntoCollection(s, top); }
        else { s.Zones[Zone.SetAside].Remove(top); s.Zones[Zone.SetAside].Add(top); s.Cards[top].Pile = DiscardPile; }
        Taken(e, s, source);
        return top;
    }
    // A stone in play is discarded: into the Infinity Stone discard pile (its owner's discard pile is that pile).
    public static void Discard(GameEngine e, GameState s, string id)
    {
        if (!s.Zones[Zone.Environments].Contains(id)) return;
        e.Discard(s, id);
        if (s.Cards[id].Zone != Zone.EncounterDiscard) return;
        Move(s, id, Zone.SetAside); s.Cards[id].Pile = DiscardPile;
        Emit(s, "InfinityStones", e.Definition(s, id).Name + " is placed in the Infinity Stone discard pile.", id);
        Reshuffle(e, s);
    }
}
// Infinity Gauntlet. Permanent. Setup. Attach to the villain (+1 ATK, +1 SCH). [star] Forced Response: after attached villain
// activates against you, resolve the Special ability of each Infinity Stone in play; otherwise, put the top card of the
// Infinity Stone deck into play. A cancelled attack did not resolve, so it does not trigger (FFG ruling 211); a defender's
// player resolves it ("against you": ruling of May 2022). The stones resolve in the order they entered play.
[Card("21129")]
internal sealed class InfinityGauntlet : CardScript
{
    public override void InitializeInPlay(GameEngine e, GameState s, string id) => InfinityStones.Build(e, s);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is not (EventKind.EnemyAttacked or EventKind.EnemySchemed) || ev.SourceId != s.Cards[id].AttachedTo || ev.AtAlly || !s.Zones[Zone.Attachments].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            var stones = InfinityStones.InPlay(e, s);
            if (stones.Count == 0) { InfinityStones.PutTopIntoPlay(e, s, id); return; }
            e.Prepend(s, [.. GameEngine.AsCharacterPlayerOf(s, s.CurrentPlayer, [.. stones.SelectMany(stone => new[] { new Effect(EffectKind.Chosen, stone, Detail: InfinityStone.Special), new Effect(EffectKind.Chosen, stone, Detail: InfinityStone.Placed) })])]);
        });
    }
}
// An Infinity Stone environment: its Special ability, then "place this card in the Infinity Stone deck discard pile".
internal abstract class InfinityStone : CardScript
{
    public const string Special = "special", Placed = "placed";
    public override (string Label, bool Facedown)? SetAsidePile(string pile) =>
        pile == InfinityStones.DeckPile ? ("Infinity Stone Deck", true) : pile == InfinityStones.DiscardPile ? ("Infinity Stone Discard Pile", false) : null;
    protected abstract void Resolve(GameEngine e, GameState s, string id);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == Special && s.Zones[Zone.Environments].Contains(id))
        { Emit(s, "Special", e.Definition(s, id).Name + ": Special.", id); Resolve(e, s, id); }
        else if (effect.Detail == Placed) InfinityStones.Discard(e, s, id);
    }
    // "Discard an ally, upgrade or support you control" (the Reality Stone; Corvus Glaive's and Proxima Midnight's boosts).
    public static void DiscardYours(GameEngine e, GameState s, string id, string label, params Zone[] zones)
    {
        var targets = zones.SelectMany(z => s.Zones[z]).Where(t => Controls(s, t) && !e.Definition(s, t).Rules.Has(Keyword.Permanent)).ToList();
        if (targets.Count > 0) e.Pause(s, id, label, targets.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Discard, id, t) })).ToList());
    }
}
// Special: you are confused. If you were already confused, discard 1 card at random from your hand.
[Card("21130")]
internal sealed class MindStone : InfinityStone
{
    protected override void Resolve(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Confused > 0) { e.RandomDiscard(s); return; }
        s.Player.Status.Confused = 1; Emit(s, "Status", "Mind Stone: you are confused.", id);
    }
}
// Special: you are stunned. If you were already stunned, take 3 damage.
[Card("21131")]
internal sealed class InfinityPowerStone : InfinityStone
{
    protected override void Resolve(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Stunned > 0) { e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 3)); return; }
        s.Player.Status.Stunned = 1; Emit(s, "Status", "Power Stone: you are stunned.", id);
    }
}
// Special: discard an ally, upgrade, or support you control.
[Card("21132")]
internal sealed class RealityStone : InfinityStone
{
    protected override void Resolve(GameEngine e, GameState s, string id) =>
        DiscardYours(e, s, id, "Reality Stone: discard an ally, upgrade or support you control.", Zone.Allies, Zone.Upgrades, Zone.Supports);
}
// Special: heal 3 damage from the villain and give it a facedown boost card.
[Card("21133")]
internal sealed class SoulStone : InfinityStone
{
    protected override void Resolve(GameEngine e, GameState s, string id)
    {
        if (e.HealTargets(s).Contains(s.Villain.CardId)) e.Heal(s, s.Villain.CardId, 3);
        e.GiveFacedownBoost(s); Emit(s, "Boost", e.TargetName(s, s.Villain.CardId) + " is given 1 facedown boost card.", id);
    }
}
// Special: discard cards from the top of the encounter deck until a minion is discarded → put that minion into play engaged
// with you. The stone is placed in its discard pile either way (FFG rulings, June and August 2022).
[Card("21134")]
internal sealed class SpaceStone : InfinityStone
{
    protected override void Resolve(GameEngine e, GameState s, string id)
    {
        if (e.DiscardUntil(s, d => d.Type == "minion") is { } minion) e.PutMinionIntoPlay(s, minion);
    }
}
// Special: discard the top 4 cards of your deck and place 1 threat on the main scheme for each different card type
// discarded this way.
[Card("21135")]
internal sealed class TimeStone : InfinityStone
{
    protected override void Resolve(GameEngine e, GameState s, string id)
    {
        var types = e.DiscardTopOfDeck(s, 4).Select(c => e.Definition(s, c).Type).Distinct().Count();
        if (types > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, types));
    }
}
