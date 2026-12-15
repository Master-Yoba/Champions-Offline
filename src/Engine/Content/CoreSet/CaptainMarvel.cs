using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

[Card("01010b")]
internal sealed class CarolDanvers : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault("commander") == 0 && s.Zones[Zone.PlayerDeck].Count + s.Zones[Zone.PlayerDiscard].Count > 0;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Commander: draw 1 card";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, "commander");
        // Choose a player to draw 1 card (M1.4).
        if (s.Players.Count == 1) e.DrawCards(s, 1); else e.ChoosePlayer(s, id, "Commander: choose a player to draw 1 card.", () => [new Effect(EffectKind.Draw, id, Amount: 1)]);
    }
}

[Card("01010a")]
internal sealed class CaptainMarvel : CardScript
{
    // RR Costs: healing is part of the cost, so damage must exist before initiating.
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => CanResolvePaidAbility(e, s, id) && e.CanPaySymbol(s, "Energy", id);
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Rechannel: spend energy and heal 1 damage to draw 1 card";
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string? AbilityRequiredSymbol => "Energy";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Player.Health < s.Player.MaxHealth && s.RoundUses.GetValueOrDefault("rechannel") == 0;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        UseLimit(s.RoundUses, "rechannel"); e.Heal(s, id, 1); e.DrawCards(s, 1);
    }
}

[Card("01011")]
internal sealed class SpiderWoman : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id, Detail: "offer")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Zones[Zone.Allies].Contains(effect.SourceId) || s.Villain.Status.Confused > 0) return;
        if (effect.Detail == "offer") e.Pause(s, effect.SourceId, "Spider-Woman: confuse the villain?", [("use", "Confuse the villain", [effect with { Detail = "use" }])], true);
        else { s.Villain.Status.Confused = 1; Emit(s, "Status", "Spider-Woman confused the villain.", effect.SourceId, s.Villain.CardId); }
    }
}

[Card("01012")]
internal sealed class CrisisInterdiction : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; return; }
        if (target is null) e.Pause(s, id, "Crisis Interdiction: choose a scheme.", e.SchemeTargets(s, id).Select(t => (t, e.Definition(s, t).Name, new List<Effect> { new(EffectKind.Chosen, id, t, Detail: "first") })).ToList());
        else HandleEffect(e, s, new(EffectKind.Chosen, id, target, Detail: "first"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var target = effect.TargetId!;
        if (effect.Detail == "first")
        {
            var threat = target == s.MainScheme.CardId ? s.MainScheme.Threat : s.Cards[target].Counters.GetValueOrDefault("threat");
            // RR Then: the first removal must resolve fully (2 threat) before the second.
            e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, target, 2), effect with { Detail = "second", Amount = threat >= 2 ? 1 : 0 });
        }
        else if (effect.Amount > 0 && e.HasTrait(s, s.Player.IdentityId, "Aerial"))
            e.Pause(s, id, "Crisis Interdiction: choose a different scheme.", e.SchemeTargets(s, id).Where(t => t != target).Select(t => (t, e.Definition(s, t).Name, new List<Effect> { new(EffectKind.RemoveThreat, id, t, 2) })).ToList());
    }
}

[Card("01013")]
internal sealed class PhotonicBlast : AttackEvent
{
    public PhotonicBlast() : base(5) { }
    // A stun replaces only the attack; "If you paid for this card using an [energy] resource,
    // draw 1 card" is separate from it and still resolves.
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        base.OnPlayed(e, s, id, target, symbols);
        if (symbols.Any(x => x is "Energy" or "Wild")) s.Queue.Add(new(EffectKind.Draw, id, Amount: 1));
    }
}

[Card("01015")]
internal sealed class AlphaFlightStation : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Zones[Zone.Hand].Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Alpha Flight Station: discard 1 card.", s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c), new(EffectKind.Draw, id, Amount: s.Player.Form == Form.AlterEgo ? 2 : 1) })).ToList());
}

[Card("01016")]
internal sealed class CaptainMarvelsHelmet : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target == s.Player.IdentityId && s.Player.Form == Form.Hero && stat == Stat.Defense ? e.HasTrait(s, target, "Aerial") ? 2 : 1 : 0;
}

[Card("01017")]
internal sealed class CosmicFlight : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        target == s.Player.IdentityId && s.Player.Form == Form.Hero ? ["Aerial"] : [];
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.TargetId == s.Player.IdentityId && w.Amount > 0 && s.Player.Form == Form.Hero && s.Player.Status.Tough == 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id); w.Amount = Math.Max(0, w.Amount - 3); return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Discard Cosmic Flight to prevent 3 damage.");
}

[Card("01018")]
internal sealed class EnergyChannel : CardScript
{
    public override int AbilityCount => 2;
    public override bool CanUseAbility(GameEngine e, GameState s, string id, int index) => index switch
    {
        0 => e.CanPaySymbol(s, "Energy", id),
        1 => s.Player.Form == Form.Hero && s.Cards[id].Counters.GetValueOrDefault("energy") > 0 && e.EnemyTargets(s, true).Count > 0,
        _ => false
    };
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => index == 0 ? "Energy Channel: spend energy to add counters" : "Energy Channel: discard to attack";
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string? AbilityRequiredSymbol => "Energy";
    public override bool VariableAbilityCost => true;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Upgrades].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id, List<string> symbols)
    {
        s.Cards[id].Counters["energy"] = s.Cards[id].Counters.GetValueOrDefault("energy") + symbols.Count(x => x is "Energy" or "Wild");
    }
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void ActivateAbility(GameEngine e, GameState s, string id, int index, string? target)
    {
        if (index == 0) { e.UseDefaultAbility(s, id, target); return; }
        if (target is not null && !PlayTargets(e, s, id).Contains(target)) throw new RuleViolation("Invalid attack target");
        var damage = Math.Min(10, 2 * s.Cards[id].Counters.GetValueOrDefault("energy"));
        e.Discard(s, id);
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; return; }
        e.QueueTarget(s, id, EffectKind.Damage, damage, "attack", target);
    }
}

[Card("01175")]
internal sealed class FamilyEmergency : ObligationCard
{
    protected override string ConsequenceLabel => "Become stunned; Family Emergency gains surge";
    protected override void Consequence(GameEngine e, GameState s, string id) { s.Player.Status.Stunned = 1; e.Surge(s, id); }
}
