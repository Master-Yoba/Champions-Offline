using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MojoMania;

[Card("39041")]
internal sealed class GameOfMojos : Show
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HandSize && target == s.Player.IdentityId ? 1 : 0;
}

[Card("39042", "39043", "39044")]
internal sealed class FantasyMonster : CardScript
{
    static bool Printed(GameEngine e, GameState s, string source, string symbol) =>
        s.Cards.ContainsKey(source) && e.Definition(s, source).Resources.Any(r => r.Symbol == symbol);

    public override bool PreventsDamage(GameEngine e, GameState s, string id, string source) =>
        s.Cards[id].DefinitionId == "39043" && !Printed(e, s, source, "Physical");
    public override int ModifyDamageTaken(GameEngine e, GameState s, string id, string source, int amount, bool piercing) =>
        s.Cards[id].DefinitionId switch
        {
            "39042" when Printed(e, s, source, "Energy") => 2 * amount,
            "39044" when Printed(e, s, source, "Mental") => amount + 1,
            _ => amount
        };

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyDefeated || ev.TargetId != id) yield break;
        List<Effect> effects = s.Cards[id].DefinitionId switch
        {
            "39042" => GameEngine.EachPlayerEffects(s, id, () => [new(EffectKind.Draw, id, Amount: 4)]),
            "39043" => [new(EffectKind.Target, id, Amount: 2, Detail: "scheme")],
            _ => [new(EffectKind.Chosen, id)]
        };
        yield return new(id, AbilityType.ForcedResponse, Effects: effects);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } ally) { e.PutAlly(s, ally); return; }
        var options = s.Zones[Zone.PlayerDiscard].Where(c => e.CanPutAlly(s, c))
            .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { effect with { TargetId = c } })).ToList();
        if (options.Count > 0) e.Pause(s, effect.SourceId, "Troll: put an ally into play?", options, optional: true);
    }
}

[Card("39045")]
internal sealed class FetchQuest : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.PutSideSchemeIntoPlay(s, id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: GameEngine.EachPlayerEffects(s, id,
                () => [new(EffectKind.Chosen, id, Detail: "offer")]));
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "offer")
        {
            if (s.Zones[Zone.PlayerDeck].Count > 0)
                e.Pause(s, id, "Fetch Quest: search your deck?",
                    [("search", "Search", [effect with { Detail = "search" }])], optional: true);
            return;
        }
        if (effect.Detail == "search")
        {
            var options = s.Zones[Zone.PlayerDeck].Where(c => e.CanPlayFromDeckWithoutResourceCost(s, c))
                .OrderBy(c => e.Definition(s, c).Name, StringComparer.Ordinal)
                .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "play") })).ToList();
            options.Add(("skip", "Shuffle without playing a card", [new(EffectKind.Chosen, id, Detail: "shuffle")]));
            e.Pause(s, id, "Play a card ignoring its resource cost.", options);
            return;
        }
        if (effect.TargetId is { } card)
        {
            // Complete the play and its prompts before the next player searches.
            var remaining = s.Queue.ToArray();
            s.Queue.Clear();
            e.PlayWithoutResourceCost(s, card);
            s.Queue.Add(new(EffectKind.Chosen, id, Detail: "shuffle"));
            s.Queue.AddRange(remaining);
        }
        else Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}

[Card("39046")]
internal sealed class ManaDrain : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Pause(s, id, "Mana Drain: choose a resource type.", new[] { "Mental", "Physical", "Energy" }
            .Select(symbol => (symbol, symbol, new List<Effect> { new(EffectKind.Chosen, id, Detail: symbol) })).ToList());

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "discard")
        {
            foreach (var card in s.Zones[Zone.Hand].Where(c => e.Definition(s, c).Resources.Any(r => r.Symbol == effect.TargetId)).ToList())
                Move(s, card, Zone.PlayerDiscard);
            return;
        }
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, effect.SourceId, () => [new(EffectKind.Draw, effect.SourceId, Amount: 2)]),
            .. GameEngine.EachPlayerEffects(s, effect.SourceId, () => [new(EffectKind.Chosen, effect.SourceId, effect.Detail, Detail: "discard")])]);
    }

    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var options = s.Zones[Zone.Hand].Where(c => e.Discardable(s, c)).Select(c =>
            (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList();
        if (options.Count > 0) e.Pause(s, id, "Mana Drain: discard a card.", options);
    }
}
