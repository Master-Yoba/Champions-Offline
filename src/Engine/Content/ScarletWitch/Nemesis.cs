using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.ScarletWitch;

// Scarlet Witch's obligation and nemesis set (Luminous).

// Obligation. You may flip to alter-ego form. Choose: exhaust Wanda Maximoff → remove this card from the game; or discard
// the top 5 cards of the encounter deck and place 1 threat on the main scheme for each star icon in their boost areas.
[Card("15023")]
internal sealed class SlippingSanity : ObligationCard
{
    protected override string ConsequenceLabel => "Discard the top 5 encounter cards; 1 threat per boost star";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        var stars = e.DiscardEncounterCards(s, 5).Count(c => e.Definition(s, c).BoostStar);
        Emit(s, "Obligation", $"Slipping Sanity: {stars} boost star(s) discarded.", id);
        if (stars > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, stars));
    }
}
// Increase the number of boost icons on each encounter card by 1.
[Card("15024")]
internal sealed class TheNextEvolution : CardScript
{
    public override int BoostIconModifier(GameEngine e, GameState s, string source, string card) =>
        s.Zones[Zone.SideSchemes].Contains(source) && e.Definition(s, card).Aspect == "encounter" ? 1 : 0;
}
// Forced Response: after Luminous activates against you, discard the top card of the encounter deck. If 2 or more boost
// icons were discarded this way (a count: ruling 222), deal yourself 1 encounter card.
[Card("15025")]
internal sealed class Luminous : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed && ev.SourceId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "discard")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "discard")
        {
            var cards = e.DiscardEncounterCards(s, 1);
            e.Prepend(s, [.. GameEngine.CountBoostEffects(id, cards), new Effect(EffectKind.Chosen, id, Detail: "count", Cards: cards)]); return;
        }
        if (Chaos.Counted(e, s, effect.Cards) >= 2) { e.DealEncounter(s); Emit(s, "ForcedResponse", "Luminous: you are dealt an encounter card.", id); }
    }
}
// Attach to your identity. Each card you play costs 1 more resource. Hero Action: exhaust your hero → discard this card.
[Card("15026")]
internal sealed class MagicalSuspension : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => [s.Player.IdentityId];
    public override int PlayCostModifier(GameEngine e, GameState s, string source, string card) =>
        s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == s.Player.IdentityId && s.Cards[card].OwnerId == s.Player.Id ? 1 : 0;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[s.Player.IdentityId].Ready && s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == s.Player.IdentityId;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) { Exhaust(s, s.Player.IdentityId); e.Discard(s, id); Emit(s, "Action", "Magical Suspension discarded.", id); }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust your hero → discard Magical Suspension";
}
// When Revealed: search the encounter deck and discard pile for Luminous and put her into play engaged with you. Discard
// the top card of the encounter deck; with 2 or more boost icons discarded this way, Luminous activates against you.
[Card("15027")]
internal sealed class ChaosManipulation : CardScript
{
    const string LuminousCode = "15025";
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == LuminousCode) is { } luminous)
        { e.PutMinionIntoPlay(s, luminous); Shuffle(s, Zone.EncounterDeck, e.Rng); }
        var cards = e.DiscardEncounterCards(s, 1);
        e.Prepend(s, [.. GameEngine.CountBoostEffects(id, cards), new Effect(EffectKind.Chosen, id, Detail: "count", Cards: cards)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (Chaos.Counted(e, s, effect.Cards) < 2) return;
        if (s.Zones[Zone.Minions].FirstOrDefault(m => s.Cards[m].DefinitionId == LuminousCode) is { } luminous)
            e.Prepend(s, new Effect(EffectKind.Activate, luminous, Detail: "normal"));
    }
}
