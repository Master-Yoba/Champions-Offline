using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45025")]
internal sealed class FearTheFuture : CoreSet.ObligationCard
{
    protected override string ConsequenceLabel => "Discard all resource cards in your hand. If none, this gains surge.";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        var cards = Bishop.Resources(e,s);
        foreach (var card in cards) Move(s,card,Zone.PlayerDiscard);
        if (cards.Count == 0) e.Surge(s,id);
    }
}

[Card("45026","45028")]
internal sealed class TimeTravelers : CardScript
{
    static void Portal(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.SideSchemes].FirstOrDefault(c => s.Cards[c].DefinitionId == "45027") is {} scheme)
            e.Prepend(s,new Effect(EffectKind.AddThreat,id,scheme,2));
        else if (e.FindCard(s,d => d.Id == "45027") is {} found)
            e.Prepend(s,new Effect(EffectKind.RevealCard,found));
    }
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (s.Cards[id].DefinitionId == "45028") Portal(e,s,id);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (s.Cards[id].DefinitionId == "45026" && ev.Kind == EventKind.AllyDefeated &&
            s.Activation is { Attack:true } a && a.EnemyId == id && a.TargetId == ev.SourceId)
            yield return new(id,AbilityType.ForcedResponse,Resolve:() => Portal(e,s,id));
    }
}

[Card("45027")]
internal sealed class PortalThroughTime : CardScript
{
    public override void OnEncounterRevealed(GameEngine e, GameState s, string id, string revealed)
    {
        var limit = $"portal:{id}:{s.Phase}";
        if (s.Zones[Zone.SideSchemes].Contains(id) && e.HasTrait(s,revealed,"Temporal") && s.RoundUses.TryAdd(limit,1))
            e.Surge(s,revealed);
    }
}

[Card("45029")]
internal sealed class TemporalTrickery : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var hand = s.Zones[Zone.Hand];
        if (hand.Count == 0) return;
        int Icons(string card) => e.Definition(s,card).Resources.Sum(r => r.Amount);
        var most = hand.Max(Icons);
        e.Pause(s,id,"Discard a card with the most printed resources.",hand.Where(c => Icons(c) == most)
            .Select(c => (c,e.TargetName(s,c),new List<Effect> { new(EffectKind.Chosen,id,c,most) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        Move(s,x.TargetId!,Zone.PlayerDiscard);
        if (x.Amount > 0) e.Prepend(s,[.. s.Zones[Zone.SideSchemes].Prepend(s.MainScheme.CardId)
            .Select(c => new Effect(EffectKind.AddThreat,x.SourceId,c,x.Amount))]);
    }
}
