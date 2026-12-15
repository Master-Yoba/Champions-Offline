using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SpiderHam;

// Spider-Ham's nemesis set: Nefarious Trap, The Green Gobbler, Gobbler Glider, "Feast on This!".
internal static class Gobbler
{
    public const string Code = "30026";
    public static string? InPlay(GameState s) => s.Zones[Zone.Minions].FirstOrDefault(m => s.Cards[m].DefinitionId == Code);
}
// Nefarious Trap. When Defeated: The Green Gobbler attacks the player who defeated this scheme. If The Green Gobbler is not in
// play, search the encounter deck and discard pile for him and put him into play engaged with that player.
[Card("30025")]
internal sealed class NefariousTrap : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Amount: s.CurrentPlayer, Detail: "gobbler")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "gobbler") return;
        var id = effect.SourceId; var player = effect.Amount;
        if (s.Players[player].Eliminated) return;
        if (Gobbler.InPlay(s) is { } gobbler) { e.Prepend(s, [.. GameEngine.AsCharacterPlayerOf(s, player, new Effect(EffectKind.Activate, gobbler, id, Detail: "attack"))]); return; }
        var found = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == Gobbler.Code);
        var searched = found is not null && s.Zones[Zone.EncounterDeck].Contains(found);
        if (found is not null) { AsPlayer(s, player, () => e.PutMinionIntoPlay(s, found)); Emit(s, "Search", "Nefarious Trap: The Green Gobbler enters play.", id, found); }
        if (searched || found is null) Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// The Green Gobbler. Forced Response: after The Green Gobbler engages you, discard all counters from each card you control (toon
// counters on your identity included; a card with uses and no counters left is discarded: RR Uses).
[Card(Gobbler.Code)]
internal sealed class TheGreenGobbler : CardScript
{
    static bool Kept(string counter) => counter == "threat" || counter.StartsWith("internal:", StringComparison.Ordinal) || counter.StartsWith("event:", StringComparison.Ordinal);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardEnteredPlay || ev.SourceId != id || !s.Zones[Zone.Minions].Contains(id) || !GameEngine.EngagedWithYou(s, id)) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            var removed = 0;
            foreach (var card in s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades]).Where(c => Controls(s, c)).Prepend(s.Player.IdentityId).ToList())
            {
                var counters = s.Cards[card].Counters.Keys.Where(k => !Kept(k)).ToList();
                if (counters.Count == 0) continue;
                removed += counters.Sum(k => s.Cards[card].Counters[k]);
                foreach (var k in counters) s.Cards[card].Counters.Remove(k);
                if (e.Definition(s, card).Rules.Has(Keyword.Uses) && card != s.Player.IdentityId) e.Discard(s, card);
            }
            Emit(s, "Counter", $"The Green Gobbler discards {removed} counter(s) from your cards.", id);
        });
    }
}
// Gobbler Glider. Surge. Attach to The Green Gobbler. If you cannot, attach to a minion. Attached minion gains the [[Aerial]]
// trait.
[Card("30027")]
internal sealed class GobblerGlider : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => Gobbler.InPlay(s) is { } gobbler ? [gobbler] : [.. s.Zones[Zone.Minions]];
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target ? ["Aerial"] : [];
}
// "Feast on This!". When Revealed: take 2 damage. You are confused. If you are already confused, this card gains surge.
[Card("30028")]
internal sealed class FeastOnThis : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Confused > 0) e.Surge(s, id);
        else { s.Player.Status.Confused = 1; Emit(s, "Status", "\"Feast on This!\": you are confused.", id); }
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2));
    }
}
