using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

// Justice aspect cards used by the Core Spider-Man starter (Core Set, faction justice).

[Card("01058")]
internal sealed class Daredevil : CardScript
{
    // OBSERVED: the live client labels this ally with its alter ego in target choices.
    public override CardPresentation Presentation => new(DisplayName: "Daredevil (Matt Murdock)");
    // Response: after Daredevil thwarts, deal 1 damage to an enemy. Consequential damage follows the abilities his thwart
    // triggered (RR v1.8, Consequential Damage; Q1: the live game applied it first, VAL-003).
    public override void QueueThwartConsequence(GameEngine e, GameState s, string id, CardDefinition d)
    {
        s.Queue.Add(new(EffectKind.Target, id, Amount: 1, Detail: "damage", Window: TimingWindow.Response));
        s.Queue.Add(new(EffectKind.Consequence, id, Amount: e.Value(s, id, Stat.ThwartConsequence)));
    }
}

[Card("01059")]
internal sealed class JessicaJones : CardScript
{
    // Jessica Jones gets +1 THW for each side scheme in play.
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat == Stat.Thwart ? s.Zones[Zone.SideSchemes].Count : 0;
}

[Card("01060","21049")]
internal sealed class ForJustice : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); }
        else e.QueueTarget(s, id, EffectKind.RemoveThreat, symbols.Any(x => x is "Mental" or "Wild") ? 4 : 3, "scheme", target);
    }
}

[Card("01061", "30015")]
internal sealed class GreatResponsibility : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.ThreatPlacement && (w.Amount > 0 || w.AllowZeroThreat) && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.DamageCharacter(s, s.Player.IdentityId, w.Amount); w.Amount = 0; return false;
    }
}

[Card("01062","08014","15016","20014","22017","47017")]
internal sealed class ThePowerOfJustice : CardScript
{
    public override (string Aspect, int Multiplier)? ResourceBonus => ("justice", 2);
}

[Card("01063","08015","04048")]
internal sealed class InterrogationRoom : CardScript
{
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust to remove 1 threat.");
    public override bool AutoSelectSoleTarget => true;
    // Response: after your hero defeats a minion, exhaust Interrogation Room to remove 1 threat.
    // The effect itself offers the optional choice (and checks readiness when it resolves).
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.ByIdentity && ConcernsYou(s)) yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Interrogation, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "use")
        {
            if (!(s.Zones[Zone.Supports].Contains(id) && s.Cards[id].Ready)) throw new RuleViolation("Interrogation Room is unavailable");
            Exhaust(s, id); e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 1, Detail: "scheme"));
        }
        else if (s.Zones[Zone.Supports].Contains(id) && s.Cards[id].Ready)
            e.Pause(s, id, "Use Interrogation Room?", [("use", "Remove 1 threat", [new(EffectKind.Interrogation, id, Detail: "use")])], true, EffectKind.Interrogation);
    }
}

[Card("01064","08016","27045")]
internal sealed class SurveillanceTeam : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault("snoop") > 0 && e.SchemeTargets(s, id).Count > 0;
    public override bool IsValidAbilityTarget(GameEngine e, GameState s, string id, string target) => e.SchemeTargets(s, id).Contains(target);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (target is not null) s.Queue.Add(new(EffectKind.RemoveThreat, id, target, 1, Detail: "surveillance"));
        else e.QueueTarget(s, id, EffectKind.RemoveThreat, 1, "scheme");
    }
    public override bool AutoSelectSoleTarget => true;
    public override string? TargetDetail(string? detail) => detail == "scheme" ? "surveillance" : detail;
}

[Card("01065","04046","15017","21051","22019")]
internal sealed class HeroicIntuition : CardScript
{
    // Your hero gets +1 THW.
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target == s.Player.IdentityId && stat == Stat.Thwart ? 1 : 0;
}
