using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Nova;

// The Nova pack's aspect and basic cards (C13.1): its Aggression precon cards, Champion allies, Everyday Hero, and one card
// each for Justice and Protection. Chase Them Down and The Power of Aggression are reprints (their originals' scripts).

// The Locust (Fernanda Rodriguez). Play only if your identity has the Champion trait. Hero Response: after The Locust enters
// play, add 1 Aggression event from your discard pile to your hand.
[Card("28010")]
internal sealed class TheLocust : CardScript
{
    static List<string> Events(GameEngine e, GameState s) => s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s, c) is { Type: "event", Aspect: "aggression" }).ToList();
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.HasTrait(s, s.Player.IdentityId, "Champion");
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.Allies].Contains(id) && s.Player.Form == Form.Hero && Events(e, s).Count > 0)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id, Detail: "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "choose" && Events(e, s) is { Count: > 0 } events)
            e.Pause(s, id, "The Locust: add an Aggression event from your discard pile to your hand.", events.DistinctBy(c => s.Cards[c].DefinitionId)
                .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "take") })).ToList());
        else if (effect.Detail == "take" && s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!))
        { Move(s, effect.TargetId!, Zone.Hand); Emit(s, "ReturnCard", $"The Locust adds {e.Definition(s, effect.TargetId!).Name} to your hand.", id, effect.TargetId); }
    }
    public override CardPresentation Presentation => new(OfferDescription: "Add an Aggression event from your discard pile to your hand.");
}
// Pitchback. Play only if your identity has the Aerial trait. Hero Response (attack): after your hero attacks, deal 4 damage to
// an enemy (after the whole attack has resolved, whatever it damaged: FFG rulings, September 2022 and June 2025).
[Card("28012")]
internal sealed class Pitchback : CardScript
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && s.Player.Form == Form.Hero && e.HasTrait(s, s.Player.IdentityId, "Aerial") && e.EnemyTargets(s, true).Count > 0;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (!Sting.Stunned(s, id)) e.QueueTarget(s, id, EffectKind.Damage, 4, "attack");
        return false;
    }
}
// No Quarter. Requirement ([physical]). Hero Action (attack): deal 4 damage to an enemy. For each point of excess damage dealt
// to it by this attack, discard the top card of your deck and add each Aggression card discarded this way to your hand.
// Excess damage is dealt beyond the enemy's remaining hit points, even if it does not take it (FFG ruling, January 26, 2026).
[Card("28013")]
internal sealed class NoQuarter : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    static int Remaining(GameEngine e, GameState s, string target) => GameEngine.VillainOf(s, target) is { } villain ? villain.Health : e.HitPoints(s, target) - s.Cards[target].Damage;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        if (target is null) { e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "choose")); return; }
        Hit(e, s, id, target);
    }
    static void Hit(GameEngine e, GameState s, string id, string target)
    {
        var amount = 4 + s.Cards[id].Counters.GetValueOrDefault("event:damage");
        e.Prepend(s, new Effect(EffectKind.Damage, id, target, 4, Detail: "attack"), new Effect(EffectKind.Chosen, id, target, e.ExcessDamage(s, amount, Remaining(e, s, target)), Detail: "excess"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "choose")
            e.Pause(s, id, "No Quarter: choose an enemy.", PlayTargets(e, s, id).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, Detail: "hit") })).ToList());
        else if (effect.Detail == "hit" && e.EnemyTargets(s, true).Contains(effect.TargetId!)) Hit(e, s, id, effect.TargetId!);
        else if (effect.Detail == "excess" && effect.Amount > 0)
        {
            var discarded = e.DiscardTopOfDeck(s, effect.Amount);
            var aggression = discarded.Where(c => s.Zones[Zone.PlayerDiscard].Contains(c) && e.Definition(s, c).Aspect == "aggression").ToList();
            foreach (var c in aggression) Move(s, c, Zone.Hand);
            Emit(s, "Discard", $"No Quarter: {discarded.Count} card(s) discarded, {aggression.Count} Aggression card(s) added to your hand.", id);
        }
    }
}
// One by One. Hero Action (attack): deal 2 damage to an enemy. If this attack defeats that enemy, deal 2 damage to an enemy (a
// second instance of the same attack).
[Card("28014","54015")]
internal sealed class OneByOne : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        if (target is null) { e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "choose")); return; }
        Hit(e, s, id, target);
    }
    // A defeated enemy has left the targets, or the villain moved to its next stage (the face it had is kept in the detail).
    const string Defeated = "defeated:";
    static void Hit(GameEngine e, GameState s, string id, string target) =>
        e.Prepend(s, new Effect(EffectKind.Damage, id, target, 2, Detail: "attack"), new Effect(EffectKind.Chosen, id, target, Detail: Defeated + s.Cards[target].DefinitionId));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail?.StartsWith(Defeated, StringComparison.Ordinal) == true)
        {
            var target = effect.TargetId!;
            if (e.EnemyTargets(s, true).Contains(target) && s.Cards[target].DefinitionId == effect.Detail[Defeated.Length..]) return;
            if (e.EnemyTargets(s, true).Count > 0) e.QueueTarget(s, id, EffectKind.Damage, 2, "attack");
            return;
        }
        switch (effect.Detail)
        {
            case "choose":
                e.Pause(s, id, "One by One: choose an enemy.", PlayTargets(e, s, id).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, Detail: "hit") })).ToList());
                break;
            case "hit" when e.EnemyTargets(s, true).Contains(effect.TargetId!): Hit(e, s, id, effect.TargetId!); break;
        }
    }
}
// Fluid Motion. Hero Response: after you play an Attack event, exhaust this card → your hero gets +1 ATK until the end of the
// phase. (Max 1 per Attack event.)
[Card("28016")]
internal sealed class FluidMotion : CardScript
{
    static string Used(InterruptWindow w) => "fluid-motion:" + w.Id;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EventPlayed && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && s.Cards[id].Ready
        && e.HasTrait(s, w.SourceId, "Attack") && s.RoundUses.GetValueOrDefault(Used(w)) == 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id); UseLimit(s.RoundUses, Used(w));
        GameEngine.AddLastingEffect(s, new(LastingKind.StatModifier, id, 1, Expiry.EndOfPhase, s.Player.IdentityId, Stat.Attack));
        Emit(s, "Lasting", "Fluid Motion: your hero gets +1 ATK until the end of the phase.", id);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust Fluid Motion: your hero gets +1 ATK until the end of the phase.");
}
// Honed Technique. Requirement ([mental][mental]). Max 1 per player. Interrupt: when you play an Aggression Attack event, if
// you paid for it with a [mental] resource, increase the amount of damage that event deals by its printed cost (a wild
// declared as [mental] counts: FFG ruling, September 22, 2022).
[Card("28017")]
internal sealed class HonedTechnique : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EventPlaying && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id)
        && e.Definition(s, w.SourceId) is { Type: "event", Aspect: "aggression" } && e.HasTrait(s, w.SourceId, "Attack") && e.Definition(s, w.SourceId).Cost > 0
        && s.Queue.FirstOrDefault(q => q.Kind == EffectKind.ResolveEvent && q.SourceId == w.SourceId)?.Symbols is { } paid && SpiderManMiles.Spider.PaidWith(paid, "Mental")
        && s.RoundUses.GetValueOrDefault("honed-technique:" + w.Id) == 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        UseLimit(s.RoundUses, "honed-technique:" + w.Id);
        var cost = e.Definition(s, w.SourceId).Cost;
        s.Cards[w.SourceId].Counters["event:damage"] = s.Cards[w.SourceId].Counters.GetValueOrDefault("event:damage") + cost;
        Emit(s, "Increase", $"Honed Technique: {e.Definition(s, w.SourceId).Name} deals {cost} more damage.", id, w.SourceId, cost);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Increase that event's damage by its printed cost.");
}
// Moon Girl (Lunella Lafayette). Play only if your identity has the Champion or Genius trait. Response: after you play Moon
// Girl from your hand, draw 1 card for each [mental] resource used to pay for her (up to her cost: overpaid resources do not
// count, FFG ruling, June 9, 2022).
[Card("28018")]
internal sealed class MoonGirl : CardScript
{
    const string Paid = "internal:mental-paid";
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.HasTrait(s, s.Player.IdentityId, "Champion") || e.HasTrait(s, s.Player.IdentityId, "Genius");
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!s.PlayingOutsideHand) s.Cards[id].Counters[Paid] = Math.Min(e.Definition(s, id).Cost, symbols.Count(x => x is "Mental" or "Wild"));
    }
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AllyPlayed && w.SourceId == id && s.Cards[id].Counters.GetValueOrDefault(Paid) > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var draw = s.Cards[id].Counters.GetValueOrDefault(Paid); s.Cards[id].Counters.Remove(Paid);
        e.DrawCards(s, draw);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Draw 1 card for each mental resource paid for Moon Girl.");
}
// Everyday Hero. While your identity has the Civilian trait, this card can be spent for any player and gains: "Response:
// after you spend this card for a player, heal 1 damage from that player's identity."
[Card("28019")]
internal sealed class EverydayHero : CardScript
{
    static bool Civilian(GameEngine e, GameState s) => e.HasTrait(s, s.Player.IdentityId, "Civilian");
    public override bool SpentForAnyPlayer(GameEngine e, GameState s, string id) => Civilian(e, s);
    public override void OnSpent(GameEngine e, GameState s, string id, string payingFor)
    {
        if (!Civilian(e, s) || !s.Cards.TryGetValue(payingFor, out var paid)) return;
        var player = s.Players.FindIndex(p => p.Id == (paid.ControllerId ?? paid.OwnerId) || p.IdentityId == payingFor);
        if (player < 0 || s.Players[player].Health >= s.Players[player].MaxHealth) return;
        e.Prepend(s, [.. GameEngine.AsCharacterPlayerOf(s, player, new Effect(EffectKind.Heal, id, s.Players[player].IdentityId, 1))]);
    }
}
// Champions Mobile Bunker. Hero Action: exhaust Champions Mobile Bunker → choose an identity with the Champion trait. The player
// who controls that identity may draw 2 cards, then discard 2 cards from their hand.
[Card("28020")]
internal sealed class ChampionsMobileBunker : CardScript
{
    static List<int> Champions(GameEngine e, GameState s) =>
        GameEngine.PlayerOrder(s).Select(p => s.Players.IndexOf(p)).Where(p => AsPlayer(s, p, () => e.HasTrait(s, s.Player.IdentityId, "Champion"))).ToList();
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready && Champions(e, s).Count > 0;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "A Champion's player may draw 2, then discard 2";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var champions = Champions(e, s);
        var offer = new Effect(EffectKind.Chosen, id, Detail: "offer");
        if (champions.Count == 1) { e.Prepend(s, [.. GameEngine.AsCharacterPlayerOf(s, champions[0], offer)]); return; }
        e.Pause(s, id, "Champions Mobile Bunker: choose an identity with the Champion trait.", champions.Select(p => ("player:" + (p + 1), e.DisplayName(s, s.Players[p].IdentityId), GameEngine.AsCharacterPlayerOf(s, p, offer))).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "offer":
                e.Pause(s, id, "Champions Mobile Bunker: draw 2 cards, then discard 2?", [("draw", "Draw 2, then discard 2", [new(EffectKind.Chosen, id, Detail: "draw")]), ("pass", "Do not draw", [])]);
                break;
            case "draw":
                e.DrawCards(s, 2);
                e.Prepend(s, new Effect(EffectKind.Chosen, id, Amount: 2, Detail: "discard"));
                break;
            case "discard" when effect.Amount > 0 && s.Zones[Zone.Hand].Count > 0:
                e.Pause(s, id, $"Champions Mobile Bunker: discard {effect.Amount} card(s) from your hand.", s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name,
                    new List<Effect> { new(EffectKind.DiscardFromHand, id, c), new(EffectKind.Chosen, id, Amount: effect.Amount - 1, Detail: "discard") })).ToList());
                break;
        }
    }
}
// Yaw and Roll. Play only if your identity has the Aerial trait. Hero Response (thwart): after your hero thwarts, remove 3
// threat from a scheme.
[Card("28026")]
internal sealed class YawAndRoll : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroThwartResolved && s.Player.Form == Form.Hero && e.HasTrait(s, s.Player.IdentityId, "Aerial");
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (!Sting.Confused(s, id)) e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 3, Detail: "scheme"));
        return false;
    }
}
// Height Advantage. While your identity has the Aerial trait, reduce the amount of damage you take from each enemy attack by 1.
// Forced Interrupt: when your turn begins, discard this card.
[Card("28027")]
internal sealed class HeightAdvantage : CardScript
{
    public override int FriendlyAttackDamageReduction(GameEngine e, GameState s, string id, string target) =>
        s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && target == s.Player.IdentityId && e.HasTrait(s, target, "Aerial") ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.PlayerTurnBegan && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id))
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => { if (s.Zones[Zone.Upgrades].Contains(id)) { e.Discard(s, id); Emit(s, "Discard", "Height Advantage is discarded as your turn begins.", id); } });
    }
}
