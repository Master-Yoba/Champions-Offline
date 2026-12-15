using MarvelChampions.Local.Engine.Content.GreenGoblin;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// Scenario #2 of The Galaxy's Most Wanted, Infiltrate the Museum (docs/rules/galaxys-most-wanted-rules.md). The Collection
// is an out-of-play area shared by all players (Zone.Collection). Collector's Forced Interrupt puts every card leaving
// play for a discard pile into it instead (GameEngine.Discard: cards in play only, rulebook FAQ).
internal static class Collection
{
    public static int Count(GameState s) => s.Zones[Zone.Collection].Count;
    // "Put the top card of your deck faceup into The Collection" (an empty deck is replenished first, as for a draw).
    public static void TopOfDeck(GameEngine e, GameState s)
    {
        if (!e.EnsurePlayerDeck(s)) return;
        e.PutIntoCollection(s, s.Zones[Zone.PlayerDeck][0]);
    }
    // A card leaves The Collection for its owner's discard pile.
    public static void Return(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].Zone != Zone.Collection) return;
        Move(s, id, s.Cards[id].OwnerId == "encounter" ? Zone.EncounterDiscard : Zone.PlayerDiscard);
        Emit(s, "Collection", e.Definition(s, id).Name + " leaves The Collection for its owner's discard pile.", id);
    }
}
internal class CollectorVillain : CardScript
{
    public override bool CollectsDiscards => true;
}
[Card("16070")] internal sealed class CollectorI : CollectorVillain;
// When Revealed: in player order, each player must choose to either put the top card of their deck faceup into The
// Collection or take 3 damage. Revealed at setup (expert), it waits for the mulligans (setup cannot pause).
[Card("16071")]
internal sealed class CollectorII : CollectorVillain
{
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (s.Phase == Phase.Mulligan) { s.Cards[id].Counters[GameEngine.RevealAfterMulligan] = 1; return; }
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "offer")])]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "offer")
            e.Pause(s, effect.SourceId, "Collector: put the top card of your deck into The Collection, or take 3 damage.",
                [("collection", "Put the top card of your deck into The Collection", [new(EffectKind.Chosen, effect.SourceId, Detail: "top")]),
                 ("damage", "Take 3 damage", [new(EffectKind.DamageFriendly, effect.SourceId, s.Player.IdentityId, 3)])]);
        else Collection.TopOfDeck(e, s);
    }
}
// When Revealed: put the top card of each player's deck faceup into The Collection; place 1 threat on the main scheme for
// each card in The Collection. Forced Interrupt: … put it faceup into The Collection instead, then place 1 threat on the
// main scheme.
[Card("16072")]
internal sealed class CollectorIII : CollectorVillain
{
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        GameEngine.EachPlayer(s, id, () => Collection.TopOfDeck(e, s));
        var count = Collection.Count(s);
        if (count > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, count));
    }
    public override void OnCollected(GameEngine e, GameState s, string id, string card) => e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 1));
}
// The Grand Collection 1A. Setup: create The Collection; put the top card of each player's deck faceup into it.
[Card("16073a")]
internal sealed class GrandCollectionSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id) => GameEngine.EachPlayer(s, id, () => Collection.TopOfDeck(e, s));
}
// The Grand Collection 1B. Hero Action: choose to either exhaust your hero or spend 2 resources of any type → discard 1 card
// from The Collection (to its owner's discard pile). Limit once per round per player. The players lose with at least 5 per
// player cards in The Collection.
[Card("16073b")]
internal sealed class GrandCollection : CardScript
{
    static string Limit(GameState s) => "grand-collection:" + s.Player.Id;
    static bool Usable(GameState s) => s.Player.Form == Form.Hero && Collection.Count(s) > 0 && s.RoundUses.GetValueOrDefault(Limit(s)) == 0;
    public override int AbilityCount => 2;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id, int index) =>
        Usable(s) && (index == 0 ? s.Cards[s.Player.IdentityId].Ready : index == 1 && e.CanAfford(s, id, 2));
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) =>
        index == 0 ? "Exhaust your hero: discard a card from The Collection" : "Spend 2 resources: discard a card from The Collection";
    public override void ActivateAbility(GameEngine e, GameState s, string id, int index, string? target)
    {
        if (index == 1) { s.Payment = new(NextId(s), s.Player.Id, id, 2, Ability: true); return; }
        Exhaust(s, s.Player.IdentityId); Choose(e, s, id);
    }
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => Usable(s);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) => Choose(e, s, id);
    static void Choose(GameEngine e, GameState s, string id)
    {
        UseLimit(s.RoundUses, Limit(s));
        e.Pause(s, id, "The Grand Collection: choose a card to leave The Collection.",
            s.Zones[Zone.Collection].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Collection.Return(e, s, effect.TargetId!);
    public override string? LossCondition(GameEngine e, GameState s, string id) =>
        Collection.Count(s) >= 5 * GameEngine.PlayerCount(s) ? $"The Collection holds {Collection.Count(s)} cards. Collector wins." : null;
}
// Attach to Collector. Forced Interrupt: when Collector would take any amount of damage, put this card faceup into The
// Collection → prevent all of that damage, then place threat on the main scheme equal to the amount prevented this way.
// Boost: after this activation ends, reveal this card.
[Card("16074")]
internal sealed class BiogramImage : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.DamageWouldBeDealt || ev.TargetId != s.Cards[id].AttachedTo || ev.Amount <= 0 || !s.Zones[Zone.Attachments].Contains(id)) yield break;
        var amount = ev.Amount;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, Resolve: () =>
        {
            e.PutIntoCollection(s, id);
            Emit(s, "Prevent", $"Biogram Image prevents {amount} damage.", id);
            e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, amount));
        });
    }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (asBoost && s.Cards[id].Zone == Zone.EncounterDiscard) e.Prepend(s, new Effect(EffectKind.RevealCard, id));
    }
}
// Monarch Starstalker: Villainous (a keyword the engine applies).
[Card("16075")] internal sealed class MonarchStarstalker : CardScript;
// When Revealed: put the lowest cost card you control faceup into The Collection; if you cannot, this card gains surge.
// Boost: if there are 3 per player or fewer cards in The Collection, put the top card of your deck faceup into it.
[Card("16076")]
internal sealed class InconspicuousBox : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var controlled = s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades]).Where(c => Controls(s, c) && !e.Definition(s, c).Rules.Has(Keyword.Permanent)).ToList();
        if (controlled.Count == 0) { e.Surge(s, id); return; }
        var lowest = controlled.Min(c => e.Definition(s, c).Cost);
        var cards = controlled.Where(c => e.Definition(s, c).Cost == lowest).ToList();
        if (cards.Count == 1) { e.PutIntoCollection(s, cards[0]); return; }
        e.Pause(s, id, "Inconspicuous Box: choose your lowest cost card to put into The Collection.", cards.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (s.Cards[effect.TargetId!].Zone is Zone.Allies or Zone.Supports or Zone.Upgrades) e.PutIntoCollection(s, effect.TargetId!); }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (Collection.Count(s) <= 3 * GameEngine.PlayerCount(s)) Collection.TopOfDeck(e, s);
    }
}
// When Revealed: choose one: put the highest cost card from your hand faceup into The Collection; or discard the highest
// cost card from your hand, then place threat on the main scheme equal to its printed cost.
[Card("16077")]
internal sealed class ViewTheCosmos : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var hand = s.Zones[Zone.Hand].ToList();
        if (hand.Count == 0) { Emit(s, "WhenRevealed", "View the Cosmos: no card in hand.", id); return; }
        var highest = hand.Max(c => e.Definition(s, c).Cost);
        var choices = new List<(string, string, List<Effect>)>();
        foreach (var c in hand.Where(c => e.Definition(s, c).Cost == highest))
        {
            choices.Add(("collection:" + c, "Put " + e.Definition(s, c).Name + " into The Collection", [new(EffectKind.Chosen, id, c, Detail: "collection")]));
            choices.Add(("discard:" + c, $"Discard {e.Definition(s, c).Name}, then place {Math.Max(0, highest)} threat", [new(EffectKind.Chosen, id, c, Detail: "discard")]));
        }
        e.Pause(s, id, "View the Cosmos: choose one.", choices);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var card = effect.TargetId!; if (!s.Zones[Zone.Hand].Contains(card)) return;
        if (effect.Detail == "collection") { e.PutIntoCollection(s, card); return; }
        Move(s, card, Zone.PlayerDiscard); Emit(s, "Discard", "Discarded " + e.Definition(s, card).Name + ".", card);
        var cost = Math.Max(0, e.Definition(s, card).Cost);
        if (cost > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, effect.SourceId, s.MainScheme.CardId, cost));
    }
}
// When Revealed (Alter-Ego): choose to either spend [physical][physical] resources or put the top card of your deck faceup
// into The Collection. (Hero): Collector attacks you with +1 ATK; if you take any damage from that attack, put the top card
// of your deck faceup into The Collection.
[Card("16078")]
internal sealed class StayAwhile : EncounterPayment
{
    protected override string[] Required => ["Physical", "Physical"];
    protected override string AlternativeLabel => "Put the top card of your deck into The Collection";
    protected override List<Effect> Alternative(GameState s, string id) => [new(EffectKind.Chosen, id, Detail: "top")];
    protected override void ResolveAlternative(GameEngine e, GameState s, Effect effect) => Collection.TopOfDeck(e, s);
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.AlterEgo) { Offer(e, s, id); return; }
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, 1, Detail: "attack"));
    }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (!asBoost && a.Damaged.Contains(s.Player.IdentityId)) Collection.TopOfDeck(e, s);
    }
}
// When Revealed: discard an upgrade or support you control. If no cards were discarded this way, this card gains surge.
[Card("16079")]
internal sealed class CaughtOffGuard : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var cards = s.Zones[Zone.Supports].Concat(s.Zones[Zone.Upgrades]).Where(c => Controls(s, c) && !e.Definition(s, c).Rules.Has(Keyword.Permanent)).ToList();
        if (cards.Count == 0) { e.Surge(s, id); return; }
        e.Pause(s, id, "Caught Off Guard: discard an upgrade or support you control.", cards.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList());
    }
}
