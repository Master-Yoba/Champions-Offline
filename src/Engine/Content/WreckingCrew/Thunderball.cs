using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.WreckingCrew;

[Card("07020")]
internal sealed class BallAndChain : ExhaustDiscardAttachment
{
    protected override string Key => "thunderball";
    // After Thunderball attacks, place 1 threat on the main scheme.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    { if (AttachedAttacked(s, id, ev)) yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.AddThreat, id, s.MainScheme.CardId, 1)]); }
}
[Card("07022")]
internal sealed class RadioactiveBuildup : CrewAttachment
{
    protected override string Key => "thunderball";
    // Excess damage dealt by Thunderball is placed as threat on his side scheme.
    public override void ExcessDamage(GameEngine e, GameState s, string id, Activation a, int excess)
    { if (Crew.PlaceThreat(e, s, Key, excess, id) is { } threat) e.Prepend(s, threat); }
    // After Thunderball attacks, discard this card.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    { if (AttachedAttacked(s, id, ev)) yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Discard, id, id)]); }
}

// When Revealed: deal 1 damage to each friendly character you control. Boost: deal 1 damage to the defending character.
[Card("07027")]
internal sealed class EnergyProjectiles : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => e.Prepend(s, Crew.DamageEach(s, id, 1));
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    { if (a.Attack && a.DefenderId is { } defender) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, defender, 1)); }
}

// When Revealed (Alter-Ego): place 3 threat on the side scheme with the most threat.
// When Revealed (Hero): Thunderball attacks you; if this attack is undefended, place 3 threat on his side scheme.
[Card("07030")]
internal sealed class LightningBlast : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.AlterEgo) Crew.ChooseScheme(e, s, id, true, "place", "Lightning Blast: choose the side scheme with the most threat.");
        else if (Crew.Villain(s, "thunderball") is { } v) e.Prepend(s, Crew.Activate(v.CardId, id, attack: true));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => e.Prepend(s, new Effect(EffectKind.AddThreat, effect.SourceId, effect.TargetId, 3));
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    { if (!asBoost && a.Attack && a.DefenderId is null && Crew.PlaceThreat(e, s, "thunderball", 3, id) is { } threat) e.Prepend(s, threat); }
}

// When Revealed: move all threat from the side scheme with the least threat to the side scheme with the
// most threat. If that scheme's Forced Response is not triggered this way (10 or more threat), surge.
[Card("07031")]
internal sealed class TacticalProwess : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.SideSchemes].Count < 2) { e.Surge(s, id); return; }
        Crew.ChooseScheme(e, s, id, false, "from", "Tactical Prowess: choose the side scheme with the least threat.");
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "from") { Crew.ChooseScheme(e, s, id, true, "to:" + effect.TargetId, "Tactical Prowess: choose the side scheme with the most threat.", except: effect.TargetId); return; }
        var from = effect.Detail![3..]; var to = effect.TargetId!;
        var moved = Crew.Threat(s, from); var after = Crew.Threat(s, to) + moved;
        s.Cards[from].Counters["threat"] = 0;
        Emit(s, "Threat", $"Moved {moved} threat from {e.DisplayName(s, from)} to {e.DisplayName(s, to)}.", id, to, moved);
        if (!CardRegistry.For(s.Cards[from].DefinitionId).PersistsAtZeroThreat(e, s, from)) e.Discard(s, from);
        if (moved > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, to, moved));
        if (after < 10) e.Surge(s, id);
    }
}
