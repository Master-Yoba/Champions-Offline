using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45164","45165")]
internal sealed class MissionEncounter : CardScript
{
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        if (s.Mission is {Finished:false}) e.Pause(s,id,"Choose an effect.",[
            ("mission","Move to the mission",[new(EffectKind.Chosen,id)]),
            ("activate","Activate against you",[new(EffectKind.Activate,id,id,Detail:"normal")])]);
        else e.Prepend(s,new Effect(EffectKind.Activate,id,id,Detail:"normal"));
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if (s.Mission is {Finished:false}) e.Pause(s,id,"Choose an effect.",[
            ("threat","Place 3 threat on the mission",[new(EffectKind.Chosen,id,Detail:"threat")]),
            ("surge","Take 1 damage and gain surge",[new(EffectKind.Chosen,id,Detail:"surge")])]);
        else HandleEffect(e,s,new(EffectKind.Chosen,id,Detail:"surge"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (x.Detail=="surge")
        {
            e.Surge(s,x.SourceId);
            e.Prepend(s,new Effect(EffectKind.DamageFriendly,x.SourceId,s.Player.IdentityId,1));
        }
        else if (x.Detail=="threat") s.Mission!.Threat+=3;
        else Move(s,x.SourceId,Zone.Mission);
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if (s.Mission is {Finished:false} m)
        {
            if (s.Cards[id].DefinitionId=="45165") m.Threat++;
            else e.Prepend(s,new Effect(EffectKind.Chosen,m.Team,Detail:"hit"));
        }
        if (e.TakeEncounter(s,Zone.Boost) is {} next) a.BoostIds.Add(next);
    }
}

[Card("45172","45173","45174","45175")]
internal sealed class CampaignAlly : CardScript
{
    public override bool RespondsWhenEnteringHand=>true;
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;
        if (x.Detail==EnteredHandDetail)
        {
            e.Pause(s,id,"Use "+e.Definition(s,id).Name+"'s response?",[
                ("use","Use response",[new(EffectKind.Chosen,id)]),("pass","Pass",[])]);
            return;
        }
        switch(s.Cards[id].DefinitionId)
        {
            case "45172": e.Prepend(s,new Effect(EffectKind.RemoveThreat,id,s.MainScheme.CardId,2)); break;
            case "45173": e.Prepend(s,new Effect(EffectKind.Damage,id,s.Villain.CardId,2)); break;
            case "45174": s.Villain.Status.Confused=1; break;
            case "45175": e.GainTough(s,s.Player.IdentityId); break;
        }
    }
}

[Card("45176")]
internal sealed class Measures : CardScript
{
    public override bool AddsWildToMission=>true;
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.AllyUpgradeTargets(s,id).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols) =>
        e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        s.Cards[source].AttachedTo==target && stat is Stat.Attack or Stat.Thwart or Stat.HitPoints ? 1 : 0;
}

[Card("45177")]
internal sealed class SeaWall : CardScript
{
    public override bool BlocksDamageTo(GameEngine e,GameState s,string id,string target) => s.Villain.CardId==target;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a) => Move(s,id,Zone.DealtEncounter);
}

[Card("45178")]
internal sealed class Refugees : CardScript
{
    public override bool HeldInHand=>true;
    public override bool RespondsWhenEnteringHand=>true;
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Player.Form==Form.AlterEgo && s.Cards[s.Player.IdentityId].Ready && s.Zones[Zone.Supports].Contains(id);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        Exhaust(s,s.Player.IdentityId);
        Move(s,id,Zone.Removed);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        Move(s,effect.SourceId,Zone.Supports);
        s.Cards[effect.SourceId].Ready=true;
        e.Prepend(s,new Effect(EffectKind.Draw,effect.SourceId,Amount:1));
    }
}
