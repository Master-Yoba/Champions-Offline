using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// The Galaxy's Most Wanted campaign's encounter cards (16178–16187): the Campaign – Challenge side schemes, revealed by
// each scenario's campaign setup (A side Standard, B side Expert), and the Badoon Headhunter set, shuffled in by the number
// of Headhunter marks in the campaign log.

// "When Defeated: …" on a challenge side scheme (after it goes to the victory display).
internal abstract class ChallengeScheme : CardScript
{
    protected abstract void Defeated(GameEngine e, GameState s, string id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id) yield return new(id, AbilityType.ForcedResponse, Resolve: () => Defeated(e, s, id));
    }
}
// Badoon Blitz (A). When Defeated: each player may draw 1 card.
[Card("16178a")]
internal sealed class BadoonBlitzA : ChallengeScheme
{
    protected override void Defeated(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "offer")])]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "offer") e.Pause(s, effect.SourceId, "Badoon Blitz: draw 1 card?", [("draw", "Draw 1 card", [new(EffectKind.Draw, effect.SourceId, Amount: 1)])], true);
    }
}
// Badoon Blitz (B). When Defeated: each player must choose and discard 1 card from their hand.
[Card("16178b")]
internal sealed class BadoonBlitzB : ChallengeScheme
{
    protected override void Defeated(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "discard")])]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Zones[Zone.Hand].Count > 0)
            e.Pause(s, effect.SourceId, "Badoon Blitz: discard 1 card from your hand.", s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, effect.SourceId, c) })).ToList());
    }
}
// Gallery of Splendor (A). When Defeated: place the top card of each player's deck faceup into The Collection.
[Card("16179a")]
internal sealed class GalleryOfSplendorA : ChallengeScheme
{
    protected override void Defeated(GameEngine e, GameState s, string id) => GameEngine.EachPlayer(s, id, () =>
    {
        if (s.Zones[Zone.PlayerDeck].FirstOrDefault() is { } top) { e.PutIntoCollection(s, top); e.EnsurePlayerDeck(s); }
    });
}
// Gallery of Splendor (B). When Defeated: each player must place 1 card at random from their hand faceup into The Collection.
[Card("16179b")]
internal sealed class GalleryOfSplendorB : ChallengeScheme
{
    protected override void Defeated(GameEngine e, GameState s, string id) => GameEngine.EachPlayer(s, id, () =>
    {
        var hand = s.Zones[Zone.Hand];
        if (hand.Count > 0) e.PutIntoCollection(s, hand[e.Rng.Next(s.Random, hand.Count)]);
    });
}
// "There Is No Escape" (A/B). When Defeated: deal 1 (2) damage to each player.
internal abstract class NoEscape(int damage) : ChallengeScheme
{
    protected override void Defeated(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, damage)])]);
}
[Card("16180a")] internal sealed class NoEscapeA() : NoEscape(1);
[Card("16180b")] internal sealed class NoEscapeB() : NoEscape(2);
// Guerrilla Tactics (A/B). When Defeated: place 2 (3) evasion counters on Nebula's Ship.
internal abstract class GuerrillaTactics(int counters) : ChallengeScheme
{
    protected override void Defeated(GameEngine e, GameState s, string id) => Evasion.Add(s, counters, id);
}
[Card("16181a")] internal sealed class GuerrillaTacticsA() : GuerrillaTactics(2);
[Card("16181b")] internal sealed class GuerrillaTacticsB() : GuerrillaTactics(3);
// Kree Supremacy (A/B): hinder and victory only (KeywordParser).

// Badoon Headhunter. Victory 2. Villainous. Boost: put Badoon Headhunter into play engaged with you.
[Card("16183")]
internal sealed class BadoonHeadhunter : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.PutMinionIntoPlay(s, id);
}
// Surge. When Revealed: take 2 damage, or discard 1 card at random from your hand. Boost: 1 additional boost card.
[Card("16184")]
internal sealed class OnTheHunt : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var options = new List<(string, string, List<Effect>)> { ("damage", "Take 2 damage", [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2)]) };
        if (s.Zones[Zone.Hand].Count > 0) options.Add(("discard", "Discard 1 card at random", [new(EffectKind.RandomDiscard, id)]));
        e.Pause(s, id, "On the Hunt: take 2 damage or discard 1 card at random?", options);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (GameEngine.IsVillain(s, a.EnemyId)) e.GiveBoostCard(s, a); }
}
// Surge. When Revealed: exhaust your identity. If you cannot, place 2 threat on the main scheme. Boost: 1 additional boost card.
[Card("16185")]
internal sealed class DeadToRights : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Cards[s.Player.IdentityId].Ready) { Exhaust(s, s.Player.IdentityId); Emit(s, "Exhaust", "Dead to Rights exhausted " + e.DisplayName(s, s.Player.IdentityId) + ".", id); }
        else e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (GameEngine.IsVillain(s, a.EnemyId)) e.GiveBoostCard(s, a); }
}
// Headhunter's Henchman (Surge, Patrol) and Fugitive Recovery (Surge, Hinder 3 per player): keywords only.
