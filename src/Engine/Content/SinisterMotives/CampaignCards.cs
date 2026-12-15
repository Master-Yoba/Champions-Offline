using MarvelChampions.Local.Engine.Content.MadTitansShadow;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// The Sinister Motives campaign's cards (C12.8): Public Outcry and Smear Campaign (Campaign - Bad Publicity), the five
// Campaign - Community Service side schemes, Snitches Get Stitches, and the eight Campaign - S.H.I.E.L.D. Tech upgrades.
internal static class Outcry
{
    public const string Standard = "27174a", Expert = "27174b", Smear = "27175", Snitches = "27181", VenomAlly = "27190";
    public const string Counter = "notoriety";
    public static string? Card(GameState s) => s.Zones[Zone.Environments].FirstOrDefault(c => s.Cards[c].DefinitionId is Standard or Expert);
    // Put into play on the side of the game's mode, with its Uses counters (2 or 3 per player).
    public static void Enter(GameEngine e, GameState s)
    {
        var id = MadTitanCampaign.Create(s, s.Setup.Difficulty == "expert" ? Expert : Standard);
        e.PutEnvironmentIntoPlay(s, id);
        s.Cards[id].Counters[Counter] = (s.Cards[id].DefinitionId == Expert ? 3 : 2) * GameEngine.PlayerCount(s);
        Emit(s, "Campaign", $"Public Outcry enters play with {s.Cards[id].Counters[Counter]} notoriety counters.", id);
    }
    // Uses with Victory 1: its last counter removed, it goes to the victory display instead of the discard pile (RR Victory X).
    public static void Remove(GameEngine e, GameState s, string id, int count)
    {
        var left = Math.Max(0, s.Cards[id].Counters.GetValueOrDefault(Counter) - count);
        s.Cards[id].Counters[Counter] = left;
        Emit(s, "Counter", $"Public Outcry: {count} notoriety counter(s) removed ({left} left).", id);
        if (left == 0) { s.Cards[id].Counters.Remove(Counter); Move(s, id, Zone.VictoryDisplay); Emit(s, "Victory", "Public Outcry goes to the victory display.", id); }
    }
}
// Public Outcry (Standard / Expert Mode Only). Victory 1. Uses (2 or 3 per player notoriety counters). Response: after a
// minion or side scheme is defeated, remove 1 notoriety counter from here (always taken). The Standard side has an
// acceleration icon, the Expert side a hazard icon (printed).
[Card(Outcry.Standard, Outcry.Expert)]
internal sealed class PublicOutcry : CardScript
{
    public override int AccelerationIcons(GameEngine e, GameState s, string id) => s.Zones[Zone.Environments].Contains(id) ? e.Definition(s, id).Acceleration : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (!s.Zones[Zone.Environments].Contains(id) || s.Cards[id].Counters.GetValueOrDefault(Outcry.Counter) == 0) yield break;
        var minion = ev.Kind == EventKind.EnemyDefeated && ev.TargetId is { } t && s.Cards.TryGetValue(t, out var card) && e.Definition(s, card.Id).Type == "minion";
        if (minion || ev.Kind == EventKind.SchemeDefeated)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { if (s.Zones[Zone.Environments].Contains(id)) Outcry.Remove(e, s, id, 1); });
    }
}
// Smear Campaign. In expert mode, it gains surge. When Revealed: if Public Outcry is in play, place 2 notoriety counters on it,
// then remove this card from the game; if not, place 2 threat on the main scheme.
[Card(Outcry.Smear)]
internal sealed class SmearCampaign : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Setup.Difficulty == "expert") e.Surge(s, id);
        if (Outcry.Card(s) is { } outcry)
        {
            s.Cards[outcry].Counters[Outcry.Counter] = s.Cards[outcry].Counters.GetValueOrDefault(Outcry.Counter) + 2;
            Move(s, id, Zone.Removed);
            Emit(s, "Counter", "Smear Campaign: 2 notoriety counters on Public Outcry; it is removed from the game.", id, outcry);
        }
        else e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
    }
}
// The Community Service side schemes (Surge, Victory 1, printed).
internal static class CommunityService
{
    public static readonly string[] Codes = ["27176", "27177", "27178", "27179", "27180"];
    public static bool ByPlayer(GameState s, string source) => s.Cards.TryGetValue(source, out var card) && card.OwnerId != "encounter";
    // A response "after" threat is removed does not trigger when that removal defeated the scheme: it is already discarded by
    // then (FFG ruling, January 2025, on Henchmen Heist).
    public static bool Defeated(GameState s, string id) => s.Cards[id].Counters.GetValueOrDefault("threat") == 0;
}
// Back Alley Burglary. Forced Response: after you thwart this scheme, choose to either spend a [physical] resource or discard
// 1 random card from your hand.
[Card("27176")]
internal sealed class BackAlleyBurglary : CardScript
{
    public override void OnThreatRemoved(GameEngine e, GameState s, string id, string source, int removed)
    {
        if (!CommunityService.ByPlayer(s, source) || CommunityService.Defeated(s, id)) return;
        var sources = e.SingleResourceSources(s, id, "Physical");
        if (sources.Count == 0) { e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "random")); return; }
        var options = sources.Select(x => (x.Id, $"Spend {x.Label}", new List<Effect> { new(EffectKind.Chosen, id, x.Id, Detail: "spend") })).ToList();
        if (s.Zones[Zone.Hand].Count > 0) options.Add(("random", "Discard 1 random card from your hand", [new(EffectKind.Chosen, id, Detail: "random")]));
        e.Pause(s, id, "Back Alley Burglary: spend a [physical] resource or discard a random card.", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "spend" && e.SingleResourceSources(s, effect.SourceId, "Physical").Any(x => x.Id == effect.TargetId)) e.SpendOne(s, effect.SourceId, effect.TargetId!, "Physical");
        else if (effect.Detail == "random" && e.RandomDiscard(s) is { } card) Emit(s, "Discard", $"Back Alley Burglary: {e.Definition(s, card).Name} discarded at random.", effect.SourceId, card);
    }
}
// Cat in a Tree. As an additional cost to thwart it, take 2 indirect damage (taken as the thwart removes its threat).
[Card("27177")]
internal sealed class CatInATree : CardScript
{
    public override void OnThreatRemoved(GameEngine e, GameState s, string id, string source, int removed)
    {
        if (CommunityService.ByPlayer(s, source)) e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 2));
    }
}
// Henchmen Heist. Forced Response: after any amount of threat is removed from this scheme, place an equal amount of threat on
// the main scheme.
[Card("27178")]
internal sealed class HenchmenHeist : CardScript
{
    public override void OnThreatRemoved(GameEngine e, GameState s, string id, string source, int removed)
    {
        if (!CommunityService.Defeated(s, id)) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, removed));
    }
}
// Off the Rails. Forced Interrupt: when the villain phase begins, place 1 speed counter here. With at least 2, remove this card
// from the game and discard the top 3 cards of each player's deck.
[Card("27179")]
internal sealed class OffTheRails : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.VillainPhaseBegan || !s.Zones[Zone.SideSchemes].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            var speed = s.Cards[id].Counters["speed"] = s.Cards[id].Counters.GetValueOrDefault("speed") + 1;
            Emit(s, "Counter", $"Off the Rails: {speed} speed counter(s).", id);
            if (speed < 2) return;
            Move(s, id, Zone.Removed); s.Cards[id].Counters.Clear();
            foreach (var p in GameEngine.PlayerOrder(s).Select(x => s.Players.IndexOf(x)).ToList()) AsPlayer(s, p, () => e.DiscardTopOfDeck(s, 3));
            Emit(s, "Removed", "Off the Rails is removed from the game; each player discards the top 3 cards of their deck.", id);
        });
    }
}
// Rubble Rescue. Interrupt: when a character makes a basic thwart against it, they may use their ATK instead of their THW (the
// higher of the two is used).
[Card("27180")]
internal sealed class RubbleRescue : CardScript
{
    public override bool AllyThwartMayUseAttack(GameEngine e, GameState s, string id, string ally) => true;
    public override bool BasicThwartMayUseAttack => true;
}
// Snitches Get Stitches. Victory -1. Attach to Venom (Eddie Brock); if you cannot, it gains surge. Forced Interrupt: when a
// villain attacks, it attacks Venom. If that attack defeats Venom, add Venom and this card to the victory display. Action:
// exhaust Venom and spend 2 resources of the same type → discard this card.
[Card(Outcry.Snitches)]
internal sealed class SnitchesGetStitches : CardScript
{
    public static string? Venom(GameState s) => Enumerable.Range(0, s.Players.Count).SelectMany(p => s.ZonesOf(p)[Zone.Allies]).FirstOrDefault(c => s.Cards[c].DefinitionId == Outcry.VenomAlly);
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => Venom(s) is { } venom ? [venom] : [];
    static string? Host(GameState s, string id) => s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo is { } h && s.Cards.ContainsKey(h) && s.Cards[h].Zone == Zone.Allies ? h : null;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        // The activation is created once its initiation triggers are collected: it is read as this resolves.
        if (ev.Kind != EventKind.AttackInitiated || !GameEngine.IsVillain(s, ev.SourceId) || Host(s, id) is null) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            if (s.Activation is not { Attack: true } attack || Host(s, id) is not { } target || attack.TargetId == target) return;
            attack.TargetId = target; attack.AtAlly = true;
            Emit(s, "Attack", $"Snitches Get Stitches: {e.TargetName(s, attack.EnemyId)} attacks Venom.", id, target);
        });
    }
    // Venom defeated by a villain's attack while it is attached: both go to the victory display.
    public static void VenomLeaving(GameEngine e, GameState s, string venom)
    {
        var snitches = s.Zones[Zone.Attachments].FirstOrDefault(c => s.Cards[c].DefinitionId == Outcry.Snitches && s.Cards[c].AttachedTo == venom);
        if (snitches is null || s.Activation is not { Attack: true } a || a.TargetId != venom || !GameEngine.IsVillain(s, a.EnemyId)) return;
        e.Prepend(s, new Effect(EffectKind.Chosen, snitches, venom, Detail: "display"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "display") return;
        foreach (var card in new[] { effect.TargetId!, effect.SourceId }) if (s.Cards[card].Zone is Zone.PlayerDiscard or Zone.EncounterDiscard) { Move(s, card, Zone.VictoryDisplay); s.Cards[card].AttachedTo = null; }
        Emit(s, "Victory", "Venom and Snitches Get Stitches go to the victory display.", effect.SourceId, effect.TargetId);
    }
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        Host(s, id) is { } venom && Controls(s, venom) && s.Cards[venom].Ready && e.CanAfford(s, id, 2);
    public override bool AbilityExhausts => false;
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override string? AbilityRequiredSymbol => "Same";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => Host(s, id) is { } venom && s.Cards[venom].Ready;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        if (Host(s, id) is { } venom) Exhaust(s, venom);
        e.Discard(s, id); Emit(s, "Discard", "Snitches Get Stitches is discarded.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust Venom and spend 2 resources of one type: discard it";
}

// Campaign - S.H.I.E.L.D. Tech: Setup, Permanent upgrades, each with an Enhanced side (b) a reputation reward flips them to.
internal static class ShieldTech
{
    public static readonly string[] Codes = ["27182a", "27183a", "27184a", "27185a", "27186a", "27187a", "27188a", "27189a"];
    public static bool Enhanced(GameState s, string id) => s.Cards[id].DefinitionId.EndsWith('b');
    public static bool Yours(GameState s, string id) => s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id);
    public static string PhaseKey(GameState s) => $"{s.Round}:{s.Phase}";
}
// Compact Darts. Hero Response: after your hero attacks, remove 1 dart counter from here → deal 1 damage to an enemy (Enhanced:
// to up to 2 different enemies). Alter-Ego Action: spend 1 resource of any type → place 3 dart counters here (limit once per
// round).
[Card("27182a", "27182b")]
internal sealed class CompactDarts : CardScript
{
    const string Dart = "dart";
    static string Limit(GameState s, string id) => "compact-darts:" + id;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && s.Player.Form == Form.Hero && ShieldTech.Yours(s, id) && s.Cards[id].Counters.GetValueOrDefault(Dart) > 0 && e.EnemyTargets(s).Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        s.Cards[id].Counters[Dart]--;
        e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "first"));
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Remove a dart counter: 1 damage to an enemy.");
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && ShieldTech.Yours(s, id) && s.RoundUses.GetValueOrDefault(Limit(s, id)) == 0 && e.CanAfford(s, id, 1);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => ShieldTech.Yours(s, id) && s.Player.Form == Form.AlterEgo;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        UseLimit(s.RoundUses, Limit(s, id));
        s.Cards[id].Counters[Dart] = s.Cards[id].Counters.GetValueOrDefault(Dart) + 3;
        Emit(s, "Counter", "Compact Darts: 3 dart counters placed.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Spend 1 resource: 3 dart counters";
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "first")
            e.Pause(s, id, "Compact Darts: deal 1 damage to an enemy.", e.EnemyTargets(s).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, Detail: "hit") })).ToList());
        else if (effect.Detail == "hit" && e.EnemyTargets(s).Contains(effect.TargetId!))
        {
            var second = ShieldTech.Enhanced(s, id) ? e.EnemyTargets(s).Where(t => t != effect.TargetId).ToList() : [];
            e.Prepend(s, new Effect(EffectKind.Damage, id, effect.TargetId!, 1, Detail: "damage"));
            if (second.Count > 0)
                s.Queue.Insert(1, new Effect(EffectKind.Chosen, id, Cards: second, Detail: "second"));
        }
        else if (effect.Detail == "second")
        {
            var targets = (effect.Cards ?? []).Where(t => e.EnemyTargets(s).Contains(t)).ToList();
            if (targets.Count == 0) return;
            e.Pause(s, id, "Compact Darts: 1 damage to a second, different enemy?", [.. targets.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Damage, id, t, 1, Detail: "damage") })), ("pass", "No second enemy", [])]);
        }
    }
}
// Impact-Dampening Suit. Your identity gets +2 hit points (Enhanced: +3). Hero Interrupt: when the villain phase begins, spend 1
// resource of any type → until the end of the phase, reduce the damage your hero takes from each enemy attack by 1. Enhanced:
// Hero Interrupt: when your hero would take damage from an enemy attack, discard the top card of your deck → prevent 1 of it.
[Card("27183a", "27183b")]
internal sealed class ImpactDampeningSuit : CardScript
{
    const string Dampened = "internal:dampened";
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && target == s.Player.IdentityId && ShieldTech.Yours(s, source) ? ShieldTech.Enhanced(s, source) ? 3 : 2 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.VillainPhaseBegan || ShieldTech.Enhanced(s, id) || !ShieldTech.Yours(s, id) || s.Player.Form != Form.Hero) yield break;
        if (e.SingleResourceSources(s, id, "Wild").Count == 0 && !s.Zones[Zone.Hand].Any(c => e.CanSpendFromHand(s, c) && e.ResourceValue(s, c, id) > 0) && !e.ResourceAbilities(s, id).Any()) yield break;
        yield return new(id, AbilityType.Interrupt, Offer: ("Impact-Dampening Suit: spend 1 resource to take 1 less damage from each enemy attack this phase?", "use", "Spend 1 resource"), Effects: [new(EffectKind.Chosen, id, Detail: "pay")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "pay")
        {
            var sources = s.Zones[Zone.Hand].Where(c => e.CanSpendFromHand(s, c) && e.ResourceValue(s, c, id) > 0).Select(c => (c, e.Definition(s, c).Name))
                .Concat(e.ResourceAbilities(s, id).Select(a => a.Id).Distinct().Select(c => (c, e.TargetName(s, c) + "'s resource"))).ToList();
            if (sources.Count == 0) return;
            e.Pause(s, id, "Impact-Dampening Suit: spend 1 resource.", sources.Select(x => (x.Item1, x.Item2, new List<Effect> { new(EffectKind.Chosen, id, x.Item1, Detail: "spend") })).ToList());
        }
        else if (effect.Detail == "spend")
        {
            if (s.Zones[Zone.Hand].Contains(effect.TargetId!)) Move(s, effect.TargetId!, Zone.PlayerDiscard); else e.SpendAbilityResource(s, effect.TargetId!);
            s.Cards[id].Counters[Dampened] = s.Round; Emit(s, "Prevent", "Impact-Dampening Suit: 1 less damage from each enemy attack this phase.", id);
        }
    }
    public override int FriendlyAttackDamageReduction(GameEngine e, GameState s, string id, string target) =>
        target == s.Player.IdentityId && ShieldTech.Yours(s, id) && !ShieldTech.Enhanced(s, id) && s.Phase == Phase.Villain && s.Cards[id].Counters.TryGetValue(Dampened, out var round) && round == s.Round ? 1 : 0;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && ShieldTech.Enhanced(s, id) && ShieldTech.Yours(s, id) && w.TargetId == s.Player.IdentityId && w.Amount > 0 && s.Player.Form == Form.Hero && s.Zones[Zone.PlayerDeck].Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.DiscardTopOfDeck(s, 1); w.Amount = Math.Max(0, w.Amount - 1);
        Emit(s, "Prevent", "Impact-Dampening Suit prevents 1 damage.", id);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Discard the top card of your deck: prevent 1 damage.");
}
// Laser Goggles. Your hero gets -1 THW, +1 ATK (Enhanced: +2), and your hero's basic attacks gain overkill (Enhanced: and
// piercing).
[Card("27184a", "27184b")]
internal sealed class LaserGoggles : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target != s.Player.IdentityId || !ShieldTech.Yours(s, source) ? 0 : stat switch { Stat.Thwart => -1, Stat.Attack => ShieldTech.Enhanced(s, source) ? 2 : 1, _ => 0 };
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        target == s.Player.IdentityId && ShieldTech.Yours(s, source) && (keyword == Keyword.Overkill || keyword == Keyword.Piercing && ShieldTech.Enhanced(s, source)) ? 1 : 0;
}
// Propulsion Gauntlet. Hero Action: exhaust it and take 2 indirect damage → ready your hero (Enhanced: and your hero gets +1 THW,
// +1 ATK and +1 DEF until the end of the phase).
[Card("27185a", "27185b")]
internal sealed class PropulsionGauntlet : CardScript
{
    const string Boosted = "internal:propelled";
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && ShieldTech.Yours(s, id) && s.Cards[id].Ready && !s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId);
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Take 2 indirect damage: ready your hero";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 2), new Effect(EffectKind.Chosen, id, Detail: "ready"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "ready" || s.Phase == Phase.GameOver) return;
        if (CanReady(s, s.Player.IdentityId)) Ready(s, s.Player.IdentityId);
        if (ShieldTech.Enhanced(s, effect.SourceId)) s.Cards[effect.SourceId].Counters[Boosted] = s.Round * 10 + (int)s.Phase;
        Emit(s, "Ready", "Propulsion Gauntlet readies your hero.", effect.SourceId);
    }
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target == s.Player.IdentityId && ShieldTech.Yours(s, source) && stat is Stat.Thwart or Stat.Attack or Stat.Defense
        && s.Cards[source].Counters.TryGetValue(Boosted, out var at) && at == s.Round * 10 + (int)s.Phase ? 1 : 0;
}
// Retinal Display. Your hero's basic thwart can only remove threat from the scheme with the most threat. +1 THW (Enhanced: +2);
// basic thwarts ignore the crisis icon (Enhanced: and the patrol keyword).
[Card("27186a", "27186b")]
internal sealed class RetinalDisplay : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Thwart && target == s.Player.IdentityId && ShieldTech.Yours(s, source) ? ShieldTech.Enhanced(s, source) ? 2 : 1 : 0;
    public override bool IdentityIgnores(GameEngine e, GameState s, string id, string what) =>
        ShieldTech.Yours(s, id) && (what == "crisis" || what == "patrol" && ShieldTech.Enhanced(s, id));
    public override bool LimitsBasicThwartToMostThreat(GameEngine e, GameState s, string id) => ShieldTech.Yours(s, id);
}
// Shock Knuckles. (Enhanced: your hero gets +1 ATK.) Hero Response: after your hero makes a basic attack against an enemy,
// discard the top card of the encounter deck. If no boost icons were discarded (Enhanced: 1 or fewer), stun that enemy.
[Card("27187a", "27187b")]
internal sealed class ShockKnuckles : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && target == s.Player.IdentityId && ShieldTech.Yours(s, source) && ShieldTech.Enhanced(s, source) ? 1 : 0;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && w.Detail == "basic" && s.Player.Form == Form.Hero && ShieldTech.Yours(s, id) && e.EnemyTargets(s).Contains(w.TargetId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var cards = e.DiscardEncounterCards(s, 1); var icons = cards.Sum(c => e.BoostIcons(s, c));
        var stun = icons <= (ShieldTech.Enhanced(s, id) ? 1 : 0);
        Emit(s, "Discard", $"Shock Knuckles: {icons} boost icon(s) discarded.", id);
        if (stun && e.EnemyTargets(s).Contains(w.TargetId)) { e.EnemyStatus(s, w.TargetId).Stunned = Math.Max(1, e.EnemyStatus(s, w.TargetId).Stunned); Emit(s, "Status", $"Shock Knuckles stuns {e.TargetName(s, w.TargetId)}.", id, w.TargetId); }
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Discard the top encounter card: few boost icons stun that enemy.");
}
// Wave Bracers. Your hero gets -1 ATK, +1 DEF (Enhanced: +2), retaliate 1, and steady (Enhanced: stalwart).
[Card("27188a", "27188b")]
internal sealed class WaveBracers : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target != s.Player.IdentityId || !ShieldTech.Yours(s, source) ? 0 : stat switch { Stat.Attack => -1, Stat.Defense => ShieldTech.Enhanced(s, source) ? 2 : 1, _ => 0 };
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        target != s.Player.IdentityId || !ShieldTech.Yours(s, source) ? 0 : keyword switch
        {
            Keyword.Retaliate => 1,
            Keyword.Steady => ShieldTech.Enhanced(s, source) ? 0 : 1,
            Keyword.Stalwart => ShieldTech.Enhanced(s, source) ? 1 : 0,
            _ => 0,
        };
}
// Wrist Navigator. Forced Response: after a minion or side scheme enters play, attach Wrist Navigator to it. Interrupt: when the
// attached card is defeated, draw 1 card (Enhanced: draw 2, then discard 1). It returns to your play area.
[Card("27189a", "27189b")]
internal sealed class WristNavigator : CardScript
{
    public override void OnEncounterEntered(GameEngine e, GameState s, string id, string card)
    {
        if (!ShieldTech.Yours(s, id)) return;
        s.Cards[id].AttachedTo = card;
        Emit(s, "Attach", $"Wrist Navigator attaches to {e.TargetName(s, card)}.", id, card);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (!ShieldTech.Yours(s, id) || s.Cards[id].AttachedTo is not { } host || ev.TargetId != host
            || ev.Kind is not (EventKind.EnemyDefeated or EventKind.SchemeDefeated)) yield break;
        yield return new(id, AbilityType.Interrupt, Offer: ("Wrist Navigator: draw " + (ShieldTech.Enhanced(s, id) ? "2 cards, then discard 1?" : "1 card?"), "use", "Draw"), Effects: [new(EffectKind.Chosen, id, Detail: "draw")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail != "draw") return;
        s.Cards[id].AttachedTo = null;
        e.DrawCards(s, ShieldTech.Enhanced(s, id) ? 2 : 1);
        if (ShieldTech.Enhanced(s, id) && s.Zones[Zone.Hand].Count > 0)
            e.Pause(s, id, "Wrist Navigator: discard 1 card from your hand.", s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList());
    }
}
