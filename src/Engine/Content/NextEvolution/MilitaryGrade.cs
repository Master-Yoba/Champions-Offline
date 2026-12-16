using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40090")]
internal sealed class HeavyArmament : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        e.EnemyTargets(s).GroupBy(c => e.Value(s, c, Stat.Attack)).OrderByDescending(g => g.Key).FirstOrDefault()?.ToList() ?? [];
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        s.Cards[source].AttachedTo == target && keyword == Keyword.Retaliate ? 2 : 0;
    public override int WindowAbilityCost => 2;
    public override string WindowAbilityRequiredSymbol => "Same";
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && s.Player.Form == Form.Hero && w.TargetId == s.Cards[id].AttachedTo && e.CanPaySame(s, 2);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id);
        return false;
    }
}

[Card("40091")]
internal sealed class TitaniumExoskeleton : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        e.EnemyTargets(s).GroupBy(c => GameEngine.VillainOf(s, c)?.Health ?? e.HitPoints(s, c) - s.Cards[c].Damage)
            .OrderBy(g => g.Key).FirstOrDefault()?.ToList() ?? [];
    public override int? AttackDamageCap(GameEngine e, GameState s, string id, string target) =>
        s.Cards[id].AttachedTo == target ? 2 : null;
    public override int AbilityCount => 3;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) =>
        index switch { 0 => "Spend 3 resources", 1 => "Remove stunned", _ => "Remove confused" };
    public override bool CanUseAbility(GameEngine e, GameState s, string id, int index)
    {
        if (!CanResolvePaidAbility(e, s, id)) return false;
        var status = e.EnemyStatus(s, s.Cards[id].AttachedTo!);
        return index switch { 0 => e.CanAfford(s, id, 3), 1 => status.Stunned > 0, _ => status.Confused > 0 };
    }
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].AttachedTo != null;
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 3;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) => e.Discard(s, id);
    public override void ActivateAbility(GameEngine e, GameState s, string id, int index, string? target)
    {
        if (index == 0) { e.UseDefaultAbility(s, id, null); return; }
        var status = e.EnemyStatus(s, s.Cards[id].AttachedTo!);
        if (index == 1) status.Stunned--; else status.Confused--;
        e.Discard(s, id);
    }
}

[Card("40092")]
internal sealed class InhibitorCollar : CardScript
{
    public override bool BlanksAttachedIdentity => true;
    public override string AttachmentTarget(GameEngine e, GameState s, string id) => s.Player.IdentityId;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Attachments].Contains(id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var options = Luck.Choices(e, s, id, s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready), "exhaust");
        options.Add(("damage", "Take 3 damage", [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 3), new(EffectKind.Discard, id, id)]));
        e.Pause(s, id, "Discard Inhibitor Collar: exhaust a character or take 3 damage.", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Exhaust(s, effect.TargetId!);
        e.Discard(s, effect.SourceId);
    }
}

[Card("40093")]
internal sealed class SenatorsSupport : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse,
                Effects: GameEngine.AsCharacterPlayerOf(s, s.FirstPlayer, new Effect(EffectKind.Chosen, id)));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (e.DiscardUntil(s, d => d.Type == "attachment") is {} attachment) e.Prepend(s, new Effect(EffectKind.RevealCard, attachment));
    }
}
