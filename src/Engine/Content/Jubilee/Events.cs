using static MarvelChampions.Local.Engine.Operations;
using static MarvelChampions.Local.Engine.Content.Psylocke.PsiEnergy;
using MarvelChampions.Local.Engine.Content.Wasp;
namespace MarvelChampions.Local.Engine.Content.Jubilee;

[Card("47001a")]
internal sealed class JubileeHero : CardScript
{
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        id == s.Player.IdentityId && s.Player.Form == Form.Hero && s.Cards[id].Ready ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
    public override CardPresentation Presentation => new(ResourceAbility: new("Wild", "Exhaust Jubilee to generate a wild resource.", "Jubilee must be ready."));
}

[Card("47004", "47005")]
internal sealed class Equipment : CardScript
{
    private static bool Attack(GameState s, string id) => s.Cards[id].DefinitionId == "47005";
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target == s.Player.IdentityId && s.Zones[Zone.Upgrades].Contains(source) &&
        stat == (Attack(s, source) ? Stat.Attack : Stat.Thwart) ? 1 : 0;

    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EventPlayed && w.TargetId == s.Player.IdentityId && s.Player.Form == Form.Hero &&
        w.PaidTypes is { Count: > 0 } && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) &&
        (Attack(s, id) ? e.HasTrait(s, w.SourceId, "Attack") && e.EnemyTargets(s, true).Count > 0
            : e.HasTrait(s, w.SourceId, "Thwart") && e.SchemeTargets(s, id).Count > 0);

    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);

    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id);
        var attack = Attack(s, id);
        if (!(attack ? Sting.Stunned(s, id) : Sting.Confused(s, id)))
            e.Prepend(s, new Effect(EffectKind.Target, id, Amount: w.PaidTypes!.Count, Detail: attack ? "attack" : "scheme"));
        return false;
    }
}

[Card("47007a", "47007b", "47007c")]
internal sealed class Firecracker : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id) || target is null) return;
        e.QueueTarget(s, id, EffectKind.Damage, 4, "attack", target);
        if (symbols.Distinct().Count() >= 2) s.Queue.Add(new(EffectKind.Chosen, id, target));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} t && e.EnemyTargets(s).Contains(t)) StunEnemy(e, s, t);
    }
}

[Card("47006", "47008a", "47008b", "47008c")]
internal sealed class Flash : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var count = symbols.Distinct().Count();
        if (s.Cards[id].DefinitionId != "47006")
        {
            if (Sting.Confused(s, id)) return;
            e.QueueTarget(s, id, EffectKind.RemoveThreat, 3, "scheme", target);
            if (count < 2) return;
            count = 1;
        }
        if (count > 0) s.Queue.Add(new(EffectKind.Chosen, id, Amount: count, Cards: []));
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        var chosen = effect.Cards!;
        var remaining = e.EnemyTargets(s).Except(chosen).ToList();
        if (remaining.Count + chosen.Count <= effect.Amount) chosen = [..chosen, ..remaining];
        else if (chosen.Count < effect.Amount)
        {
            e.Pause(s, id, "Choose an enemy.", remaining.Select(t =>
                (t, e.TargetName(s, t), new List<Effect> { effect with { Cards = [..chosen, t] } })).ToList());
            return;
        }
        foreach (var t in chosen)
        {
            if (s.Cards[id].DefinitionId == "47006") StunEnemy(e, s, t);
            ConfuseEnemy(e, s, t);
        }
    }
}

[Card("47009", "47015")]
internal sealed class RepeatedEffect : CardScript
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var attack = s.Cards[id].DefinitionId == "47009";
        if (attack ? Sting.Stunned(s, id) : Sting.Confused(s, id)) return;
        if (attack) e.QueueTarget(s, id, EffectKind.Damage, 2, "attack", target);
        foreach (var type in symbols.Distinct())
            e.QueueTarget(s, id, attack ? EffectKind.Damage : EffectKind.RemoveThreat, 2, attack ? "attack" : "scheme");
    }
}
