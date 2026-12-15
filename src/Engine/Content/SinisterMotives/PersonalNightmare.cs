using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// The Personal Nightmare modular set (Sinister Motives): required with Mysterio, a modular set elsewhere.

// Induced Panic. Attach to your identity. You cannot resolve triggered abilities in your hero's printed text box
// (GameEngine.HeroTriggersBlocked). Alter-Ego Action: discard 1 identity-specific card at random from your hand → discard
// this card.
[Card("27153")]
internal sealed class InducedPanic : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Player.IdentityId;
    public override bool BlocksHeroTriggeredAbilities => true;
    static List<string> Specific(GameEngine e, GameState s) => s.Zones[Zone.Hand].Where(c => DownToEarth.IdentitySpecific(e, s, c)).ToList();
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == s.Player.IdentityId && Specific(e, s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var cards = Specific(e, s); var card = cards[e.Rng.Next(s.Random, cards.Count)];
        Move(s, card, Zone.PlayerDiscard); Emit(s, "Discard", $"Induced Panic: {e.Definition(s, card).Name} is discarded at random.", id, card);
        e.Discard(s, id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Discard a random identity-specific card: discard Induced Panic";
}
// Evil Doppelgänger. +X SCH and +X ATK, X the identity-specific cards in the engaged player's hand. [star] Boost: draw 3
// cards; discard 3 random cards from your hand.
[Card("27154")]
internal sealed class EvilDoppelganger : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat is Stat.Attack or Stat.Scheme && s.Zones[Zone.Minions].Contains(source)
            ? GameEngine.AsEngagedPlayer(s, source, () => s.Zones[Zone.Hand].Count(c => DownToEarth.IdentitySpecific(e, s, c))) : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        e.DrawCards(s, 3);
        for (var i = 0; i < 3 && e.RandomDiscard(s) is not null; i++) { }
        Emit(s, "Boost", "Evil Doppelgänger: drew 3 cards and discarded 3 at random.", id);
    }
}
// Fool's Paradise (crisis, hazard, acceleration). Victory 1. Each identity gets +2 hand size.
[Card("27155")]
internal sealed class FoolsParadise : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HandSize && s.Zones[Zone.SideSchemes].Contains(source) && s.Players.Any(p => p.IdentityId == target) ? 2 : 0;
}
// Weakness from Within (hazard). When Revealed: place 1 additional threat here for each card in your hand.
[Card("27156")]
internal sealed class WeaknessFromWithin : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) => s.Cards[id].Counters["threat"] += s.Zones[Zone.Hand].Count;
}
// Deepest Fears. Peril. When Revealed: discard cards from the top of your deck equal to the cards in your hand. If at least 1
// identity-specific card was discarded this way, place 1 threat on the main scheme; if none was, take 1 damage.
[Card("27157")]
internal sealed class DeepestFears : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var discarded = e.DiscardTopOfDeck(s, s.Zones[Zone.Hand].Count);
        if (discarded.Any(c => DownToEarth.IdentitySpecific(e, s, c))) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 1));
        else e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1));
    }
}
