using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40006")]
internal sealed class TechnovirusPurge : CardScript
{
    // MC40 FAQ and post-1.5 rulings 62, 78. Supports are independent of their controller.
    public override bool AllowsThreatRemovalFrom(GameEngine e, GameState s, string source)
    {
        if (!s.Cards.TryGetValue(source, out var card)) return true;
        var d = e.Definition(s, source);
        if (d.Type is "event" or "upgrade")
        {
            var owner = s.Players.FirstOrDefault(p => p.Id == (card.ControllerId ?? card.OwnerId));
            return owner is null || s.Cards[owner.IdentityId].DefinitionId == "40001a";
        }
        return d.Type is not ("hero" or "alter_ego" or "ally" or "villain" or "leader" or "minion") || d.Name == "Cable";
    }
}

[Card("40031")]
internal sealed class TechnovirusResurgence : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var purge = s.Cards.Values.FirstOrDefault(c => c.OwnerId == s.Player.Id && c.DefinitionId == "40006");
        // Resolve overflow first. The first player can discard Purge itself (MC40 FAQ p. 21).
        e.Prepend(s, new Effect(EffectKind.Chosen, id, purge?.Id));
        if (purge?.Zone is Zone.PlayerDeck or Zone.PlayerDiscard or Zone.Hand or Zone.VictoryDisplay)
            e.PutSideSchemeIntoPlay(s, purge.Id);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } target && s.Zones[Zone.SideSchemes].Contains(target))
            e.AttachEncounterCard(s, effect.SourceId, target);
        else
        {
            e.Discard(s, effect.SourceId);
            e.DealEncounter(s);
        }
    }
}

[Card("40018", "40019", "40020", "40027", "51026", "40054", "40059")]
internal sealed class SchemeReward : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.SchemeDefeated || ev.TargetId != id) yield break;
        yield return new(id, AbilityType.ForcedResponse, Effects: GameEngine.AreaPlayers(s).SelectMany(p =>
            GameEngine.AsCharacterPlayerOf(s, s.Players.IndexOf(p), new Effect(EffectKind.Chosen, id, Detail: "reward"))).ToList());
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        var code = s.Cards[id].DefinitionId;
        if (code == "40020") { e.GainTough(s, s.Player.IdentityId); return; }
        if (code == "40054")
        {
            if (effect.TargetId is {} minion) { e.Discard(s, minion); return; }
            var options = s.Zones[Zone.Minions].Where(c => !e.HasTrait(s, c, "Elite") && e.CanLeavePlay(s, c))
                .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "discard") })).ToList();
            if (options.Count > 0) e.Pause(s, id, "Take Out the Guards: discard a non-Elite minion?", options, true);
            return;
        }
        if (effect.Detail == "reward")
        {
            e.Pause(s, id, e.Definition(s, id).Name + ": search your deck and discard pile?",
                [("search", "Search", [new(EffectKind.Chosen, id, Detail: "search")])], true);
            return;
        }
        if (effect.Detail == "search")
        {
            bool Eligible(string card)
            {
                var d = e.Definition(s, card);
                return (code switch {
                    "40018" => d.Type == "ally",
                    "40019" => d.Type == "upgrade" && d.Cost <= 3 && e.HasTrait(s, card, "Weapon"),
                    "40059" => d.Type == "upgrade" && d.SetCode == e.Catalog.Definitions[e.Identity(s).HeroFace].SetCode,
                    "40027" or "51026" => d.Type == "support" && d.Cost <= 3,
                    _ => false
                }) && e.CanPutPermanent(s, card);
            }
            var options = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(Eligible)
                .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "put") })).ToList();
            options.Add(("done", "Finish search", [new(EffectKind.Chosen, id, Detail: "put")]));
            e.Pause(s, id, e.Definition(s, id).Name + ": choose a card to put into play.", options);
            return;
        }
        if (effect.Detail == "put")
        {
            if (effect.TargetId is {} card) e.PutPlayerCard(s, card);
            Shuffle(s, Zone.PlayerDeck, e.Rng);
        }
    }
}
