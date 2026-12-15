namespace MarvelChampions.Local.Engine.Content.CoreSet;

// Masters of Evil modular set (Core Set, set masters_of_evil).

internal static class MastersOfEvil
{
    public const string Trait = "Masters of Evil";
    public static bool Minion(CardDefinition d) => d.Type == "minion" && d.Traits.Contains(Trait);
}

[Card("01128")]
internal sealed class TheMastersOfEvil : CardScript
{
    // When Revealed: discard cards from the encounter deck until a Masters of Evil minion is
    // discarded. Put that minion into play engaged with the first player.
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        GameEngine.AsFirstPlayer(s, id, () => { if (e.DiscardUntil(s, MastersOfEvil.Minion) is { } minion) e.PutMinionIntoPlay(s, minion); });
    }
}

[Card("01129")]
internal sealed class RadioactiveMan : CardScript
{
    // Forced Response: after Radioactive Man attacks you, discard 1 card at random from your hand.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id && !ev.AtAlly)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.RandomDiscard(s));
    }
    // Boost: discard 1 card at random from your hand.
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.RandomDiscard(s);
}

[Card("01130")]
internal sealed class Whirlwind : CardScript
{
    // Boost: deal 1 damage to each hero.
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Players.Count == 1) { if (s.Player.Form == Form.Hero) e.DamageCharacter(s, s.Player.IdentityId, 1); return; }
        GameEngine.EachPlayer(s, id, () => { if (s.Player.Form == Form.Hero) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1)); });
    }
    // Forced Interrupt: when Whirlwind attacks you, also resolve his attack against each other hero (local
    // multiplayer, M1.4): after his attack against you, he attacks each other player in hero form, in player order.
    const string Each = "whirlwind:each";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.SourceId != id || ev.AtAlly || s.Players.Count == 1 || s.Counters.ContainsKey(Each + id)) yield break;
        var attacked = s.CurrentPlayer;
        var others = GameEngine.EachPlayerEffects(s, id, () => s.CurrentPlayer != attacked && s.Player.Form == Form.Hero ? [new Effect(EffectKind.Activate, id, Detail: "attack")] : []);
        if (others.Count == 0) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () => s.Counters[Each + id] = 1, Effects: [.. others, new(EffectKind.Chosen, id, Detail: "each-done")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "each-done") s.Counters.Remove(Each + effect.SourceId); }
}

[Card("01131")]
internal sealed class TigerShark : CardScript
{
    // Forced Response: after Tiger Shark attacks, give him a tough status card.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => s.Cards[id].Status.Tough = 1);
    }
    // Boost: give the villain a tough status card.
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => s.Villain.Status.Tough = 1;
}

[Card("01132")]
internal sealed class Melter : CardScript
{
    // The engaged player must defend against Melter's attacks with an ally they control, if able.
    public override bool MustDefendWithAlly(Activation a) => true;
    // Boost: exhaust each ally you control.
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        foreach (var ally in s.Zones[Zone.Allies]) s.Cards[ally].Ready = false;
    }
}

[Card("01133")]
internal sealed class MastersOfMayhem : CardScript
{
    // When Revealed: each Masters of Evil minion attacks the hero it is engaged with. If no attacks
    // were made this way, search the encounter deck and discard pile for a Masters of Evil minion
    // and put it into play engaged with you, then shuffle the encounter deck. A stunned minion's
    // attack is replaced by removing the stun, and an alter-ego is not a hero, so neither attacks.
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        // Each attacks the hero it is engaged with, as that player (minions are shared by the game area; Q2 minion audit).
        var minions = s.Zones[Zone.Minions].Where(m => MastersOfEvil.Minion(e.Definition(s, m)) && GameEngine.AsEngagedPlayer(s, m, () => s.Player.Form == Form.Hero)).ToList();
        if (minions.Any(m => s.Cards[m].Status.Stunned == 0))
        {
            e.Prepend(s, [.. minions.SelectMany(m => GameEngine.AsCharacterPlayerOf(s, s.Players.IndexOf(GameEngine.EngagedPlayer(s, m)), new Effect(EffectKind.Activate, m, id, Detail: "attack")))]);
            return;
        }
        foreach (var m in minions) s.Cards[m].Status.Stunned = 0;
        var found = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(x => MastersOfEvil.Minion(e.Definition(s, x)));
        if (found is not null) e.PutMinionIntoPlay(s, found);
        Operations.Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
