using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

[Card("01096")]
internal sealed class RhinoIII : CardScript
{
    public override void OnStageEntered(GameEngine e,GameState s,string id)=>GameEngine.EachPlayer(s,id,()=>{if(s.Player.Form==Form.Hero)s.Player.Status.Stunned=1;});
}
[Card("01191")]
internal sealed class Exhaustion : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id){if(s.Cards[s.Player.IdentityId].Ready)Exhaust(s,s.Player.IdentityId);}
}
[Card("01192")]
internal sealed class Masterplan : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(s.Zones[Zone.SideSchemes].Count>0)e.Prepend(s,s.Zones[Zone.SideSchemes].Select(t=>new Effect(EffectKind.AddThreat,id,t,4)).ToArray());
        else if(e.DiscardUntil(s,d=>d.Type=="side_scheme") is {} scheme)e.Prepend(s,new Effect(EffectKind.RevealCard,scheme));
    }
}
[Card("01193")]
internal sealed class UnderFire : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(e.TakeEncounter(s,Zone.Resolving) is {} top)e.Prepend(s,new Effect(EffectKind.RevealCard,top));
    }
}
