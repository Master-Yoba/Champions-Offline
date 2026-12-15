using MarvelChampions.Local.Engine.Content.CoreSet;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Gamora;

// Gamora's obligation and nemesis set (MC18).

// Obligation. You may flip to alter-ego form. Choose: exhaust your alter-ego → remove Unfulfilled Destiny from the game; or
// choose and discard 2 events from your hand (as many as you have, up to 2), then discard this.
[Card("18024")]
internal sealed class UnfulfilledDestiny : ObligationCard
{
    protected override string ConsequenceLabel => "Discard 2 events from your hand";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        var events = s.Zones[Zone.Hand].Where(c => e.Definition(s, c).Type == "event").ToList();
        if (events.Count <= 2) { foreach (var c in events) Move(s, c, Zone.PlayerDiscard); Emit(s, "Discard", $"Unfulfilled Destiny: {events.Count} event(s) discarded.", id); return; }
        e.PauseMulti(s, id, "Unfulfilled Destiny: discard 2 events from your hand.", events.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList(), 2, 2);
    }
    // The choice's continuation (a Chosen effect) has nothing more to do.
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Kind != EffectKind.Chosen) base.HandleEffect(e, s, effect); }
}
// Players other than Gamora cannot remove threat from Sibling Rivalry. Forced Response: after the villain phase begins,
// deal 1 facedown encounter card to Gamora.
[Card("18025")]
internal sealed class SiblingRivalry : CardScript
{
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) => Zehoberei.Player(s) is var p && p >= 0 && s.CurrentPlayer != p;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.VillainPhaseBegan || !s.Zones[Zone.SideSchemes].Contains(id) || Zehoberei.Player(s) is not (>= 0 and var p)) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            AsPlayer(s, p, () => e.DealEncounter(s));
            Emit(s, "Deal", "Sibling Rivalry deals Gamora a facedown encounter card.", id);
        });
    }
}
// Retaliate 2. Forced Interrupt: when this minion would enter play, discard the Nebula ally from play.
[Card("18026")]
internal sealed class NebulaMinion : CardScript
{
    public override void BeforeEnteringPlay(GameEngine e, GameState s, string id) => DiscardAlly(e, s, id);
    public override void InitializeInPlay(GameEngine e, GameState s, string id) { if (s.Zones[Zone.Minions].Contains(id)) DiscardAlly(e, s, id); }
    static void DiscardAlly(GameEngine e, GameState s, string id)
    {
        for (var p = 0; p < s.Players.Count; p++)
            AsPlayer(s, p, () =>
            {
                foreach (var ally in s.Zones[Zone.Allies].Where(a => s.Cards[a].DefinitionId == Zehoberei.NebulaAlly).ToList())
                { e.Discard(s, ally); Emit(s, "Discard", "Nebula (the minion) discards the Nebula ally.", id, ally); }
            });
    }
}
// Attach to Gamora. Treat Gamora's printed text box as if it were blank (except for traits). Hero Action: choose and discard
// an attack event from your hand and deal 1 damage to Gamora → discard this card.
[Card("18027")]
internal sealed class InABind : CardScript
{
    public override bool BlanksPrintedText(CardDefinition card) => card.Id is "18001a" or "18001b";
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) =>
        Zehoberei.Player(s) is >= 0 and var p ? s.Players[p].IdentityId : null;
    static List<string> AttackEvents(GameEngine e, GameState s) => s.Zones[Zone.Hand].Where(c => e.Definition(s, c).Type == "event" && e.HasTrait(s, c, "Attack")).ToList();
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == s.Player.IdentityId && AttackEvents(e, s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "In a Bind: choose an attack event to discard.", Zehoberei.Choices(e, s, AttackEvents(e, s), id));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var card = effect.TargetId!;
        if (!s.Zones[Zone.Hand].Contains(card)) return;
        Move(s, card, Zone.PlayerDiscard);
        Emit(s, "Discard", "In a Bind: discarded " + e.Definition(s, card).Name + ".", effect.SourceId, card);
        e.Discard(s, effect.SourceId);
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, effect.SourceId, s.Player.IdentityId, 1));
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "In a Bind: discard an attack event, take 1 damage";
}
// When Revealed: stun and confuse Gamora. If Gamora is already stunned or confused, this card gains surge.
[Card("18028")]
internal sealed class Waylay : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Zehoberei.Player(s) is not (>= 0 and var p)) return;
        AsPlayer(s, p, () =>
        {
            if (s.Player.Status.Stunned > 0 || s.Player.Status.Confused > 0) e.Surge(s, id);
            s.Player.Status.Stunned = 1; s.Player.Status.Confused = 1;
        });
        Emit(s, "Status", "Waylay stuns and confuses Gamora.", id);
    }
}
