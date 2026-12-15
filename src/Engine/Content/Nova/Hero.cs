using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Nova;

// Nova / Sam Alexander (C13.1). Supernova Helmet generates a [wild] resource and readies after Nova uses a basic power;
// Lightspeed Flight and Pot Shot count each [wild] twice while they are paid for.
internal static class Corps
{
    public const string Hero = "28001a", AlterEgo = "28001b", Helmet = "28009", Connection = "28007", Warbringer = "28023";
    public static string? HelmetInPlay(GameState s) => s.Zones[Zone.Upgrades].FirstOrDefault(c => s.Cards[c].DefinitionId == Helmet && Controls(s, c));
    // A card's printed [wild] resources: the icons in its corner, not what an ability generates (FFG ruling, January 11, 2026:
    // Supernova Helmet's [wild] is not a printed one).
    public static int PrintedWild(GameEngine e, GameState s, string card) => e.Definition(s, card).Resources.Where(r => r.Symbol == "Wild").Sum(r => r.Amount);
    public static IEnumerable<string> Controlled(GameState s) =>
        s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades]).Where(c => Controls(s, c));
    // Unleash Nova Force's lasting effect for this round, kept with its Max 1 per round.
    public static string Unleashed(GameState s) => "unleash-nova-force:" + s.Player.Id;
    // The source is Nova himself, or one of his player's events or upgrades: a defeat or cleared scheme "by Nova", not by an
    // ally or an encounter card's ability (FFG ruling, August 8, 2024).
    public static bool ByNova(GameEngine e, GameState s, string? source) => source is not null && s.Cards.ContainsKey(source)
        && (source == s.Player.IdentityId || s.Cards[source].OwnerId == s.Player.Id && e.Definition(s, source).Type is "event" or "upgrade");
}
// Nova. Response: after you use one of Nova's basic powers (thwart, attack or defense), ready Supernova Helmet: once the
// power's action has concluded (FFG ruling, October 21, 2022).
[Card(Corps.Hero)]
internal sealed class NovaHero : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPowerUsed && id == s.Player.IdentityId && s.Player.Form == Form.Hero
        && Corps.HelmetInPlay(s) is { } helmet && !s.Cards[helmet].Ready && CanReady(s, helmet);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (Corps.HelmetInPlay(s) is { } helmet) { Ready(s, helmet); Emit(s, "Ready", "Nova readies Supernova Helmet.", id, helmet); }
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Ready Supernova Helmet.");
    // Unleash Nova Force, until the end of the round: each time Nova defeats an enemy or removes the last threat from a
    // scheme, ready Nova and draw 1 card.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (id != s.Player.IdentityId || s.RoundUses.GetValueOrDefault(Corps.Unleashed(s)) == 0) yield break;
        var byNova = ev.Kind is EventKind.EnemyDefeated or EventKind.ThreatCleared && ev.ByIdentity && Corps.ByNova(e, s, ev.SourceId)
            || ev.Kind == EventKind.VillainStageDefeated && Corps.ByNova(e, s, ev.SourceId);
        if (byNova) yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "unleashed")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "unleashed") { base.HandleEffect(e, s, effect); return; }
        if (CanReady(s, s.Player.IdentityId)) Ready(s, s.Player.IdentityId);
        e.DrawCards(s, 1);
        Emit(s, "Ready", "Unleash Nova Force: Nova readies and draws 1 card.", effect.SourceId);
    }
}
// Sam Alexander. Alter-Ego Action: spend 1 resource of any type → search your deck and discard pile for Supernova Helmet and
// add it to your hand, or put it into play if you paid with a [wild] resource.
[Card(Corps.AlterEgo)]
internal sealed class SamAlexander : CardScript
{
    static string? Helmet(GameState s) => s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == Corps.Helmet);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => CanResolvePaidAbility(e, s, id) && Helmet(s) is not null && e.CanAfford(s, id, 1);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => id == s.Player.IdentityId && s.Player.Form == Form.AlterEgo;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id, List<string> symbols)
    {
        if (Helmet(s) is not { } helmet) return;
        var fromDeck = s.Zones[Zone.PlayerDeck].Contains(helmet);
        if (symbols.Contains("Wild"))
        {
            Move(s, helmet, Zone.Upgrades); s.Cards[helmet].Ready = true; s.Cards[helmet].AttachedTo = null; e.EntersPlay(s, helmet);
            Emit(s, "Upgrade", "Sam Alexander puts Supernova Helmet into play.", id, helmet);
        }
        else { Move(s, helmet, Zone.Hand); Emit(s, "Search", "Sam Alexander adds Supernova Helmet to his hand.", id, helmet); }
        if (fromDeck) Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Find Supernova Helmet (into play if paid with a wild resource)";
}
// Ms. Marvel (Kamala Khan). Hero Response: after you play an event, exhaust Ms. Marvel and deal 1 damage to her → return that
// event to your hand from your discard pile. Her damage counts as paid even when prevented (RR Cost; FFG ruling, January 26,
// 2026); an event removed from the game is not in the discard pile to return.
[Card("28002")]
internal sealed class MsMarvelKamala : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EventPlayed && s.Player.Form == Form.Hero && s.Zones[Zone.Allies].Contains(id) && Controls(s, id) && s.Cards[id].Ready
        && s.Zones[Zone.PlayerDiscard].Contains(w.SourceId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id);
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, id, 1), new Effect(EffectKind.Chosen, id, w.SourceId, Detail: "return"));
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "return" && s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!))
        { Move(s, effect.TargetId!, Zone.Hand); Emit(s, "ReturnCard", $"Ms. Marvel returns {e.Definition(s, effect.TargetId!).Name} to your hand.", effect.SourceId, effect.TargetId); }
    }
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust Ms. Marvel and deal 1 damage to her: return that event to your hand.");
}
// Forcefield Projection. Hero Interrupt: when a friendly character would take any amount of damage from an attack, prevent 3
// of that damage. If you paid for it with a [wild] resource, deal 3 damage to an enemy. A tough status card is discarded
// first, so there is nothing to prevent with one (RR FAQ).
[Card("28003")]
internal sealed class ForcefieldProjection : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && w.Amount > 0 && s.Player.Form == Form.Hero && GameEngine.CharacterStatus(s, w.TargetId).Tough == 0;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w, List<string> symbols)
    {
        var prevented = Math.Min(3, w.Amount); w.Amount -= prevented;
        Emit(s, "Prevent", $"Forcefield Projection prevents {prevented} damage.", id, w.TargetId, prevented);
        if (symbols.Contains("Wild") && e.EnemyTargets(s).Count > 0) e.QueueTarget(s, id, EffectKind.Damage, 3, "damage");
        return false;
    }
}
// Lightspeed Flight (thwart) and Pot Shot (attack): double the number of [wild] resources generated while paying for this
// card (each can be declared a different type: RR Wild Resource).
internal abstract class DoubledWild : CardScript
{
    public override int GeneratedResourceFactor(string symbol) => symbol == "Wild" ? 2 : 1;
}
// Lightspeed Flight. Hero Action (thwart): remove 3 threat from a scheme.
[Card("28004")]
internal sealed class LightspeedFlight : DoubledWild
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Confused(s, id)) return;
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 3, Detail: "scheme"));
    }
}
// Pot Shot. Hero Action (attack): deal 4 damage to an enemy.
[Card("28005")]
internal sealed class PotShot : DoubledWild
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        e.Prepend(s, target is null ? new Effect(EffectKind.Target, id, Amount: 4, Detail: "attack") : new Effect(EffectKind.Damage, id, target, 4, Detail: "attack"));
    }
}
// Unleash Nova Force. Max 1 per round. Hero Action: until the end of the round, each time Nova defeats an enemy or removes the
// last threat from a scheme, ready Nova and draw 1 card (Nova's hero face resolves it).
[Card("28006")]
internal sealed class UnleashNovaForce : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Corps.Unleashed(s)) == 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        UseLimit(s.RoundUses, Corps.Unleashed(s));
        Emit(s, "Lasting", "Unleash Nova Force: until the end of the round, each enemy Nova defeats and scheme he clears readies him and draws 1 card.", id);
    }
}
// Connection to the Worldmind. Does not count toward your hand size, checked after each card drawn (FFG rulings, July 2022
// and September 2023).
[Card(Corps.Connection)]
internal sealed class ConnectionToTheWorldmind : CardScript
{
    public override bool CountsTowardHandSize => false;
}
// Jesse Alexander. Alter-Ego Action: exhaust Jesse Alexander → shuffle 1 copy of Connection to the Worldmind from your
// discard pile into your deck. Draw 1 card (both after the exhaust: FFG ruling 110).
[Card("28008")]
internal sealed class JesseAlexander : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Shuffle a Connection to the Worldmind into your deck, draw 1";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Zones[Zone.PlayerDiscard].FirstOrDefault(c => s.Cards[c].DefinitionId == Corps.Connection) is { } connection)
        {
            Move(s, connection, Zone.PlayerDeck); Shuffle(s, Zone.PlayerDeck, e.Rng);
            Emit(s, "Shuffle", "Jesse Alexander shuffles Connection to the Worldmind into your deck.", id, connection);
        }
        e.DrawCards(s, 1);
    }
}
// Supernova Helmet. Nova gains the Aerial trait (in hero form: the card names Nova, not you). Hero Resource: exhaust Supernova
// Helmet → generate a [wild] resource.
[Card(Corps.Helmet)]
internal sealed class SupernovaHelmet : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        target == s.Player.IdentityId && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(source) && Controls(s, source) ? ["Aerial"] : [];
    public override bool ResourceFor(GameEngine e, GameState s, string id, string? payingFor) => s.Player.Form == Form.Hero;
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
    public override CardPresentation Presentation => new(ResourceAbility: new("Wild", "Exhaust: generate a wild resource.", "Requires a ready Supernova Helmet in hero form."));
}
// Weight of the World. Give to the Sam Alexander player. While this card is in play, Supernova Helmet cannot ready.
// Alter-Ego Action: exhaust Sam Alexander → remove this obligation from the game.
[Card("28021")]
internal sealed class WeightOfTheWorld : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports); s.Cards[id].Ready = true; e.EntersPlay(s, id);
        Emit(s, "Obligation", "Weight of the World stays in your play area: Supernova Helmet cannot ready.", id);
    }
    public override bool BlocksReadying(GameState s, string id, string target) => s.Cards[target].DefinitionId == Corps.Helmet;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && s.Cards[s.Player.IdentityId].Ready;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust Sam Alexander: remove Weight of the World";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s, s.Player.IdentityId); Move(s, id, Zone.Removed);
        Emit(s, "Obligation", "Sam Alexander removes Weight of the World from the game.", id);
    }
}
