using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.AntMan;
namespace MarvelChampions.Local.Engine.Content.Wasp;

// Wasp (Cycle 2, C7.4). A three-sided identity like Ant-Man: Nadia Van Dyne, Tiny Wasp (13001a) and Giant Wasp
// (13001c). Giant Wasp divides her basic thwart and attack among targets; each target is thwarted or attacked
// (rulesheet; ruling 285: she declares one target, then divides).
internal static class Sting
{
    public static bool Stunned(GameState s, string id)
    {
        if (s.Player.Status.Stunned == 0) return false;
        s.Player.Status.Stunned--; Replaced(s, id); Emit(s, "Status", "Stunned replaced the attack.", id); return true;
    }
    public static bool Confused(GameState s, string id)
    {
        if (s.Player.Status.Confused == 0) return false;
        s.Player.Status.Confused--; Replaced(s, id); Emit(s, "Status", "Confused replaced the thwart.", id); return true;
    }
    // A status card replaced the ability, so it did not resolve (Dizzying Reflexes: FFG ruling 165).
    static void Replaced(GameState s, string id) { if (s.Cards.TryGetValue(id, out var card)) card.Counters[GameEngine.StatusReplaced] = 1; }
    public static List<Effect> Each(IEnumerable<string> targets, EffectKind kind, string source, string? detail) => targets.Select(t => new Effect(kind, source, t, 1, Detail: detail)).ToList();
}

// Wasp (Tiny). "Small but Mighty" — Response: after Wasp (or an event you play) defeats a minion or side scheme, deal 1
// damage to the villain.
[Card("13001a")]
internal sealed class WaspTiny : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is not (EventKind.EnemyDefeated or EventKind.SchemeDefeated) || ev.SourceId is not { } source || !s.Cards.ContainsKey(source)) yield break;
        if (ev.Kind == EventKind.EnemyDefeated && GameEngine.IsVillain(s, ev.TargetId)) yield break;
        if (source != s.Player.IdentityId && !(e.Definition(s, source).Type == "event" && s.Cards[source].OwnerId == s.Player.Id)) yield break;
        if (!e.EnemyTargets(s).Contains(s.Villain.CardId)) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Small but Mighty: deal 1 damage to the villain?", "damage", "Deal 1 damage"), Effects: [new(EffectKind.Damage, id, s.Villain.CardId, 1, Detail: "damage")]);
    }
}
// Wasp (Giant). Threat you remove and damage you deal with your basic thwart and attack can be divided as you choose.
[Card("13001c")]
internal sealed class WaspGiant : CardScript
{
    public override bool DividesBasicPower(GameEngine e, GameState s, bool attack) => true;
}
// Nadia Van Dyne. "G.I.R.L." — Action: shuffle up to 2 cards with a printed [mental] resource from your discard pile into
// your deck (limit once per round).
[Card("13001b")]
internal sealed class NadiaVanDyne : CardScript
{
    const string Limit = "girl";
    static List<string> Mental(GameEngine e, GameState s) => s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s, c).Resources.Any(r => r.Symbol == "Mental")).ToList();
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Limit) == 0 && Mental(e, s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Limit); var cards = Mental(e, s);
        e.PauseMulti(s, id, "G.I.R.L.: shuffle up to 2 cards with a printed [mental] resource into your deck.", cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList(), 1, Math.Min(2, cards.Count));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } card) { if (s.Zones[Zone.PlayerDiscard].Contains(card)) Move(s, card, Zone.PlayerDeck); return; }
        Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Shuffle", $"G.I.R.L.: {effect.Amount} card(s) shuffled into your deck.", effect.SourceId);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "G.I.R.L.: shuffle 2 [mental] cards into your deck";
}

// While you are in Giant form, Ant-Man gains the Giant trait and +1 ATK; in Tiny form, the Tiny trait and +1 THW.
[Card("13002")]
internal sealed class AntManWaspAlly : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        source == target && s.Zones[Zone.Allies].Contains(source) ? Size.Giant(e, s) ? ["Giant"] : Size.Tiny(e, s) ? ["Tiny"] : [] : [];
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && s.Zones[Zone.Allies].Contains(source) && (stat == Stat.Attack && Size.Giant(e, s) || stat == Stat.Thwart && Size.Tiny(e, s)) ? 1 : 0;
}
// Hero Action (thwart): remove 3 threat from a scheme (a total of 4 divided among schemes instead in Giant form).
[Card("13003")]
internal sealed class GiantHelp : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Confused(s, id)) return;
        if (Size.Giant(e, s)) e.Divide(s, id, 4, Sting.Each(e.SchemeTargets(s, id), EffectKind.RemoveThreat, id, null), "Giant Help: divide 4 threat removal among schemes.");
        else e.QueueTarget(s, id, EffectKind.RemoveThreat, 3, "scheme");
    }
}
// Hero Action (attack): deal 7 damage to an enemy; in Tiny form 1 more, and the attack gains overkill.
[Card("13004")]
internal sealed class PinpointStrike : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        var tiny = Size.Tiny(e, s);
        e.QueueTarget(s, id, EffectKind.Damage, tiny ? 8 : 7, tiny ? "attack-overkill" : "attack", target);
    }
}
// Hero Interrupt: when you use one of your hero's basic powers (THW, ATK or DEF), change to Giant form and get +2 to that
// power for this use (it boosts the stat being used: ruling, Oct 2022).
[Card("13005")]
internal sealed class RapidGrowth : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.Player.Form == Form.Hero && (w.Kind == WindowKind.BasicPower || w.Kind == WindowKind.HeroDefending && s.Activation is { DefenderId: { } d } && d == s.Player.IdentityId);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (w.Kind == WindowKind.BasicPower) w.Amount += 2; else if (s.Activation is { } a) { if (a.Defense > 0) a.Defense += 2; a.DefenseBonus += 2; }
        Emit(s, "Interrupt", "Rapid Growth: +2 to that power.", id);
        var giant = e.Identity(s).SecondHeroFace;
        if (giant is not null && s.Cards[s.Player.IdentityId].DefinitionId != giant && GameEngine.CanChangeFormByEffect(s))
        {
            e.ChangeFace(s, giant, responses: false);
            s.Queue.Add(new(EffectKind.AfterWindow, s.Player.IdentityId, s.Player.IdentityId, Detail: nameof(WindowKind.FormChanged) + "|" + nameof(Form.Hero)));
        }
        return false;
    }
}
// Hero Action (attack): in Giant form, deal a total of 4 damage divided among enemies you choose. Hero Action (attack): in
// Tiny form, deal 5 damage to an enemy.
[Card("13006")]
internal sealed class WaspSting : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Size.Giant(e, s) || Size.Tiny(e, s);
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        if (Size.Giant(e, s)) e.Divide(s, id, 4, Sting.Each(e.EnemyTargets(s, true), EffectKind.Damage, id, "attack"), "Wasp Sting: divide 4 damage among enemies.");
        else e.QueueTarget(s, id, EffectKind.Damage, 5, "attack");
    }
}
// While you are in Giant form, you gain retaliate 1. While you are in Tiny form, your basic attacks gain piercing.
[Card("13008")]
internal sealed class RedRoomTraining : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        target == s.Player.IdentityId && s.Zones[Zone.Upgrades].Contains(source) && (keyword == Keyword.Retaliate && Size.Giant(e, s) || keyword == Keyword.Piercing && Size.Tiny(e, s)) ? 1 : 0;
}
// Wasp gains the Aerial trait. Interrupt: when you would take any amount of damage, if you are in Tiny form, exhaust
// Bio-Synthetic Wings → prevent 1 of that damage.
[Card("13009")]
internal sealed class BioSyntheticWings : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        target == s.Player.IdentityId && s.Zones[Zone.Upgrades].Contains(source) ? ["Aerial"] : [];
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.TargetId == s.Player.IdentityId && w.Amount > 0 && Size.Tiny(e, s) && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { Exhaust(s, id); w.Amount--; Emit(s, "Interrupt", "Bio-Synthetic Wings prevented 1 damage.", id); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Bio-Synthetic Wings: exhaust to prevent 1 damage.");
}
// While you are in Giant form, you get +1 THW. While you are in Tiny form, you get +1 ATK.
[Card("13010")]
internal sealed class WaspsHelmet : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target == s.Player.IdentityId && s.Zones[Zone.Upgrades].Contains(source) && (stat == Stat.Thwart && Size.Giant(e, s) || stat == Stat.Attack && Size.Tiny(e, s)) ? 1 : 0;
}

// Response: after you play Thor from your hand, deal 2 damage to the villain (3 if you paid with a [physical] resource).
[Card("13011")]
internal sealed class ThorWaspAlly : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        // Played from your hand only: not from The Bifrost (FFG ruling, July 6, 2022).
        if (!s.PlayingOutsideHand && e.EnemyTargets(s).Contains(s.Villain.CardId)) e.Prepend(s, new Effect(EffectKind.Damage, id, s.Villain.CardId, symbols.Contains("Physical") ? 3 : 2, Detail: "damage"));
    }
}
// Wasp gets +1 hit point for each pym counter on her. Interrupt: when Wasp enters play, place 1 pym counter on her (to a
// maximum of 3) for each [energy] resource you overpaid for her cost.
[Card("13012")]
internal sealed class WaspAlly2 : CardScript
{
    public override bool CanOverpay => true;
    const string Pym = "pym";
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => source == target && stat == Stat.HitPoints ? s.Cards[source].Counters.GetValueOrDefault(Pym) : 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var overpaid = Math.Max(0, symbols.Count - e.Cost(s, id));
        var counters = Math.Min(3, Math.Min(overpaid, symbols.Count(x => x is "Energy" or "Wild")));
        if (counters > 0) s.Cards[id].Counters[Pym] = counters;
        Emit(s, "Interrupt", $"Wasp enters play with {counters} pym counter(s).", id);
        if (counters == 0) e.DefeatCharacter(s, id);
    }
}
// Hero Action (attack): deal 6 damage to a minion. For each point of excess damage dealt, remove 1 threat from the main
// scheme (excess damage is dealt beyond the minion's remaining hit points: ruling, Jan 2026).
[Card("13013","16042")]
internal sealed class IntoTheFray : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true).Where(t => s.Zones[Zone.Minions].Contains(t)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id) || target is null) return;
        var remaining = e.HitPoints(s, target) - s.Cards[target].Damage;
        s.Queue.Add(new(EffectKind.Damage, id, target, 6, Detail: "attack"));
        s.Queue.Add(new(EffectKind.Chosen, id, target, e.ExcessDamage(s, 6 + s.Cards[id].Counters.GetValueOrDefault("event:damage"), remaining)));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Amount == 0 || !e.SchemeTargets(s, effect.SourceId).Contains(s.MainScheme.CardId)) return;
        e.Prepend(s, new Effect(EffectKind.RemoveThreat, effect.SourceId, s.MainScheme.CardId, effect.Amount));
    }
}
// Hero Response (attack): after you change form, deal 3 damage to an enemy (4 if you paid with a [physical] resource).
[Card("13014")]
internal sealed class SurpriseAttack : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.FormChanged && s.Player.Form == Form.Hero && (e.EnemyTargets(s, true).Count > 0 || s.Player.Status.Stunned > 0);
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w, List<string> symbols)
    {
        if (!Sting.Stunned(s, id)) e.QueueTarget(s, id, EffectKind.Damage, symbols.Contains("Physical") ? 4 : 3, "attack");
        return false;
    }
}
// Each ally you control gets +1 ATK.
[Card("13016")]
internal sealed class BootCamp : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && s.Zones[Zone.Supports].Contains(source) && s.Zones[Zone.Allies].Contains(target) && s.Cards[target].OwnerId == s.Cards[source].OwnerId ? 1 : 0;
}
// Hero Response (attack): after a minion engages you, discard Lie in Wait → deal 3 damage to that minion.
[Card("13017")]
internal sealed class LieInWait : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.MinionEntered && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && s.Zones[Zone.Minions].Contains(w.TargetId) && GameEngine.EngagedPlayer(s, w.TargetId) == s.Player;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id);
        if (!Sting.Stunned(s, id) && e.EnemyTargets(s, true).Contains(w.TargetId)) e.Prepend(s, new Effect(EffectKind.Damage, id, w.TargetId, 3, Detail: "attack"));
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Lie in Wait: discard it to deal 3 damage to that minion.");
}
// Response: after you play Ironheart from your hand, draw 1 card.
[Card("13018")]
internal sealed class Ironheart : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.Prepend(s, new Effect(EffectKind.Draw, id, Amount: 1));
}
// Response: after you play Spider-Man from your hand, choose THW or ATK; he gets +2 to it until the end of the phase.
[Card("13019")]
internal sealed class SpiderManChampion : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        e.Pause(s, id, "Spider-Man: +2 THW or +2 ATK until the end of the phase?", [("thw", "+2 THW", [new(EffectKind.Chosen, id, id, Detail: "thw")]), ("atk", "+2 ATK", [new(EffectKind.Chosen, id, id, Detail: "atk")])]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Zones[Zone.Allies].Contains(effect.SourceId)) return;
        s.LastingEffects.Add(new(LastingKind.StatModifier, effect.SourceId, 2, Expiry.EndOfPhase, effect.SourceId, effect.Detail == "thw" ? Stat.Thwart : Stat.Attack));
    }
}
// Double the resources this card generates when paying for a basic card.
[Card("13024", "46023")]
internal sealed class ThePowerInAllOfUs : CardScript
{
    public override (string Aspect, int Multiplier)? ResourceBonus => ("basic", 2);
}

// Play only if your identity has the Avenger trait. Hero Action (thwart): remove 2 threat from the main scheme, and X more
// (to a maximum of 3), where X is the villain's stage number.
[Card("13031")]
internal sealed class RunningInterference : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Size.Avenger(e, s) && (e.SchemeTargets(s, id).Contains(s.MainScheme.CardId) || s.Player.Status.Confused > 0);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Confused(s, id)) return;
        e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 2 + Math.Min(3, Size.VillainStage(e, s))));
    }
}
// Hero Action (attack): deal 3 damage to an enemy and exhaust any number of Avenger characters you control; 1 more damage
// for each character exhausted this way.
[Card("13032")]
internal sealed class AllForOne : CardScript
{
    const string Count = "all-for-one";
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    static List<string> Avengers(GameEngine e, GameState s) =>
        new[] { s.Player.IdentityId }.Concat(s.Zones[Zone.Allies]).Where(c => s.Cards[c].Ready && e.HasTrait(s, c, "Avenger")).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id) || target is null) return;
        s.Cards[id].Counters[Count] = 0; Ask(e, s, id, target);
    }
    static void Ask(GameEngine e, GameState s, string id, string target)
    {
        var options = Avengers(e, s).Select(c => (c, "Exhaust " + e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: target) })).ToList();
        options.Add(("done", $"Deal {3 + s.Cards[id].Counters.GetValueOrDefault(Count)} damage", [new(EffectKind.Chosen, id, target, Detail: "done")]));
        e.Pause(s, id, "All for One: exhaust Avenger characters you control for 1 more damage each.", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "done")
        {
            var amount = 3 + s.Cards[id].Counters.GetValueOrDefault(Count); s.Cards[id].Counters.Remove(Count);
            if (e.EnemyTargets(s, true).Contains(effect.TargetId!)) e.Prepend(s, new Effect(EffectKind.Damage, id, effect.TargetId, amount, Detail: "attack"));
            return;
        }
        if (effect.TargetId is { } c && s.Cards[c].Ready) { Exhaust(s, c); s.Cards[id].Counters[Count] = s.Cards[id].Counters.GetValueOrDefault(Count) + 1; }
        Ask(e, s, id, effect.Detail!);
    }
}
// Hero Response: after you change form, give your hero a tough status card.
[Card("13033", "32016")]
internal sealed class Perseverance : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.FormChanged && s.Player.Form == Form.Hero && e.CanGainTough(s, s.Player.IdentityId);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w) { e.GainTough(s, s.Player.IdentityId); Emit(s, "Status", "Perseverance: your hero is tough.", id); return false; }
}
// Hero Action: discard 1 stun or confuse status card from your hero.
[Card("13034","19021")]
internal sealed class AthleticConditioning : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Player.Status.Stunned > 0 || s.Player.Status.Confused > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Stunned > 0 && s.Player.Status.Confused > 0)
            e.Pause(s, id, "Athletic Conditioning: discard which status card?", [("stunned", "Stunned", [new(EffectKind.Chosen, id, Detail: "stunned")]), ("confused", "Confused", [new(EffectKind.Chosen, id, Detail: "confused")])]);
        else Remove(s, id, s.Player.Status.Stunned > 0 ? "stunned" : "confused");
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Remove(s, effect.SourceId, effect.Detail!);
    static void Remove(GameState s, string id, string status)
    {
        if (status == "stunned") s.Player.Status.Stunned = Math.Max(0, s.Player.Status.Stunned - 1); else s.Player.Status.Confused = Math.Max(0, s.Player.Status.Confused - 1);
        Emit(s, "Status", $"Athletic Conditioning: {status} discarded.", id);
    }
}
