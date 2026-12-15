using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

// Mutant Genesis campaign role upgrades (32176–32195): Brawler, Commander, Defender, Peacekeeper.
// Each resolves once from Zone.Upgrades, logs CampaignRemove for the campaign pool, and moves to Zone.Removed.
internal abstract class RoleUpgrade : CardScript
{
    protected const string ThreatDetail = "role-threat";

    protected static bool InPlay(GameState s, string id) => s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id);
    protected static bool InHeroPlay(GameState s, string id) => s.Player.Form == Form.Hero && InPlay(s, id);
    protected static bool InAlterEgoPlay(GameState s, string id) => s.Player.Form == Form.AlterEgo && InPlay(s, id);

    protected static void Remove(GameEngine e, GameState s, string id)
    {
        RedSkull.CampaignLog.RemoveFromLog(s, id, e.Definition(s, id).Name);
        Move(s, id, Zone.Removed);
    }

    protected static void ReadyEachAlly(GameState s)
    {
        foreach (var ally in s.Zones[Zone.Allies].ToList())
            if (Controls(s, ally) && !s.Cards[ally].Ready && CanReady(s, ally))
                Ready(s, ally);
    }

    protected static int SchemeThreat(GameState s, string scheme) =>
        GameEngine.MainSchemeOf(s, scheme) is { } main ? main.Threat : s.Cards[scheme].Counters.GetValueOrDefault("threat");

    protected static void RemoveThreatStep(GameEngine e, GameState s, string id, int remaining, bool thwart)
    {
        if (remaining <= 0) return;
        var targets = e.SchemeTargets(s, id);
        if (targets.Count == 0) return;
        var detail = thwart ? GameEngine.Thwarting : null;
        if (targets.Count == 1)
        {
            var target = targets[0];
            var take = Math.Min(remaining, SchemeThreat(s, target));
            if (take <= 0) return;
            if (take < remaining)
                e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, target, take, Detail: detail),
                    new Effect(EffectKind.Chosen, id, Amount: remaining - take, Detail: ThreatDetail));
            else
                e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, target, take, Detail: detail));
            return;
        }
        e.Pause(s, id, $"{e.Definition(s, id).Name}: choose a scheme to remove 1 threat ({remaining} remaining).",
            targets.Select(t => (t, e.TargetName(s, t), new List<Effect>
            {
                new(EffectKind.RemoveThreat, id, t, 1, Detail: detail),
                new(EffectKind.Chosen, id, Amount: remaining - 1, Detail: ThreatDetail)
            })).ToList());
    }

    protected static void ApplyEnemyStatus(GameEngine e, GameState s, Effect effect, bool stun, string detail)
    {
        var id = effect.SourceId;
        var name = e.Definition(s, id).Name;
        if (effect.TargetId is { } target)
        {
            if (!e.EnemyTargets(s).Contains(target)) return;
            SetStatus(e.EnemyStatus(s, target));
            Emit(s, "Status", $"{name} {(stun ? "stuns" : "confuses")} {e.TargetName(s, target)}.", id, target);
            return;
        }
        var enemies = e.EnemyTargets(s);
        if (enemies.Count == 1)
        {
            SetStatus(e.EnemyStatus(s, enemies[0]));
            Emit(s, "Status", $"{name} {(stun ? "stuns" : "confuses")} {e.TargetName(s, enemies[0])}.", id, enemies[0]);
        }
        else if (enemies.Count > 1)
            e.Pause(s, id, $"{name}: choose an enemy to {(stun ? "stun" : "confuse")}.",
                enemies.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, Detail: detail) })).ToList());

        void SetStatus(Statuses status) { if (stun) status.Stunned = 1; else status.Confused = 1; }
    }
}

internal abstract class RolePaidUpgrade : RoleUpgrade
{
    public override bool AbilityExhausts => false;
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 3;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => InHeroPlay(s, id) && ActionEligible(e, s, id) && e.CanAfford(s, id, 3);
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => InHeroPlay(s, id);
    protected abstract bool ActionEligible(GameEngine e, GameState s, string id);
}

internal abstract class RolePaidAttackUpgrade : RolePaidUpgrade
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    protected override bool ActionEligible(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true).Count > 0 || s.Player.Status.Stunned > 0;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        if (Sting.Stunned(s, id)) return;
        Remove(e, s, id);
        if (e.EnemyTargets(s, true).Count > 0) e.QueueTarget(s, id, EffectKind.Damage, 6, "attack");
        s.Queue.Add(new(EffectKind.Chosen, id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => AfterAttack(s);
    protected abstract void AfterAttack(GameState s);
}

internal abstract class RolePaidThwartUpgrade : RolePaidUpgrade
{
    protected virtual bool ExtraUsable(GameEngine e, GameState s) => false;
    protected override bool ActionEligible(GameEngine e, GameState s, string id) =>
        e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0 || ExtraUsable(e, s);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        if (Sting.Confused(s, id)) return;
        Remove(e, s, id);
        e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "after"));
        RemoveThreatStep(e, s, id, 5, thwart: true);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == ThreatDetail) RemoveThreatStep(e, s, effect.SourceId, effect.Amount, thwart: true);
        else if (effect.Detail == "after") AfterThwart(e, s);
    }
    protected abstract void AfterThwart(GameEngine e, GameState s);
}

internal abstract class RoleResourceUpgrade : RoleUpgrade
{
    protected abstract (string First, string Second) EventTraits { get; }
    public override bool ResourceFor(GameEngine e, GameState s, string id, string? payingFor) =>
        payingFor is not null && e.Definition(s, payingFor).Type == "event"
        && (e.HasTrait(s, payingFor, EventTraits.First) || e.HasTrait(s, payingFor, EventTraits.Second));
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        InHeroPlay(s, id) ? ["Wild", "Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id)
    {
        ResolveResource(e, s, id);
        Remove(e, s, id);
    }
    protected abstract void ResolveResource(GameEngine e, GameState s, string id);
}

internal abstract class ConsequencePreventionUpgrade : RoleUpgrade
{
    protected abstract Stat ConsequenceStat { get; }
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => InHeroPlay(s, id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        s.LastingEffects.Add(new(LastingKind.StatModifier, id, -99, Expiry.EndOfPhase, Stat: ConsequenceStat, FriendlyCharacters: true) { Player = GameEngine.AnyPlayer });
        Remove(e, s, id);
    }
}

// 32176 (Brawler), 32181 (Commander): Coup de Grâce. Hero Interrupt: When you attack, this attack deals 3 additional
// damage and gains overkill.
[Card("32176", "32181")]
internal sealed class CoupDeGrace : RoleUpgrade
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPower && w.Detail == "attack" && InHeroPlay(s, id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount += 3;
        w.Overkill = true;
        Remove(e, s, id);
        return false;
    }
}

// 32177 (Brawler), 32186 (Defender): Swagger. Hero Interrupt (defense): When you make a basic defense, you get +3 DEF.
// Ready your hero.
[Card("32177", "32186")]
internal sealed class Swagger : RoleUpgrade
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroDefending && InHeroPlay(s, id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (s.Activation is { } a) { if (a.Defense > 0) a.Defense += 3; a.DefenseBonus += 3; }
        Ready(s, s.Player.IdentityId);
        Remove(e, s, id);
        return false;
    }
}

// 32178 (Brawler): Brazen Defense. Hero Interrupt (attack/defense): When an enemy attacks, spend 1 resource -> prevent
// 3 damage from this attack and deal 3 damage to that enemy.
[Card("32178")]
internal sealed class BrazenDefense : RoleUpgrade
{
    public override int WindowAbilityCost => 1;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && w.Amount > 0 && InHeroPlay(s, id) && e.CanAfford(s, id, 1);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (e.CancelLabelled(s, id)) return false;
        w.Amount = Math.Max(0, w.Amount - 3);
        if (e.EnemyTargets(s, true).Contains(w.SourceId))
            e.Prepend(s, new Effect(EffectKind.Damage, id, w.SourceId, 3, Detail: "attack"));
        Remove(e, s, id);
        return false;
    }
}

// 32179 (Brawler): Ferocious Attack. Hero Action (attack): Spend 3 resources -> deal 6 damage to an enemy and ready your hero.
[Card("32179")]
internal sealed class FerociousAttack : RolePaidAttackUpgrade
{
    protected override void AfterAttack(GameState s) => Ready(s, s.Player.IdentityId);
}

// 32180 (Brawler): War Cry. Hero Resource: [wild][wild] for an Attack or Defense event. Gain a tough status card.
[Card("32180")]
internal sealed class WarCry : RoleResourceUpgrade
{
    protected override (string First, string Second) EventTraits => ("Attack", "Defense");
    protected override void ResolveResource(GameEngine e, GameState s, string id) => e.GainTough(s, s.Player.IdentityId);
}

// 32182 (Commander), 32192 (Peacekeeper): Compassion. Alter-Ego Response: After you recover, heal 3 damage from among
// characters you control and draw 1 card.
[Card("32182", "32192")]
internal sealed class Compassion : RoleUpgrade
{
    static List<string> FriendlyHealTargets(GameEngine e, GameState s) =>
        [.. e.HealTargets(s).Where(t => t == s.Player.IdentityId || s.Zones[Zone.Allies].Contains(t) && Controls(s, t))];

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.Recovered && ev.SourceId == s.Player.IdentityId && InAlterEgoPlay(s, id))
            yield return new(id, AbilityType.Response,
                Offer: ("Compassion: heal 3 damage from among characters you control and draw 1 card?", "use", "Heal 3 and draw 1"),
                Effects: [new(EffectKind.Chosen, id, Amount: 3, Detail: "start")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "start")
        {
            if (!InAlterEgoPlay(s, id)) return;
            Remove(e, s, id);
            e.Prepend(s, new Effect(EffectKind.Draw, id, Amount: 1));
            HealStep(e, s, id, 3);
        }
        else if (effect.Detail == "heal")
        {
            if (effect.TargetId is { } target && FriendlyHealTargets(e, s).Contains(target))
                e.Heal(s, target, 1);
            HealStep(e, s, id, effect.Amount - 1);
        }
    }

    static void HealStep(GameEngine e, GameState s, string id, int remaining)
    {
        if (remaining <= 0) return;
        var injured = FriendlyHealTargets(e, s);
        if (injured.Count == 0) return;
        if (injured.Count == 1) { e.Heal(s, injured[0], remaining); return; }
        e.Pause(s, id, $"Compassion: choose a character to heal 1 damage ({remaining} remaining).",
            injured.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, remaining, Detail: "heal") })).ToList());
    }
}

// 32183 (Commander): Group Assault. Hero Action: Until the end of the phase, prevent all consequential damage each ally
// would take from attacking.
[Card("32183")]
internal sealed class GroupAssault : ConsequencePreventionUpgrade
{
    protected override Stat ConsequenceStat => Stat.AttackConsequence;
}

// 32184 (Commander): Shock and Awe. Hero Action (attack): Spend 3 resources -> deal 6 damage to an enemy and ready each
// ally you control.
[Card("32184")]
internal sealed class ShockAndAwe : RolePaidAttackUpgrade
{
    protected override void AfterAttack(GameState s) => ReadyEachAlly(s);
}

// 32185 (Commander): Improvisation. Hero Resource: [wild][wild] for an Attack or Tactic event. Ready an ally and heal 2
// damage from it.
[Card("32185")]
internal sealed class Improvisation : RoleResourceUpgrade
{
    protected override (string First, string Second) EventTraits => ("Attack", "Tactic");
    protected override void ResolveResource(GameEngine e, GameState s, string id) => s.Queue.Add(new(EffectKind.Chosen, id));

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.TargetId is { } target)
        {
            Apply(e, s, target);
            return;
        }
        var allies = s.Zones[Zone.Allies].Where(a => !s.Cards[a].Ready && CanReady(s, a) || s.Cards[a].Damage > 0 && e.HealTargets(s).Contains(a)).ToList();
        if (allies.Count == 0) allies = [.. s.Zones[Zone.Allies]];
        if (allies.Count == 1) Apply(e, s, allies[0]);
        else if (allies.Count > 1)
            e.Pause(s, id, "Improvisation: choose an ally to ready and heal 2 damage.",
                allies.Select(a => (a, e.TargetName(s, a), new List<Effect> { new(EffectKind.Chosen, id, a) })).ToList());
    }

    static void Apply(GameEngine e, GameState s, string ally)
    {
        if (!s.Zones[Zone.Allies].Contains(ally)) return;
        Ready(s, ally);
        if (e.HealTargets(s).Contains(ally)) e.Heal(s, ally, 2);
    }
}

// 32187 (Defender), 32191 (Peacekeeper): Surprise!. Hero Response: After you thwart, remove 3 threat from among schemes
// in play. Confuse an enemy.
[Card("32187", "32191")]
internal sealed class Surprise : RoleUpgrade
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroThwartResolved && InHeroPlay(s, id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Remove(e, s, id);
        e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "confuse"));
        RemoveThreatStep(e, s, id, 3, thwart: false);
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == ThreatDetail) RemoveThreatStep(e, s, effect.SourceId, effect.Amount, thwart: false);
        else if (effect.Detail == "confuse") ApplyEnemyStatus(e, s, effect, stun: false, "confuse");
    }
}

// 32188 (Defender): Heroic Intervention. Hero Action (thwart): Spend 3 resources -> remove 5 threat from among schemes
// in play. You gain a tough status card.
[Card("32188")]
internal sealed class HeroicIntervention : RolePaidThwartUpgrade
{
    protected override bool ExtraUsable(GameEngine e, GameState s) => e.CanGainTough(s, s.Player.IdentityId);
    protected override void AfterThwart(GameEngine e, GameState s) => e.GainTough(s, s.Player.IdentityId);
}

// 32189 (Defender): Determined Defense. Hero Interrupt (defense/thwart): When you defend against an attack, spend 2
// resources -> that attack removes threat from the main scheme instead of dealing damage.
[Card("32189")]
internal sealed class DeterminedDefense : RoleUpgrade
{
    public override int WindowAbilityCost => 2;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && w.Amount > 0 && s.Activation is { Attack: true, DefenderId: { } d } && d == s.Player.IdentityId
        && InHeroPlay(s, id) && e.CanAfford(s, id, 2);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (e.CancelLabelled(s, id)) return false;
        var amt = w.Amount;
        w.Amount = 0;
        if (e.SchemeTargets(s, id).Contains(s.MainScheme.CardId))
            e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, s.MainScheme.CardId, amt, Detail: GameEngine.Thwarting));
        Remove(e, s, id);
        return false;
    }
}

// 32190 (Defender): Bodyguard. Hero Resource: [wild][wild] for a Defense or Thwart event. Draw 1 card.
[Card("32190")]
internal sealed class Bodyguard : RoleResourceUpgrade
{
    protected override (string First, string Second) EventTraits => ("Defense", "Thwart");
    protected override void ResolveResource(GameEngine e, GameState s, string id) => e.DrawCards(s, 1);
}

// 32193 (Peacekeeper): Rescue Operation. Hero Action: Until the end of the phase, prevent all consequential damage each
// ally would take from thwarting.
[Card("32193")]
internal sealed class RescueOperation : ConsequencePreventionUpgrade
{
    protected override Stat ConsequenceStat => Stat.ThwartConsequence;
}

// 32194 (Peacekeeper): Mentorship. Hero Action (thwart): Spend 3 resources -> remove 5 threat from among schemes in play.
// Ready each ally you control.
[Card("32194")]
internal sealed class Mentorship : RolePaidThwartUpgrade
{
    protected override bool ExtraUsable(GameEngine e, GameState s) =>
        s.Zones[Zone.Allies].Any(a => Controls(s, a) && !s.Cards[a].Ready && CanReady(s, a));
    protected override void AfterThwart(GameEngine e, GameState s) => ReadyEachAlly(s);
}

// 32195 (Peacekeeper): Fortitude. Hero Resource: [wild][wild] for a Tactic or Thwart event. Stun an enemy.
[Card("32195")]
internal sealed class Fortitude : RoleResourceUpgrade
{
    protected override (string First, string Second) EventTraits => ("Tactic", "Thwart");
    protected override void ResolveResource(GameEngine e, GameState s, string id) => s.Queue.Add(new(EffectKind.Chosen, id));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => ApplyEnemyStatus(e, s, effect, stun: true, "fortitude");
}
