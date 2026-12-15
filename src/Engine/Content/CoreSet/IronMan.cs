using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

// Iron Man / Tony Stark and his signature cards (Core Set, set iron_man). C3b.

internal static class Tech
{
    public const string Trait = "Tech", Aerial = "Aerial";
    public static int Upgrades(GameEngine e, GameState s) => s.Zones[Zone.Upgrades].Count(u => e.HasTrait(s, u, Trait));
    public static bool Flying(GameEngine e, GameState s) => e.HasTrait(s, s.Player.IdentityId, Aerial);
}

[Card("01029a")]
internal sealed class IronMan : CardScript
{
    // You get +1 hand size for each Tech upgrade you control (errata: to a maximum of +6 hand size).
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HandSize && target == s.Player.IdentityId ? Math.Min(6, Tech.Upgrades(e, s)) : 0;
}

[Card("01029b")]
internal sealed class TonyStark : CardScript
{
    // Futurist — Action: look at the top 3 cards of your deck. Add 1 to your hand and discard the others. (Limit once per round.)
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.RoundUses.GetValueOrDefault("futurist") == 0 && s.Zones[Zone.PlayerDeck].Count + s.Zones[Zone.PlayerDiscard].Count > 0;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Futurist: look at the top 3 cards, keep 1";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, "futurist");
        if (!e.EnsurePlayerDeck(s)) return;
        var top = s.Zones[Zone.PlayerDeck].Take(3).ToList();
        e.Pause(s, id, "Futurist: add 1 card to your hand; the others are discarded.",
            top.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Cards: top) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Move(s, effect.TargetId!, Zone.Hand);
        foreach (var other in (effect.Cards ?? []).Where(c => c != effect.TargetId && s.Zones[Zone.PlayerDeck].Contains(c))) Move(s, other, Zone.PlayerDiscard);
        Emit(s, "Draw", "Futurist added " + e.Definition(s, effect.TargetId!).Name + " to your hand.", effect.TargetId);
        e.EnsurePlayerDeck(s);
    }
}

[Card("01030")]
internal sealed class WarMachine : CardScript
{
    // Action: exhaust War Machine and deal 2 damage to him → deal 1 damage to each enemy.
    // The damage to him is a cost: it resolves even if it defeats him.
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var enemies = e.EnemyTargets(s);
        e.DamageCharacter(s, id, 2, resolved: true);
        e.Prepend(s, enemies.Select(enemy => new Effect(EffectKind.Damage, id, enemy, 1, Detail: "damage")).ToArray());
    }
}

[Card("01031")]
internal sealed class RepulsorBlast : AttackEvent
{
    // Hero Action (attack): deal 1 damage to an enemy and discard the top 5 cards of your deck. For each
    // printed [energy] resource discarded this way, deal 2 additional damage to that enemy. The FAQ
    // treats the additional damage as part of the first, so it is dealt as one amount.
    public RepulsorBlast() : base(1) { }
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Stunned > 0) { base.OnPlayed(e, s, id, target, symbols); return; }
        var energy = e.PrintedResources(s, e.DiscardTopOfDeck(s, 5), "Energy");
        e.QueueTarget(s, id, EffectKind.Damage, 1 + 2 * energy, "attack", target);
    }
}

[Card("01032")]
internal sealed class SupersonicPunch : AttackEvent
{
    // Hero Action (attack): deal 4 damage to an enemy (8 damage instead if you have the Aerial trait).
    public SupersonicPunch() : base(4) { }
    protected override int Damage(GameEngine e, GameState s, string id) => Tech.Flying(e, s) ? 8 : 4;
}

[Card("01033")]
internal sealed class PepperPotts : CardScript
{
    // Resource: exhaust Pepper Potts → generate the resources of the top card in your discard pile
    // (same quantity and type; a "Power of" card on top is not doubled).
    public override CardPresentation Presentation => new(ResourceAbility: new("Wild", "Exhaust: generate the resources of the top card of your discard pile.", "Requires a ready Pepper Potts and a resource card on top of your discard pile."));
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id)
    {
        if (!s.Cards[id].Ready || s.Zones[Zone.PlayerDiscard].LastOrDefault() is not { } top) yield break;
        foreach (var r in e.Definition(s, top).Resources) for (var i = 0; i < r.Amount; i++) yield return r.Symbol;
    }
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
}

[Card("01034")]
internal sealed class StarkTower : CardScript
{
    // Alter-Ego Action: exhaust Stark Tower → choose a player. That player returns the topmost Tech
    // upgrade in their discard pile to their hand. Solo, the player is you.
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Player.Form == Form.AlterEgo && (Topmost(e, s) is not null || s.Players.Count > 1);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Players.Count == 1) { Return(e, s, id, Topmost(e, s)!); return; }
        e.ChoosePlayer(s, id, "Stark Tower: choose a player.", () => Topmost(e, s) is { } tech ? [new Effect(EffectKind.Chosen, id, tech)] : []);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!)) Return(e, s, effect.SourceId, effect.TargetId!); }
    private static void Return(GameEngine e, GameState s, string id, string tech)
    {
        Move(s, tech, Zone.Hand);
        Emit(s, "ReturnCard", "Stark Tower returned " + e.Definition(s, tech).Name + " to " + e.DisplayName(s, s.Player.IdentityId) + "'s hand.", id, tech);
    }
    private static string? Topmost(GameEngine e, GameState s) =>
        s.Zones[Zone.PlayerDiscard].LastOrDefault(c => e.Definition(s, c).Type == "upgrade" && e.HasTrait(s, c, Tech.Trait));
}

[Card("01035")]
internal sealed class ArcReactor : CardScript
{
    // Hero Action: exhaust Arc Reactor → ready Iron Man.
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Player.Form == Form.Hero && !s.Cards[s.Player.IdentityId].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Ready(s, s.Player.IdentityId); Emit(s, "Ready", "Arc Reactor readied Iron Man.", id);
    }
}

[Card("01036")]
internal sealed class MarkVArmor : CardScript
{
    // You get +6 hit points.
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && target == s.Player.IdentityId ? 6 : 0;
}

[Card("01037")]
internal sealed class MarkVHelmet : CardScript
{
    // Hero Action (thwart): exhaust Mark V Helmet → remove 1 threat from a scheme (from each scheme
    // instead if you have the Aerial trait). A confused hero's thwart is replaced by removing confused.
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Player.Form == Form.Hero && (e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); return; }
        if (Tech.Flying(e, s)) e.Prepend(s, e.SchemeTargets(s, id).Select(scheme => new Effect(EffectKind.RemoveThreat, id, scheme, 1)).ToArray());
        else e.QueueTarget(s, id, EffectKind.RemoveThreat, 1, "scheme");
    }
}

[Card("01038")]
internal sealed class PoweredGauntlets : CardScript
{
    // Hero Action (attack): exhaust Powered Gauntlets → deal 1 damage to an enemy (2 damage instead
    // if you have the Aerial trait). A stunned hero's attack is replaced by removing stunned.
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Player.Form == Form.Hero && e.EnemyTargets(s, true).Count > 0;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return; }
        e.QueueTarget(s, id, EffectKind.Damage, Tech.Flying(e, s) ? 2 : 1, "attack", target);
    }
}

[Card("01039")]
internal sealed class RocketBoots : CardScript
{
    // You get +1 hit point. Hero Action: exhaust Rocket Boots and spend a [mental] resource → gain the
    // Aerial trait until the end of the phase.
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && target == s.Player.IdentityId ? 1 : 0;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => CanResolvePaidAbility(e, s, id) && e.CanPaySymbol(s, "Mental", id);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string? AbilityRequiredSymbol => "Mental";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        Exhaust(s, id);
        GameEngine.AddLastingEffect(s, new(LastingKind.Trait, id, 0, Expiry.EndOfPhase, s.Player.IdentityId, Trait: Tech.Aerial));
        Emit(s, "Trait", "Iron Man gains Aerial until the end of the phase.", id);
    }
}

[Card("01170")]
internal sealed class BusinessProblems : ObligationCard
{
    protected override string ConsequenceLabel => "Exhaust each upgrade you control";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        foreach (var upgrade in s.Zones[Zone.Upgrades]) s.Cards[upgrade].Ready = false;
    }
}
