using MarvelChampions.Local.Engine.Content.CoreSet;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Vision;

// Vision (MC26, Protection starter). His mass form is one Permanent two-sided upgrade, Intangible (26002a) and Dense (26002b);
// MarvelCDB lists it as one card, 26002, which decklists name. Vision's Setup puts it into play Intangible side faceup, after
// the mulligan (the Permanent card is never in the deck: FFG ruling, June 9, 2022). Changing mass form flips it: it does
// not use the once-per-turn change of form, but it is a change of form for "after you change form" (rulesheet, additional
// forms), through the FormChanged window with a MassForm detail. Corrupted Programming blanks its text box, not its keywords,
// so Vision stays in that mass form.
internal static class VisionForms
{
    public const string Card = "26002", Intangible = "26002a", Dense = "26002b", Corrupted = "26028";
    public static bool VisionEvent(GameEngine e, GameState s, string c) => e.Definition(s, c) is { Type: "event", SetCode: "vision" };
}

// Vision. Density Manipulation — Action: change mass form by flipping your mass form upgrade over. (Limit once per round.)
[Card("26001a")]
internal sealed class VisionHero : CardScript
{
    static string Key(string id) => "density-manipulation:" + id;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.IdentityId == id && s.Player.Form == Form.Hero && MassForms.Of(s, s.CurrentPlayer) is not null && s.RoundUses.GetValueOrDefault(Key(id)) == 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Key(id));
        if (MassForms.Change(e, s, id) is { } after) e.Prepend(s, after);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Density Manipulation: change mass form";
}
// Vision (alter-ego). While you are in Dense mass form, you get +2 REC. While you are in Intangible mass form, you get +1
// hand size. Setup: put your mass form upgrade into play, Intangible side faceup.
[Card("26001b")]
internal sealed class VisionAlterEgo : CardScript
{
    public override void SetupBeforeDraw(GameEngine e, GameState s, string id) => MassForms.SetAside(s);
    public override void PlayerSetup(GameEngine e, GameState s, string id) => MassForms.Setup(e, s);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source != target ? 0 : stat == Stat.Recovery && MassForms.In(s, source, VisionForms.Dense) ? 2 : stat == Stat.HandSize && MassForms.In(s, source, VisionForms.Intangible) ? 1 : 0;
}
// Intangible. Mass form. Permanent. Vision cannot attack or defend. Reduce the amount of damage Vision takes from each attack
// by 2 (a constant: before a tough status card, which he keeps when no damage is left: RR v1.8 FAQ).
[Card(VisionForms.Card, VisionForms.Intangible)]
internal sealed class Intangible : CardScript
{
    static bool Active(GameState s, string id) => s.Cards[id].Zone == Zone.Upgrades && !MassForms.Blank(s, id);
    public override bool PreventsIdentityAttacking(GameState s, string id) => Active(s, id);
    public override bool PreventsIdentityDefending(GameState s, string id) => Active(s, id);
    public override int FriendlyAttackDamageReduction(GameEngine e, GameState s, string id, string target) =>
        Active(s, id) && MassForms.Player(s, id)?.IdentityId == target ? 2 : 0;
}
// Dense. Mass form. Permanent. While in hero form, Vision gets +2 ATK and +2 DEF. Response: after you change to this mass
// form, draw 1 card.
[Card(VisionForms.Dense)]
internal sealed class Dense : CardScript
{
    static bool Active(GameState s, string id) => s.Cards[id].Zone == Zone.Upgrades && !MassForms.Blank(s, id);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat is Stat.Attack or Stat.Defense && Active(s, source) && MassForms.Player(s, source) is { Form: Form.Hero } p && p.IdentityId == target ? 2 : 0;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.FormChanged && w.Detail == GameEngine.MassFormDetail + id && Active(s, id) && Controls(s, id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { e.Prepend(s, new Effect(EffectKind.Draw, id, Amount: 1)); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Dense: draw 1 card.");
}
// Vivian (ally). While you are in Intangible mass form, Vivian gets +2 THW. While you are in Dense mass form, she gets +2 ATK.
[Card("26003")]
internal sealed class Vivian : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source != target ? 0 : stat == Stat.Thwart && MassForms.In(s, source, VisionForms.Intangible) || stat == Stat.Attack && MassForms.In(s, source, VisionForms.Dense) ? 2 : 0;
}
// 616 Hickory Branch Lane. Alter-Ego Action: exhaust this card → search your deck and discard pile for an Android ally and add
// it to your hand. (Shuffle.)
[Card("26004")]
internal sealed class HickoryBranchLane : CardScript
{
    static List<string> Androids(GameEngine e, GameState s) =>
        s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c => e.Definition(s, c).Type == "ally" && e.HasTrait(s, c, "Android")).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var androids = Androids(e, s);
        if (androids.Count == 0) { Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Search", "616 Hickory Branch Lane found no Android ally.", id); return; }
        e.Pause(s, id, "616 Hickory Branch Lane: choose an Android ally to add to your hand.", androids.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } ally && s.Cards[ally].Zone is Zone.PlayerDeck or Zone.PlayerDiscard)
        { Move(s, ally, Zone.Hand); Emit(s, "Search", "616 Hickory Branch Lane adds " + e.Definition(s, ally).Name + " to your hand.", effect.SourceId, ally); }
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Search for an Android ally";
}
// Solar Gem. Vision gains the Aerial trait. Resource: exhaust Solar Gem → generate a [wild] resource.
[Card("26005")]
internal sealed class SolarGem : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        s.Cards[source].Zone == Zone.Upgrades && MassForms.Player(s, source)?.IdentityId == target ? ["Aerial"] : [];
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
}
// Vision's Cape. While you are in Dense mass form, you gain retaliate 1. While you are in Intangible mass form, you gain
// stalwart.
[Card("26006")]
internal sealed class VisionsCape : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        s.Cards[source].Zone != Zone.Upgrades || MassForms.Player(s, source)?.IdentityId != target ? 0
        : keyword == Keyword.Retaliate && MassForms.In(s, source, VisionForms.Dense) || keyword == Keyword.Stalwart && MassForms.In(s, source, VisionForms.Intangible) ? 1 : 0;
}
// Density Control. Hero Response: after you change mass form, discard this card → add a Vision event from your discard pile to
// your hand.
[Card("26007")]
internal sealed class DensityControl : CardScript
{
    static List<string> Events(GameEngine e, GameState s) => s.Zones[Zone.PlayerDiscard].Where(c => VisionForms.VisionEvent(e, s, c)).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.FormChanged && w.Detail?.StartsWith(GameEngine.MassFormDetail) == true && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && Events(e, s).Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id);
        e.Pause(s, id, "Density Control: choose a Vision event to add to your hand.", Events(e, s).Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } card && s.Zones[Zone.PlayerDiscard].Contains(card))
        { Move(s, card, Zone.Hand); Emit(s, "Return", "Density Control returns " + e.Definition(s, card).Name + " to your hand.", effect.SourceId, card); }
    }
    public override CardPresentation Presentation => new(OfferDescription: "Density Control: discard it to return a Vision event to your hand.");
}
// Solar Beam. Hero Action (attack): if Vision is in Dense mass form, deal 7 damage to an enemy. Hero Action (thwart): if Vision
// is in Intangible mass form, remove 5 threat from a scheme. Only the ability of his current form can be initiated, decided
// as the card's play restrictions are checked (FFG ruling, October 18, 2024).
[Card("26008")]
internal sealed class SolarBeam : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override string[]? PlayLabels(GameEngine e, GameState s, string id) =>
        MassForms.In(s, s.Player.IdentityId, VisionForms.Dense) ? ["attack"] : MassForms.In(s, s.Player.IdentityId, VisionForms.Intangible) ? ["thwart"] : [];
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => PlayLabels(e, s, id) is { Length: > 0 };
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        MassForms.In(s, s.Player.IdentityId, VisionForms.Dense) ? e.EnemyTargets(s, true) : MassForms.In(s, s.Player.IdentityId, VisionForms.Intangible) ? e.SchemeTargets(s, id) : [];
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (MassForms.In(s, s.Player.IdentityId, VisionForms.Dense))
        {
            if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); }
            else e.QueueTarget(s, id, EffectKind.Damage, 7, "attack", target);
        }
        else if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); }
        else e.QueueTarget(s, id, EffectKind.RemoveThreat, 5, "scheme", target);
    }
}
// Superdense Strike. Play only if Vision is in Dense mass form. Hero Action (attack): deal 5 damage to an enemy. This attack
// gains piercing.
[Card("26009")]
internal sealed class SuperdenseStrike() : AttackEvent(5)
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => MassForms.In(s, s.Player.IdentityId, VisionForms.Dense);
    protected override DamageSpec Attack(List<string> symbols) => new(DamageOrigin.Ability, Piercing: true);
}
// Just Passing Through. Play only if Vision is in Intangible mass form, even to remove a confused status card (FFG ruling,
// April 17, 2025). Hero Action (thwart): remove 3 threat from a scheme, ignoring the patrol keyword and the crisis icon.
[Card("26010")]
internal sealed class JustPassingThrough : CardScript
{
    public override bool IgnoresCrisis => true;
    public override bool IgnoresPatrol => true;
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => MassForms.In(s, s.Player.IdentityId, VisionForms.Intangible);
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); }
        else e.QueueTarget(s, id, EffectKind.RemoveThreat, 3, "scheme", target);
    }
}
// Phase Disruption. Play only if Vision is in Intangible mass form. Hero Action: confuse an enemy. Choose an attachment on that
// enemy with the text "Hero Action" or "Hero Response" and discard that attachment. Playable on an enemy without one, or a
// stalwart one: the choice limits only its own sentence (FFG rulings, July 2022 and November 17, 2022).
[Card("26011")]
internal sealed class PhaseDisruption : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => MassForms.In(s, s.Player.IdentityId, VisionForms.Intangible);
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s);
    static List<string> Attachments(GameEngine e, GameState s, string enemy) => s.Zones[Zone.Attachments].Where(a => s.Cards[a].AttachedTo == enemy
        && (e.Definition(s, a).Text.Contains("<b>Hero Action</b>", StringComparison.Ordinal) || e.Definition(s, a).Text.Contains("<b>Hero Response</b>", StringComparison.Ordinal))).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (target is null || !e.EnemyTargets(s).Contains(target)) return;
        e.EnemyStatus(s, target).Confused = 1; Emit(s, "Status", "Phase Disruption confuses " + e.TargetName(s, target) + ".", id, target);
        var attachments = Attachments(e, s, target);
        if (attachments.Count > 0)
            e.Pause(s, id, "Phase Disruption: discard an attachment on " + e.TargetName(s, target) + ".", attachments.Select(a => (a, e.Definition(s, a).Name, new List<Effect> { new(EffectKind.Chosen, id, a) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } attachment && s.Zones[Zone.Attachments].Contains(attachment))
        { e.Discard(s, attachment); Emit(s, "Discard", "Phase Disruption discards " + e.Definition(s, attachment).Name + ".", effect.SourceId, attachment); }
    }
}
// Mass Increase. Play only if Vision is in Dense mass form. Hero Interrupt (defense): when Vision defends, prevent all damage
// from that attack. Stun the attacking enemy after that attack resolves.
[Card("26012")]
internal sealed class MassIncrease : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroDefending && s.Player.Form == Form.Hero && MassForms.In(s, s.Player.IdentityId, VisionForms.Dense);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (s.Activation is not { Attack: true } a) return false;
        a.PreventAll = true; a.Then.Add(new Effect(EffectKind.Chosen, id, a.EnemyId, Detail: "stun"));
        Emit(s, "Prevent", "Mass Increase prevents all damage from " + e.TargetName(s, a.EnemyId) + "'s attack.", id, a.EnemyId);
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } enemy && e.EnemyTargets(s).Contains(enemy))
        { e.EnemyStatus(s, enemy).Stunned = 1; Emit(s, "Status", "Mass Increase stuns " + e.TargetName(s, enemy) + ".", effect.SourceId, enemy); }
    }
}
// Corrupted Programming (obligation). Give to the Vision player. It stays in their play area: treat your mass form upgrade's
// text box as if it were blank, except for keywords. Alter-Ego Action: exhaust your identity → remove Corrupted Programming from
// the game.
[Card(VisionForms.Corrupted)]
internal sealed class CorruptedProgramming : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports); s.Cards[id].Ready = true; e.EntersPlay(s, id);
        Emit(s, "Obligation", "Corrupted Programming stays in your play area: your mass form's text box is blank.", id);
    }
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && s.Cards[s.Player.IdentityId].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s, s.Player.IdentityId); Move(s, id, Zone.Removed);
        Emit(s, "Obligation", "Vision exhausts: Corrupted Programming is removed from the game.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust Vision → remove Corrupted Programming from the game";
}
