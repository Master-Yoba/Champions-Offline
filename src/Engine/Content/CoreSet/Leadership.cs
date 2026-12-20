using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

[Card("01066","03012")]
internal sealed class Hawkeye : CardScript
{
    public override void InitializeInPlay(GameEngine e, GameState s, string id) => s.Cards[id].Counters["arrow"] = 4;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.MinionEntered && s.Zones[Zone.Minions].Contains(w.TargetId) && s.Cards[id].Counters.GetValueOrDefault("arrow") > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        // These are counters, not Uses: Hawkeye stays in play after spending the last arrow.
        s.Cards[id].Counters["arrow"]--; e.Prepend(s, new Effect(EffectKind.Damage, id, w.TargetId, 2, Detail: "damage")); return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Spend 1 arrow counter to deal 2 damage to the minion.");
}

[Card("01067")]
internal sealed class MariaHill : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Zones[Zone.Allies].Contains(effect.SourceId)) e.Pause(s, effect.SourceId, "Maria Hill: each player draws 1 card?", [("draw", s.Players.Count == 1 ? "Draw 1 card" : "Each player draws 1 card", GameEngine.EachPlayerEffects(s, effect.SourceId, () => [new Effect(EffectKind.Draw, effect.SourceId, Amount: 1)]))], true);
    }
}

[Card("01068")]
internal sealed class Vision : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => CanResolvePaidAbility(e, s, id) && e.CanPaySymbol(s, "Energy", id);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string? AbilityRequiredSymbol => "Energy";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Counters.GetValueOrDefault("internal:vision-round") != s.Round;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        s.Cards[id].Counters["internal:vision-round"] = s.Round;
        e.Pause(s, id, "Vision: choose a power to increase by 2 this phase.", new[] { Stat.Attack, Stat.Thwart }.Select(stat => (stat.ToString(), stat == Stat.Attack ? "+2 ATK" : "+2 THW", new List<Effect> { new(EffectKind.Chosen, id, Detail: stat.ToString()) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        GameEngine.AddLastingEffect(s, new(LastingKind.StatModifier, effect.SourceId, 2, Expiry.EndOfPhase, effect.SourceId, Enum.Parse<Stat>(effect.Detail!)));
}

[Card("01069", "17016")]
internal sealed class GetReady : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => GameEngine.FriendlyCharacters(s).Where(a => s.Cards[a].Zone == Zone.Allies && !s.Cards[a].Ready && CanReady(s,a)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (target is not null) Ready(s, target);
        else e.Pause(s, id, "Get Ready: choose an ally.", PlayTargets(e, s, id).Select(a => (a, e.Definition(s, a).Name, new List<Effect> { new(EffectKind.Chosen, id, a) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Ready(s, effect.TargetId!);
}

[Card("01070","04018","45018")]
internal sealed class LeadFromTheFront : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        // RR Lasting Effects: characters entering later in the phase also receive the bonus. Choose a player (M1.4).
        if (s.Players.Count == 1) { Lead(s, id, null); return; }
        e.ChoosePlayer(s, id, "Lead from the Front: choose a player.", () => [new Effect(EffectKind.Chosen, id, s.Player.Id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Lead(s, effect.SourceId, effect.TargetId);
    private static void Lead(GameState s, string id, string? player)
    {
        foreach (var stat in new[] { Stat.Attack, Stat.Thwart }) GameEngine.AddLastingEffect(s, new(LastingKind.StatModifier, id, 1, Expiry.EndOfPhase, Stat: stat, FriendlyCharacters: true) { Player = player });
    }
}

[Card("01071","03016","21056","23020")]
internal sealed class MakeTheCall : CardScript
{
    public override bool RequiresPlayTarget => true;
    // An ally whose cost can still be paid after paying for Make the Call (it can cost more: Physical Toll).
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        e.RecruitTargets(s,id).Where(a => e.Cost(s,id) == 0 || e.CanAfford(s, a, e.Definition(s, a).Cost + e.Cost(s, id), id)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (target is not null) e.RecruitPayment(s, id, target);
        else e.Pause(s, id, "Make the Call: choose an ally and pay its printed cost.", e.RecruitTargets(s).Select(a => (a, e.Definition(s, a).Name, new List<Effect> { new(EffectKind.Chosen, id, a) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => e.RecruitPayment(s, effect.SourceId, effect.TargetId!);
}

[Card("01072","03018","04019","17018","29021","45019")]
internal sealed class ThePowerOfLeadership : CardScript
{
    public override (string Aspect, int Multiplier)? ResourceBonus => ("leadership", 2);
}

[Card("01073","53022")]
internal sealed class TheTriskelion : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => target == s.Player.IdentityId && stat == Stat.AllyLimit ? 1 : 0;
}

[Card("01074","21057")]
internal sealed class Inspired : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.AllyUpgradeTargets(s,id).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => s.Cards[source].AttachedTo == target && stat is Stat.Attack or Stat.Thwart ? 1 : 0;
}
