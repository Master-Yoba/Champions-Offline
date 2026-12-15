using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.GreenGoblin;
namespace MarvelChampions.Local.Engine.Content.RedSkull;

// The Rise of Red Skull modular sets used by Crossbones (C6.1): Weapon Master, Hydra Assault and
// Experimental Weapons. Each works with every supported villain; "the villain" is the active one.
internal static class Weapons
{
    public static bool Armed(GameEngine e, GameState s, string enemy) =>
        s.Zones[Zone.Attachments].Any(a => s.Cards[a].AttachedTo == enemy && e.HasTrait(s, a, "Weapon"));
    // "When attached villain attacks, the attack gains ranged."
    public static IEnumerable<Trigger> GainsRanged(GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackInitiated && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => { if (s.Activation is { } a && a.EnemyId == ev.SourceId) a.Ranged = true; });
    }
    // "Discard a support you control" (Hydra Flame-Soldier): the player chooses when there are several.
    public static void DiscardSupport(GameEngine e, GameState s, string id)
    {
        var supports = s.Zones[Zone.Supports].Where(c => e.CanLeavePlay(s, c)).ToList();
        if (supports.Count == 1) e.Discard(s, supports[0]);
        else if (supports.Count > 1) e.Pause(s, id, e.Definition(s, id).Name + ": discard a support you control.", supports.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList());
    }
}

// --- Weapon Master -------------------------------------------------------------------------

[Card("04148")]
internal sealed class CombatKnife : RemoveAttachment
{
    protected override string Symbols => "Mental,Physical";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Piercing && s.Cards[source].AttachedTo == target ? 1 : 0;
}
[Card("04149")]
internal sealed class HydraSidearm : RemoveAttachment
{
    protected override string Symbols => "Mental,Physical";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev) => Weapons.GainsRanged(s, id, ev);
}
// When Revealed (Alter-Ego): the villain schemes; (Hero): the villain attacks you. If they have a
// Weapon attachment, this card gains surge. An attack's initiation interrupts resolve first, so a
// Machine Gun discarded for its last ammo counter no longer counts (FFG ruling 147); a replaced
// (stunned) attack checks after it.
[Card("04150")]
internal sealed class WeaponMaster : CardScript
{
    public override bool ResolvesAfterAttackInitiation => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: s.Player.Form == Form.Hero ? "attack" : "scheme"), new Effect(EffectKind.Chosen, id, Detail: "check"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var card = s.Cards[effect.SourceId];
        if (effect.Detail == "attack-initiated") card.Counters["internal:weapon-checked"] = 1;
        else if (effect.Detail != "check" || card.Counters.Remove("internal:weapon-checked")) return;
        if (Weapons.Armed(e, s, s.Villain.CardId)) e.Surge(s, effect.SourceId);
    }
}
// When Revealed (Alter-Ego): you are confused; place 1 threat on the main scheme (2 if already confused).
// (Hero): you are stunned; deal 1 damage to your hero (2 if already stunned).
[Card("04151")]
internal sealed class ConcussionGrenade : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var status = s.Player.Status;
        if (s.Player.Form == Form.AlterEgo)
        {
            var already = status.Confused > 0; status.Confused = 1;
            e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, already ? 2 : 1));
        }
        else
        {
            var already = status.Stunned > 0; status.Stunned = 1;
            e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, already ? 2 : 1));
        }
    }
}

// --- Hydra Assault -------------------------------------------------------------------------

// Forced Response: after it makes an undefended attack against you, discard a support you control.
// Boost: if this card resolves during an undefended attack, discard a support you control.
[Card("04145")]
internal sealed class HydraFlameSoldier : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id && ev.Undefended && !ev.AtAlly && s.Zones[Zone.Supports].Any(c => e.CanLeavePlay(s, c)))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Weapons.DiscardSupport(e, s, id));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    { if (a.Attack && a.DefenderId is null && !a.AtAlly) Weapons.DiscardSupport(e, s, id); }
}
// Quickstrike. Boost: if you are in hero form, the villain attacks you after this activation, with
// no boost cards. That attack is a delayed effect: it happens before the first attack's retaliate
// and responses (FFG ruling 109).
[Card("04146")]
internal sealed class HydraJetTrooper : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Player.Form != Form.Hero) return;
        (a.Delayed ??= []).Add(new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack-noboost"));
        Emit(s, "Boost", "Hydra Jet-Trooper: the villain attacks you after this activation.", id);
    }
}

// --- Experimental Weapons ------------------------------------------------------------------

// Attachments on the villain. Printed ATK/SCH modifiers apply through the host's values.
[Card("04072")]
internal sealed class LaserRifle : RemoveAttachment
{
    protected override string Symbols => "Energy,Physical";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev) => Weapons.GainsRanged(s, id, ev);
}
[Card("04073")]
internal sealed class EnergyShield : RemoveAttachment
{
    protected override string Symbols => "Energy,Mental";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Cards[source].AttachedTo == target ? 1 : 0;
}
// Forced Response: after the attached villain attacks and damages you, discard 1 card from your hand.
[Card("04074")]
internal sealed class PowerGauntlets : RemoveAttachment
{
    protected override string Symbols => "Mental,Physical";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == s.Cards[id].AttachedTo && ev.TargetId == s.Player.IdentityId && ev.Amount > 0 && !ev.AtAlly && s.Zones[Zone.Hand].Count > 0)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
                e.Pause(s, id, "Power Gauntlets: discard 1 card from your hand.", s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList()));
    }
}
[Card("04075")]
internal sealed class ExoSuit : RemoveAttachment
{
    protected override string Symbols => "Energy,Mental,Physical";
}
