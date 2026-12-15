using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.WreckingCrew;

// After Bulldozer attacks you, discard 1 card from the top of your deck for each point of damage dealt by this attack.
[Card("07049")]
internal sealed class BulldozersHelmet : ExhaustDiscardAttachment
{
    protected override string Key => "bulldozer";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    { if (AttachedAttacked(s, id, ev) && !ev.AtAlly && ev.Dealt > 0) yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Amount: ev.Dealt)]); }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => e.DiscardTopOfDeck(s, effect.Amount);
}
// When Bulldozer attacks you, you must defend with an ally you control, if able. After he attacks you, discard this card.
[Card("07051")]
internal sealed class RammingSpeed : CrewAttachment
{
    protected override string Key => "bulldozer";
    // An attack aimed at your ally is an attack against you too (RR v1.8 Attacks Against Allies; Q3.4 a).
    public override bool MustDefendWithAlly(Activation a) => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    { if (AttachedAttacked(s, id, ev) && !ev.AtAlly) yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Discard, id, id)]); }
}

// When Revealed (Alter-Ego): Bulldozer schemes; discard the top card of your deck for each threat placed.
// When Revealed (Hero): Bulldozer attacks you; discard the top card of your deck for each damage dealt.
[Card("07055")]
internal sealed class BullRush : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) { if (Crew.ActivateByForm(s, "bulldozer", id) is { } activation) e.Prepend(s, activation); }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    { if (!asBoost && (a.Attack ? a.DamageDealt : a.ThreatPlaced) is var count and > 0) e.DiscardTopOfDeck(s, count); }
}

// When Revealed: discard 1 card at random from your hand. Hero form: take damage equal to its printed cost;
// alter-ego form: place that much threat on Bulldozer's side scheme.
[Card("07058")]
internal sealed class Headbutt : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (e.RandomDiscard(s) is not { } card) return;
        var cost = Math.Max(0, e.Definition(s, card).Cost);
        if (cost == 0) return;
        if (s.Player.Form == Form.Hero) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, cost));
        else if (Crew.PlaceThreat(e, s, "bulldozer", cost, id) is { } threat) e.Prepend(s, threat);
    }
}

// When Revealed: discard the top X cards of your deck (X is Bulldozer's ATK); place 1 threat on his side
// scheme for each different card type discarded this way.
[Card("07059")]
internal sealed class LeadingTheCharge : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Crew.Villain(s, "bulldozer") is not { } bulldozer) return;
        var discarded = e.DiscardTopOfDeck(s, e.Value(s, bulldozer.CardId, Stat.Attack));
        var types = discarded.Select(c => e.Definition(s, c).Type).Distinct().Count();
        if (Crew.PlaceThreat(e, s, "bulldozer", types, id) is { } threat) e.Prepend(s, threat);
    }
}
