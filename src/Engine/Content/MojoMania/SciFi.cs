using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MojoMania;

[Card("39053")]
internal sealed class MojoRunner : Show
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Toughness && s.Cards[target].Zone is Zone.Minions or Zone.Allies ? 1 : 0;
}

[Card("39054","39055","39056","39057","39058")]
internal sealed class CyberMinion : CardScript
{
    public override void InitializeInPlay(GameEngine e, GameState s, string id)
    {
        if (s.Phase == Phase.Mulligan && s.Cards[id].DefinitionId is "39054" or "39058")
            s.Cards[id].Counters[GameEngine.RevealAfterMulligan] = 1;
    }

    public override int? AttackDamageCap(GameEngine e, GameState s, string id, string target) =>
        id == target && s.Cards[id].DefinitionId == "39055" ? 2 : null;

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (s.Phase == Phase.Mulligan || ev.SourceId != id) yield break;
        switch (s.Cards[id].DefinitionId)
        {
            case "39054" or "39058" when ev.Kind == EventKind.CardEnteredPlay:
            case "39056" when ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed:
                yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id)]);
                break;
            case "39057" when ev.Kind == EventKind.AttackInitiated && !ev.AtAlly:
                yield return new(id, AbilityType.ForcedInterrupt, Effects: [new(EffectKind.IndirectDamage, id, Amount: 2)]);
                break;
        }
    }

    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "39054": ExhaustChoice(e, s, id, false); break;
            case "39055": s.Player.Status.Stunned = 1; break;
            case "39057": e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 2)); break;
        }
    }

    static void ExhaustChoice(GameEngine e, GameState s, string id, bool damage)
    {
        var choices = s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready)
            .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, damage ? 1 : 0) })).ToList();
        if (choices.Count > 0) e.Pause(s, id, "Exhaust a character you control.", choices);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        var id = x.SourceId;
        switch (s.Cards[id].DefinitionId)
        {
            case "39054":
                if (x.TargetId is not {} character) { ExhaustChoice(e, s, id, true); return; }
                Exhaust(s, character);
                if (x.Amount > 0) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, character, 1));
                break;
            case "39056":
                if (x.Amount > 0) return; // Multi-select completion.
                var counters = s.Cards[id].Counters;
                var count = counters["magnetic"] = counters.GetValueOrDefault("magnetic") + 1;
                var choices = s.Zones[Zone.Hand].Where(c => e.Discardable(s, c)).Select(c =>
                    (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList();
                count = Math.Min(count, choices.Count);
                if (count > 0) e.PauseMulti(s, id, $"Discard {count} card(s).", choices, count, count);
                break;
            case "39058":
                if (x.TargetId is {} upgrade)
                {
                    e.Discard(s, upgrade);
                    Move(s, upgrade, Zone.Captured);
                    s.Cards[upgrade].AttachedTo = id;
                    return;
                }
                var upgrades = s.Zones[Zone.Upgrades].Select(c =>
                    (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList();
                if (upgrades.Count > 0) e.Pause(s, id, "Place an upgrade under Toad 2.0.", upgrades);
                break;
        }
    }
}

[Card("39059")]
internal sealed class IceTeroid : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword is Keyword.Guard or Keyword.Patrol && s.Cards[target].Zone == Zone.Minions ? 1 : 0;

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.RoundEnded)
            yield return new(id, AbilityType.ForcedInterrupt, Effects: [new(EffectKind.Chosen, id)]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        if (x.TargetId is {} minion)
        {
            e.PutMinionIntoPlay(s, minion);
            Shuffle(s, Zone.EncounterDeck, e.Rng);
            return;
        }
        if (s.CurrentPlayer != s.FirstPlayer)
        {
            e.Prepend(s, [.. GameEngine.AsCharacterPlayerOf(s, s.FirstPlayer, x)]);
            return;
        }
        var options = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard])
            .Where(c => e.Definition(s, c).Type == "minion").OrderBy(c => e.Definition(s, c).Name, StringComparer.Ordinal)
            .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { x with { TargetId = c } })).ToList();
        if (options.Count > 0) e.Pause(s, x.SourceId, "Put a minion into play engaged with you.", options);
        else Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
