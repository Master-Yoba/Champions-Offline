using System.Text.RegularExpressions;
using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GhostSpider;

// Ghost-Spider (Sinister Motives, C12.6). Dizzying Reflexes and Web-Bracelet answer an event's resolved Interrupt or
// Response ability (the EventPlayed window); Ghost Kick and Phantom Flip answer her basic powers (the BasicPowerUsed
// window); George Stacy holds events facedown, playable as if from hand.
internal static partial class Reflexes
{
    public const string Hero = "27001a", AlterEgo = "27001b", George = "27007", Ticket = "27008", Ally = "27048";
    [GeneratedRegex(@"<b>(?:Hero |Alter-Ego )?(?:Interrupt|Response)</b>")] private static partial Regex TriggeredAbility();
    // "After you resolve an 'Interrupt' or 'Response' ability on an event": one a status card replaced was not resolved
    // (FFG ruling 165); one played during her own basic attack counts (ruling 100).
    public static bool Resolved(GameEngine e, GameState s, InterruptWindow w) =>
        w.Kind == WindowKind.EventPlayed && s.Cards.TryGetValue(w.SourceId, out var card) && e.Definition(s, w.SourceId).Type == "event"
        && TriggeredAbility().IsMatch(e.Definition(s, w.SourceId).Text) && !card.Counters.ContainsKey(GameEngine.StatusReplaced);
    public static bool IsGhostSpider(GameState s) => s.Cards[s.Player.IdentityId].DefinitionId == Hero;
    // George Stacy in any player's play area (another player may attach to him: FFG ruling 239).
    public static string? GeorgeInPlay(GameState s) => Enumerable.Range(0, s.Players.Count).SelectMany(p => s.ZonesOf(p)[Zone.Supports]).FirstOrDefault(c => s.Cards[c].DefinitionId == George);
    // Your identity and the cards you control in play.
    public static IEnumerable<string> Yours(GameState s) => s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades]).Where(c => Controls(s, c)).Prepend(s.Player.IdentityId);
    public static int HeldBy(GameState s, string george) => s.Zones[Zone.Captured].Count(c => s.Cards[c].AttachedTo == george);
    public static void Hold(GameEngine e, GameState s, string george, string card)
    {
        Move(s, card, Zone.Captured); s.Cards[card].AttachedTo = george;
        Emit(s, "Attach", $"{e.Definition(s, card).Name} is attached facedown to George Stacy.", george, card);
    }
}
// Dizzying Reflexes — Response: after you resolve an "Interrupt" or "Response" ability on an event, ready Ghost-Spider. (Limit
// once per phase.)
[Card(Reflexes.Hero)]
internal sealed class GhostSpiderHero : CardScript
{
    static string Limit(GameState s) => $"dizzying-reflexes:{s.Player.Id}:{s.Phase}";
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        id == s.Player.IdentityId && Reflexes.Resolved(e, s, w) && !s.Cards[id].Ready && CanReady(s, id) && s.RoundUses.GetValueOrDefault(Limit(s)) == 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        UseLimit(s.RoundUses, Limit(s)); Ready(s, id);
        Emit(s, "Ready", "Dizzying Reflexes: Ghost-Spider readies.", id);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Dizzying Reflexes: ready Ghost-Spider.");
}
// Gwen Stacy. Action: choose to either shuffle Ticket to the Multiverse from your discard pile into your deck or ready George
// Stacy. (Limit once per round.)
[Card(Reflexes.AlterEgo)]
internal sealed class GwenStacy : CardScript
{
    static string Limit(GameState s) => "gwen-stacy:" + s.Player.Id;
    static string? Ticket(GameState s) => s.Zones[Zone.PlayerDiscard].FirstOrDefault(c => s.Cards[c].DefinitionId == Reflexes.Ticket);
    static string? George(GameState s) => Reflexes.GeorgeInPlay(s) is { } g && Controls(s, g) && !s.Cards[g].Ready && CanReady(s, g) ? g : null;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        id == s.Player.IdentityId && s.RoundUses.GetValueOrDefault(Limit(s)) == 0 && (Ticket(s) is not null || George(s) is not null);
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Shuffle Ticket to the Multiverse back, or ready George Stacy";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Limit(s));
        var options = new List<(string, string, List<Effect>)>();
        if (Ticket(s) is not null) options.Add(("ticket", "Shuffle Ticket to the Multiverse into your deck", [new(EffectKind.Chosen, id, Detail: "ticket")]));
        if (George(s) is not null) options.Add(("george", "Ready George Stacy", [new(EffectKind.Chosen, id, Detail: "george")]));
        if (options.Count == 1) e.Prepend(s, options[0].Item3[0]); else e.Pause(s, id, "Gwen Stacy: choose.", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "ticket" && Ticket(s) is { } ticket)
        {
            Move(s, ticket, Zone.PlayerDeck); Shuffle(s, Zone.PlayerDeck, e.Rng);
            Emit(s, "Shuffle", "Gwen Stacy shuffles Ticket to the Multiverse into her deck.", effect.SourceId, ticket);
        }
        else if (effect.Detail == "george" && George(s) is { } george) { Ready(s, george); Emit(s, "Ready", "Gwen Stacy readies George Stacy.", effect.SourceId, george); }
    }
}
// Ghost Kick (attack) and Phantom Flip (thwart). Hero Response: after Ghost-Spider uses a basic power, deal 6 damage to an
// enemy / remove 5 threat from a scheme. (Max 1 per basic power use, by title.) "After" means once the whole power has
// resolved: its damage or threat removal dealt (FFG ruling, October 2022).
internal abstract class BasicPowerResponse : CardScript
{
    protected abstract bool HasTarget(GameEngine e, GameState s, string id);
    protected abstract void Resolve(GameEngine e, GameState s, string id);
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPowerUsed && s.Player.Form == Form.Hero && Reflexes.IsGhostSpider(s)
        && !w.UsedCards.Any(u => s.Cards.TryGetValue(u, out var used) && used.DefinitionId == s.Cards[id].DefinitionId) && HasTarget(e, s, id);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w) { w.UsedCards.Add(id); Resolve(e, s, id); return false; }
}
[Card("27002")]
internal sealed class GhostKick : BasicPowerResponse
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    protected override bool HasTarget(GameEngine e, GameState s, string id) => PlayTargets(e, s, id).Count > 0 || s.Player.Status.Stunned > 0;
    protected override void Resolve(GameEngine e, GameState s, string id) { if (!Sting.Stunned(s, id)) e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 6, Detail: "attack")); }
}
[Card("27004")]
internal sealed class PhantomFlip : BasicPowerResponse
{
    protected override bool HasTarget(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0;
    protected override void Resolve(GameEngine e, GameState s, string id) { if (!Sting.Confused(s, id)) e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 5, Detail: "scheme")); }
}
// Parental Guidance. Alter-Ego Action: if George Stacy is in play, attach 1 event from your hand or discard pile facedown to
// him (a 4th too: FFG ruling, March 2026); if not, search your deck and discard pile for him and add him to your hand
// (shuffle).
[Card("27003")]
internal sealed class ParentalGuidance : CardScript
{
    static List<string> Events(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Hand].Concat(s.Zones[Zone.PlayerDiscard]).Where(c => c != id && e.Definition(s, c).Type == "event" && s.Cards[c].OwnerId == s.Player.Id).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Reflexes.GeorgeInPlay(s) is { } george)
        {
            var events = Events(e, s, id);
            if (events.Count == 0) { Emit(s, "Attach", "Parental Guidance: no event to attach to George Stacy.", id); return; }
            e.Pause(s, id, "Parental Guidance: attach an event facedown to George Stacy.", events
                .Select(c => (c, $"{e.Definition(s, c).Name} ({(s.Zones[Zone.Hand].Contains(c) ? "hand" : "discard pile")})", new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "attach") })).ToList());
            return;
        }
        var found = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == Reflexes.George);
        if (found is not null) Move(s, found, Zone.Hand);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Search", found is null ? "Parental Guidance: George Stacy was not found." : "Parental Guidance: George Stacy is added to your hand.", id);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "attach" && Reflexes.GeorgeInPlay(s) is { } george && s.Cards[effect.TargetId!].Zone is Zone.Hand or Zone.PlayerDiscard) Reflexes.Hold(e, s, george, effect.TargetId!);
    }
}
// Pirouette and Punch. Hero Interrupt: when a card is revealed from the encounter deck, deal damage to the villain equal to 1
// more than its boost icons; cancel its "When Revealed" effects (a treachery resolves nothing; another card still enters
// play; its surge is cancelled too: RR v1.8 Surge).
[Card("27005")]
internal sealed class PirouetteAndPunch : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EncounterReveal && s.Player.Form == Form.Hero && s.Cards.TryGetValue(w.SourceId, out var card) && card.OwnerId == "encounter";
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var card = w.SourceId; var damage = e.BoostIcons(s, card) + 1;
        s.Cards[card].Counters[e.Definition(s, card).Type is "treachery" or "obligation" ? "internal:effects-cancelled" : GameEngine.WhenRevealedCancelled] = 1;
        Emit(s, "Cancel", $"Pirouette and Punch cancels {e.Definition(s, card).Name}'s When Revealed effects.", id, card);
        if (GameEngine.VillainsInPlay(s).Any()) e.Prepend(s, new Effect(EffectKind.Damage, id, s.Villain.CardId, damage, Detail: "damage"));
        return false;
    }
}
// Web Binding. Requirement ([mental]). Hero Interrupt: when an enemy would activate, cancel that activation. If a minion's
// activation was cancelled this way, deal 4 damage to that minion.
[Card("27006")]
internal sealed class WebBinding : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EnemyActivating && s.Player.Form == Form.Hero && !w.Cancelled && e.EnemyTargets(s).Contains(w.SourceId);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var enemy = w.SourceId; w.Cancelled = true; s.Cards[enemy].Counters.Remove(GameEngine.ActivatingOffered);
        Emit(s, "Cancel", $"Web Binding cancels {e.TargetName(s, enemy)}'s activation.", id, enemy);
        if (s.Zones[Zone.Minions].Contains(enemy)) e.Prepend(s, new Effect(EffectKind.Damage, id, enemy, 4, Detail: "damage"));
        return false;
    }
}
// George Stacy. Events attached to him may be played as if they were in your hand. Action: exhaust George Stacy → attach 1
// event from your hand facedown here (his ability stops at 3; other effects may attach more: FFG ruling, March 2026). Leaving
// play, they go to their owner's discard pile (ruling 202).
[Card(Reflexes.George)]
internal sealed class GeorgeStacy : CardScript
{
    public override bool PlaysAttachedCard(GameEngine e, GameState s, string holder, string card) => e.Definition(s, card).Type == "event";
    public override bool DiscardCapturedOnLeave => true;
    static List<string> Events(GameEngine e, GameState s) => s.Zones[Zone.Hand].Where(c => e.Definition(s, c).Type == "event").ToList();
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready && Reflexes.HeldBy(s, id) < 3 && Events(e, s).Count > 0;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Attach an event from your hand facedown";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "George Stacy: attach an event from your hand facedown.", Events(e, s).Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Zones[Zone.Hand].Contains(effect.TargetId!) && s.Zones[Zone.Supports].Contains(effect.SourceId)) Reflexes.Hold(e, s, effect.SourceId, effect.TargetId!);
    }
}
// Ticket to the Multiverse. Action: remove it from the game → discard your hand, shuffle your discard pile into your deck,
// draw up to your hand size, and ready each Ghost-Spider card you control (the identity's hero face too: ruling 80).
[Card(Reflexes.Ticket)]
internal sealed class TicketToTheMultiverse : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id);
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Remove it: a new hand, and ready your Ghost-Spider cards";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Move(s, id, Zone.Removed);
        foreach (var card in s.Zones[Zone.Hand].ToArray()) Move(s, card, Zone.PlayerDiscard);
        foreach (var card in s.Zones[Zone.PlayerDiscard].ToArray()) Move(s, card, Zone.PlayerDeck);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Ticket", "Ticket to the Multiverse is removed from the game: hand discarded, discard pile shuffled into the deck.", id);
        e.DrawCards(s, Math.Max(0, e.HandSize(s) - s.Zones[Zone.Hand].Count));
        foreach (var card in Reflexes.Yours(s).Where(c => e.Definition(s, c).Name == "Ghost-Spider" && !s.Cards[c].Ready && CanReady(s, c)).ToList())
        { Ready(s, card); Emit(s, "Ready", $"Ticket to the Multiverse readies {e.TargetName(s, card)}.", id, card); }
    }
}
// Web-Bracelet. Hero Response: after you resolve an "Interrupt" or "Response" ability on an event, exhaust Web-Bracelet → draw
// 1 card. (Max 1 per event.) The window stays open for the card drawn (ruling 284).
[Card("27009")]
internal sealed class WebBracelet : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        Reflexes.Resolved(e, s, w) && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && s.Cards[id].Ready
        && !w.UsedCards.Any(u => s.Cards.TryGetValue(u, out var used) && used.DefinitionId == s.Cards[id].DefinitionId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { Exhaust(s, id); e.DrawCards(s, 1); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust Web-Bracelet to draw 1 card.");
}
// Worried Father (obligation). Give to the Gwen Stacy player. Search your deck, hand, discard pile and play area for George
// Stacy and attach him facedown to this card (not found: nothing attaches, and it stays: FFG ruling, May 2024). Alter-Ego
// Action: exhaust Gwen Stacy and remove this obligation from the game → add George Stacy to your hand, wherever he is.
[Card("27025")]
internal sealed class WorriedFather : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports); s.Cards[id].Ready = true; e.EntersPlay(s, id);
        var george = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.Hand]).Concat(s.Zones[Zone.PlayerDiscard]).Concat(s.Zones[Zone.Supports])
            .FirstOrDefault(c => s.Cards[c].DefinitionId == Reflexes.George && s.Cards[c].OwnerId == s.Player.Id);
        if (george is null) { Emit(s, "Obligation", "Worried Father stays in your play area; George Stacy was not found.", id); return; }
        if (s.Zones[Zone.Supports].Contains(george)) e.Discard(s, george);
        Move(s, george, Zone.Captured); s.Cards[george].AttachedTo = id;
        if (s.Zones[Zone.PlayerDeck].Count > 0) Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Obligation", "Worried Father stays in your play area, George Stacy attached facedown to it.", id, george);
    }
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && s.Cards[s.Player.IdentityId].Ready;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust Gwen Stacy: remove it, and George Stacy to your hand";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s, s.Player.IdentityId);
        var george = s.Cards.Values.FirstOrDefault(c => c.DefinitionId == Reflexes.George && c.OwnerId == s.Player.Id)?.Id;
        if (george is not null && s.Cards[george].Zone == Zone.Supports) e.Discard(s, george);
        if (george is not null) { Move(s, george, Zone.Hand); s.Cards[george].AttachedTo = null; }
        Move(s, id, Zone.Removed);
        Emit(s, "Obligation", "Worried Father is removed from the game" + (george is null ? "." : "; George Stacy goes to your hand."), id);
    }
}
