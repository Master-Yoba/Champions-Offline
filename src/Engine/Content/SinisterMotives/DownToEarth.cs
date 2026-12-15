using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.Kang;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// The Down to Earth modular set (Sinister Motives; recommended with Sandman and Venom).

internal static class DownToEarth
{
    // An identity-specific card: one of the identity's own set (FAQ: cards share a set icon with their identity).
    public static bool IdentitySpecific(GameEngine e, GameState s, string card) =>
        e.Definition(s, card).SetCode is { Length: > 0 } set && set == e.Catalog.Definitions[e.Identity(s).HeroFace].SetCode;
}
// Common Criminal. Surge. Alter-Ego Action: spend a [physical] resource → deal 3 damage to Common Criminal. If this minion is
// defeated this way, choose to either draw 1 card or remove 3 threat from a side scheme. Any player may use it; the damage is
// the encounter card's, not the identity's (FFG ruling, August 2024).
[Card("27131")]
internal sealed class CommonCriminal : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Minions].Contains(id) && e.CanPaySymbol(s, "Physical", id);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string? AbilityRequiredSymbol => "Physical";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Minions].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) =>
        e.Prepend(s, new Effect(EffectKind.Damage, id, id, 3), new Effect(EffectKind.Chosen, id, Detail: "defeated"));
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Spend [physical]: deal 3 damage to Common Criminal";
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail != "defeated") { base.HandleEffect(e, s, effect); return; }
        if (s.Cards[id].Zone == Zone.Minions) return;
        var choices = new List<(string, string, List<Effect>)> { ("draw", "Draw 1 card", [new(EffectKind.Draw, id, Amount: 1)]) };
        choices.AddRange(s.Zones[Zone.SideSchemes].Where(c => s.Cards[c].Counters.GetValueOrDefault("threat") > 0)
            .Select(c => (c, $"Remove 3 threat from {e.Definition(s, c).Name}", new List<Effect> { new(EffectKind.RemoveThreat, id, c, 3, Detail: GameEngine.ByEncounterCard) })));
        e.Pause(s, id, "Common Criminal is defeated: choose one.", choices);
    }
}
// Friends and Family. Obligation (in a modular set: it goes to the player who reveals it, and stays in their play area). While
// in hero form, increase the resource cost of each event you play by 1. Alter-Ego Action: discard 1 identity-specific card
// from your hand → discard this obligation.
[Card("27132")]
internal sealed class FriendsAndFamily : KangObligation
{
    protected override bool Pays(GameEngine e, GameState s, string card) => DownToEarth.IdentitySpecific(e, s, card);
    protected override string CostText => "an identity-specific card";
    public override int PlayCostModifier(GameEngine e, GameState s, string source, string card) =>
        s.Zones[Zone.Supports].Contains(source) && s.Player.Form == Form.Hero && e.Definition(s, card).Type == "event" ? 1 : 0;
}
// Volunteer Work (acceleration). You cannot thwart this scheme. Alter-Ego Action: spend 2 resources of any type → remove threat
// from this scheme equal to your alter-ego's REC. If your identity has the Civilian trait, draw 1 card.
[Card("27133")]
internal sealed class VolunteerWork : CardScript
{
    public override bool BlocksThwarting => true;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.SideSchemes].Contains(id) && s.Cards[id].Counters.GetValueOrDefault("threat") > 0 && e.CanAfford(s, id, 2);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.SideSchemes].Contains(id) && s.Player.Form == Form.AlterEgo;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        var effects = new List<Effect> { new(EffectKind.RemoveThreat, id, id, e.IdentityRecovery(s), Detail: GameEngine.ByEncounterCard) };
        if (e.HasTrait(s, s.Player.IdentityId, "Civilian")) effects.Add(new(EffectKind.Draw, id, Amount: 1));
        e.Prepend(s, [.. effects]);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Spend 2 resources: remove threat equal to your REC";
}
// "Threat or Menace?" When Revealed: you may change form (any form: Hero/Alter-Ego, or another hero form; FFG ruling 237). If
// you are in hero form, place 2 threat on the main scheme. If you are in alter-ego form, you cannot change form during your
// next turn.
[Card("27134")]
internal sealed class ThreatOrMenace : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var faces = GameEngine.CanChangeFormByEffect(s) ? e.FormTargets(s) : [];
        if (faces.Count == 0) { Consequence(e, s, id); return; }
        e.Pause(s, id, "\"Threat or Menace?\": you may change form.", faces
            .Select(f => (f, "Change to " + e.Catalog.Definitions[f].Name, new List<Effect> { new(EffectKind.Chosen, id, f, Detail: "form"), new(EffectKind.Chosen, id, Detail: "consequence") }))
            .Append(("stay", "Do not change form", [new(EffectKind.Chosen, id, Detail: "consequence")])).ToList());
    }
    static void Consequence(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.Hero) { e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2)); return; }
        // The player's next turn: the next round's (this round's, during setup).
        s.Counters[GameEngine.PlayerLock(s, GameEngine.FormLock)] = s.Phase is Phase.Mulligan ? s.Turn : s.Turn + 1;
        Emit(s, "Treachery", "\"Threat or Menace?\": you cannot change form during your next turn.", id);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        switch (effect.Detail)
        {
            case "form": if (GameEngine.CanChangeFormByEffect(s) && e.FormTargets(s).Contains(effect.TargetId!)) e.ChangeFace(s, effect.TargetId!); break;
            case "consequence": Consequence(e, s, effect.SourceId); break;
            default: base.HandleEffect(e, s, effect); break;
        }
    }
}
// Loose Ends. When Revealed: search the encounter deck, discard pile, set-aside area and removed-from-game area for a copy of
// your obligation, then reveal it. During that reveal, if you change to alter-ego form, discard 1 random card from your hand
// (checked once the obligation has resolved in full: FFG ruling 88). If your obligation was not revealed, this card gains surge.
[Card("27135")]
internal sealed class LooseEnds : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var obligation = e.Catalog.Definitions[e.Identity(s).Obligation].Name;
        var found = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.SetAside]).Concat(s.Zones[Zone.Removed])
            .FirstOrDefault(c => e.Definition(s, c) is { Type: "obligation" } d && d.Name == obligation);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        if (found is null) { Emit(s, "Search", "Loose Ends finds no copy of your obligation.", id); e.Surge(s, id); return; }
        Move(s, found, Zone.Resolving);
        Emit(s, "Search", $"Loose Ends reveals {obligation}.", id, found);
        e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: s.Player.Form == Form.Hero ? "was-hero" : "was-alter-ego"));
        e.RevealEffects(s, found);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail is not ("was-hero" or "was-alter-ego")) { base.HandleEffect(e, s, effect); return; }
        if (effect.Detail == "was-hero" && s.Player.Form == Form.AlterEgo && e.RandomDiscard(s) is { } card)
            Emit(s, "Discard", $"Loose Ends: you changed to alter-ego form, so {e.Definition(s, card).Name} is discarded at random.", effect.SourceId, card);
    }
}
