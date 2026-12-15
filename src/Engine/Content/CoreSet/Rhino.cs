using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

// Rhino scenario (Core Set, set rhino).

[Card(Code)]
internal sealed class RhinoII : CardScript
{
    public const string Code = "01095";
    // Setup: search the encounter deck and discard pile for Breakin' & Takin', reveal it, shuffle.
    public override void OnStageEntered(GameEngine e, GameState s, string id) =>
        e.SearchAndReveal(s, d => d.Id == BreakinAndTakin.Code, discardPile: true);
}

// Also Crossbones' Armor (C6.1), whose text differs in one word: "would take" damage.
[Card("01098","04065")]
internal sealed class ArmoredRhinoSuit : CardScript
{
    // Forced Interrupt: when any amount of damage would be dealt to Rhino, place it here instead;
    // discard this card when it holds 5 damage. It resolves before Rhino's tough status card: a
    // "would be dealt damage" interrupt comes before tough (RR v1.8 Damage, step 1; FFG ruling,
    // Jul 2023), which is also what the live game does (D028). Crossbones' Armor triggers when
    // Crossbones "would take" damage, which comes after tough (step 3): a tough card absorbs the hit
    // first (Q2 LC-131).
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.DamageWouldBeDealt && ev.Amount > 0 && s.Cards[id].AttachedTo == ev.TargetId)
            yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, BeforeStatusCards: s.Cards[id].DefinitionId == "01098", Resolve: () => Absorb(e, s, id, ev.Amount));
    }
    private static void Absorb(GameEngine e, GameState s, string armor, int amount)
    {
        s.Cards[armor].Counters["internal:damage:" + s.Cards[armor].Damage] = amount; s.Cards[armor].Damage += amount;
        Emit(s, "Armor", $"{e.Definition(s, armor).Name} absorbed {amount} damage.", armor);
        if (s.Cards[armor].Damage >= 5) e.Discard(s, armor);
        e.Notify(s, "ForcedInterrupt", e.Definition(s, armor).Name + " absorbed damage.", armor);
    }
}

[Card("01099")]
internal sealed class Charge : CardScript
{
    // Forced Interrupt: when Rhino attacks, the attack gains overkill. At the end of this attack, discard Charge.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AttackInitiated || s.Cards[id].AttachedTo != ev.SourceId) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            if (s.Activation is { } a && a.EnemyId == ev.SourceId) { a.Overkill = true; a.ChargeIds.Add(id); }
        });
    }
}

[Card("01100")]
internal sealed class EnhancedIvoryHorn : CardScript
{
    // Hero Action: spend 3 physical resources to discard this card.
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && e.PhysicalResources(s) >= 3;
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 3;
    public override string? AbilityRequiredSymbol => "Physical";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Attachments].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) => e.Discard(s, id);
}

[Card("01103")]
internal sealed class Shocker : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        // Each hero (M1.4).
        GameEngine.EachPlayer(s, id, () => { if (s.Player.Form == Form.Hero) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1)); });
    }
}

[Card("01104")]
internal sealed class HardToKeepDown : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var healed = Math.Min(4, s.Villain.MaxHealth - s.Villain.Health); s.Villain.Health += healed;
        if (healed == 0) e.Surge(s, id);
    }
}

[Card("01105")]
internal sealed class ImTough : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Villain.Status.Tough > 0) e.Surge(s, id); else s.Villain.Status.Tough = 1;
    }
}

// Stampede and Assault: the villain attacks you; surge if you are in alter-ego form.
internal abstract class VillainAttackTreachery(string detail) : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.AlterEgo) e.Surge(s, id);
        else e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: detail));
    }
}
[Card("01106")] internal sealed class Stampede() : VillainAttackTreachery("stampede");

[Card(Code)]
internal sealed class BreakinAndTakin : CardScript
{
    public const string Code = "01107";
    public override int InitialThreatPerPlayer => 1;
}
