using static MarvelChampions.Local.Engine.Operations;
using static MarvelChampions.Local.Engine.Content.TricksterTakeover.Enchantment;
namespace MarvelChampions.Local.Engine.Content.TricksterTakeover;

[Card("55001","55002","55003")]
internal sealed class Enchantress : CardScript
{
    public override void OnStageEntered(GameEngine e,GameState s,string id)
    {
        if(s.Phase==Phase.Mulligan)return;
        var future=s.Zones[Zone.SetAside].Single(c=>s.Cards[c].DefinitionId=="55006");
        e.PutSideSchemeIntoPlay(s,future);
        s.Cards[future].Counters["threat"]+=(s.Setup.Difficulty=="expert"?4:3)*GameEngine.PlayerCount(s);
    }
    public override void AfterAttacking(GameEngine e,GameState s,string id,Activation a)=>Charm(e,s,id);
}

[Card("55016")]
internal sealed class Crown : CardScript
{
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        keyword==Keyword.Stalwart && target==s.Villain.CardId && s.Setup.Difficulty=="expert"?1:0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemySchemed && ev.SourceId==s.Villain.CardId)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>Charm(e,s,id));
    }
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero &&
        GameEngine.PlayerOrder(s).All(p=>s.Cards[p.IdentityId].Ready && p.Status.Tough==0);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        GameEngine.EachPlayer(s,id,()=>{
            Exhaust(s,s.Player.IdentityId);
            e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,1));
        });
        e.Discard(s,id);
    }
}

[Card("55017","55018","55019","55020")]
internal sealed class Thralls : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        source==target && stat==Stat.HitPoints && s.Cards[source].DefinitionId=="55018" &&
        e.HasTrait(s,GameEngine.EngagedPlayer(s,source).IdentityId,"Enthralled")?3:0;
    public override bool AttackDealsIndirect(GameEngine e,GameState s,string id)=>s.Cards[id].DefinitionId=="55019";
    public override void AfterAttacking(GameEngine e,GameState s,string id,Activation a)
    {
        if(s.Cards[id].DefinitionId=="55017")Charm(e,s,id);
    }
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        if(s.Cards[id].DefinitionId!="55019")return;
        if(e.HasTrait(s,s.Player.IdentityId,"Defiant"))e.Prepend(s,new Effect(EffectKind.Activate,id,id,Detail:"normal"));
        if(e.HasTrait(s,s.Player.IdentityId,"Enthralled"))e.GiveTough(s,id);
    }
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        keyword==Keyword.Toughness && source==target && s.Cards[source].DefinitionId=="55020" && s.Setup.Difficulty=="expert"?1:0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(s.Cards[id].DefinitionId!="55020")yield break;
        if(ev.Kind==EventKind.EnemyDamaged && ev.TargetId==s.Villain.CardId && ev.SourceId!=null && s.Cards.TryGetValue(ev.SourceId,out var card)&&card.OwnerId!="encounter")
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.Prepend(s,new Effect(EffectKind.Activate,id,id,Detail:"attack")));
        if(ev.Kind==EventKind.EnemyDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,1,Detail:"attack")));
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        var confuse=s.Cards[id].DefinitionId=="55017";
        var options=new List<(string,string,List<Effect>)>{("charm","Place charm",[new(EffectKind.Chosen,id,Detail:"charm")])};
        if(confuse?s.Player.Status.Confused==0&&!e.HasKeyword(s,s.Player.IdentityId,Keyword.Stalwart):s.Cards[s.Player.IdentityId].Ready)
            options.Add(("other",confuse?"Become confused":"Exhaust identity",[new(EffectKind.Chosen,id)]));
        e.Pause(s,id,"Choose a boost effect.",options);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail=="charm")Charm(e,s,effect.SourceId);
        else if(s.Cards[effect.SourceId].DefinitionId=="55017")s.Player.Status.Confused=1;
        else Exhaust(s,s.Player.IdentityId);
    }
}

[Card("55006","55021","55022")]
internal sealed class Spellbound : CardScript
{
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        keyword==Keyword.Stalwart && BlocksDamageTo(e,s,source,target)?1:0;
    public override bool PreventsAttack(GameEngine e,GameState s,string source,string target)=>BlocksDamageTo(e,s,source,target);
    public override bool BlocksDamageTo(GameEngine e,GameState s,string id,string target)=>s.Cards[id].DefinitionId=="55006"&&target==s.Villain.CardId;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>Charm(e,s,id);
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        if(s.Cards[id].DefinitionId=="55021")
        {
            if(e.DiscardUntil(s,d=>d.Type=="minion"&&d.Traits.Contains("Enthralled")) is {} card)e.Prepend(s,new Effect(EffectKind.RevealCard,card));
            return;
        }
        GameEngine.EachPlayer(s,id,()=>e.Prepend(s,new Effect(EffectKind.Chosen,id)));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if(s.Cards[id].DefinitionId=="55022" && e.HasTrait(s,s.Player.IdentityId,"Enthralled"))DiscardControlled(e,s,id,false);
        else Charm(e,s,id);
    }
}

[Card("55023","55024","55025","55026")]
internal sealed class Spells : CardScript
{
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>Charm(e,s,id);
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(s.Cards[id].DefinitionId=="55026")
        {
            e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:3),new Effect(EffectKind.Chosen,id,Amount:s.Player.Health,Detail:"shards"));
            return;
        }
        string[] labels=s.Cards[id].DefinitionId switch
        {
            "55023"=>["minion","side_scheme"],"55024"=>["stun","confuse"],_=>["scheme","attack"]
        };
        var both=e.HasTrait(s,s.Player.IdentityId,"Enthralled");
        e.Pause(s,id,both?"Resolve both. Choose the first effect.":"Choose one.",labels.Select(label=>{
            var effects=new List<Effect>{new(EffectKind.Chosen,id,Detail:label)};
            if(both)effects.Add(new(EffectKind.Chosen,id,Detail:labels.First(x=>x!=label)));
            return (label,label.Replace('_',' '),effects);
        }).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        switch(effect.Detail)
        {
            case "shards":if(s.Player.Health<effect.Amount)Charm(e,s,id);break;
            case "minion":case "side_scheme":Find(e,s,id,effect.Detail);break;
            case "stun":s.Player.Status.Stunned=1;Charm(e,s,id);break;
            case "confuse":s.Player.Status.Confused=1;Charm(e,s,id);break;
            default:e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,s.Setup.Difficulty=="expert"?1:0,Detail:effect.Detail));break;
        }
    }
}
