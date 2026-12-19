using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50080","50082")]
internal sealed class Abduction : CardScript
{
    static string? Scheme(GameState s) => s.Zones[Zone.SideSchemes].FirstOrDefault(c => s.Cards[c].DefinitionId == "50081");
    static string? Find(GameEngine e, GameState s)
    {
        if (Scheme(s) is { } existing) return existing;
        var card = s.Zones[Zone.EncounterDiscard].Concat(s.Zones[Zone.EncounterDeck]).FirstOrDefault(c => s.Cards[c].DefinitionId == "50081");
        if (card == null) return null;
        var shuffle = s.Cards[card].Zone == Zone.EncounterDeck;
        e.PutSideSchemeIntoPlay(s,card);
        if (shuffle) Shuffle(s,Zone.EncounterDeck,e.Rng);
        return card;
    }
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (Scheme(s) == null) { Find(e,s); return; }
        var allies = s.Zones[Zone.Allies].GroupBy(c => e.HitPoints(s,c)-s.Cards[c].Damage).OrderByDescending(g => g.Key).FirstOrDefault();
        if (allies == null) { e.Prepend(s,new Effect(EffectKind.AddThreat,id,Scheme(s),2)); return; }
        if (allies.Count() == 1) { e.Discard(s,allies.First()); return; }
        e.Pause(s,id,"Choose an ally to abduct.",allies.Select(c => (c,e.TargetName(s,c),
            new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => e.Discard(s,effect.TargetId!);
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Find(e,s) is not { } scheme) return;
        var count = s.Zones[Zone.PlayerDeck].Count;
        for (var n=0;n<count;n++)
        {
            var ally = e.DiscardTopOfDeck(s,1).FirstOrDefault();
            if (ally == null || e.Definition(s,ally).Type != "ally") continue;
            Move(s,ally,Zone.Captured);
            s.Cards[ally].AttachedTo = scheme;
            AbductSuperhumans.Add(e,s,scheme,ally);
            break;
        }
    }
}

[Card("50081")]
internal sealed class AbductSuperhumans : CardScript
{
    public override bool KeepCapturedOnLeave => true;
    public override int AccelerationIcons(GameEngine e, GameState s, string id) => s.Cards[id].Counters.GetValueOrDefault("acceleration");
    internal static void Add(GameEngine e, GameState s, string id, string ally)
    {
        var counters = s.Cards[id].Counters;
        counters["acceleration"] = counters.GetValueOrDefault("acceleration")+1;
        var cost = e.Definition(s,ally).Cost;
        if (cost > 0) e.Prepend(s,new Effect(EffectKind.AddThreat,id,id,cost));
    }
    public override bool CapturesDepartingAlly(GameEngine e, GameState s, string id, string ally)
    {
        Add(e,s,id,ally);
        return true;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        foreach (var ally in s.Zones[Zone.Captured].Where(c => s.Cards[c].AttachedTo == effect.SourceId).ToArray())
        {
            var owner = s.Players.FindIndex(p => p.Id == s.Cards[ally].OwnerId);
            if (owner < 0) continue;
            GameEngine.AsPlayerFor(s,owner,effect.SourceId,() =>
            {
                s.Cards[ally].AttachedTo = null;
                if (e.CanPutAlly(s,ally)) e.PutAlly(s,ally);
                else Move(s,ally,Zone.PlayerDiscard);
            });
        }
    }
}

[Card("50083")]
internal sealed class AimScientist : CardScript
{
    public override bool PreventsAttack(GameEngine e, GameState s, string source, string target) =>
        source == target && s.Zones[Zone.Minions].Any(c => c != source && GameEngine.EngagedPlayer(s,c) == GameEngine.EngagedPlayer(s,source));
}

[Card("50084")]
internal sealed class AimSoldier : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        var scientist = s.Zones[Zone.Minions].Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.EncounterDeck])
            .FirstOrDefault(c => s.Cards[c].DefinitionId == "50083");
        if (scientist != null && s.Cards[scientist].Zone != Zone.Minions)
        {
            var shuffle = s.Cards[scientist].Zone == Zone.EncounterDeck;
            e.PutMinionIntoPlay(s,scientist);
            if (shuffle) Shuffle(s,Zone.EncounterDeck,e.Rng);
            return;
        }
        if (scientist != null) s.Cards[scientist].AssignedTo = s.Player.Id;
        e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,1));
    }
}

[Card("50085")]
internal sealed class MadScience : CardScript
{
    public override int AccelerationIcons(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].Count(c => e.HasTrait(s,c,"A.I.M"));
}
