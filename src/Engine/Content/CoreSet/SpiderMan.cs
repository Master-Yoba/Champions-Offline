using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

// Spider-Man identity, signature cards and obligation (Core Set, set spider_man).

[Card("01001a")]
internal sealed class SpiderManHero : CardScript
{
    // Spider-Sense — Interrupt: when the villain initiates an attack against you, draw 1 card.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackInitiated && ev.SourceId == s.Villain.CardId && !ev.AtAlly && s.Player.Form == Form.Hero && ConcernsYou(s))
            yield return new(id, AbilityType.Interrupt, Effects: [new(EffectKind.Draw, s.Player.IdentityId, Amount: 1)], Offer: ("Use Spider-Sense to draw 1 card?", "draw", "Draw 1 card"),
                Presentation: new("Spider-Sense: draw 1 card.", "Before this attack resolves", $"Before {e.Definition(s, ev.SourceId!).Name}'s attack resolves.", ev.SourceId));
    }
}

[Card("01001b")]
internal sealed class PeterParker : CardScript
{
    public override CardPresentation Presentation => new(ResourceAbility: new("Mental", "Generate a mental resource. Limit once per round.", "Already used this round"));
    // Scientist — Resource: generate a mental resource (limit once per round).
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.AlterEgo && s.RoundUses.GetValueOrDefault("scientist") == 0) yield return "Mental";
    }
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => UseLimit(s.RoundUses, "scientist");
}

[Card("01002")]
internal sealed class BlackCat : CardScript
{
    // Forced Response: after Black Cat enters play, discard the top 2 cards of your deck; add each discarded card with a printed mental resource to your hand.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id) yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.BlackCat, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Zones[Zone.Allies].Contains(effect.SourceId)) return;
        var discarded = new List<string>();
        for (var i = 0; i < 2; i++)
        {
            if (!e.EnsurePlayerDeck(s)) break;
            var id = s.Zones[Zone.PlayerDeck][0]; Move(s, id, Zone.PlayerDiscard); discarded.Add(id);
            if (s.Zones[Zone.PlayerDeck].Count == 0) { e.EnsurePlayerDeck(s); break; }
        }
        foreach (var id in discarded.Distinct().Where(id => s.Zones[Zone.PlayerDiscard].Contains(id) && e.Definition(s, id).Resources.Any(r => r.Symbol == "Mental"))) Move(s, id, Zone.Hand);
        Emit(s, "BlackCat", "Black Cat discarded two cards and returned the eligible printed mental resources.", effect.SourceId);
        e.Notify(s, "PlayerDiscard", "Black Cat discarded " + discarded.Count + " cards.", discarded.ToArray());
    }
}

[Card("01003")]
internal sealed class Backflip : CardScript
{
    // When your hero would take any amount of damage: none when the attack deals 0 (Q1; the live game also offers it
    // after a fully defended minion attack, D11).
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && w.TargetId == s.Player.IdentityId && w.Amount > 0 && s.Player.Status.Tough == 0;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount = 0;
        for (var i = 0; i < s.Queue.Count; i++) if (s.Queue[i].Kind == EffectKind.FinishActivation) s.Queue[i] = s.Queue[i] with { Detail = "prevented" };
        e.FinishWindow(s); return true;
    }
}

[Card("01004")]
internal sealed class EnhancedSpiderSense : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.Treachery && s.Player.Form == Form.Hero;
    // RR v1.8 Surge: surge is a "When Revealed" ability, so it is cancelled too (FFG ruling, Sep 2026).
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w) { w.Cancelled = true; s.Cards[w.SourceId].Counters["internal:effects-cancelled"] = 1; return false; }
}

// Swinging Web Kick (8 damage) and Haymaker (3 damage) share the hero-form attack event rules.
internal abstract class AttackEvent(int damage) : CardScript
{
    // OBSERVED: the live client tags these attack events' target choices as "Heal".
    public override CardPresentation Presentation => new(TargetChoiceEffectType: "Heal");
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); }
        else e.QueueTarget(s, id, EffectKind.Damage, Damage(e, s, id), AttackDetail(symbols), target);
    }
    protected virtual int Damage(GameEngine e, GameState s, string id) => damage;
    // "attack", or "attack-overkill" when this attack gains overkill (excess to the villain).
    protected virtual string AttackDetail(List<string> symbols) => "attack";
}
[Card("01005")] internal sealed class SwingingWebKick() : AttackEvent(8);

[Card("01006")]
internal sealed class AuntMay : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Player.Form == Form.AlterEgo && s.Player.Health < s.Player.MaxHealth;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) => e.Heal(s, s.Player.IdentityId, 4);
}

[Card("01007")]
internal sealed class SpiderTracer : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => s.Zones[Zone.Minions].ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override bool AutoSelectSoleTarget => true;
    // Forced Response: when attached minion is defeated, remove 3 threat from a scheme.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && s.Cards[id].AttachedTo == ev.TargetId)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Target, id, Amount: 3, Detail: "scheme")],
                Notices: [new(EffectKind.Acknowledge, id, Detail: "forced:Spider-Tracer removed threat.")]);
    }
}

[Card("01008", "27039")]
internal sealed class WebShooter : CardScript
{
    public override CardPresentation Presentation => new(ResourceAbility: new("Wild", "Exhaust and spend 1 web counter: generate a wild resource.", "Requires hero form, a ready Web-Shooter and a web counter."));
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault("web") > 0) yield return "Wild";
    }
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) { Exhaust(s, id); e.SpendCounter(s, id, "web"); }
}

[Card("01009")]
internal sealed class WebbedUp : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        e.EnemyTargets(s).Where(t => !s.Zones[Zone.Upgrades].Any(u => s.Cards[u].DefinitionId == s.Cards[id].DefinitionId && s.Cards[u].AttachedTo == t)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    // Forced Interrupt: when attached enemy would attack, discard Webbed Up instead and stun that enemy.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AttackInitiated || s.Cards[id].AttachedTo != ev.SourceId) yield break;
        var attacker = ev.SourceId!;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, Resolve: () =>
        {
            e.Discard(s, id); e.EnemyStatus(s, attacker).Stunned = 1;
            Emit(s, "WebbedUp", "Webbed Up replaced the attack and stunned the enemy.", attacker);
        });
    }
}

[Card("01165")]
internal sealed class EvictionNotice : ObligationCard
{
    // OBSERVED: live option wording.
    public override CardPresentation Presentation => new(ChoiceDescriptions: new Dictionary<string, string> { ["flip"] = "Yes", ["stay"] = "No", ["discard"] = "Discard 1 card at random from your hand. This card gains surge." });
    protected override string ConsequenceLabel => "Discard a random card; surge";
    // Discard 1 card at random from your hand. This card gains surge.
    protected override void Consequence(GameEngine e, GameState s, string id) { e.RandomDiscard(s); e.Surge(s, id); }
}
