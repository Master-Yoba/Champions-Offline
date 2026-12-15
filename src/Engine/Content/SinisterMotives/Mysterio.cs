using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.GreenGoblin;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// Sinister Motives scenario #3, Mysterio (MC27; docs/rules/sinister-motives-rules.md). Encounter cards go into the players'
// decks (shuffled in, or an Illusion boost card placed in a discard pile or on top or bottom of a deck); they keep their
// encounter ownership. While Maze of Mirrors or Edge of Reality is the main scheme, one a player would draw or discard is dealt
// to them facedown instead and replaced by a draw (GameEngine.DealtFromDeck).
internal static class Illusions
{
    public const string Set = "mysterio", Apparition = "27091", Trait = "Illusion";
    // "Shuffle the top N cards of the encounter deck into your deck".
    public static int ShuffleIn(GameEngine e, GameState s, int count, string source)
    {
        var moved = 0;
        for (; moved < count && e.TakeEncounter(s, Zone.PlayerDeck) is not null; moved++) { }
        if (moved > 0) Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Shuffle", $"{e.Definition(s, source).Name}: {moved} encounter card(s) shuffled into {e.DisplayName(s, s.Player.IdentityId)}'s deck.", source, s.Player.IdentityId, moved);
        return moved;
    }
    // Each player in turn, without a pause (also during setup: Mysterio (II) in expert mode).
    public static void EachPlayer(GameEngine e, GameState s, Action act) { foreach (var p in GameEngine.PlayerOrder(s).Select(x => s.Players.IndexOf(x)).ToList()) AsPlayer(s, p, act); }
}
// Mysterio (I) Seeds of Fear, (II) Creeping Fear, (III) Bound by Fear. Forced Response: after you resolve a boost card during
// Mysterio's activation, place it in your discard pile (I), on the bottom of your deck (II) or on top of it (III), if it has
// the Illusion trait. "You": the player he activated against.
internal abstract class MysterioStage : CardScript
{
    protected abstract void Place(GameState s, string boost);
    public override void AfterBoostResolved(GameEngine e, GameState s, string id, string boost, Activation a)
    {
        if (!e.HasTrait(s, boost, Illusions.Trait)) return;
        void Act() { Place(s, boost); Emit(s, "Boost", $"{e.Definition(s, id).Name}: {e.Definition(s, boost).Name} goes to {e.DisplayName(s, s.Player.IdentityId)}'s {(s.Cards[boost].Zone == Zone.PlayerDiscard ? "discard pile" : "deck")}.", id, boost); }
        if (a.Home is { } home) AsPlayer(s, home, Act); else Act();
    }
}
[Card("27084")]
internal sealed class MysterioI : MysterioStage
{
    protected override void Place(GameState s, string boost) => Move(s, boost, Zone.PlayerDiscard);
}
// Mysterio (II). When Revealed: in player order, shuffle the top card of the encounter deck into each player's deck.
[Card("27085")]
internal sealed class MysterioII : MysterioStage
{
    protected override void Place(GameState s, string boost) => Move(s, boost, Zone.PlayerDeck);
    public override void OnStageEntered(GameEngine e, GameState s, string id) => Illusions.EachPlayer(e, s, () => Illusions.ShuffleIn(e, s, 1, id));
}
// Mysterio (III). When Revealed: discard the top 5 cards of each player's deck.
[Card("27086")]
internal sealed class MysterioIII : MysterioStage
{
    protected override void Place(GameState s, string boost) { Move(s, boost, Zone.PlayerDeck); s.Zones[Zone.PlayerDeck].Remove(boost); s.Zones[Zone.PlayerDeck].Insert(0, boost); }
    public override void OnStageEntered(GameEngine e, GameState s, string id) => Illusions.EachPlayer(e, s, () => e.DiscardTopOfDeck(s, 5));
}
// Maze of Mirrors 1A. Setup: put a Shifting Apparition into play engaged with each player (shuffle).
[Card("27087a")]
internal sealed class MazeOfMirrorsSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        Illusions.EachPlayer(e, s, () =>
        {
            if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == Illusions.Apparition) is { } apparition) e.PutMinionIntoPlay(s, apparition);
        });
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Maze of Mirrors 1B and Edge of Reality 2B. Forced Interrupt: when you would draw or discard an encounter card from your
// deck, deal it to yourself as a facedown encounter card → draw 1 card. Edge of Reality: if completed, the players lose.
[Card("27087b", "27088b")]
internal sealed class DealtFromYourDeck : CardScript
{
    public override bool DealsEncounterCardsFromDeck => true;
}
// Edge of Reality 2A. When Revealed: in player order, shuffle the top 2 cards of the encounter deck into each player's deck.
[Card("27088a")]
internal sealed class EdgeOfRealityReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id) => Illusions.EachPlayer(e, s, () => Illusions.ShuffleIn(e, s, 2, id));
}
// Humongous Hallucination. Attach to Mysterio (+3 ATK, printed). Hero Action: spend 1 resource of any type and shuffle the top
// 2 cards of the encounter deck into your deck → discard this card.
[Card("27089")]
internal sealed class HumongousHallucination : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Attachments].Contains(id) && e.CanAfford(s, id, 1);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Attachments].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) { Illusions.ShuffleIn(e, s, 2, id); e.Discard(s, id); }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Spend 1 resource, shuffle 2 encounter cards into your deck: discard Humongous Hallucination";
}
// Masterful Mirage. Attach to Mysterio (+1 SCH, printed). Forced Interrupt: when you would deal any amount of damage to
// Mysterio, discard the top 4 cards of your deck instead; discard this card. [star] Boost: give Mysterio 1 additional boost card
// this activation.
[Card("27090")]
internal sealed class MasterfulMirage : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.DamageWouldBeDealt || ev.Amount <= 0 || !s.Zones[Zone.Attachments].Contains(id) || ev.TargetId != s.Cards[id].AttachedTo
            || ev.SourceId is not { } source || !s.Cards.TryGetValue(source, out var card) || card.OwnerId == "encounter") yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, BeforeStatusCards: true, Resolve: () =>
        {
            Emit(s, "Prevent", "Masterful Mirage: the top 4 cards of your deck are discarded instead of the damage to Mysterio.", id);
            e.Discard(s, id);
            e.DiscardTopOfDeck(s, 4);
        });
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (GameEngine.IsVillain(s, a.EnemyId)) e.GiveBoostCard(s, a); }
}
// Shifting Apparition. Guard. When Defeated: if defeated with excess damage, the defeating player shuffles the top card of the
// encounter deck into their deck.
[Card(Illusions.Apparition)]
internal sealed class ShiftingApparition : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id && s.Cards[id].Damage > e.HitPoints(s, id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Illusions.ShuffleIn(e, s, 1, id));
    }
}
// Déjà Vu. Peril. When Revealed: choose to take 1 damage or place 1 threat on the main scheme; shuffle Déjà Vu into any player's
// deck. [star] Boost: reveal this card.
[Card("27092")]
internal sealed class DejaVu : CardScript
{
    public override bool BoostRevealsCard => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Pause(s, id, "Déjà Vu: choose one.", [("damage", "Take 1 damage", [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1), new(EffectKind.Chosen, id, Detail: "shuffle")]),
            ("threat", "Place 1 threat on the main scheme", [new(EffectKind.AddThreat, id, s.MainScheme.CardId, 1), new(EffectKind.Chosen, id, Detail: "shuffle")])]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "shuffle":
                if (GameEngine.PlayerCount(s) == 1) { Shuffle(e, s, id); return; }
                e.ChoosePlayer(s, id, "Déjà Vu: shuffle it into which player's deck?", () => [new Effect(EffectKind.Chosen, id, Detail: "into")]);
                return;
            case "into": Shuffle(e, s, id); return;
            default: base.HandleEffect(e, s, effect); return;
        }
    }
    static void Shuffle(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].Zone is not (Zone.Resolving or Zone.EncounterDiscard)) return;
        Move(s, id, Zone.PlayerDeck); Operations.Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Shuffle", $"Déjà Vu is shuffled into {e.DisplayName(s, s.Player.IdentityId)}'s deck.", id);
    }
}
// Fearmonger. Surge. When Revealed: discard your hand; draw up to your hand size. [star] Boost: choose to either spend
// [mental][mental] resources or deal this card to yourself as a facedown encounter card.
[Card("27093")]
internal sealed class Fearmonger : EncounterPayment
{
    protected override string[] Required => ["Mental", "Mental"];
    protected override string AlternativeLabel => "Deal Fearmonger to yourself facedown";
    protected override List<Effect> Alternative(GameState s, string id) => [new(EffectKind.Chosen, id, Detail: "deal")];
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var hand = s.Zones[Zone.Hand].ToList();
        foreach (var card in hand) Move(s, card, Zone.PlayerDiscard);
        Emit(s, "Discard", $"Fearmonger: {hand.Count} card(s) discarded from your hand.", id);
        e.DrawCards(s, Math.Max(0, e.HandSize(s) - s.Zones[Zone.Hand].Count));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "offer"));
    protected override void ResolveAlternative(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "deal" || s.Cards[effect.SourceId].Zone != Zone.Boost) return;
        Move(s, effect.SourceId, Zone.DealtEncounter); s.Cards[effect.SourceId] = s.Cards[effect.SourceId] with { AssignedTo = s.Player.Id };
        Emit(s, "Deal", "Fearmonger is dealt to you facedown.", effect.SourceId);
    }
}
