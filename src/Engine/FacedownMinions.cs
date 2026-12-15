using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine
{
    // The physical card keeps its definition and owner; its environment supplies its in-play role.
    internal string? PutFacedownMinion(GameState s,string environment)
    {
        Require(s.Zones[Zone.Environments].Contains(environment)&&Script(s,environment).FacedownMinionDefinition is not null,"No facedown minion definition");
        if(!EnsurePlayerDeck(s))return null;
        var id=s.Zones[Zone.PlayerDeck][0];
        Move(s,id,Zone.Minions);s.Cards[id].FacedownSourceId=environment;
        s.Cards[id].Damage=0;s.Cards[id].Status=new();s.Cards[id].Counters.Clear();s.Cards[id].AttachedTo=null;
        Emit(s,"Minion",Definition(s,id).Name+" enters play engaged with you.",id);
        MinionEnteredResponse(s,id);EnsurePlayerDeck(s);return id;
    }
}
