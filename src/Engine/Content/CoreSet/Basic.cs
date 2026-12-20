using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

// Basic cards used by the Core Spider-Man starter (Core Set, faction basic).

[Card("01083","03020","23022")]
internal sealed class Mockingbird : CardScript
{
    // Response: after Mockingbird enters play, stun an enemy.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Target, id, Amount: 1, Detail: "stun", Optional: true)]);
    }
    public override bool TargetLapsesWhenSourceLeaves => true;
}

[Card("01084","08019")]
internal sealed class NickFury : CardScript
{
    public override CardPresentation Presentation => new(
        ChoiceOrder: new Dictionary<string, int> { ["damage"] = 0, ["threat"] = 1 },
        ChoiceDescriptions: new Dictionary<string, string> {
            ["damage"] = "Deal 4 damage to an enemy", ["threat"] = "Remove 2 threat from a scheme" });
    // Response: after Nick Fury enters play, choose one. Forced Response: at the end of the round, discard Nick Fury.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.FuryResponse, id, Window: TimingWindow.Response)]);
        if (ev.Kind == EventKind.RoundEnded) yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.Discard(s, id));
    }
    // The ally limit is checked before abilities that trigger on entering play (Q1; the live game resolves his choice
    // first, VAL-003). Discarded to the limit, he resolves nothing.
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Zones[Zone.Allies].Contains(effect.SourceId)) return;
        var options = new List<(string, string, List<Effect>)>();
        if (s.Zones[Zone.PlayerDeck].Count + s.Zones[Zone.PlayerDiscard].Count > 0) options.Add(("draw", "Draw 3 cards", [new(EffectKind.Draw, effect.SourceId, Amount: 3)]));
        if (e.EnemyTargets(s).Count > 0) options.Add(("damage", "Deal 4 damage", [new(EffectKind.Target, effect.SourceId, Amount: 4, Detail: "damage")]));
        if (s.Zones[Zone.MainScheme].Count + s.Zones[Zone.SideSchemes].Count > 0) options.Add(("threat", "Remove 2 threat", [new(EffectKind.Target, effect.SourceId, Amount: 2, Detail: "scheme")]));
        e.Pause(s, effect.SourceId, "Nick Fury: choose one effect.", options, continuation: EffectKind.FuryResponse);
    }
}

[Card("01085")]
internal sealed class Emergency : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.VillainScheme && w.SourceId == s.Villain.CardId && w.Amount > 0;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (s.Player.Status.Confused > 0) s.Player.Status.Confused--; else w.Amount = Math.Max(0, w.Amount - 1);
        return false;
    }
}

[Card("01086", "12019", "22023")]
internal sealed class FirstAid : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.HealTargets(s);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Heal, 2, "heal", target);
}

[Card("01087")] internal sealed class Haymaker() : AttackEvent(3);

[Card("01091","05022","06025","09025","10023","21021","26023")]
internal sealed class AvengersMansion : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && (s.Players.Count > 1 || s.Zones[Zone.PlayerDeck].Count + s.Zones[Zone.PlayerDiscard].Count > 0);
    // Choose a player: that player draws 1 card (M1.4).
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Players.Count == 1) { e.DrawCards(s, 1); return; }
        e.ChoosePlayer(s, id, "Avengers Mansion: choose a player to draw 1 card.", () => [new Effect(EffectKind.Draw, id, Amount: 1)]);
    }
}

[Card("01092","10024","29026")]
internal sealed class Helicarrier : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Players.Count == 1) { GameEngine.AddLastingEffect(s, new(LastingKind.CostReduction, id, 1, Expiry.NextPaidCard)); Emit(s, "Discount", "The next card this phase costs 1 less.", id); return; }
        // Choose a player: the next card that player plays this phase costs 1 less (M1.4).
        e.ChoosePlayer(s, id, "Helicarrier: choose a player.", () => [new Effect(EffectKind.Chosen, id, s.Player.Id, Detail: "discount")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        GameEngine.AddLastingEffect(s, new(LastingKind.CostReduction, effect.SourceId, 1, Expiry.NextPaidCard) { Player = effect.TargetId });
        Emit(s, "Discount", "The next card that player plays this phase costs 1 less.", effect.SourceId);
    }
}

[Card("01093")]
internal sealed class Tenacity : CardScript
{
    // Hero Action: spend a physical resource and discard Tenacity to ready your hero.
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && !s.Cards[s.Player.IdentityId].Ready && e.CanPayPhysical(s);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string? AbilityRequiredSymbol => "Physical";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && !s.Cards[s.Player.IdentityId].Ready;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        e.Discard(s, id);
        Ready(s, s.Player.IdentityId); Emit(s, "Ready", "Tenacity readied " + e.Definition(s, s.Player.IdentityId).Name + ".", s.Player.IdentityId);
    }
}
