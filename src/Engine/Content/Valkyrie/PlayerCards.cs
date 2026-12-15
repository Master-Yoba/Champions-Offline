using MarvelChampions.Local.Engine.Content.CoreSet;
using MarvelChampions.Local.Engine.Content.Wasp;
using MarvelChampions.Local.Engine.Content.WarMachine;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Valkyrie;

// The Valkyrie pack's aspect and basic cards (MC25). Reprints share their original's script: Angela, Hall of Heroes,
// Combat Training, Audacity and The Power of Aggression.

// Thor (Odinson). Toughness. Interrupt: when Thor attacks a minion engaged with a player, spend an [energy] resource →
// resolve this attack against each minion engaged with that player (in the order of your choice). Local limit: the
// attacked minion is first; the others follow in the order chosen, after his consequential damage.
[Card("25013")]
internal sealed class ThorOdinson : CardScript
{
    static List<string> Others(GameState s, string target) =>
        GameEngine.EngagedPlayer(s, target) is { } player ? s.Zones[Zone.Minions].Where(m => m != target && GameEngine.EngagedPlayer(s, m) == player).ToList() : [];
    public override int WindowAbilityCost => 1;
    public override string? WindowAbilityRequiredSymbol => "Energy";
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AllyAttacking && w.SourceId == id && s.Zones[Zone.Minions].Contains(w.TargetId) && Others(s, w.TargetId).Count > 0 && e.CanPaySymbol(s, "Energy", id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var detail = w.Overkill || e.HasKeyword(s, id, Keyword.Overkill) ? "ally-attack-overkill" : "ally-attack";
        w.After.Insert(0, new(EffectKind.Chosen, id, Amount: w.Amount, Detail: detail, Cards: Others(s, w.TargetId)));
        Emit(s, "Interrupt", "Thor: this attack resolves against each minion engaged with that player.", id);
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var left = (effect.Cards ?? []).Where(m => e.EnemyTargets(s).Contains(m)).ToList();
        List<Effect> Hit(string m) => [new(EffectKind.Damage, effect.SourceId, m, effect.Amount, Detail: effect.Detail), effect with { Cards = left.Where(x => x != m).ToList() }];
        if (left.Count == 1) e.Prepend(s, [.. Hit(left[0])]);
        else if (left.Count > 1) e.Pause(s, effect.SourceId, "Thor: choose the next minion this attack resolves against.", left.Select(m => (m, e.TargetName(s, m), Hit(m))).ToList());
    }
    public override CardPresentation Presentation => new(OfferDescription: "Spend an [energy] resource: Thor's attack resolves against each minion engaged with that player.");
}
// Throg. Response: after Throg enters play, give him a tough status card if you are engaged with a minion. (Local
// convenience: no downside, so it resolves without asking.)
[Card("25014")]
internal sealed class Throg : CardScript
{
    static bool Engaged(GameState s) => s.Zones[Zone.Minions].Any(m => GameEngine.EngagedPlayer(s, m) == s.Player);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.Allies].Contains(id) && Engaged(s))
            yield return new(id, AbilityType.Response, Offer: ("Throg: gain a tough status card?", "tough", "Gain tough"), Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Zones[Zone.Allies].Contains(effect.SourceId) || !Engaged(s)) return;
        s.Cards[effect.SourceId].Status.Tough = 1; Emit(s, "Status", "Throg gains a tough status card.", effect.SourceId);
    }
}
// Quick Strike. Hero Action (attack): deal damage to an enemy equal to your ATK (read for that enemy: Dragonfang).
[Card("25018")]
internal sealed class QuickStrike() : AttackEvent(0)
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        if (target is not null) { Strike(e, s, id, target); return; }
        e.Pause(s, id, "Quick Strike: choose an enemy.", PlayTargets(e, s, id).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Strike(e, s, effect.SourceId, effect.TargetId!);
    static void Strike(GameEngine e, GameState s, string id, string target)
    {
        if (e.EnemyTargets(s, true).Contains(target)) e.Prepend(s, new Effect(EffectKind.Damage, id, target, e.AttackValue(s, s.Player.IdentityId, target), Detail: "attack"));
    }
}
// Smash the Problem. Hero Action (thwart): exhaust your hero → remove threat from a scheme equal to your hero's ATK.
[Card("25019")]
internal sealed class SmashTheProblem : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Cards[s.Player.IdentityId].Ready && (e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var x = e.Value(s, s.Player.IdentityId, Stat.Attack);
        Exhaust(s, s.Player.IdentityId);
        if (!Sting.Confused(s, id)) e.QueueTarget(s, id, EffectKind.RemoveThreat, x, "scheme");
    }
}
// The Best Defense…. Hero Interrupt (defense): when your hero defends against an attack, use its ATK instead of its DEF for
// this attack.
[Card("25020")]
internal sealed class TheBestDefense : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.HeroDefending && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (s.Activation is { } a) { a.Defense = e.Value(s, s.Player.IdentityId, Stat.Attack); Emit(s, "Defend", $"The Best Defense…: your hero defends with its ATK ({a.Defense}).", id); }
        return false;
    }
}
// The Bifrost. Play only if your identity has the Asgard trait. Action: exhaust The Bifrost → search your deck for an Asgard
// ally and play it (paying its cost). Shuffle your deck. The ally is played, but not from your hand (FFG ruling, July 6,
// 2022); it waits beneath The Bifrost while it is paid for, and a cancelled payment returns it to the deck.
[Card("25023")]
internal sealed class TheBifrost : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.HasTrait(s, s.Player.IdentityId, "Asgard");
    List<string> Allies(GameEngine e, GameState s) => s.Zones[Zone.PlayerDeck].Where(c => e.Definition(s, c).Type == "ally" && e.HasTrait(s, c, "Asgard")
        && !(e.Definition(s, c).Unique && e.UniqueInPlay(s, c)) && !e.PlayPrevented(s, c) && e.CanAfford(s, c, e.Cost(s, c))).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Supports].Contains(id) && s.Cards[id].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var allies = Allies(e, s);
        if (allies.Count == 0) { Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Search", "The Bifrost found no Asgard ally to play.", id); return; }
        e.Pause(s, id, "The Bifrost: choose an Asgard ally to play.", allies.Select(c => (c, $"{e.Definition(s, c).Name} (cost {e.Cost(s, c)})", new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var ally = effect.TargetId!;
        if (!s.Zones[Zone.PlayerDeck].Contains(ally)) return;
        Move(s, ally, Zone.Captured); s.Cards[ally].AttachedTo = effect.SourceId;
        Shuffle(s, Zone.PlayerDeck, e.Rng);
        e.OpenPayment(s, ally, 0);
    }
    public override bool PlaysAttachedCard(GameEngine e, GameState s, string holder, string card) => s.Payment is { Ability: false } p && p.CardId == card;
    public override void PaymentCancelled(GameEngine e, GameState s, string holder, string card)
    {
        s.Cards[card].AttachedTo = null; Move(s, card, Zone.PlayerDeck); Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Search", "The Bifrost: the ally returns to your deck.", holder);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Search your deck for an Asgard ally and play it";
}
// Godlike Stamina. Play only if your identity has the Asgard trait. Action: heal 2 damage from your identity. You may discard
// a status card from your identity.
[Card("25024")]
internal sealed class GodlikeStamina : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.HasTrait(s, s.Player.IdentityId, "Asgard");
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (e.HealTargets(s).Contains(s.Player.IdentityId)) e.Heal(s, s.Player.IdentityId, 2);
        var status = s.Player.Status;
        var options = new List<(string, string, List<Effect>)>();
        if (status.Stunned > 0) options.Add(("stunned", "Discard your stunned status card", [new(EffectKind.Chosen, id, Detail: "stunned")]));
        if (status.Confused > 0) options.Add(("confused", "Discard your confused status card", [new(EffectKind.Chosen, id, Detail: "confused")]));
        if (status.Tough > 0) options.Add(("tough", "Discard your tough status card", [new(EffectKind.Chosen, id, Detail: "tough")]));
        if (options.Count > 0) e.Pause(s, id, "Godlike Stamina: you may discard a status card from your identity.", options, true);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var status = s.Player.Status;
        switch (effect.Detail) { case "stunned": status.Stunned = 0; break; case "confused": status.Confused = 0; break; case "tough": e.DiscardTough(s, s.Player.IdentityId); break; default: return; }
        Emit(s, "Status", $"Godlike Stamina: discarded the {effect.Detail} status card.", effect.SourceId);
    }
}
// Problem Solvers (Justice). Alliance. Hero Action (thwart): exhaust an Avenger character and a Guardian character → remove X
// threat from each scheme, where X is the combined THW of those characters.
[Card("25033")]
internal sealed class ProblemSolvers : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => AvengerAndGuardian.Any(e, s);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        AvengerAndGuardian.Choose(e, s, id, "Problem Solvers: exhaust an Avenger character and a Guardian character.");
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail != "pair") return;
        var x = AvengerAndGuardian.Thwart(e, s, effect.TargetId!) + AvengerAndGuardian.Thwart(e, s, effect.Cards![0]);
        AvengerAndGuardian.Exhaust(s, effect.TargetId!, effect.Cards[0]);
        if (Sting.Confused(s, id)) return;
        e.Prepend(s, e.SchemeTargets(s, id).Select(t => new Effect(EffectKind.RemoveThreat, id, t, x)).ToArray());
    }
}
// Leadership Training (Leadership). Uses (2 training counters). Alter-Ego Action: exhaust this card and remove 1 training
// counter → choose a Leadership event in your discard pile and shuffle it into your deck.
[Card("25034")] internal sealed class LeadershipTraining : Nebula.AspectTraining { protected override string Aspect => "leadership"; }
// Anticipation (Protection). Max 1 per player. Hero Interrupt: when you engage a minion, discard this card → ready your hero.
[Card("25035")]
internal sealed class Anticipation : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.MinionEngaging && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && s.Zones[Zone.Minions].Contains(w.TargetId)
        && GameEngine.EngagedPlayer(s, w.TargetId) == s.Player && !s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id); Ready(s, s.Player.IdentityId);
        Emit(s, "Ready", "Anticipation: your hero readies.", id); return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Discard Anticipation to ready your hero.");
}
// Cosmic Alliance (basic). Alliance. Hero Action: choose an Avenger character and a Guardian character → ready each of those
// characters.
[Card("25036")]
internal sealed class CosmicAlliance : CardScript
{
    static List<string> With(GameEngine e, GameState s, string trait) => GameEngine.FriendlyCharacters(s).Where(c => GameEngine.OfCharacter(s, c, () => e.HasTrait(s, c, trait))).ToList();
    static List<(string Avenger, string Guardian)> Pairs(GameEngine e, GameState s) =>
        With(e, s, "Avenger").SelectMany(a => With(e, s, "Guardian").Where(g => g != a).Select(g => (a, g))).ToList();
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Pairs(e, s).Count > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var pairs = Pairs(e, s);
        if (pairs.Count > 0) e.Pause(s, id, "Cosmic Alliance: choose an Avenger character and a Guardian character to ready.", pairs.Select(p => (p.Avenger + "+" + p.Guardian, e.TargetName(s, p.Avenger) + " and " + e.TargetName(s, p.Guardian),
            new List<Effect> { new(EffectKind.Chosen, id, p.Avenger, Cards: [p.Guardian]) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        foreach (var c in new[] { effect.TargetId!, effect.Cards![0] })
            GameEngine.OfCharacter(s, c, () => { if (CanReady(s, c)) Ready(s, c); return 0; });
        Emit(s, "Ready", "Cosmic Alliance readies " + e.TargetName(s, effect.TargetId!) + " and " + e.TargetName(s, effect.Cards[0]) + ".", effect.SourceId);
    }
}
// Energy, Genius and Strength (Max 1 per deck): printed resource values and deck limits are handled by the engine.
[Card("25025", "25026", "25027")] internal sealed class BasicResources : CardScript;
