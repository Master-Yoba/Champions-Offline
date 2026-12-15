using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Phoenix;

[Card("34028")]
internal sealed class BurningHunger : CardScript
{
    internal static void Search(GameEngine e,GameState s,string code)
    {
        var card=GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).Concat(s.Zones[Zone.EncounterDiscard])
            .Concat(s.Zones[Zone.SetAside]).FirstOrDefault(c=>s.Cards[c].DefinitionId==code);
        RedSkull.ZolaLab.Reveal(e,s,card);
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(Force.Free(s)){Search(e,s,"34029");Move(s,id,Zone.Removed);}
        else {Force.Change(s,-1);e.Surge(s,id);}
    }
}

[Card("34029")]
internal sealed class DarkPhoenix : CardScript
{
    public override string? SchemeRedirect(GameEngine e,GameState s,string id)=>Consume.World(s);
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)=>BurningHunger.Search(e,s,"34030");
}

[Card("34030")]
internal sealed class Consume : CardScript
{
    internal static string? World(GameState s)=>s.Zones[Zone.SideSchemes].FirstOrDefault(c=>s.Cards[c].DefinitionId=="34030");
    public override bool PersistsAtZeroThreat(GameEngine e,GameState s,string id)=>true;
    public override bool SuppressAmplify(GameState s,string id)=>s.Cards[id].Counters.GetValueOrDefault("threat")==0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.ThreatPlaced && ev.TargetId==id && s.Cards[id].Counters.GetValueOrDefault("threat")>=12)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.EndGame(s,"Defeat","Consume the World reached 12 threat."));
    }
}

[Card("34031")]
internal sealed class FieryRage : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(s.Zones[Zone.Minions].FirstOrDefault(c=>s.Cards[c].DefinitionId=="34029") is {} enemy)
            e.Prepend(s,new Effect(EffectKind.Activate,enemy,id,Detail:"normal"));
        else
        {
            e.Surge(s,id);
            if(Consume.World(s) is {} scheme)e.Prepend(s,new Effect(EffectKind.AddThreat,id,scheme,1));
        }
    }
}
