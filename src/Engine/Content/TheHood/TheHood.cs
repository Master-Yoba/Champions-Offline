using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.TheHood;

// The Hood scenario pack (MC24; docs/rules/cycle-4-rulesheets.md). One villain, The Hood (I–III), whose "Foul Play" deals
// discarded encounter cards to the players facedown. The players choose seven modular sets and set them aside
// (content/scenarios.json modulesSetAside); setup shuffles one in at random, and each later stage and Field Recruitment
// another.
internal static class Hood
{
    public const string Set = "the_hood";
    // "Foul Play", the current stage's Special, resolved by the player acting now (the cards are dealt to "yourself"):
    // (I) discard the top card of the encounter deck and deal it facedown unless it belongs to The Hood set; (II) discard
    // the top 2 and deal the first that does not; (III) discard the top 2 and deal each that does not. Returns how many
    // cards were dealt (Promised Prosperity counts them).
    public static int FoulPlay(GameEngine e, GameState s, string source)
    {
        var stage = e.Definition(s, s.Villain.CardId).Stage;
        var discarded = e.DiscardEncounterCards(s, stage == "I" ? 1 : 2);
        foreach (var c in discarded) Emit(s, "Discard", "Foul Play discards " + e.Definition(s, c).Name + ".", c);
        var outside = discarded.Where(c => s.Cards[c].Zone == Zone.EncounterDiscard && e.Definition(s, c).SetCode != Set).ToList();
        var dealt = stage == "III" ? outside : outside.Take(1).ToList();
        foreach (var c in dealt) Move(s, c, Zone.DealtEncounter);
        Emit(s, "Deal", dealt.Count == 0 ? "Foul Play deals no card." : $"Foul Play deals {e.DisplayName(s, s.Player.IdentityId)} {dealt.Count} facedown encounter card(s).", source);
        return dealt.Count;
    }
    // "Each player must resolve The Hood's 'Foul Play' ability in player order"; returns the players dealt no card.
    public static int EachPlayer(GameEngine e, GameState s, string source)
    {
        var none = 0;
        GameEngine.EachPlayer(s, source, () => { if (FoulPlay(e, s, source) == 0) none++; });
        return none;
    }
    // A Foul Play queued behind other effects (after an activation): Chosen with this detail on the source.
    public const string Queued = "foul-play";
    public static Effect After(string source) => new(EffectKind.Chosen, source, Detail: Queued);
}
// The Hood (I). Foul Play: the Special above. The stages print no other ability.
[Card("24001")] internal sealed class HoodI : CardScript;
// The Hood (II) and (III). When Revealed: choose 1 set-aside modular encounter set at random, then shuffle it into the
// encounter deck (also at setup, when expert mode starts with The Hood (II)).
[Card("24002", "24003")]
internal sealed class HoodLater : CardScript
{
    public override void OnStageEntered(GameEngine e, GameState s, string id) => e.ShuffleInSetAsideModule(s, id);
}
// Making Connections 1A. Setup: choose 7 modular sets and set them aside (the setup's choice, content/scenarios.json);
// choose 1 of those at random and shuffle it into the encounter deck.
[Card("24004a")]
internal sealed class MakingConnectionsSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id) => e.ShuffleInSetAsideModule(s, id);
}
// Making Connections 1B. When Revealed: each player must resolve Foul Play in player order.
[Card("24004b")]
internal sealed class MakingConnections : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id) => Hood.EachPlayer(e, s, id);
}
// Promised Prosperity 2A and Crime State 3A. When Revealed: shuffle in a set-aside modular set chosen at random; place 1
// acceleration token on the main scheme. 3A also: each player must resolve Foul Play in player order.
[Card("24005a", "24006a")]
internal sealed class HoodStageReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        e.ShuffleInSetAsideModule(s, id);
        e.PlaceAccelerationToken(s);
        Emit(s, "Acceleration", e.Definition(s, id).Name + ": 1 acceleration token.", id);
        if (s.Cards[id].DefinitionId == "24006a") Hood.EachPlayer(e, s, id);
    }
}
// Promised Prosperity 2B. When Revealed: each player must resolve Foul Play in player order; for each player who was not
// dealt at least 1 facedown encounter card this way, place 2 threat here.
[Card("24005b")]
internal sealed class PromisedProsperity : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        var none = Hood.EachPlayer(e, s, id);
        if (none > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, id, 2 * none));
    }
}
// Crime State 3B. [star] Forced Response: after resolving step one of the villain phase, each player must resolve Foul
// Play in player order. If this stage is completed, the players lose the game (the last stage).
[Card("24006b")]
internal sealed class CrimeState : CardScript
{
    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id) => Hood.EachPlayer(e, s, id);
}
// Established Dominance. Attach to your identity. Forced Response: after The Hood activates against you, resolve his Foul
// Play. Alter-Ego Action: exhaust your identity and place 2 threat on the main scheme → discard this card.
[Card("24007")]
internal sealed class EstablishedDominance : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Player.IdentityId;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed && ev.SourceId == s.Villain.CardId && !ev.AtAlly
            && s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == s.Player.IdentityId)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Hood.FoulPlay(e, s, id));
    }
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Cards[id].AttachedTo == s.Player.IdentityId && s.Cards[s.Player.IdentityId].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s, s.Player.IdentityId);
        e.Discard(s, id);
        e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust your identity, place 2 threat on the main scheme: discard Established Dominance";
}
// The Hood's Mantle. Attach to The Hood. The Hood gains retaliate 1 and steady. Hero Action: spend [energy][mental]
// [physical] resources → discard this card.
[Card("24008")]
internal sealed class HoodsMantle : GreenGoblin.RemoveAttachment
{
    protected override string Symbols => "Energy,Mental,Physical";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        target == s.Cards[source].AttachedTo && s.Zones[Zone.Attachments].Contains(source) ? keyword switch { Keyword.Retaliate => 1, Keyword.Steady => 1, _ => 0 } : 0;
}
// The Hood's Pistol. Attach to The Hood (+1 SCH, +1 ATK: printed). Hero Action: spend [mental][physical] resources →
// discard this card. [star] Boost: reveal this card.
[Card("24009")]
internal sealed class HoodsPistol : GreenGoblin.RemoveAttachment
{
    protected override string Symbols => "Mental,Physical";
    public override bool BoostRevealsCard => true;
}
// Madame Masque. Guard. When Revealed: resolve The Hood's Foul Play. When Defeated: the defeating player must resolve it.
[Card("24010")]
internal sealed class MadameMasque : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => Hood.FoulPlay(e, s, id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id) yield return new(id, AbilityType.ForcedResponse, Resolve: () => Hood.FoulPlay(e, s, id));
    }
}
// Unbridled Ambition. Hinder 2 per hero. Forced Interrupt: when the villain phase begins, each player must resolve The
// Hood's Foul Play in player order.
[Card("24011")]
internal sealed class UnbridledAmbition : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.VillainPhaseBegan && s.Zones[Zone.SideSchemes].Contains(id))
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => Hood.EachPlayer(e, s, id));
    }
}
// Field Recruitment. When Revealed: shuffle in a set-aside modular set chosen at random; resolve The Hood's Foul Play;
// remove this card from the game. [star] Boost: after this activation ends, resolve Foul Play.
[Card("24012")]
internal sealed class FieldRecruitment : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        e.ShuffleInSetAsideModule(s, id);
        Hood.FoulPlay(e, s, id);
        if (s.Cards[id].Zone == Zone.Resolving) { Move(s, id, Zone.Removed); Emit(s, "Remove", "Field Recruitment is removed from the game.", id); }
    }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (asBoost) Hood.FoulPlay(e, s, id);
    }
}
// Upper Hand. When Revealed (Alter-Ego): The Hood schemes; then Foul Play. (Hero): The Hood attacks you; then Foul Play.
[Card("24013")]
internal sealed class UpperHand : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: s.Player.Form == Form.Hero ? "attack" : "scheme"), Hood.After(id));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == Hood.Queued) Hood.FoulPlay(e, s, effect.SourceId); else base.HandleEffect(e, s, effect);
    }
}
