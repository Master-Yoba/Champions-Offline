using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.RedSkull;

// The Rise of Red Skull campaign cards (roadmap G2). Hydra Campaign (155–162): campaign-only cards added by the
// campaign's victory instructions; TECH upgrades begin in play (Setup) and remove themselves from the campaign log
// when used; Condition upgrades are Permanent with a Basic and an Improved side. Expert Campaign obligations are put
// into play when drawn from a player deck (rulebook, Expert campaign rules).
internal static class CampaignLog
{
    // The event a campaign reads to remove a card from the log after the game (a used TECH upgrade).
    public const string Remove = "CampaignRemove";
    public static void RemoveFromLog(GameState s, string id, string name) => Emit(s, Remove, name + " is removed from the campaign log.", id);
}

// TECH: Setup. Hero Action: discard this card and remove it from the campaign log → its effect.
internal abstract class TechUpgrade : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Possible(e, s);
    protected virtual bool Possible(GameEngine e, GameState s) => true;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        CampaignLog.RemoveFromLog(s, id, e.Definition(s, id).Name);
        e.Discard(s, id);
        Resolve(e, s, id);
    }
    protected abstract void Resolve(GameEngine e, GameState s, string id);
}
// Ready your hero and heal 5 damage from them.
[Card("04155")]
internal sealed class AdrenalStims : TechUpgrade
{
    protected override void Resolve(GameEngine e, GameState s, string id)
    {
        Ready(s, s.Player.IdentityId);
        if (s.Player.Health < s.Player.MaxHealth) e.Heal(s, s.Player.IdentityId, 5);
    }
}
// Draw 5 cards.
[Card("04156")] internal sealed class TacticalScanner : TechUpgrade { protected override void Resolve(GameEngine e, GameState s, string id) => e.DrawCards(s, 5); }
// Search your deck and discard pile for an ally, put it into play and give it a tough status card.
[Card("04157")]
internal sealed class EmergencyTeleporter : TechUpgrade
{
    protected override void Resolve(GameEngine e, GameState s, string id)
    {
        var allies = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c => e.CanPutAlly(s, c)).DistinctBy(c => e.Definition(s, c).Id).ToList();
        if (allies.Count == 0) { Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Search", "Emergency Teleporter found no ally.", id); return; }
        e.Pause(s, id, "Emergency Teleporter: choose an ally to put into play.", allies.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var ally = effect.TargetId!;
        if (e.CanPutAlly(s, ally)) { e.PutAlly(s, ally); s.Cards[ally].Status.Tough = 1; Emit(s, "Status", e.Definition(s, ally).Name + " is tough.", ally); }
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}
// Deal 5 damage to the villain and each enemy engaged with you.
[Card("04158")]
internal sealed class LaserCannon : TechUpgrade
{
    protected override void Resolve(GameEngine e, GameState s, string id) =>
        s.Queue.AddRange(new[] { s.Villain.CardId }.Concat(s.Zones[Zone.Minions].Where(m => GameEngine.EngagedWithYou(s, m))).Where(t => e.EnemyTargets(s).Contains(t)).Select(t => new Effect(EffectKind.Damage, id, t, 5, Detail: "damage")));
}

// Condition: Permanent. Setup. You get +N hit points; your hero (or alter-ego) gets +1 to a stat.
internal abstract class ConditionUpgrade : CardScript
{
    protected abstract int HitPoints { get; }
    protected abstract Stat Stat { get; }
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat)
    {
        if (target != s.Player.IdentityId || !s.Zones[Zone.Upgrades].Contains(source)) return 0;
        if (stat == Stat.HitPoints) return HitPoints;
        if (stat != Stat) return 0;
        return (Stat == Stat.Recovery ? s.Player.Form == Form.AlterEgo : s.Player.Form == Form.Hero) ? 1 : 0;
    }
}
[Card("04159a")] internal sealed class BasicThwartUpgrade : ConditionUpgrade { protected override int HitPoints => 2; protected override Stat Stat => Stat.Thwart; }
[Card("04160a")] internal sealed class BasicAttackUpgrade : ConditionUpgrade { protected override int HitPoints => 1; protected override Stat Stat => Stat.Attack; }
[Card("04161a")] internal sealed class BasicDefenseUpgrade : ConditionUpgrade { protected override int HitPoints => 3; protected override Stat Stat => Stat.Defense; }
[Card("04162a")] internal sealed class BasicRecoveryUpgrade : ConditionUpgrade { protected override int HitPoints => 4; protected override Stat Stat => Stat.Recovery; }
// Improved sides: the same, plus "exhaust this card → draw 1 card" after their trigger.
internal abstract class ImprovedCondition : ConditionUpgrade
{
    protected abstract bool Triggered(GameEngine e, GameState s, GameEvent ev);
    protected virtual bool HeroOnly => false;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && (!HeroOnly || s.Player.Form == Form.Hero) && Triggered(e, s, ev))
            yield return new(id, AbilityType.Response, Offer: (e.Definition(s, id).Name + ": exhaust to draw 1 card?", "draw", "Draw 1 card"), Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (s.Cards[effect.SourceId].Ready) { Exhaust(s, effect.SourceId); e.DrawCards(s, 1); } }
}
// Response: after you defeat a side scheme.
[Card("04159b")]
internal sealed class ImprovedThwartUpgrade : ImprovedCondition
{
    protected override int HitPoints => 2; protected override Stat Stat => Stat.Thwart;
    protected override bool Triggered(GameEngine e, GameState s, GameEvent ev) => ev.Kind == EventKind.SchemeDefeated && ev.TargetId != s.MainScheme.CardId && ev.SourceId is { } src && s.Cards.TryGetValue(src, out var c) && c.OwnerId == s.Player.Id;
}
// Hero Response: after you defeat a minion.
[Card("04160b")]
internal sealed class ImprovedAttackUpgrade : ImprovedCondition
{
    protected override int HitPoints => 1; protected override Stat Stat => Stat.Attack; protected override bool HeroOnly => true;
    protected override bool Triggered(GameEngine e, GameState s, GameEvent ev) => ev.Kind == EventKind.EnemyDefeated && ev.ByIdentity && ev.TargetId is { } t && e.Definition(s, t).Type == "minion";
}
// Hero Response: after you defend against an attack.
[Card("04161b")]
internal sealed class ImprovedDefenseUpgrade : ConditionUpgrade
{
    protected override int HitPoints => 3; protected override Stat Stat => Stat.Defense;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroDefended && s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { Exhaust(s, id); e.DrawCards(s, 1); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust to draw 1 card.");
}
// Response: after you use your REC.
[Card("04162b")]
internal sealed class ImprovedRecoveryUpgrade : ImprovedCondition
{
    protected override int HitPoints => 4; protected override Stat Stat => Stat.Recovery;
    protected override bool Triggered(GameEngine e, GameState s, GameEvent ev) => ev.Kind == EventKind.Recovered;
}

// Expert Campaign obligations: in play once drawn; only their Alter-Ego Action discards them.
internal abstract class CampaignObligation : CardScript
{
    protected abstract string Symbol { get; }
    protected virtual bool CostPayable(GameEngine e, GameState s, string id) => true;
    protected abstract void PayCost(GameEngine e, GameState s, string id);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && CostPayable(e, s, id) && e.CanPaySymbol(s, Symbol, id);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string? AbilityRequiredSymbol => Symbol;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && CostPayable(e, s, id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        PayCost(e, s, id);
        Move(s, id, Zone.PlayerDiscard); Emit(s, "Discard", e.Definition(s, id).Name + " is discarded.", id);
    }
}
// Alter-Ego Action: exhaust your alter-ego and spend a [mental] resource → discard this card.
[Card("04163")]
internal sealed class ZolasAlgorithm : CampaignObligation
{
    protected override string Symbol => "Mental";
    protected override bool CostPayable(GameEngine e, GameState s, string id) => s.Cards[s.Player.IdentityId].Ready;
    protected override void PayCost(GameEngine e, GameState s, string id) => Exhaust(s, s.Player.IdentityId);
}
// Forced Response: at the end of your turn, take 1 damage if you are in hero form. Alter-Ego Action: discard the top 5
// cards of your deck and spend a [physical] resource → discard this card.
[Card("04164")]
internal sealed class MedicalEmergency : CampaignObligation
{
    protected override string Symbol => "Physical";
    protected override void PayCost(GameEngine e, GameState s, string id) => e.DiscardTopOfDeck(s, 5);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.PlayerTurnEnded && s.Zones[Zone.Supports].Contains(id) && s.Player.Form == Form.Hero)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1)]);
    }
}
// Your hand size is reduced by 1. Alter-Ego Action: deal yourself an encounter card and spend an [energy] resource → discard.
[Card("04165")]
internal sealed class MartialLaw : CampaignObligation
{
    protected override string Symbol => "Energy";
    protected override void PayCost(GameEngine e, GameState s, string id) => e.DealEncounter(s);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HandSize && target == s.Player.IdentityId && s.Zones[Zone.Supports].Contains(source) ? -1 : 0;
}
// Your hero gets -1 THW, -1 ATK and -1 DEF. Alter-Ego Action: take 2 damage and spend a [wild] resource → discard.
[Card("04166")]
internal sealed class AntiHeroPropaganda : CampaignObligation
{
    protected override string Symbol => "Wild";
    protected override void PayCost(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2));
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target == s.Player.IdentityId && s.Zones[Zone.Supports].Contains(source) && s.Player.Form == Form.Hero && stat is Stat.Thwart or Stat.Attack or Stat.Defense ? -1 : 0;
}
