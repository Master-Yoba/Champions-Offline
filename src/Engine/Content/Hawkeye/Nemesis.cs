using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Hawkeye;

// Quickstrike. Crossfire's attacks gain piercing. Boost: if this boost resolves during an attack, it gains piercing.
[Card("04027")]
internal sealed class Crossfire : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Piercing && source == target ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (a.Attack) a.Piercing = true; }
}
// When Revealed: the Clint Barton player searches their hand, deck, discard pile and play area for Mockingbird
// and places her faceup beneath this card (tucked: out of play). When this scheme is defeated, return that
// Mockingbird to her owner's hand (FFG ruling, February 2026: only the tucked, identity-specific copy).
[Card("04028")]
internal sealed class MarkedForDeath : CardScript
{
    public override bool HoldsFaceUp => true;
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var bird = s.Zones[Zone.Hand].Concat(s.Zones[Zone.PlayerDeck]).Concat(s.Zones[Zone.PlayerDiscard]).Concat(s.Zones[Zone.Allies])
            .FirstOrDefault(c => s.Cards[c].DefinitionId == "04004" && s.Cards[c].OwnerId == s.Player.Id);
        if (bird is null) { Emit(s, "WhenRevealed", "Marked for Death found no Mockingbird.", id); return; }
        var fromPlay = s.Zones[Zone.Allies].Contains(bird);
        if (fromPlay) { foreach (var attached in s.Zones[Zone.Upgrades].Where(c => s.Cards[c].AttachedTo == bird).ToArray()) e.Discard(s, attached); s.Cards[bird].Damage = 0; s.Cards[bird].Status = new(); s.Cards[bird].Counters.Clear(); }
        Move(s, bird, Zone.Captured); s.Cards[bird].AttachedTo = id;
        if (s.Zones[Zone.PlayerDeck].Count > 0) Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Captive", "Mockingbird is placed beneath Marked for Death.", bird);
    }
    public override bool DefeatedRemovesFromGame(GameEngine e, GameState s, string id)
    {
        foreach (var bird in s.Zones[Zone.Captured].Where(c => s.Cards[c].AttachedTo == id).ToArray())
        { Move(s, bird, Zone.Hand); s.Cards[bird].AttachedTo = null; Emit(s, "ReturnCard", "Mockingbird returns to your hand.", bird); }
        return false;
    }
}
// Attach to Crossfire; otherwise attach to the villain. When attached enemy attacks, the attack gains ranged.
// Hero Action: exhaust your hero and spend a [wild] resource → discard Crossfire's Rifle.
[Card("04029")]
internal sealed class CrossfiresRifle : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].FirstOrDefault(m => e.Definition(s, m).Id == "04027") ?? s.Villain.CardId;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackInitiated && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => { if (s.Activation is { } a && a.EnemyId == ev.SourceId) a.Ranged = true; });
    }
    static bool Usable(GameState s) => s.Player.Form == Form.Hero && s.Cards[s.Player.IdentityId].Ready;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => Usable(s) && s.Zones[Zone.Attachments].Contains(id) && e.CanPaySymbols(s, ["Wild"]);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string? AbilityRequiredSymbol => "Wild";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => Usable(s) && s.Zones[Zone.Attachments].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) { Exhaust(s, s.Player.IdentityId); e.Discard(s, id); }
}
// When Revealed (Alter-Ego): place 3 threat on the main scheme. (Hero): deal 3 damage to your hero.
[Card("04030")]
internal sealed class SniperShot : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => e.Prepend(s, s.Player.Form == Form.Hero
        ? new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 3)
        : new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 3));
}
