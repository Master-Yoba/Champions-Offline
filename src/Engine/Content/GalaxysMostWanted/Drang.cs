using MarvelChampions.Local.Engine.Content.GreenGoblin;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// Scenario #1 of The Galaxy's Most Wanted, Brotherhood of Badoon (docs/rules/galaxys-most-wanted-rules.md).
// Charge Up — Special: place 1 barrage counter on the Badoon Ship; then, at 4 or more, deal 2 indirect damage to each
// player and remove all barrage counters. Other cards resolve it; without the Badoon Ship in play nothing happens.
internal static class BadoonShip
{
    public const string Code = "16063";
    public static void ChargeUp(GameEngine e, GameState s, string source)
    {
        if (s.Zones[Zone.Environments].FirstOrDefault(c => s.Cards[c].DefinitionId == Code) is not { } ship) return;
        var barrage = s.Cards[ship].Counters["barrage"] = s.Cards[ship].Counters.GetValueOrDefault("barrage") + 1;
        Emit(s, "ChargeUp", $"Charge Up: {barrage} barrage counter(s) on the Badoon Ship.", ship, source);
        if (barrage < 4) return;
        s.Cards[ship].Counters.Remove("barrage");
        Emit(s, "ChargeUp", "The Badoon Ship fires: 2 indirect damage to each player.", ship);
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, ship, () => [new Effect(EffectKind.IndirectDamage, ship, Amount: 2)])]);
    }
    // "After [this enemy] schemes / activates": a forced response resolving Charge Up.
    public static Trigger Response(GameEngine e, GameState s, string id) => new(id, AbilityType.ForcedResponse, Resolve: () => ChargeUp(e, s, id));
}
[Card(BadoonShip.Code)] internal sealed class BadoonShipEnvironment : CardScript;

// Drang (I) and (II): Forced Response: after Drang schemes, resolve Charge Up.
internal class DrangVillain : CardScript
{
    protected virtual bool AfterAttacks => false;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.SourceId == id && (ev.Kind == EventKind.EnemySchemed || AfterAttacks && ev.Kind == EventKind.EnemyAttacked)) yield return BadoonShip.Response(e, s, id);
    }
}
[Card("16058")] internal sealed class DrangI : DrangVillain;
// When Revealed: if Drang's Spear is in play, give Drang 1 facedown boost card; otherwise, search the encounter deck and
// discard pile for Drang's Spear, reveal it, and shuffle the encounter deck.
[Card("16059")]
internal sealed class DrangII : DrangVillain
{
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.Attachments].Any(a => s.Cards[a].DefinitionId == DrangsSpear.Code)) { e.GiveFacedownBoost(s); return; }
        e.SearchAndReveal(s, d => d.Id == DrangsSpear.Code, discardPile: true);
    }
}
// When Revealed: discard the top 4 per player cards of the encounter deck; each minion discarded this way is put into
// play engaged with the player engaged with the fewest minions (ties: the first in player order), without When Revealed
// text; once all have engaged, their quickstrike attacks, then their responses (FFG ruling, Nov 2024). Forced Response:
// after Drang activates, resolve Charge Up.
[Card("16060")]
internal sealed class DrangIII : DrangVillain
{
    protected override bool AfterAttacks => true;
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        var engaged = GameEngine.AreaPlayers(s).ToDictionary(p => p, p => s.Zones[Zone.Minions].Count(m => GameEngine.EngagedPlayer(s, m) == p));
        var minions = new List<(string, int)>();
        foreach (var card in e.DiscardEncounterCards(s, 4 * GameEngine.PlayerCount(s)).Where(c => e.Definition(s, c).Type == "minion" && s.Cards[c].Zone == Zone.EncounterDiscard))
        {
            var fewest = engaged.MinBy(x => x.Value).Key; engaged[fewest]++;
            minions.Add((card, s.Players.IndexOf(fewest)));
        }
        if (minions.Count > 0) e.PutMinionsIntoPlay(s, id, minions);
    }
}

// Terrestrial Invasion 1A. Setup: put the Badoon Ship environment and the Milano support into play.
[Card("16061a")]
internal sealed class TerrestrialInvasionSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == BadoonShip.Code) is { } ship) e.PutEnvironmentIntoPlay(s, ship);
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == Milano.Code) is { } milano) e.PutEncounterSupportIntoPlay(s, milano);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Terrestrial Invasion 1B and Bombardment. Forced Response: after resolving step one of the villain phase, resolve Charge
// Up. First Player Action: exhaust the Milano → remove 3 threat from this scheme.
[Card("16061b", "16067")]
internal sealed class ChargingScheme : MilanoThwart
{
    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id) => BadoonShip.ChargeUp(e, s, id);
}
// Protect the Planet 2A. When Revealed: resolve Charge Up.
[Card("16062a")]
internal sealed class ProtectThePlanetReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id) => BadoonShip.ChargeUp(e, s, id);
}
// Protect the Planet 2B. Forced Response: after resolving step one of the villain phase, resolve Charge Up. First Player
// Action: exhaust the Milano → remove 3 threat from this scheme or deal 3 damage to a minion. Completing it loses.
[Card("16062b")]
internal sealed class ProtectThePlanet : MilanoAction
{
    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id) => BadoonShip.ChargeUp(e, s, id);
    protected override bool Usable(GameEngine e, GameState s, string id) => s.MainScheme.Threat > 0 || s.Zones[Zone.Minions].Count > 0;
    protected override void Resolve(GameEngine e, GameState s, string id)
    {
        var choices = new List<(string, string, List<Effect>)>();
        if (s.MainScheme.Threat > 0) choices.Add(("threat", "Remove 3 threat from Protect the Planet", [new(EffectKind.RemoveThreat, id, id, 3, Detail: GameEngine.ByEncounterCard)]));
        choices.AddRange(s.Zones[Zone.Minions].Select(m => (m, "Deal 3 damage to " + e.TargetName(s, m), new List<Effect> { new(EffectKind.Damage, id, m, 3) })));
        e.Pause(s, id, "Protect the Planet: remove 3 threat or deal 3 damage to a minion.", choices);
    }
}

// Attach to Drang. Drang gains stalwart. Hero Action: spend [mental][physical][physical] resources → discard this card.
[Card(Code)]
internal sealed class DrangsSpear : RemoveAttachment
{
    public const string Code = "16064";
    protected override string Symbols => "Mental,Physical,Physical";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Stalwart && s.Cards[source].AttachedTo == target ? 1 : 0;
}
// Forced Response: after Badoon Engineer engages you or activates against you, resolve Charge Up. Boost: resolve Charge Up.
[Card("16065")]
internal sealed class BadoonEngineer : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.SourceId == id && ev.Kind is EventKind.CardEnteredPlay or EventKind.EnemyAttacked or EventKind.EnemySchemed && s.Zones[Zone.Minions].Contains(id)) yield return BadoonShip.Response(e, s, id);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => BadoonShip.ChargeUp(e, s, id);
}
// Blockade (hinder 2 per player, crisis), Oppressive Armada (hinder 3 per player, hazard) and Spatial Positioning
// (amplify). First Player Action: exhaust the Milano → remove 3 threat from this scheme.
[Card("16066", "16068", "16069")] internal sealed class BadoonSideScheme : MilanoThwart;
