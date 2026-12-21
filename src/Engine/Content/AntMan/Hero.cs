using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AntMan;

// Ant-Man (Cycle 2, C7.3). A three-sided identity: Scott Lang, Tiny Ant-Man (12001a) and Giant Ant-Man (12001c). He
// changes from any form to any other; a card that changes his form does not use the turn's change (rulesheet).
internal static class Size
{
    public const string ArmyOfAnts = "12007";
    public static bool Is(GameEngine e, GameState s, string trait) => s.Player.Form == Form.Hero && e.Definition(s, s.Player.IdentityId).Traits.Contains(trait);
    public static bool Giant(GameEngine e, GameState s) => Is(e, s, "Giant");
    public static bool Tiny(GameEngine e, GameState s) => Is(e, s, "Tiny");
    public static bool Avenger(GameEngine e, GameState s) => e.HasTrait(s, s.Player.IdentityId, "Avenger");
    // The villain's stage number: its numeral, none without one (FFG ruling 11).
    public static int VillainStage(GameEngine e, GameState s) => e.Definition(s, s.Villain.CardId).Stage switch { "I" or "1" => 1, "II" or "2" => 2, "III" or "3" => 3, _ => 0 };
    // Changed to this form: the after window of a change to hero form (either hero face) or to alter-ego form.
    public static bool ChangedTo(InterruptWindow w, Form form) => w.Kind == WindowKind.FormChanged && w.Detail == form.ToString();
    // Change to the other hero form, then (once the rest of the ability resolves) open the form-change responses.
    public static void Resize(GameEngine e, GameState s, string id, params Effect[] then)
    {
        if (!e.ChangeToOtherHeroForm(s, responses: false)) return;
        s.Queue.AddRange(then);
        s.Queue.Add(new(EffectKind.AfterWindow, s.Player.IdentityId, s.Player.IdentityId, Detail: nameof(WindowKind.FormChanged) + "|" + nameof(Form.Hero)));
    }
}

// Ant-Man (Tiny). "Puny Pest" — Response: after you change to this form, remove 1 threat from a scheme.
[Card("12001a")]
internal sealed class AntManTiny : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => Size.ChangedTo(w, Form.Hero) && e.SchemeTargets(s).Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 1, Detail: "scheme")); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Puny Pest: remove 1 threat from a scheme.");
}
// Ant-Man (Giant). "Giant Nuisance" — Response: after you change to this form, deal 1 damage to an enemy.
[Card("12001c")]
internal sealed class AntManGiant : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => Size.ChangedTo(w, Form.Hero) && e.EnemyTargets(s).Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 1, Detail: "damage")); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Giant Nuisance: deal 1 damage to an enemy.");
}
// Scott Lang. "Time to Unwind" — Response: after you change to this form, heal 1 damage from Scott Lang.
[Card("12001b")]
internal sealed class ScottLang : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => Size.ChangedTo(w, Form.AlterEgo) && s.Player.Health < s.Player.MaxHealth;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { e.Heal(s, s.Player.IdentityId, 1); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Time to Unwind: heal 1 damage from Scott Lang.");
}

// Hero Response: after Wasp enters play, deal 2 damage to an enemy if you are in Giant form, or remove 2 threat from a
// scheme if you are in Tiny form.
[Card("12002")]
internal sealed class WaspAlly : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Size.Giant(e, s) && e.EnemyTargets(s).Count > 0) e.QueueTarget(s, id, EffectKind.Damage, 2, "damage", optional: true);
        else if (Size.Tiny(e, s) && e.SchemeTargets(s).Count > 0) e.QueueTarget(s, id, EffectKind.RemoveThreat, 2, "scheme", optional: true);
    }
}
// Play only if you are in Giant hero form. Hero Action (attack): deal 1 damage to each minion. Deal 8 damage to an enemy.
[Card("12003")]
internal sealed class GiantStomp : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Size.Giant(e, s);
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return; }
        s.Queue.AddRange(s.Zones[Zone.Minions].Where(m => e.EnemyTargets(s, true).Contains(m)).Select(m => new Effect(EffectKind.Damage, id, m, 1, Detail: "attack")));
        e.QueueTarget(s, id, EffectKind.Damage, 8, "attack");
    }
}
// Play only if you are in Tiny hero form. Hero Action (thwart): remove 2 threat from a scheme, and 1 more for each Army of
// Ants support you control.
[Card("12004")]
internal sealed class HiveMind : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Size.Tiny(e, s);
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); return; }
        var ants = s.Zones[Zone.Supports].Count(c => s.Cards[c].DefinitionId == Size.ArmyOfAnts && Controls(s, c));
        e.QueueTarget(s, id, EffectKind.RemoveThreat, 2 + ants, "scheme", target);
    }
}
// Hero Action: change to your other hero form. Draw 1 card.
[Card("12005")]
internal sealed class Resize : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => GameEngine.CanChangeFormByEffect(s) && e.Identity(s).SecondHeroFace is not null;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => Size.Resize(e, s, id, new Effect(EffectKind.Draw, id, Amount: 1));
}
// Hero Response: after you spend this card, heal 2 damage from your hero if you are in Giant form, or draw 1 card if you
// are in Tiny form. It resolves right after the cost is paid (FFG ruling, June 2022).
[Card("12006", "13007")]
internal sealed class PymParticles : CardScript
{
    // Hero Response, so the player may decline it (RR Response): offered once the cost is paid.
    public override void OnSpent(GameEngine e, GameState s, string id, string payingFor)
    {
        if (Size.Giant(e, s) && s.Player.Health < s.Player.MaxHealth || Size.Tiny(e, s)) e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "offer"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var giant = Size.Giant(e, s);
        if (effect.Detail == "offer") { if (giant && s.Player.Health < s.Player.MaxHealth || Size.Tiny(e, s)) e.Pause(s, id, "Pym Particles: " + (giant ? "heal 2 damage?" : "draw 1 card?"), [("use", giant ? "Heal 2 damage" : "Draw 1 card", [effect with { Detail = "use" }])], true); }
        else if (giant) { e.Heal(s, s.Player.IdentityId, 2); Emit(s, "Response", "Pym Particles: healed 2 damage.", id); }
        else if (Size.Tiny(e, s)) { e.DrawCards(s, 1); Emit(s, "Response", "Pym Particles: drew 1 card.", id); }
    }
}
// Hero Action: if you are in Tiny hero form, exhaust Army of Ants → deal 1 damage to an enemy.
[Card("12007")]
internal sealed class ArmyOfAnts : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => Size.Tiny(e, s) && s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id) && e.EnemyTargets(s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) => e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 1, Detail: "damage"));
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Deal 1 damage to an enemy";
}
// Hero Response: after you change to Giant form, heal 2 damage from your hero. Hero Response: after you change to Tiny
// form, draw 1 card.
[Card("12008")]
internal sealed class AntMansHelmet : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => Size.ChangedTo(w, Form.Hero) && s.Zones[Zone.Upgrades].Contains(id)
        && (Size.Giant(e, s) && s.Player.Health < s.Player.MaxHealth || Size.Tiny(e, s));
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (Size.Giant(e, s)) e.Heal(s, s.Player.IdentityId, 2); else e.DrawCards(s, 1);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Ant-Man's Helmet: heal 2 (Giant) or draw 1 card (Tiny).");
}
// Hero Response: after you change to Giant form, you get +1 ATK until the end of this turn.
[Card("12009")]
internal sealed class GiantStrength : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => Size.ChangedTo(w, Form.Hero) && Size.Giant(e, s) && s.Zones[Zone.Upgrades].Contains(id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        s.LastingEffects.Add(new(LastingKind.StatModifier, id, 1, Expiry.EndOfTurn, s.Player.IdentityId, Stat.Attack));
        Emit(s, "Response", "Giant Strength: +1 ATK until the end of the turn.", id); return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Giant Strength: +1 ATK until the end of the turn.");
}
// Hero Action: if you are in Giant form, exhaust Wrist Gauntlets and spend [physical][physical] → stun an enemy.
// Hero Action: if you are in Tiny form, exhaust Wrist Gauntlets and spend [energy][energy] → confuse an enemy.
[Card("12010")]
internal sealed class WristGauntlets : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => (Size.Giant(e, s) || Size.Tiny(e, s)) && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && e.CanAfford(s, id, 2);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override string? AbilityRequiredSymbolFor(GameEngine e, GameState s, string id) => Size.Giant(e, s) ? "Physical" : "Energy";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && (Size.Giant(e, s) || Size.Tiny(e, s));
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        Exhaust(s, id);
        var stun = Size.Giant(e, s);
        var targets = e.EnemyTargets(s);
        if (targets.Count == 0) return;
        e.Pause(s, id, $"Wrist Gauntlets: {(stun ? "stun" : "confuse")} an enemy.", targets.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, Detail: stun ? "stun" : "confuse") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var target = effect.TargetId!; if (!e.EnemyTargets(s).Contains(target)) return;
        var status = e.EnemyStatus(s, target);
        if (effect.Detail == "stun") status.Stunned = 1; else status.Confused = 1;
        Emit(s, "Status", $"Wrist Gauntlets: {e.TargetName(s, target)} is {(effect.Detail == "stun" ? "stunned" : "confused")}.", effect.SourceId, target);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Stun (Giant) or confuse (Tiny) an enemy";
}

// Ant-Man gets +1 hit point for each pym counter on him. Interrupt: when Ant-Man enters play, place 1 pym counter on him
// (to a maximum of 4) for each resource you overpaid for his cost. A cost reduction does not add counters (FFG ruling 158).
[Card("12011")]
internal sealed class AntManAlly : CardScript
{
    public override bool CanOverpay => true;
    const string Pym = "pym";
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => source == target && stat == Stat.HitPoints ? s.Cards[source].Counters.GetValueOrDefault(Pym) : 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var counters = Math.Min(4, Math.Max(0, symbols.Count - e.Cost(s, id)));
        if (counters > 0) s.Cards[id].Counters[Pym] = counters;
        Emit(s, "Interrupt", $"Ant-Man enters play with {counters} pym counter(s).", id);
        // With no counter he has no hit points and is defeated.
        if (counters == 0) e.DefeatCharacter(s, id);
    }
}
// Giant-Man gets +2 ATK while he has 3 or more remaining hit points.
[Card("12012")]
internal sealed class GiantMan : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat == Stat.Attack && s.Zones[Zone.Allies].Contains(source) && e.HitPoints(s, source) - s.Cards[source].Damage >= 3 ? 2 : 0;
}
// Ronin gets +1 THW and +1 ATK while an upgrade is attached to them.
[Card("12013")]
internal sealed class Ronin : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat is Stat.Thwart or Stat.Attack && s.Zones[Zone.Upgrades].Any(u => s.Cards[u].AttachedTo == source) ? 1 : 0;
}
// Play only if your identity has the Avenger trait. Stinger does not count against your ally limit.
[Card("12014")]
internal sealed class Stinger : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Size.Avenger(e, s);
    public override bool IgnoresAllyLimit => true;
}
// Hero Action: discard cards from the top of your deck until you discard an Avenger ally; add that ally to your hand.
[Card("12015")]
internal sealed class CallForAid : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        // The search ends when the deck runs out (the reshuffle follows as usual).
        while (s.Zones[Zone.PlayerDeck].FirstOrDefault() is { } top)
        {
            Move(s, top, Zone.PlayerDiscard);
            var d = e.Definition(s, top);
            if (d.Type == "ally" && d.Traits.Contains("Avenger")) { Move(s, top, Zone.Hand); Emit(s, "Search", $"Call for Aid: {d.Name} added to your hand.", top); return; }
            Emit(s, "Discard", "Call for Aid discarded " + d.Name + ".", top);
        }
        Emit(s, "Search", "Call for Aid found no Avenger ally.", id);
    }
}
// Hero Response: after you change form, your hero gets +1 THW, +1 ATK and +1 DEF until the end of the round.
[Card("12016","21017")]
internal sealed class Moxie : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.FormChanged && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        foreach (var stat in new[] { Stat.Thwart, Stat.Attack, Stat.Defense }) s.LastingEffects.Add(new(LastingKind.StatModifier, id, 1, Expiry.EndOfRound, s.Player.IdentityId, stat));
        Emit(s, "Response", "Moxie: +1 THW, +1 ATK and +1 DEF until the end of the round.", id); return false;
    }
}
// Attach to an Avenger ally. Max 1 per ally. Response: after the attached ally attacks or thwarts, deal 1 damage to an enemy.
[Card("12017")]
internal sealed class PowerGloves : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        e.AllyUpgradeTargets(s,id).Where(a => GameEngine.OfCharacter(s,a,()=>e.HasTrait(s,a,"Avenger"))).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (!s.Zones[Zone.Upgrades].Contains(id) || s.Cards[id].AttachedTo is not { } ally || ev.SourceId != ally) yield break;
        if (ev.Kind == EventKind.AttackResolved && !ev.ByIdentity || ev.Kind == EventKind.AllyThwarted)
            yield return new(id, AbilityType.Response, Offer: ("Power Gloves: deal 1 damage to an enemy?", "damage", "Deal 1 damage"), Effects: [new(EffectKind.Target, id, Amount: 1, Detail: "damage")]);
    }
}
// Attach to an ally. Max 1 per ally. The attached ally gets +2 hit points.
[Card("12018")]
internal sealed class ReinforcedSuit : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        e.AllyUpgradeTargets(s,id).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => s.Cards[source].AttachedTo == target && stat == Stat.HitPoints ? 2 : 0;
}
// Team-Up (Ant-Man and Wasp). Hero Action: change to your other hero form. Ready your hero.
[Card("12020", "13020")]
internal sealed class SwarmTactics : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && GameEngine.CanChangeFormByEffect(s) && e.Identity(s).SecondHeroFace is not null;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => Size.Resize(e, s, id, new Effect(EffectKind.ReadyHero, id));
}
// Hero Action: exhaust Team-Building Exercise → play a card from your hand that shares a trait with your hero, reducing
// its resource cost by 1.
[Card("12024", "30022", "46021")]
internal sealed class TeamBuildingExercise : CardScript
{
    static IEnumerable<string> Eligible(GameEngine e, GameState s) => e.PlayFromHandCandidates(s).Where(c =>
        e.Definition(s, c).Type != "resource" && e.Traits(s, c).Intersect(e.Traits(s, s.Player.IdentityId)).Any()
        && (e.CanPlay(s, c, out var why) || why == "Insufficient available resources." && e.CanAfford(s, c, Math.Max(0, e.Cost(s, c) - 1)))
        && !(GameEngine.Script(s, c).RequiresPlayTarget && e.PlayTargets(s, c).Count != 1));
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id) && Eligible(e, s).Any();
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Team-Building Exercise: play a card that shares a trait with your hero (1 less).", Eligible(e, s).Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var card = effect.TargetId!; if (!e.PlayFromHandCandidates(s).Contains(card)) return;
        e.OpenPayment(s, card, 1);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Play a card sharing a trait with your hero, 1 less";
}

// Hero Response: after you attack and defeat an enemy, heal 1 damage from your hero for each point of excess damage dealt
// to that enemy by that attack (overkill included: Boggs).
[Card("12030","43017")]
internal sealed class MomentOfTriumph : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && w.Defeated && w.Amount > 0 && s.Player.Form == Form.Hero && s.Player.Health < s.Player.MaxHealth;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w) { e.Heal(s, s.Player.IdentityId, w.Amount); return false; }
}
// Hero Response (thwart): after you change form, remove 3 threat from a scheme (4 if you paid with a [mental] resource).
[Card("12031")]
internal sealed class LayDownTheLaw : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.FormChanged && s.Player.Form == Form.Hero && (e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w, List<string> symbols)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); return false; }
        e.QueueTarget(s, id, EffectKind.RemoveThreat, symbols.Contains("Mental") ? 4 : 3, "scheme");
        return false;
    }
}
// Play only if your identity has the Avenger trait. Hero Action: give up to X friendly characters a tough status card (to a
// maximum of 3 characters), where X is the villain's stage number (none without a numeral: FFG ruling 11).
[Card("12032")]
internal sealed class MusterCourage : CardScript
{
    // Every player's characters (RR "Friendly"; Q2 LC-80).
    static List<string> Friendly(GameEngine e, GameState s) => GameEngine.FriendlyCharacters(s).Where(c => e.CanGainTough(s, c)).ToList();
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && Size.Avenger(e, s);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var x = Math.Min(3, Size.VillainStage(e, s)); var friendly = Friendly(e, s);
        if (x == 0 || friendly.Count == 0) { Emit(s, "Fizzle", "Muster Courage: no character is given a tough status card.", id); return; }
        e.PauseMulti(s, id, $"Muster Courage: give up to {x} friendly character(s) a tough status card.", friendly.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList(), 0, Math.Min(x, friendly.Count));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is not { } c) return;
        if (GameEngine.CharacterPlayer(s, c) >= 0) e.GainTough(s, c);
        Emit(s, "Status", $"Muster Courage: {e.TargetName(s, c)} is tough.", effect.SourceId, c);
    }
}
// Action: you get +1 hand size until the end of the phase.
[Card("12033", "56053")]
internal sealed class AssessTheSituation : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        s.LastingEffects.Add(new(LastingKind.StatModifier, id, 1, Expiry.EndOfPhase, s.Player.IdentityId, Stat.HandSize));
        Emit(s, "Action", "Assess the Situation: +1 hand size until the end of the phase.", id);
    }
}
