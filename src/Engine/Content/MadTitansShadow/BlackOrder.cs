using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MadTitansShadow;

// The Mad Titan's Shadow modular sets Black Order and Armies of Titan: they work with every supported villain.
internal static class TitanArmies
{
    public static bool BlackOrderMinion(CardDefinition d) => d.Type == "minion" && d.Traits.Contains("Black Order");
    public static void ToughenVillain(GameEngine e, GameState s, string source)
    {
        if (!e.EnemyTargets(s).Contains(s.Villain.CardId)) return;
        e.EnemyStatus(s, s.Villain.CardId).Tough = 1;
        Emit(s, "Status", e.TargetName(s, s.Villain.CardId) + " gains a tough status card.", source, s.Villain.CardId);
    }
}
// Black Dwarf. [star] Black Dwarf's attacks gain overkill.
[Card("21085")]
internal sealed class BlackDwarf : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Overkill && source == target ? 1 : 0;
}
// Supergiant. Quickstrike. [star] Forced Response: after Supergiant attacks and damages a character, that character is stunned.
[Card("21086")]
internal sealed class Supergiant : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.SourceId != id || ev.Amount == 0 || ev.TargetId is not { } target) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            if (target == s.Player.IdentityId) s.Player.Status.Stunned = 1;
            else if (s.Zones[Zone.Allies].Contains(target)) s.Cards[target].Status.Stunned = 1;
            else return;
            Emit(s, "Status", "Supergiant stuns " + e.TargetName(s, target) + ".", id, target);
        });
    }
}
// The Black Order (side scheme). While a Black Order minion is in play, threat cannot be removed from this side scheme.
[Card("21087")]
internal sealed class TheBlackOrder : CardScript
{
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) => s.Zones[Zone.Minions].Any(m => TitanArmies.BlackOrderMinion(e.Definition(s, m)));
}
// When Revealed: each minion engaged with a player activates against that player. Each player who is not engaged with a
// minion searches the encounter deck and discard pile for a Black Order minion and puts it into play engaged with them.
// Shuffle the encounter deck. (Sentence by sentence: the minions found do not activate.)
[Card("21088")]
internal sealed class BloodToSpare : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var activations = s.Zones[Zone.Minions].ToList().SelectMany(m => GameEngine.AsCharacterPlayerOf(s, s.Players.IndexOf(GameEngine.EngagedPlayer(s, m)), new Effect(EffectKind.Activate, m, id, Detail: "normal")));
        e.Prepend(s, [.. activations, new Effect(EffectKind.Chosen, id, Detail: "search")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        for (var p = 0; p < s.Players.Count; p++)
        {
            if (s.Players[p].Eliminated || s.Zones[Zone.Minions].Any(m => GameEngine.EngagedPlayer(s, m) == s.Players[p])) continue;
            var found = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => TitanArmies.BlackOrderMinion(e.Definition(s, c)));
            if (found is not null) AsPlayer(s, p, () => e.PutMinionIntoPlay(s, found));
        }
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Black Order Infantry. Guard. When Defeated: give the villain a tough status card (after an overkill attack's damage to
// the villain: FFG ruling 141). [star] Boost: give the villain a tough status card.
[Card("21089")]
internal sealed class BlackOrderInfantry : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id) yield return new(id, AbilityType.ForcedResponse, Resolve: () => TitanArmies.ToughenVillain(e, s, id));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => TitanArmies.ToughenVillain(e, s, id);
}
// Outrider. When Revealed: discard 1 card at random from your hand. [star] Boost: the same.
[Card("21090")]
internal sealed class Outrider : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) { if (s.Zones[Zone.Hand].Count > 0) e.RandomDiscard(s); }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (s.Zones[Zone.Hand].Count > 0) e.RandomDiscard(s); }
}
// Landing Craft (side scheme). When Defeated: discard cards from the top of the encounter deck until a minion is discarded.
// Put that minion into play engaged with the player who defeated this scheme (the player acting now).
[Card("21091")]
internal sealed class LandingCraft : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { if (e.DiscardUntil(s, d => d.Type == "minion") is { } minion) e.PutMinionIntoPlay(s, minion); });
    }
}
