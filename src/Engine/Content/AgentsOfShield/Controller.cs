using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50029")]
internal sealed class PressConference : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s,id,Zone.Supports);
        s.Cards[id].Ready = true;
        e.EntersPlay(s,id);
    }
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Supports].Contains(id) && s.Player.Form == Form.AlterEgo && s.Cards[s.Player.IdentityId].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s,s.Player.IdentityId);
        e.Discard(s,id);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.VillainPhaseBegan && s.Zones[Zone.Supports].Contains(id))
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        foreach (var card in s.Zones[Zone.Supports].Where(c => e.Definition(s,c).Type == "support").ToArray())
            Controller.Remove(e,s,card);
    }
}

[Card("50030","50033")]
internal sealed class Controller : CardScript
{
    internal static IEnumerable<string> Supports(GameEngine e, GameState s) =>
        GameEngine.AreaPlayers(s).SelectMany(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Supports])
            .Where(c => e.Definition(s,c).Type == "support");

    internal static void Remove(GameEngine e, GameState s, string card)
    {
        var type = e.CounterType(s,card);
        if (s.Cards[card].Counters.GetValueOrDefault(type) > 0)
            e.SpendCounter(s,card,type,e.Definition(s,card).Rules.Has(Keyword.Uses));
    }

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.SourceId == id && ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id) => HandleEffect(e,s,new(EffectKind.Chosen,id));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } target) Remove(e,s,target);
        else
        {
            var options = Supports(e,s).Where(c => s.Cards[c].Counters.GetValueOrDefault(e.CounterType(s,c)) > 0)
                .Select(c => (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,effect.SourceId,c)})).ToList();
            if (options.Count > 0) { e.Pause(s,effect.SourceId,"Remove a counter from a support.",options); return; }
        }
        if (s.Zones[Zone.Environments].FirstOrDefault(c => s.Cards[c].DefinitionId == "50032") is { } environment)
            e.PutFacedownMinion(s,environment);
    }
}

[Card("50031")]
internal sealed class ArmyOfTheControlled : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var environment = s.Zones[Zone.SetAside].Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.EncounterDeck])
            .FirstOrDefault(c => s.Cards[c].DefinitionId == "50032");
        if (environment == null) return;
        var shuffle = s.Cards[environment].Zone == Zone.EncounterDeck;
        s.Cards[environment].Pile = null;
        e.PutEnvironmentIntoPlay(s,environment);
        if (shuffle) Shuffle(s,Zone.EncounterDeck,e.Rng);
    }

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,Detail:"discard")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var remaining = effect.Amount;
        if (effect.Detail == "discard")
        {
            var minions = s.Zones[Zone.Minions].Where(c => e.HasTrait(s,c,"Controlled")).ToArray();
            foreach (var minion in minions) e.Discard(s,minion);
            remaining = minions.Length;
        }
        else e.PlaceCounters(s,effect.SourceId,effect.TargetId!,1);
        if (remaining == 0) return;
        var options = Controller.Supports(e,s).Select(c => (c,e.TargetName(s,c),
            new List<Effect>{new(EffectKind.Chosen,effect.SourceId,c,remaining-1)})).ToList();
        if (options.Count > 0) e.Pause(s,effect.SourceId,"Place a counter on a support.",options);
    }
}

[Card("50032")]
internal sealed class ControlledInnocents : CardScript
{
    public override CardDefinition? FacedownMinionDefinition { get; } =
        new("facedown-minion","Controlled","minion","encounter",0,false,1,1,0,0,0,0,"",["Controlled"],[],Scheme:1);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId is { } target && e.HasTrait(s,target,"Controlled"))
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.AddThreat,id,s.MainScheme.CardId,1)]);
    }
}
