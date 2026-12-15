using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Nova;

// Nova's nemesis set: "Bring the War!", Warbringer, War Delivery, "The War's Been Brought". Each counts printed [wild]
// resources: the icons in a card's corner (FFG ruling, January 11, 2026).

// "Bring the War!". When Revealed: each player discards 1 card they control with a printed [wild] resource. For each card
// discarded this way, place 1 threat here (the text is a correction: MarvelCDB has none).
[Card("28022")]
internal sealed class BringTheWar : CardScript
{
    static List<string> Wild(GameEngine e, GameState s) => Corps.Controlled(s).Where(c => Corps.PrintedWild(e, s, c) > 0).ToList();
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. GameEngine.PlayerOrder(s).ToList().SelectMany(p => GameEngine.AsCharacterPlayerOf(s, s.Players.IndexOf(p), new Effect(EffectKind.Chosen, id, Detail: "discard")))]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "discard")
        {
            var cards = Wild(e, s);
            if (cards.Count == 1) Discard(e, s, id, cards[0]);
            else if (cards.Count > 1)
                e.Pause(s, id, "\"Bring the War!\": discard a card you control with a printed [wild] resource.", cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "discarded") })).ToList());
        }
        else if (effect.Detail == "discarded" && Wild(e, s).Contains(effect.TargetId!)) Discard(e, s, id, effect.TargetId!);
    }
    static void Discard(GameEngine e, GameState s, string id, string card)
    {
        e.Discard(s, card);
        Emit(s, "Discard", $"\"Bring the War!\": {e.Definition(s, card).Name} discarded; 1 threat placed here.", id, card);
        if (s.Zones[Zone.SideSchemes].Contains(id)) e.Prepend(s, new Effect(EffectKind.AddThreat, id, id, 1));
    }
}
// Warbringer. [star] Forced Interrupt: when Warbringer attacks you, he gets +1 ATK for that attack for each card with a printed
// [wild] resource in your hand. That attack gains overkill.
[Card(Corps.Warbringer)]
internal sealed class Warbringer : CardScript
{
    public override int ActivationAttackBonus(GameEngine e, GameState s, string id) => s.Zones[Zone.Hand].Count(c => Corps.PrintedWild(e, s, c) > 0);
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Overkill && source == target && s.Zones[Zone.Minions].Contains(source) && s.Activation is { Attack: true } a && a.EnemyId == source ? 1 : 0;
}
// War Delivery. When Revealed: you may spend a [wild] resource. If you do not, the villain and Warbringer each attack you (even
// in alter-ego form). [star] Boost: place 1 threat on the main scheme for each card with a printed [wild] resource in your
// hand.
[Card("28024")]
internal sealed class WarDelivery : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var sources = e.SingleResourceSources(s, id, "Wild").Where(x => x.Id != id).ToList();
        if (sources.Count == 0) { Attacks(e, s, id); return; }
        e.Pause(s, id, "War Delivery: spend a wild resource, or the villain and Warbringer each attack you.",
            [.. sources.Select(x => (x.Id, "Spend " + x.Label, new List<Effect> { new(EffectKind.Chosen, id, x.Id, Detail: "spend") })),
             ("attacks", "Do not spend: the villain and Warbringer attack you", [new(EffectKind.Chosen, id, Detail: "attacks")])]);
    }
    static void Attacks(GameEngine e, GameState s, string id)
    {
        var player = s.CurrentPlayer;
        var enemies = new[] { s.Villain.CardId }.Concat(s.Zones[Zone.Minions].Where(m => s.Cards[m].DefinitionId == Corps.Warbringer)).ToList();
        e.Prepend(s, [.. enemies.SelectMany(enemy => GameEngine.AsCharacterPlayerOf(s, player, new Effect(EffectKind.Activate, enemy, id, Detail: "attack")))]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "attacks") Attacks(e, s, effect.SourceId);
        else if (effect.Detail == "spend" && e.SingleResourceSources(s, effect.SourceId, "Wild").Any(x => x.Id == effect.TargetId))
        { e.SpendOne(s, effect.SourceId, effect.TargetId!, "Wild"); Emit(s, "Spend", "War Delivery: a wild resource is spent.", effect.SourceId); }
        else if (effect.Detail == "spend") Attacks(e, s, effect.SourceId);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var count = s.Zones[Zone.Hand].Count(c => Corps.PrintedWild(e, s, c) > 0);
        if (count > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, count));
    }
}
// "The War's Been Brought". Surge (printed). When Revealed: discard X cards from the top of the encounter deck, where X is the
// total number of printed [wild] resources on cards in your hand, cards under your control and cards in your discard pile.
[Card("28025")]
internal sealed class TheWarsBeenBrought : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var x = s.Zones[Zone.Hand].Concat(Corps.Controlled(s)).Concat(s.Zones[Zone.PlayerDiscard]).Sum(c => Corps.PrintedWild(e, s, c));
        var discarded = x > 0 ? e.DiscardEncounterCards(s, x).Count : 0;
        Emit(s, "Discard", $"\"The War's Been Brought\": {discarded} encounter card(s) discarded.", id);
    }
}
