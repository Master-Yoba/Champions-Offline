using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// Osborn Tech: six Surge attachments to the villain, each with a Hero Action that discards it. Outside the campaign a
// modular set like any other; in the campaign only through the Osborn Tech records (C12.8).

// A Hero Action whose cost is a choice the script makes, then discards the attachment.
internal abstract class OsbornTechAttachment : CardScript
{
    public override bool AbilityExhausts => false;
    protected abstract bool CanPay(GameEngine e, GameState s);
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Attachments].Contains(id) && CanPay(e, s);
    protected static bool Attached(GameState s, string id, string? to) => to is not null && s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == to;
    protected static void DiscardThis(GameEngine e, GameState s, string id)
    {
        if (!s.Zones[Zone.Attachments].Contains(id)) return;
        e.Discard(s, id); Emit(s, "Discard", $"{e.Definition(s, id).Name} is discarded.", id);
    }
}
// Arm Cannon. [star] Attached villain's attacks gain overkill and piercing. Hero Action: discard the highest-cost upgrade
// you control → discard this card.
[Card("27147")]
internal sealed class ArmCannon : OsbornTechAttachment
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword is Keyword.Overkill or Keyword.Piercing && Attached(s, source, target) ? 1 : 0;
    static List<string> Highest(GameEngine e, GameState s)
    {
        var upgrades = s.Zones[Zone.Upgrades].Where(c => Controls(s, c) && !e.Definition(s, c).Rules.Has(Keyword.Permanent)).ToList();
        return upgrades.Count == 0 ? [] : upgrades.Where(c => e.Definition(s, c).Cost == upgrades.Max(u => e.Definition(s, u).Cost)).ToList();
    }
    protected override bool CanPay(GameEngine e, GameState s) => Highest(e, s).Count > 0;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Discard your highest-cost upgrade: discard Arm Cannon";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Arm Cannon: discard the highest-cost upgrade you control.", Highest(e, s)
            .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Discard, id, c), new(EffectKind.Chosen, id, Detail: "discard-this") })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "discard-this") DiscardThis(e, s, effect.SourceId); else base.HandleEffect(e, s, effect); }
}
// Ionic Boots. [star] Forced Response: after attached villain attacks and damages your identity, place 2 threat on the main
// scheme. Hero Action: spend [energy][mental][physical] resources → discard this card.
[Card("27148")]
internal sealed class IonicBoots : GreenGoblin.RemoveAttachment
{
    protected override string Symbols => "Energy,Mental,Physical";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.Amount <= 0 || ev.TargetId != s.Player.IdentityId || !s.Zones[Zone.Attachments].Contains(id) || ev.SourceId != s.Cards[id].AttachedTo) yield break;
        yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.AddThreat, id, s.MainScheme.CardId, 2)]);
    }
}
// Kinetic Armor. Attached villain gains retaliate 1. Hero Action: take 3 indirect damage → discard this card.
[Card("27149")]
internal sealed class KineticArmor : OsbornTechAttachment
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && Attached(s, source, target) ? 1 : 0;
    protected override bool CanPay(GameEngine e, GameState s) => true;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Take 3 indirect damage: discard Kinetic Armor";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        DiscardThis(e, s, id);
        e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 3));
    }
}
// Neocarbon Scales. Reduce the amount of damage attached villain takes from each attack by 1. Hero Action: give the villain
// a tough status card and 1 facedown boost card → discard this card.
[Card("27150")]
internal sealed class NeocarbonScales : OsbornTechAttachment
{
    public override int AttackDamageReduction(GameEngine e, GameState s, string id, string target) => Attached(s, id, target) ? 1 : 0;
    protected override bool CanPay(GameEngine e, GameState s) => true;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Give the villain a tough card and a boost card: discard Neocarbon Scales";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.EnemyStatus(s, s.Villain.CardId).Tough = 1;
        e.GiveFacedownBoost(s);
        Emit(s, "Status", "Neocarbon Scales: the villain is tough and gets 1 facedown boost card.", id);
        DiscardThis(e, s, id);
    }
}
// Spiked Gauntlet (+1 ATK, printed). Hero Action: the villain attacks you. After that attack ends, if your identity took no
// damage from that attack, discard this card.
[Card("27151")]
internal sealed class SpikedGauntlet : OsbornTechAttachment
{
    protected override bool CanPay(GameEngine e, GameState s) => true;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "The villain attacks you: undamaged, discard Spiked Gauntlet";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Emit(s, "Activate", "Spiked Gauntlet: the villain attacks you.", id);
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack"));
    }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        var attacked = a.Home is { } home ? s.Players[home].IdentityId : s.Player.IdentityId;
        if (!asBoost && a.Attack && !a.Damaged.Contains(attacked)) DiscardThis(e, s, id);
    }
}
// Tracking Display. [star] Each character cannot defend against attached villain's attacks. Hero Action: exhaust a character
// you control and discard 1 random card from your hand → discard this card.
[Card("27152")]
internal sealed class TrackingDisplay : OsbornTechAttachment
{
    public override bool PreventsDefense => true;
    static List<string> Characters(GameState s) => s.Zones[Zone.Allies].Where(c => Controls(s, c)).Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready).ToList();
    protected override bool CanPay(GameEngine e, GameState s) => Characters(s).Count > 0 && s.Zones[Zone.Hand].Count > 0;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust a character and discard a random card: discard Tracking Display";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Tracking Display: exhaust a character you control.", Characters(s)
            .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "pay") })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "pay") { base.HandleEffect(e, s, effect); return; }
        Exhaust(s, effect.TargetId!);
        if (e.RandomDiscard(s) is { } card) Emit(s, "Discard", $"Tracking Display: {e.Definition(s, card).Name} is discarded at random.", effect.SourceId, card);
        DiscardThis(e, s, effect.SourceId);
    }
}
