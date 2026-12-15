using MarvelChampions.Local.Engine.Content.GreenGoblin;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// The Galactic Artifacts modular set (Infiltrate the Museum's and Escape the Museum's own set, in the pool for every
// scenario). Artifacts attach to an enemy picked by a stat ("the enemy with the lowest ATK"; ties are the first player's
// choice) or to your identity; their Hero Actions discard them. The side schemes have Victory 0: defeated, they go to the
// victory display, and "the player who defeated this scheme" is the player acting as it is defeated.
internal abstract class ArtifactOnEnemy : RemoveAttachment
{
    protected abstract Stat Compared { get; }
    protected abstract bool Highest { get; }
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id)
    {
        var enemies = e.EnemyTargets(s);
        if (enemies.Count == 0) return [];
        var values = enemies.ToDictionary(t => t, t => e.Value(s, t, Compared));
        var best = Highest ? values.Values.Max() : values.Values.Min();
        return enemies.Where(t => values[t] == best).ToList();
    }
}
// +3 ATK. Attach to the enemy with the lowest ATK. Hero Action: spend [physical][physical][physical] → discard this card.
[Card("16122")]
internal sealed class CloakOfHercules : ArtifactOnEnemy
{
    protected override Stat Compared => Stat.Attack; protected override bool Highest => false;
    protected override string Symbols => "Physical,Physical,Physical";
}
// Attach to your identity. Attached character gets -1 THW, -1 ATK and -1 DEF. Hero Action: take 1 damage and spend
// [mental][mental] → discard this card. Any player can do this.
[Card("16123")]
internal sealed class ObediencePotion : RemoveAttachment
{
    protected override string Symbols => "Mental,Mental";
    protected override bool AnyPlayer => true;
    // "Take 1 damage" is part of the cost: a tough status card would prevent it, so it cannot be paid (RR v1.8 FAQ, Focused
    // Rage; Q3.3 P13).
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Status.Tough == 0 && base.CanUseAbility(e, s, id);
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => [s.Player.IdentityId];
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        s.Cards[source].AttachedTo == target && stat is Stat.Thwart or Stat.Attack or Stat.Defense ? -1 : 0;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1));
        e.Discard(s, id);
    }
}
// Amplify. Attach to the enemy with the highest SCH. Hero Action: place 2 threat on the main scheme and spend 2 resources
// → discard this card.
[Card("16124")]
internal sealed class TheBeyondersBlazer : ArtifactOnEnemy
{
    protected override Stat Compared => Stat.Scheme; protected override bool Highest => true;
    protected override string Symbols => "Any";
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && e.CanAfford(s, id, 2);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override string? AbilityRequiredSymbol => null;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        e.Discard(s, id);
        e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
    }
}
// Attach to your identity. Forced Interrupt: when your turn begins, place 1 poison counter here, then take 1 damage for each
// poison counter here. Hero Action: spend 3 resources of different types → discard this card. Any player can do this.
// (Three different types among energy, mental and physical; a wild resource stands in for one.)
[Card("16125")]
internal sealed class ThePoison : RemoveAttachment
{
    protected override string Symbols => "Energy,Mental,Physical";
    protected override bool AnyPlayer => true;
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => [s.Player.IdentityId];
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.PlayerTurnBegan || s.Cards[id].AttachedTo != s.Player.IdentityId || !s.Zones[Zone.Attachments].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            var poison = s.Cards[id].Counters["poison"] = s.Cards[id].Counters.GetValueOrDefault("poison") + 1;
            Emit(s, "Poison", $"The Poison: {poison} poison counter(s).", id);
            e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, poison));
        });
    }
}
// Hazard. Attach to the enemy with the lowest SCH. Hero Action: spend [energy][energy][energy] → discard this card.
[Card("16126")]
internal sealed class VandarianPowerWand : ArtifactOnEnemy
{
    protected override Stat Compared => Stat.Scheme; protected override bool Highest => false;
    protected override string Symbols => "Energy,Energy,Energy";
}

// Hinder 2 per player. Victory 0. When Defeated: the player who defeated this scheme may …
internal abstract class ArtifactScheme : CardScript
{
    protected abstract string Offer { get; }
    protected virtual bool Useful(GameEngine e, GameState s) => true;
    protected abstract List<Effect> Effects(GameEngine e, GameState s, string id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.SchemeDefeated || ev.TargetId != id || !Useful(e, s)) yield break;
        yield return new(id, AbilityType.ForcedResponse, Effects: Effects(e, s, id), Offer: (e.Definition(s, id).Name + ": " + Offer + "?", "use", Offer));
    }
}
[Card("16127")]
internal sealed class HujahdarianMonarchEgg : ArtifactScheme
{
    protected override string Offer => "ready your identity";
    protected override bool Useful(GameEngine e, GameState s) => !s.Cards[s.Player.IdentityId].Ready;
    protected override List<Effect> Effects(GameEngine e, GameState s, string id) => [new(EffectKind.ReadyHero, id)];
}
[Card("16128")]
internal sealed class MagicalTeapot : ArtifactScheme
{
    protected override string Offer => "heal 4 damage from your identity";
    protected override bool Useful(GameEngine e, GameState s) => s.Player.Health < s.Player.MaxHealth;
    protected override List<Effect> Effects(GameEngine e, GameState s, string id) => [new(EffectKind.Heal, id, s.Player.IdentityId, 4)];
}
[Card("16129")]
internal sealed class PhilosophersStone : ArtifactScheme
{
    protected override string Offer => "draw 2 cards";
    protected override List<Effect> Effects(GameEngine e, GameState s, string id) => [new(EffectKind.Draw, id, Amount: 2)];
}
// When Defeated: the player who defeated this scheme may play a card from their hand, reducing its resource cost by 3.
[Card("16130")]
internal sealed class CrystalBall : ArtifactScheme
{
    internal static IEnumerable<string> Playable(GameEngine e, GameState s, string? except = null) => s.Zones[Zone.Hand].Where(c => e.Definition(s, c).Type != "resource" && s.Cards[c].DefinitionId != except
        // A pending payment is the card offering this one's (Meditation's own, checked again as it is paid).
        && (e.CanPlay(s, c, out var why, ignorePayment: true) || why == "Insufficient available resources." && e.CanAfford(s, c, Math.Max(0, e.Cost(s, c) - 3)))
        && !(GameEngine.Script(s, c).RequiresPlayTarget && e.PlayTargets(s, c).Count != 1));
    protected override string Offer => "play a card from your hand for 3 less";
    protected override List<Effect> Effects(GameEngine e, GameState s, string id) => [new(EffectKind.Chosen, id, Detail: "offer")];
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "offer")
        {
            var cards = Playable(e, s).ToList();
            if (cards.Count == 0) { Emit(s, "Fizzle", "Crystal Ball: no card can be played now.", effect.SourceId); return; }
            e.Pause(s, effect.SourceId, "Crystal Ball: play a card from your hand, reducing its cost by 3.", cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, effect.SourceId, c, Detail: "play") })).ToList(), optional: true);
            return;
        }
        if (effect.TargetId is { } card && s.Zones[Zone.Hand].Contains(card)) e.OpenPayment(s, card, 3);
    }
}
