using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

[Card("01157")]
internal sealed class Killmonger : CardScript
{
    public override bool PreventsDamage(GameEngine e,GameState s,string id,string source)=>e.Definition(s,source).Type=="upgrade"&&e.HasTrait(s,source,"Black Panther");
}
[Card("01158")]
internal sealed class HeartShapedHerb : CardScript
{
    // The villain and each minion engaged with you (minions are shared by the game area).
    public override void WhenRevealed(GameEngine e,GameState s,string id){s.Villain.Status.Tough=1;foreach(var minion in s.Zones[Zone.Minions].Where(m=>GameEngine.EngagedWithYou(s,m)))s.Cards[minion].Status.Tough=1;}
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>s.Villain.Status.Tough=1;
}
[Card("01159")]
internal sealed class RitualCombat : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(e.TakeEncounter(s,Zone.EncounterDiscard) is not {} top)return;
        e.CountBoostIconsThen(s,id,[top],"ritual");
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail!="ritual"||effect.Cards is not [var top])return;
        var id=effect.SourceId;var icons=e.CountedIcons(s,effect.Cards);var amount=1+icons;
        var options=new List<(string,string,List<Effect>)>();
        if(s.Player.Form==Form.Hero)options.Add(("damage",$"Take {amount} damage",[new(EffectKind.DamageFriendly,id,s.Player.IdentityId,amount)]));
        options.Add(("threat",$"Place {amount} threat on the main scheme",[new(EffectKind.AddThreat,id,s.MainScheme.CardId,amount)]));
        e.Pause(s,id,$"Ritual Combat: discarded {e.Definition(s,top).Name} ({icons} boost icons).",options);
    }
}
