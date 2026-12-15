using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

// Spider-Man's nemesis set: Vulture (Core Set, set vulture).

[Card(Code)]
internal sealed class HighwayRobbery : CardScript
{
    public const string Code = "01166";
    // Each player places a random card from their hand here (M1.4).
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) => GameEngine.EachPlayer(s, id, () =>
    {
        if (s.Zones[Zone.Hand].Count == 0) return;
        var held = s.Zones[Zone.Hand][e.Rng.Next(s.Random, s.Zones[Zone.Hand].Count)];
        Move(s, held, Zone.Captured); s.Cards[held].AttachedTo = id;
        Emit(s, "Captured", "Highway Robbery captured a random card.", id);
    });
}

[Card(Code)]
internal sealed class Vulture : CardScript
{
    public const string Code = "01167";
    // Vulture's Quickstrike is the core keyword; this class only names the card for other scripts.
}

[Card("01168")]
internal sealed class SweepingSwoop : CardScript
{
    // OBSERVED: live boost wording.
    public override CardPresentation Presentation => new(BoostAbilityText: "If this activation damages a friendly character, stun that character.");
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.Hero) s.Player.Status.Stunned = 1;
        if (s.Zones[Zone.Minions].Any(x => s.Cards[x].DefinitionId == Vulture.Code)) e.Surge(s, id);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => a.StunDealt = true;
}

[Card("01169")]
internal sealed class TheVulturesPlans : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        // One card at random from each player's hand; threat for each different resource type among them (M1.4).
        var cards = new List<string>(); GameEngine.EachPlayer(s, id, () => { if (e.RandomDiscard(s) is { } card) cards.Add(card); });
        var amount = cards.SelectMany(c => e.Definition(s, c).Resources.Select(r => r.Symbol)).Distinct().Count();
        if (amount > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, amount));
    }
}
