using MarvelChampions.Local.Engine.Content.CoreSet;
using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Gamora;

// Gamora (MC18, Aggression starter). Her cards count the attack and thwart events you play; her nemesis cards name her, so
// they find her player whoever reveals them.
internal static class Zehoberei
{
    public const string Identity = "gamora", NebulaAlly = "18002";
    public static bool AttackOrThwart(GameEngine e, GameState s, string id) =>
        e.Definition(s, id).Type == "event" && (e.HasTrait(s, id, "Attack") || e.HasTrait(s, id, "Thwart"));
    // The Gamora player (index), or -1 when no one plays her or she has been eliminated.
    public static int Player(GameState s) => s.Players.FindIndex(p => !p.Eliminated && (p.Identity ?? s.Setup.Identity) == Identity);
    public static List<(string, string, List<Effect>)> Choices(GameEngine e, GameState s, IEnumerable<string> ids, string source, string? detail = null) =>
        ids.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, source, c, Detail: detail) })).ToList();
    // Search your whole deck (or its top cards) for one card; one per card name is offered. Nothing found: shuffle.
    public static void SearchDeck(GameEngine e, GameState s, string source, IEnumerable<string> cards, Func<string, bool> match, string prompt)
    {
        var found = cards.Where(match).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
        if (found.Count == 0) { Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Search", e.Definition(s, source).Name + " found nothing.", source); return; }
        e.Pause(s, source, prompt, found.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, source, c, Detail: "found") })).ToList());
    }
    public static void Found(GameEngine e, GameState s, Effect effect)
    {
        if (s.Zones[Zone.PlayerDeck].Contains(effect.TargetId!)) { Move(s, effect.TargetId!, Zone.Hand); Emit(s, "Search", e.Definition(s, effect.SourceId).Name + " added " + e.Definition(s, effect.TargetId!).Name + " to your hand.", effect.SourceId, effect.TargetId); }
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}
// Finesse — Response: after you play an attack event, remove 1 threat from a scheme. Precision — Response: after you play
// a thwart event, deal 1 damage to an enemy. (Limit once per phase each.) An event with both traits offers both.
[Card("18001a")]
internal sealed class GamoraHero : CardScript
{
    static string Limit(GameState s, string ability) => $"{ability}:{s.Player.Id}:{s.Phase}";
    static bool Finesse(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.RoundUses.GetValueOrDefault(Limit(s, "finesse")) == 0 && e.HasTrait(s, w.SourceId, "Attack") && e.SchemeTargets(s, id).Count > 0;
    static bool Precision(GameEngine e, GameState s, InterruptWindow w) =>
        s.RoundUses.GetValueOrDefault(Limit(s, "precision")) == 0 && e.HasTrait(s, w.SourceId, "Thwart") && e.EnemyTargets(s).Count > 0;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EventPlayed && e.Definition(s, w.SourceId).Type == "event" && (Finesse(e, s, id, w) || Precision(e, s, w));
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        bool finesse = Finesse(e, s, id, w), precision = Precision(e, s, w);
        if (finesse && precision)
            e.Pause(s, id, "Gamora: choose a response (the other stays available).", [("finesse", "Finesse: remove 1 threat from a scheme", [new(EffectKind.Chosen, id, Detail: "finesse")]),
                ("precision", "Precision: deal 1 damage to an enemy", [new(EffectKind.Chosen, id, Detail: "precision")])]);
        else Use(e, s, id, finesse ? "finesse" : "precision");
        // The other response stays available for this event.
        if (finesse && precision) w.UsedCards.Remove(id);
        return false;
    }
    static void Use(GameEngine e, GameState s, string id, string ability)
    {
        UseLimit(s.RoundUses, Limit(s, ability));
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 1, Detail: ability == "finesse" ? "scheme" : "damage"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail is "finesse" or "precision") Use(e, s, effect.SourceId, effect.Detail);
    }
    public override CardPresentation Presentation => new(OfferDescription: "Finesse: remove 1 threat (after an attack event); Precision: deal 1 damage (after a thwart event).");
}
// Skilled Tactician (deckbuilding: Catalog's off-aspect events). Action: look at the top card of your deck. If that card
// is an attack or thwart event, draw it. (Limit once per round.)
[Card("18001b")]
internal sealed class GamoraAlterEgo : CardScript
{
    static string Limit(GameState s) => "skilled-tactician:" + s.Player.Id;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Limit(s)) == 0 && s.Zones[Zone.PlayerDeck].Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Limit(s));
        var top = s.Zones[Zone.PlayerDeck][0];
        var draw = Zehoberei.AttackOrThwart(e, s, top);
        Emit(s, "Look", $"Gamora looks at the top card of her deck: {e.Definition(s, top).Name}" + (draw ? ", and draws it." : "."), id);
        if (draw) e.DrawCards(s, 1);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Look at the top card; draw it if it is an attack or thwart event";
}
// Response: after Nebula enters play, search your deck for an attack or thwart event and add it to your hand. Shuffle.
[Card(Zehoberei.NebulaAlly)]
internal sealed class NebulaAlly : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.PlayerDeck].Count > 0)
            yield return new(id, AbilityType.Response, Offer: ("Nebula: search your deck for an attack or thwart event?", "search", "Search your deck"), Effects: [new(EffectKind.Chosen, id, Detail: "search")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "search") Zehoberei.SearchDeck(e, s, effect.SourceId, s.Zones[Zone.PlayerDeck], c => Zehoberei.AttackOrThwart(e, s, c), "Nebula: choose an attack or thwart event.");
        else if (effect.Detail == "found") Zehoberei.Found(e, s, effect);
    }
}
// Hero Action (attack): deal 2 damage to an enemy.
[Card("18003")] internal sealed class AcrobaticMove() : AttackEvent(2);
// Hero Interrupt (attack/defense/thwart): when you would take any amount of damage, prevent 3 of that damage. Deal 1 damage
// to an enemy. Remove 1 threat from a scheme. Stunned or confused cancels all of it, and she has not defended (RR Labeled
// Ability; FFG ruling July 2023: no damage is prevented).
[Card("18004")]
internal sealed class Crosscounter : CardScript
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.TargetId == s.Player.IdentityId && w.Amount > 0 && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (e.CancelLabelled(s, id)) return false;
        w.Amount = Math.Max(0, w.Amount - 3);
        Emit(s, "Interrupt", "Crosscounter prevents 3 damage.", id);
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 1, Detail: "attack"), new Effect(EffectKind.Target, id, Amount: 1, Detail: "scheme"));
        return false;
    }
}
// Hero Action (thwart): remove 1 threat from a scheme.
[Card("18005")]
internal sealed class SetThePace : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!Sting.Confused(s, id)) e.QueueTarget(s, id, EffectKind.RemoveThreat, 1, "scheme");
    }
}
// Hero Action (attack): deal 4 damage to an enemy (7 instead if you have played a thwart event this turn).
[Card("18006")]
internal sealed class DecisiveBlow() : AttackEvent(4)
{
    protected override int Damage(GameEngine e, GameState s, string id) => GameEngine.EventsPlayedThisTurn(s, "Thwart") > 0 ? 7 : 4;
}
// Hero Action (thwart): remove 3 threat from a scheme (5 instead if you have played an attack event this turn).
[Card("18007")]
internal sealed class ForwardMomentum : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!Sting.Confused(s, id)) e.QueueTarget(s, id, EffectKind.RemoveThreat, GameEngine.EventsPlayedThisTurn(s, "Attack") > 0 ? 5 : 3, "scheme");
    }
}
// Alter-Ego Action: exhaust Conditioning Room → return the bottommost attack or thwart event from your discard pile to your
// hand. Heal 1 damage from Gamora. (The discard pile's top is its last card.)
[Card("18008")]
internal sealed class ConditioningRoom : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Zones[Zone.PlayerDiscard].FirstOrDefault(c => Zehoberei.AttackOrThwart(e, s, c)) is { } card)
        { Move(s, card, Zone.Hand); Emit(s, "ReturnCard", "Conditioning Room returned " + e.Definition(s, card).Name + " to your hand.", id, card); }
        if (s.Player.Health < s.Player.MaxHealth) e.Heal(s, s.Player.IdentityId, 1);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Conditioning Room: return an attack or thwart event, heal 1";
}
// Resource: exhaust Keen Instincts → generate a [wild] resource for an attack or thwart event.
[Card("18009")]
internal sealed class KeenInstincts : CardScript
{
    public override bool ResourceFor(GameEngine e, GameState s, string id, string? payingFor) => payingFor is not null && Zehoberei.AttackOrThwart(e, s, payingFor);
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
    public override CardPresentation Presentation => new(ResourceAbility: new("Wild", "Exhaust: generate a wild resource for an attack or thwart event.", "Requires a ready Keen Instincts and an attack or thwart event payment."));
}
// Restricted. Response: after you play an attack event, deal 1 damage to an enemy.
[Card("18010")]
internal sealed class GamorasSword : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EventPlayed && s.Zones[Zone.Upgrades].Contains(id) && e.Definition(s, w.SourceId).Type == "event" && e.HasTrait(s, w.SourceId, "Attack") && e.EnemyTargets(s).Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 1, Detail: "damage")); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Deal 1 damage to an enemy.");
}
