using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.RedSkull;

// The Rise of Red Skull's aspect and basic player cards (C6.6): the Hawkeye precon's Leadership and basic cards
// and the Spider-Woman precon's Aggression and Justice cards. Core and Captain America reprints share their
// original scripts (Lead from the Front, The Power of Leadership, Avengers Tower, Combat Training, Tac Team,
// Heroic Intuition, Interrogation Room).
internal static class Avengers
{
    public const string Trait = "Avenger";
    // Characters the player controls with the Avenger trait: the identity (in hero form) and allies.
    public static IEnumerable<string> Characters(GameEngine e, GameState s) =>
        s.Zones[Zone.Identity].Concat(s.Zones[Zone.Allies]).Where(c => e.HasTrait(s, c, Trait));
}

// Hawkeye (Kate Bishop). Action: exhaust this ally and discard 1 card from your hand → deal X damage to an enemy,
// where X is the number of printed resources on that card.
[Card("04011")]
internal sealed class KateBishop : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Zones[Zone.Allies].Contains(id) && s.Zones[Zone.Hand].Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Hawkeye: discard a card from your hand.", s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var card = effect.TargetId!; if (!s.Zones[Zone.Hand].Contains(card)) return;
        var x = e.Definition(s, card).Resources.Sum(r => r.Amount);
        Move(s, card, Zone.PlayerDiscard); Emit(s, "Discard", $"Hawkeye discarded {e.Definition(s, card).Name} ({x} printed resource{(x == 1 ? "" : "s")}).", card);
        if (x > 0) e.Prepend(s, new Effect(EffectKind.Target, effect.SourceId, Amount: x, Detail: "damage"));
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Discard a card: deal damage per printed resource";
}
// Black Knight's basic attack gains piercing.
[Card("04012")]
internal sealed class BlackKnight : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Piercing && source == target ? 1 : 0;
}
// Action: Goliath gets +4 ATK until the end of the phase; at the end of the phase, discard Goliath (max once per phase).
[Card("04013", "23015")]
internal sealed class Goliath : CardScript
{
    const string Grown = "internal:grown";
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Allies].Contains(id) && !s.Cards[id].Counters.ContainsKey(Grown);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        s.Cards[id].Counters[Grown] = 1;
        s.LastingEffects.Add(new(LastingKind.StatModifier, id, 4, Expiry.EndOfPhase, id, Stat.Attack));
        Emit(s, "Ability", "Goliath gets +4 ATK until the end of the phase.", id);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.PlayerTurnEnded && s.Cards[id].Counters.ContainsKey(Grown))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { if (s.Zones[Zone.Allies].Contains(id)) e.Discard(s, id); });
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Goliath: +4 ATK this phase, then discard";
}
// Attach to an Avenger ally (max 1 per ally). Attached ally gains Aerial. Action: exhaust Sky Cycle → ready the attached ally.
[Card("04015")]
internal sealed class SkyCycle : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Allies].Where(a => e.HasTrait(s, a, Avengers.Trait) && !s.Zones[Zone.Upgrades].Any(u => u != id && s.Cards[u].AttachedTo == a && e.Definition(s, u).Id == "04015")).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) => s.Cards[source].AttachedTo == target ? ["Aerial"] : [];
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Cards[id].AttachedTo is { } ally && s.Zones[Zone.Allies].Contains(ally) && !s.Cards[ally].Ready && CanReady(s, ally);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) { if (s.Cards[id].AttachedTo is { } ally) { Ready(s, ally); Emit(s, "Ready", "Sky Cycle readied " + e.TargetName(s, ally) + ".", ally); } }
}
// Max 1 per player. Each ally you control gets +1 hit point.
[Card("04016","45013")]
internal sealed class TeamTraining : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Zones[Zone.Supports].Contains(source) && s.Zones[Zone.Allies].Contains(target) ? 1 : 0;
}
// Hero Action: give an ally you control a tough status card.
[Card("04017")]
internal sealed class ReadyForAction : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => s.Zones[Zone.Allies].Where(a => s.Cards[a].Status.Tough == 0).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (target is null) { e.Pause(s, id, "Ready for Action: choose an ally.", PlayTargets(e, s, id).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t) })).ToList()); return; }
        Give(e, s, id, target);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Give(e, s, effect.SourceId, effect.TargetId!);
    static void Give(GameEngine e, GameState s, string id, string target)
    { if (s.Zones[Zone.Allies].Contains(target)) { s.Cards[target].Status.Tough = 1; Emit(s, "Status", e.TargetName(s, target) + " is tough.", id, target); } }
}
// Toughness. War Machine's basic attack gains ranged.
[Card("04020")]
internal sealed class WarMachineBasic : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Ranged && source == target ? 1 : 0;
}
// Hero Action: exhaust an Avenger character you control → ready another Avenger character you control.
[Card("04022")]
internal sealed class EarthsMightiestHeroes : CardScript
{
    static List<string> Ready(GameEngine e, GameState s) => Avengers.Characters(e, s).Where(c => s.Cards[c].Ready).ToList();
    static List<string> Readyable(GameEngine e, GameState s, string except) => Avengers.Characters(e, s).Where(c => c != except && !s.Cards[c].Ready && CanReady(s, c)).ToList();
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Ready(e, s).Any(c => Readyable(e, s, c).Count > 0);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var options = Ready(e, s).Where(c => Readyable(e, s, c).Count > 0).ToList();
        e.Pause(s, id, "Earth's Mightiest Heroes: exhaust an Avenger character.", options.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "exhaust") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var card = effect.TargetId!;
        if (effect.Detail == "ready") { Operations.Ready(s, card); Emit(s, "Ready", "Earth's Mightiest Heroes readied " + e.TargetName(s, card) + ".", card); return; }
        if (!s.Cards[card].Ready) return;
        Exhaust(s, card);
        var others = Readyable(e, s, card);
        if (others.Count > 0) e.Pause(s, effect.SourceId, "Earth's Mightiest Heroes: ready another Avenger character.", others.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, effect.SourceId, c, Detail: "ready") })).ToList());
    }
}

// Response: after you play Spider-Girl from your hand, stun and confuse a minion.
[Card("04040", "56011")]
internal sealed class SpiderGirl : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.AllyPlayed && w.SourceId == id && s.Zones[Zone.Minions].Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Pause(s, id, "Spider-Girl: stun and confuse a minion.", s.Zones[Zone.Minions].Select(m => (m, e.TargetName(s, m), new List<Effect> { new(EffectKind.Chosen, id, m) })).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var m = effect.TargetId!; if (!s.Zones[Zone.Minions].Contains(m)) return;
        s.Cards[m].Status.Stunned = 1; s.Cards[m].Status.Confused = 1; Emit(s, "Status", e.TargetName(s, m) + " is stunned and confused.", effect.SourceId, m);
    }
    public override CardPresentation Presentation => new(OfferDescription: "Stun and confuse a minion.");
}
// Hero Action (attack): deal 2 damage to an enemy. If that enemy is stunned or confused, draw 1 card.
[Card("04043")]
internal sealed class PressTheAdvantage : AttackEvent
{
    public PressTheAdvantage() : base(2) { }
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (target is null && s.Player.Status.Stunned == 0)
        { e.Pause(s, id, "Press the Advantage: choose an enemy.", PlayTargets(e, s, id).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t) })).ToList()); return; }
        Strike(e, s, id, target, symbols);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (e.EnemyTargets(s, true).Contains(effect.TargetId!)) Strike(e, s, effect.SourceId, effect.TargetId, []); }
    void Strike(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var dazed = target is not null && (e.EnemyStatus(s, target).Stunned > 0 || e.EnemyStatus(s, target).Confused > 0);
        var stunned = s.Player.Status.Stunned > 0;
        base.OnPlayed(e, s, id, target, symbols);
        if (!stunned && dazed) s.Queue.Add(new(EffectKind.Draw, id, Amount: 1));
    }
}
// Hero Action (attack): deal 3 damage to an enemy. This attack gains piercing.
[Card("04044")]
internal sealed class PiercingStrike : AttackEvent
{
    public PiercingStrike() : base(3) { }
    protected override DamageSpec Attack(List<string> symbols) => new(DamageOrigin.Ability, Piercing: true);
}
// Response: after you play Spider-Man from your hand, remove 3 [per hero] threat from a side scheme.
[Card("04045")]
internal sealed class SpiderManJustice : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AllyPlayed && w.SourceId == id && e.SchemeTargets(s, id).Any(t => s.Zones[Zone.SideSchemes].Contains(t));
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var amount = 3 * GameEngine.PlayerCount(s);
        e.Pause(s, id, "Spider-Man: remove threat from a side scheme.", e.SchemeTargets(s, id).Where(t => s.Zones[Zone.SideSchemes].Contains(t)).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.RemoveThreat, id, t, amount) })).ToList());
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Remove 3 threat from a side scheme.");
}
// Max 1 per player. Hero Response: after a side scheme is defeated, exhaust Skilled Investigator → draw 1 card.
[Card("04047")]
internal sealed class SkilledInvestigator : CardScript
{
    public override bool CanStillRespond(GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[id].Ready;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId != s.MainScheme.CardId && CanStillRespond(s, id) && s.Zones[Zone.Upgrades].Contains(id))
            yield return new(id, AbilityType.Response, Offer: ("Skilled Investigator: exhaust to draw 1 card?", "draw", "Draw 1 card"), Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    { if (s.Cards[effect.SourceId].Ready) { Exhaust(s, effect.SourceId); e.DrawCards(s, 1); } }
}
// Hero Action (thwart): remove 2 threat from a scheme. If this removes the last threat on that scheme, draw 1 card.
[Card("04049")]
internal sealed class ClearTheArea : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); return; }
        e.QueueTarget(s, id, EffectKind.RemoveThreat, 2, "scheme", target);
    }
    public override void ClearedByThwart(GameEngine e, GameState s, string id, string scheme)
    {
        e.DrawCards(s, 1);
        Emit(s, "Draw", "Clear the Area removed the last threat: draw 1 card.", id);
    }
}

// U.S. Agent: Retaliate 1 (printed keyword, resolved after enemy attacks). The box's basic resources: deckbuilding limit only.
[Card("04014")] internal sealed class USAgent : CardScript;
[Card("04023", "04024", "04025", "04050", "04051", "04052")] internal sealed class BasicResources : CardScript;
