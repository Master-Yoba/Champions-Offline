using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Kang;

// Anachronauts modular set (pack toafk). Each minion's boost gives the enemy it is dealt to ("this enemy": the villain, or
// a minion with villainous) more boost cards for that activation.
internal static class Anachronauts
{
    public static void MoreBoost(GameEngine e, GameState s, Activation a, int count) { for (var i = 0; i < count; i++) e.GiveBoostCard(s, a); }
    public static bool Temporal(CardDefinition d) => d.Traits.Contains("Temporal");
}
// When Revealed: discard an ally or support you control. Boost: exhaust a character you control; give this enemy another
// boost card.
[Card("11040")]
internal sealed class Apocryphus : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        var cards = s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Where(c => Controls(s, c) && e.Definition(s, c).Type is "ally" or "support").ToList();
        if (cards.Count == 0) { Emit(s, "Fizzle", "Apocryphus: you control no ally or support.", id); return; }
        e.Pause(s, id, "Apocryphus: discard an ally or support you control.", cards.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList());
    }
    // The choice is queued: pausing inside the boost loop would be overwritten by a later boost's choice.
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    { Anachronauts.MoreBoost(e, s, a, 1); e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "boost")); }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail != "boost") { if (effect.TargetId is { } c && s.Cards[c].Ready) Exhaust(s, c); return; }
        var ready = (s.Cards[s.Player.IdentityId].Ready ? new[] { s.Player.IdentityId } : []).Concat(s.Zones[Zone.Allies].Where(c => s.Cards[c].Ready)).ToList();
        if (ready.Count == 1) { Exhaust(s, ready[0]); Emit(s, "Exhaust", "Apocryphus exhausted " + e.TargetName(s, ready[0]) + ".", id); }
        else if (ready.Count > 1) e.Pause(s, id, "Apocryphus: exhaust a character you control.", ready.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
}
// Toughness. Villainous. Boost: give this enemy a tough status card and another boost card.
[Card("11041")]
internal sealed class Deathunt9000 : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var status = e.EnemyStatus(s, a.EnemyId);
        if (status.Tough == 0) { status.Tough = 1; Emit(s, "Status", $"Deathunt 9000: {e.TargetName(s, a.EnemyId)} is tough.", id); }
        Anachronauts.MoreBoost(e, s, a, 1);
    }
}
// Guard. Retaliate 1. Boost: take 1 damage; give this enemy another boost card.
[Card("11042")]
internal sealed class SirRaston : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    { Anachronauts.MoreBoost(e, s, a, 1); e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1)); }
}
// Quickstrike. Terminatrix's attacks gain piercing. Boost: give this enemy 2 more boost cards.
[Card("11043")]
internal sealed class Terminatrix : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Piercing && source == target ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Anachronauts.MoreBoost(e, s, a, 2);
}
// When Revealed: discard 1 random card from your hand. Boost: the same; give this enemy another boost card.
[Card("11044")]
internal sealed class Wildrun : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => e.RandomDiscard(s);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { e.RandomDiscard(s); Anachronauts.MoreBoost(e, s, a, 1); }
}
// When Defeated: shuffle each Temporal card in the encounter discard pile into the encounter deck.
[Card("11045")]
internal sealed class TheAnachronauts : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                var cards = s.Zones[Zone.EncounterDiscard].Where(c => Anachronauts.Temporal(e.Definition(s, c))).ToArray();
                foreach (var c in cards) Move(s, c, Zone.EncounterDeck);
                Shuffle(s, Zone.EncounterDeck, e.Rng);
                Emit(s, "WhenDefeated", $"The Anachronauts: {cards.Length} Temporal card(s) shuffled into the encounter deck.", id);
            });
    }
}
// Incite 1. When Revealed: discard cards from the top of the encounter deck until a Temporal minion is discarded; reveal it.
[Card("11046")]
internal sealed class KangsChosen : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (e.DiscardUntil(s, d => d.Type == "minion" && Anachronauts.Temporal(d)) is { } minion) e.Prepend(s, new Effect(EffectKind.RevealCard, minion));
        else Emit(s, "Fizzle", "Kang's Chosen: no Temporal minion was discarded.", id);
    }
}
