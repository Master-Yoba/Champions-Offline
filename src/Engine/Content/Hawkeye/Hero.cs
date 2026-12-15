using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.Hawkeye;

// Hawkeye (The Rise of Red Skull, C6.6). Arrow events cost exhausting Hawkeye's Bow in addition to their
// resources; Hawkeye's Quiver holds Arrow events faceup, playable as if in hand (they are out of play: FFG
// ruling 72).
internal static class Archery
{
    public const string BowCode = "04002", Arrow = "Arrow";
    public static string? Bow(GameState s) => s.Zones[Zone.Upgrades].FirstOrDefault(c => s.Cards[c].DefinitionId == BowCode && Controls(s, c));
    public static bool BowReady(GameState s) => Bow(s) is { } bow && s.Cards[bow].Ready;
    public static bool IsArrow(GameEngine e, GameState s, string card) => e.Definition(s, card).Type == "event" && e.Definition(s, card).Traits.Contains(Arrow);
}

// Hawkeye. "Quick Draw" — Action: exhaust Hawkeye → ready Hawkeye's Bow.
[Card("04001a")]
internal sealed class HawkeyeHero : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && Archery.Bow(s) is { } bow && !s.Cards[bow].Ready && CanReady(s, bow);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) { if (Archery.Bow(s) is { } bow) { Ready(s, bow); Emit(s, "Ready", "Quick Draw readied Hawkeye's Bow.", bow); } }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Quick Draw: ready Hawkeye's Bow";
}
// Clint Barton. "Weapon of Choice" — Action: spend 1 resource of any type → search your deck and discard pile
// for Hawkeye's Bow and add it to your hand; shuffle your deck (limit once per phase). A search needs no known
// target (FFG ruling, May 2025).
[Card("04001b")]
internal sealed class ClintBarton : CardScript
{
    const string Limit = "weapon-of-choice";
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.TurnUses.GetValueOrDefault(Limit) == 0 && e.CanAfford(s, id, 1);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.TurnUses.GetValueOrDefault(Limit) == 0;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        UseLimit(s.TurnUses, Limit);
        var bow = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == Archery.BowCode);
        if (bow is not null) { Move(s, bow, Zone.Hand); Emit(s, "Search", "Weapon of Choice: Hawkeye's Bow added to your hand.", bow); }
        else Emit(s, "Search", "Weapon of Choice found no Hawkeye's Bow.", id);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Weapon of Choice: search for Hawkeye's Bow";
}

// Restricted. Your hero gets +1 ATK and each of your Arrow attacks gain ranged.
[Card("04002")]
internal sealed class HawkeyesBow : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && target == s.Player.IdentityId && s.Player.Form == Form.Hero ? 1 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Ranged && s.Cards.ContainsKey(target) && Archery.IsArrow(e, s, target) && s.Cards[target].OwnerId == s.Cards[source].OwnerId ? 1 : 0;
}
// You may play Arrow events attached to this card as if they were in your hand. Hero Action: exhaust
// Hawkeye's Quiver → search the top 5 cards of your deck for an Arrow event and attach it faceup to this card.
[Card("04003")]
internal sealed class HawkeyesQuiver : CardScript
{
    public override bool HoldsFaceUp => true;
    public override bool PlaysAttachedCard(GameEngine e, GameState s, string holder, string card) => Archery.IsArrow(e, s, card);
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var arrows = s.Zones[Zone.PlayerDeck].Take(5).Where(c => Archery.IsArrow(e, s, c)).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
        // The deck is shuffled after the search, found or not (RR v1.8 FAQ, Hawkeye's Quiver; Q3.3 P6).
        if (arrows.Count == 0) { Emit(s, "Search", "Hawkeye's Quiver found no Arrow event in the top 5 cards.", id); Shuffle(s, Zone.PlayerDeck, e.Rng); return; }
        e.Pause(s, id, "Hawkeye's Quiver: choose an Arrow event to attach.", arrows.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var arrow = effect.TargetId!;
        if (!s.Zones[Zone.PlayerDeck].Contains(arrow)) return;
        Move(s, arrow, Zone.Captured); s.Cards[arrow].AttachedTo = effect.SourceId;
        Emit(s, "Attach", $"{e.Definition(s, arrow).Name} attached to Hawkeye's Quiver.", arrow);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Search the top 5 cards for an Arrow event";
}
// Interrupt: when the villain initiates an attack against you, spend 1 resource of any type and return
// Mockingbird to your hand → prevent all damage from this attack.
[Card("04004")]
internal sealed class Mockingbird : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override int WindowAbilityCost => 1;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Zones[Zone.Allies].Contains(id) && s.Zones[Zone.Villain].Contains(w.SourceId)
        && s.Activation is { AtAlly: false, PreventAll: false } a && a.EnemyId == w.SourceId && a.TargetId == s.Player.IdentityId && e.CanAfford(s, id, 1);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.ReturnToHand(s, id);
        if (s.Activation is { } a) a.PreventAll = true;
        Emit(s, "Interrupt", "Mockingbird returns to your hand: all damage from this attack is prevented.", id);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Spend 1 resource and return Mockingbird to your hand to prevent all damage from this attack.");
}

// Arrow events: in addition to their resources, exhaust Hawkeye's Bow.
internal abstract class ArrowEvent : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Archery.BowReady(s) && Possible(e, s, id);
    protected virtual bool Possible(GameEngine e, GameState s, string id) => true;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Archery.Bow(s) is { } bow && s.Cards[bow].Ready) Exhaust(s, bow);
        Resolve(e, s, id, target);
    }
    protected abstract void Resolve(GameEngine e, GameState s, string id, string? target);
}
// Hero Action (attack): exhaust the Bow → confuse (or stun) an enemy and deal 3 damage to it (5 if it already was).
internal abstract class StatusArrow : ArrowEvent
{
    protected abstract bool Stun { get; }
    public override CardPresentation Presentation => new(TargetChoiceEffectType: "Heal");
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    protected override void Resolve(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return; }
        // Played without a target (the event-timing path): choose the enemy now.
        if (target is null) { e.Pause(s, id, e.Definition(s, id).Name + ": choose an enemy.", PlayTargets(e, s, id).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t) })).ToList()); return; }
        Hit(e, s, id, target);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (e.EnemyTargets(s, true).Contains(effect.TargetId!)) Hit(e, s, effect.SourceId, effect.TargetId!); }
    void Hit(GameEngine e, GameState s, string id, string target)
    {
        var status = e.EnemyStatus(s, target!); var already = Stun ? status.Stunned > 0 : status.Confused > 0;
        if (Stun) status.Stunned = 1; else status.Confused = 1;
        Emit(s, "Status", $"{e.Definition(s, id).Name}: {e.TargetName(s, target!)} is {(Stun ? "stunned" : "confused")}.", id, target);
        e.QueueTarget(s, id, EffectKind.Damage, already ? 5 : 3, "attack", target);
    }
}
[Card("04005")] internal sealed class SonicArrow : StatusArrow { protected override bool Stun => false; }
[Card("04007")] internal sealed class ElectricArrow : StatusArrow { protected override bool Stun => true; }
// Hero Action: exhaust the Bow and choose a player → deal 3 damage to the villain and each minion engaged with that player.
[Card("04006")]
internal sealed class ExplosiveArrow : ArrowEvent
{
    // Choose a player: the villain and each minion engaged with that player (M1.4).
    protected override void Resolve(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Players.Count == 1) { s.Queue.AddRange(new[] { s.Villain.CardId }.Concat(s.Zones[Zone.Minions]).Where(t => e.EnemyTargets(s).Contains(t)).Select(t => new Effect(EffectKind.Damage, id, t, 3, Detail: "damage"))); return; }
        var enemies = e.EnemyTargets(s);
        e.ChoosePlayer(s, id, "Explosive Arrow: choose a player.", () => [.. new[] { s.Villain.CardId }.Concat(s.Zones[Zone.Minions].Where(m => GameEngine.EngagedPlayer(s, m) == s.Player)).Where(enemies.Contains).Select(t => new Effect(EffectKind.Damage, id, t, 3, Detail: "damage"))]);
    }
}
// Hero Action (thwart): exhaust the Bow → remove 3 threat from a scheme, ignoring any crisis icons in play.
[Card("04008")]
internal sealed class CableArrow : ArrowEvent
{
    public override bool IgnoresCrisis => true;
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    protected override void Resolve(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); return; }
        e.QueueTarget(s, id, EffectKind.RemoveThreat, 3, "scheme", target);
    }
}
// Hero Action (attack): exhaust the Bow → deal 6 damage to an enemy. This attack gains piercing.
[Card("04009")]
internal sealed class VibraniumArrow : ArrowEvent
{
    public override CardPresentation Presentation => new(TargetChoiceEffectType: "Heal");
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    protected override void Resolve(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return; }
        e.QueueTarget(s, id, EffectKind.Damage, 6, "attack-piercing", target);
    }
}
// Resource: exhaust Expert Marksman → generate a [wild] resource for an Arrow event.
[Card("04010")]
internal sealed class ExpertMarksman : CardScript
{
    public override bool ResourceFor(GameEngine e, GameState s, string id, string? payingFor) => payingFor is not null && Archery.IsArrow(e, s, payingFor);
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => s.Cards[id].Ready ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
    public override CardPresentation Presentation => new(ResourceAbility: new("Wild", "Generate a wild resource for an Arrow event.", "Requires an Arrow event payment and a ready Expert Marksman."));
}

// Obligation. You may flip to alter-ego form. Choose: exhaust Clint Barton → remove this card from the game;
// or discard Hawkeye's Bow from play and discard this obligation.
[Card("04026")]
internal sealed class CriminalPast : ObligationCard
{
    protected override string ConsequenceLabel => "Discard Hawkeye's Bow from play";
    protected override void Consequence(GameEngine e, GameState s, string id) { if (Archery.Bow(s) is { } bow) e.Discard(s, bow); }
}
