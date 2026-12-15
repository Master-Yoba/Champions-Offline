using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// Scenario #3 of The Galaxy's Most Wanted, Escape the Museum (docs/rules/galaxys-most-wanted-rules.md). One two-sided
// villain card: Collector A1 (B1 for expert) flips to A2 (B2) instead of being defeated, and A2 has infinite hit points
// until it flips back as the round ends. The players win by thwarting the main schemes; completing any stage loses.
// Ship Command starts set aside (content/scenarios.json setAsideSets).
internal static class Escape
{
    public const string Labyrinth = "16085a", MuseumShip = "16085b";
}
// [star] Collector gets +X SCH and +X ATK, where X is the main scheme's current stage number. Forced Interrupt: when
// Collector would be defeated, remove 3 per player threat from the main scheme and flip this card instead.
[Card("16080a", "16081a")]
internal sealed class CollectorFront : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat is Stat.Scheme or Stat.Attack && s.Zones[Zone.Villain].Contains(source) ? e.MainSchemeStageNumber(s) : 0;
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id)
    {
        var villain = s.Villains.First(v => v.CardId == id);
        e.RemoveMainSchemeThreat(s, id, 3 * GameEngine.PlayerCount(s));
        e.FlipEncounter(s, id, s.Cards[id].DefinitionId[..^1] + "b");
        villain.MaxHealth = villain.Health = GameEngine.InfiniteHitPoints;
        return true;
    }
}
// Collector cannot be defeated (infinite hit points). Forced Interrupt: when the round ends, flip this card, then set
// Collector's hit point dial to his printed hit points.
[Card("16080b", "16081b")]
internal sealed class CollectorWounded : CardScript
{
    public override bool InfiniteHitPoints => true;
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id) => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.RoundEnded || !s.Zones[Zone.Villain].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            e.FlipEncounter(s, id, s.Cards[id].DefinitionId[..^1] + "a");
            var villain = s.Villains.First(v => v.CardId == id);
            villain.MaxHealth = villain.Health = e.VillainHitPoints(s, id);
            Emit(s, "HitPoints", $"Collector's hit points reset to {villain.Health}.", id);
        });
    }
}
// The Missing Milano 1A. Setup: put the Library Labyrinth environment into play; set aside the Ship Command set (data).
[Card("16082a")]
internal sealed class MissingMilanoSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == Escape.Labyrinth) is { } labyrinth) e.PutEnvironmentIntoPlay(s, labyrinth);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// The Missing Milano 1B and Lost in the Museum 2B. Forced Interrupt: when the last threat is removed from this scheme,
// advance to the next stage (the players win by advancing). If this stage is completed, the players lose the game.
[Card("16082b", "16083b")]
internal sealed class EscapeStage : CardScript
{
    public override bool AdvancesWhenCleared => true;
    public override bool TakesOverCompletion(GameEngine e, GameState s, string id) => true;
    public override void MainSchemeCompleted(GameEngine e, GameState s, string id) =>
        e.EndGame(s, "Defeat", $"{e.Definition(s, id).Name} was completed. Collector wins.");
}
// Lost in the Museum 2A. When Revealed: put the set-aside Milano into play under the first player's control.
[Card("16083a")]
internal sealed class LostInTheMuseumReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == Milano.Code) is { } milano) e.PutEncounterSupportIntoPlay(s, milano);
    }
}
// The Great Escape 3A. When Revealed: flip Library Labyrinth; place 1 acceleration token on the main scheme; shuffle the
// remaining set-aside Ship Command cards into the encounter deck.
[Card("16084a")]
internal sealed class GreatEscapeReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.Environments].FirstOrDefault(c => s.Cards[c].DefinitionId == Escape.Labyrinth) is { } labyrinth) e.FlipEncounter(s, labyrinth, Escape.MuseumShip);
        e.PlaceAccelerationToken(s);
        Emit(s, "Acceleration", "The Great Escape: 1 acceleration token.", id);
        var ship = s.Zones[Zone.SetAside].Where(c => e.Definition(s, c).SetCode == "ship_command").ToList();
        foreach (var card in ship) Move(s, card, Zone.EncounterDeck);
        if (ship.Count > 0) { Shuffle(s, Zone.EncounterDeck, e.Rng); Emit(s, "Shuffle", "The rest of Ship Command is shuffled into the encounter deck.", id); }
    }
}
// The Great Escape 3B. First Player Action: exhaust the Milano → remove 3 threat from here. If there is no threat here,
// the players win the game. Completing it, the last stage, loses.
[Card("16084b")]
internal sealed class GreatEscape : MilanoThwart
{
    public override string? WinCondition(GameEngine e, GameState s, string id) => s.MainScheme.Threat == 0 ? "The players escaped the museum!" : null;
}
// Library Labyrinth. "This way?" — Hero Action: deal yourself 1 facedown encounter card → remove 5 threat from the main
// scheme (limit once per round per player). The environment removes the threat, so crisis does not stop it (FFG ruling,
// Nov 2024).
[Card(Escape.Labyrinth)]
internal sealed class LibraryLabyrinth : CardScript
{
    static string Limit(GameState s) => "library-labyrinth:" + s.Player.Id;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.MainScheme.Threat > 0 && s.RoundUses.GetValueOrDefault(Limit(s)) == 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Limit(s));
        e.DealEncounter(s);
        e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 5, Detail: GameEngine.ByEncounterCard));
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "This way? Take an encounter card: remove 5 threat";
}
// Museum Ship. "Hold on to your butts!" — Forced Interrupt: when the villain phase begins, choose one: exhaust the Milano →
// assign 2 per player indirect damage among players; or assign 3 per player indirect damage among players.
[Card(Escape.MuseumShip)]
internal sealed class MuseumShip : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.VillainPhaseBegan && s.Zones[Zone.Environments].Contains(id))
            yield return new(id, AbilityType.ForcedInterrupt, Effects: [new(EffectKind.Chosen, id, Detail: "offer")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var players = GameEngine.PlayerCount(s);
        Effect Indirect(int amount) => new(EffectKind.IndirectDamage, id, Amount: amount * players, Detail: GameEngine.AmongPlayers);
        if (effect.Detail == "milano") { Milano.Exhaust(s, id); e.Prepend(s, Indirect(2)); return; }
        var three = $"Assign {3 * players} indirect damage among players";
        if (!Milano.Ready(s)) { e.Prepend(s, Indirect(3)); return; }
        e.Pause(s, id, "Museum Ship: choose one.",
            [("milano", $"Exhaust the Milano: assign {2 * players} indirect damage among players", [new(EffectKind.Chosen, id, Detail: "milano")]), ("three", three, [Indirect(3)])]);
    }
}
// When Revealed (Alter-Ego): exhaust your identity; Collector schemes. (Hero): you are stunned; Collector attacks you.
// Boost: give Collector a tough status card.
[Card("16086")]
internal sealed class IHaveYouNow : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.AlterEgo)
        {
            if (s.Cards[s.Player.IdentityId].Ready) Exhaust(s, s.Player.IdentityId);
            e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "scheme"));
            return;
        }
        s.Player.Status.Stunned = 1; Emit(s, "Status", "I Have You Now!: you are stunned.", id);
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack"));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { e.EnemyStatus(s, s.Villain.CardId).Tough = 1; Emit(s, "Status", "Collector is tough.", id); }
}
// Incite 1. When Revealed: you are confused. If you are already confused, choose and discard 1 card you control.
[Card("16087")]
internal sealed class ImpossibleGeometry : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Confused == 0) { s.Player.Status.Confused = 1; Emit(s, "Status", "Impossible Geometry: you are confused.", id); return; }
        var cards = s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades]).Where(c => Controls(s, c) && !e.Definition(s, c).Rules.Has(Keyword.Permanent)).ToList();
        if (cards.Count == 0) return;
        e.Pause(s, id, "Impossible Geometry: discard a card you control.", cards.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList());
    }
}
