using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

// She-Hulk identity and signature cards (Core Set, set she_hulk).

[Card("01019a")]
internal sealed class SheHulkHero : CardScript
{
    // "Do You Even Lift?" — Response: after you change to this form, deal 2 damage to an enemy.
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.FormChanged && w.Detail == nameof(Form.Hero) && e.EnemyTargets(s).Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 2, Detail: "damage")); return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Do You Even Lift?: deal 2 damage to an enemy.");
}

[Card("01019b")]
internal sealed class JenniferWalters : CardScript
{
    // "I Object!" — Interrupt: when threat would be placed on a scheme, prevent 1 of that threat. (Limit once per round.)
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.ThreatPlacement && w.Amount > 0 && s.RoundUses.GetValueOrDefault("i-object") == 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        UseLimit(s.RoundUses, "i-object"); w.Amount--; return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "I Object!: prevent 1 of that threat (once per round).");
}

[Card("01020")]
internal sealed class Hellcat : CardScript
{
    // Action: return Hellcat to your hand (no exhaust cost).
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Allies].Contains(id);
    public override bool AbilityExhausts => false;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) => e.ReturnToHand(s, id);
}

// Gamma Slam: deal X damage to an enemy (maximum 15), X = damage you have sustained.
[Card("01021")]
internal sealed class GammaSlam() : AttackEvent(0)
{
    protected override int Damage(GameEngine e, GameState s, string id) => Math.Min(15, s.Player.MaxHealth - s.Player.Health);
}

[Card("01022")]
internal sealed class GroundStomp : CardScript
{
    // Hero Action: deal 1 damage to each enemy (not an attack).
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        foreach (var enemy in e.EnemyTargets(s)) s.Queue.Add(new(EffectKind.Damage, id, enemy, 1, Detail: "damage"));
    }
}

[Card("01023")]
internal sealed class LegalPractice : CardScript
{
    // Alter-Ego Action (thwart): choose and discard up to 5 cards from your hand → remove 1 threat
    // from a scheme for each card discarded. Discarding is the cost; confused replaces the thwart.
    // At least one card must be discarded to play it (FFG ruling).
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Zones[Zone.Hand].Any(c => c != id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var hand = s.Zones[Zone.Hand].ToList();
        if (hand.Count == 0) return;
        e.PauseMulti(s, id, "Legal Practice: discard up to 5 cards to remove that much threat from a scheme.",
            hand.Select(card => (card, e.Definition(s, card).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, card) })).ToList(), 1, 5);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", effect.SourceId); return; }
        if (effect.Amount > 0 && e.SchemeTargets(s, effect.SourceId).Count > 0) e.Prepend(s, new Effect(EffectKind.Target, effect.SourceId, Amount: effect.Amount, Detail: "scheme"));
    }
}

[Card("01024")]
internal sealed class OneTwoPunch : CardScript
{
    // Response: after you make a basic attack (using your ATK), ready She-Hulk.
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && w.Detail == "basic" && !s.Cards[s.Player.IdentityId].Ready;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Ready(s, s.Player.IdentityId); Emit(s, "Ready", "One-Two Punch readied " + e.Definition(s, s.Player.IdentityId).Name + ".", s.Player.IdentityId);
        return false;
    }
}

[Card("01025")]
internal sealed class SplitPersonality : CardScript
{
    // Action: change your form. Then, draw up to your printed hand size.
    // Responses to the form change wait until the whole ability has resolved.
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var form = s.Player.Form == Form.Hero ? Form.AlterEgo : Form.Hero;
        e.SetForm(s, form, responses: false);
        var printed = e.Definition(s, s.Player.IdentityId).HandSize;
        if (printed > s.Zones[Zone.Hand].Count) e.DrawCards(s, printed - s.Zones[Zone.Hand].Count);
        e.OpenAfterWindow(s, WindowKind.FormChanged, s.Player.IdentityId, s.Player.IdentityId, form.ToString());
    }
}

[Card("01026")]
internal sealed class SuperhumanLawDivision : CardScript
{
    // Alter-Ego Action: exhaust Superhuman Law Division and spend a [mental] resource → remove 2 threat from a scheme.
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Player.Form == Form.AlterEgo && e.SchemeTargets(s, id).Count > 0 && e.CanPaySymbol(s, "Mental", id);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string? AbilityRequiredSymbol => "Mental";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Supports].Contains(id) && s.Cards[id].Ready && s.Player.Form == Form.AlterEgo;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        Exhaust(s, id); e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 2, Detail: "scheme"));
    }
}

[Card("01027")]
internal sealed class FocusedRage : CardScript
{
    // Hero Action: exhaust Focused Rage and take 1 damage → draw 1 card. A tough status card would
    // prevent the damage, so the cost cannot be paid (Rules Reference FAQ, Focused Rage).
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Player.Form == Form.Hero && s.Player.Status.Tough == 0 && s.Zones[Zone.PlayerDeck].Count + s.Zones[Zone.PlayerDiscard].Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.DamageCharacter(s, s.Player.IdentityId, 1, resolved: true);
        if (s.Phase != Phase.GameOver) e.DrawCards(s, 1);
    }
}

[Card("01028")]
internal sealed class SuperhumanStrength : CardScript
{
    // She-Hulk gets +2 ATK.
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target == s.Player.IdentityId && stat == Stat.Attack ? 2 : 0;
    // Forced Response: after She-Hulk attacks, discard Superhuman Strength → stun the attacked enemy.
    // It does not resolve if the enemy cannot be stunned (already stunned, or stalwart: RR v1.8 FAQ, Q3.3 P5) or is gone (Rules Reference FAQ); a villain
    // stage it defeats is not gone when the next stage is the same character (RR Villain Defeat).
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AttackResolved || !ev.ByIdentity || !ConcernsYou(s)) yield break;
        var attacked = ev.TargetId!;
        // A defeated villain stage may be followed by the same character, known once the stage has advanced.
        if (ev.Amount > 0 ? GameEngine.VillainOf(s, attacked) is null && e.CurrentCharacter(s, attacked) == attacked : !e.EnemyTargets(s).Contains(attacked) || e.EnemyStatus(s, attacked).Stunned > 0 || e.HasKeyword(s, attacked, Keyword.Stalwart)) yield break;
        // Queued, so it resolves after a defeated stage has been replaced (the queue then names the new stage).
        yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, attacked)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var enemy = e.CurrentCharacter(s, effect.TargetId!);
        if (!s.Zones[Zone.Upgrades].Contains(effect.SourceId) || !e.EnemyTargets(s).Contains(enemy) || e.EnemyStatus(s, enemy).Stunned > 0) return; // does not initiate; stays in play
        e.Discard(s, effect.SourceId); e.EnemyStatus(s, enemy).Stunned = 1;
        Emit(s, "Status", "Superhuman Strength stunned " + e.TargetName(s, enemy) + ".", effect.SourceId, enemy);
    }
}

[Card("01160")]
internal sealed class LegalWork : ObligationCard
{
    protected override string ConsequenceLabel => "Give the main scheme 1 acceleration token";
    // Give the main scheme 1 acceleration token. Discard this obligation.
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        e.PlaceAccelerationToken(s);
        Emit(s, "Acceleration", "Legal Work gave the main scheme an acceleration token.", id);
    }
}
