using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GhostSpider;

// Ghost-Spider's nemesis set: The Lizard, Regenerative Research, Experimental Injection, In Cold Blood.

// The Lizard. Forced Interrupt: when the villain phase begins, heal 1 damage from The Lizard.
[Card(Lizard.Code)]
internal sealed class Lizard : CardScript
{
    public const string Code = "27027", InColdBlood = "27029";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.VillainPhaseBegan && s.Zones[Zone.Minions].Contains(id) && s.Cards[id].Damage > 0)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => e.Heal(s, id, 1));
    }
    // In Cold Blood: "You cannot play events until after that attack resolves."
    public override bool PreventsPlaying(GameEngine e, GameState s, string source, string card) =>
        s.Activation is { Attack: true } a && a.EnemyId == source && a.EncounterCardId is { } cause && s.Cards.TryGetValue(cause, out var c) && c.DefinitionId == InColdBlood
        && e.Definition(s, card).Type == "event";
}
// Regenerative Research. Forced Interrupt: when the villain phase begins, heal 1 damage from each enemy.
[Card("27026")]
internal sealed class RegenerativeResearch : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.VillainPhaseBegan && s.Zones[Zone.SideSchemes].Contains(id))
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => { foreach (var enemy in e.EnemyTargets(s).Where(x => e.HealTargets(s).Contains(x)).ToList()) e.Heal(s, enemy, 1); });
    }
}
// Experimental Injection. Attach to the minion with the most remaining hit points; if you cannot, it gains surge. Attached
// minion gains the [[Creature]] trait and gets +4 hit points.
[Card("27028")]
internal sealed class ExperimentalInjection : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id)
    {
        var minions = s.Zones[Zone.Minions].ToList();
        if (minions.Count == 0) return [];
        int Left(string m) => e.HitPoints(s, m) - s.Cards[m].Damage;
        var most = minions.Max(Left); return minions.Where(m => Left(m) == most).ToList();
    }
    static bool Host(GameState s, string source, string target) => s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target;
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) => Host(s, source, target) ? ["Creature"] : [];
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => stat == Stat.HitPoints && Host(s, source, target) ? 4 : 0;
}
// In Cold Blood. When Revealed: The Lizard attacks you. You cannot play events until after that attack resolves (The Lizard's
// PreventsPlaying). If no attack was made this way (not in play, or stunned), it gains surge.
[Card(Lizard.InColdBlood)]
internal sealed class InColdBlood : CardScript
{
    const string Attacked = "internal:in-cold-blood";
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var lizard = s.Zones[Zone.Minions].FirstOrDefault(m => s.Cards[m].DefinitionId == Lizard.Code);
        if (lizard is null) { e.Surge(s, id); return; }
        e.Prepend(s, new Effect(EffectKind.Activate, lizard, id, Detail: "attack"), new Effect(EffectKind.Chosen, id, Detail: "attacked"));
    }
    public override void OnActivationStarted(GameEngine e, GameState s, string id, Activation a) => s.Cards[id].Counters[Attacked] = 1;
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "attacked" && !s.Cards[effect.SourceId].Counters.Remove(Attacked)) e.Surge(s, effect.SourceId);
    }
}
