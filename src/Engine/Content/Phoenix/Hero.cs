using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Phoenix;

[Card("34002a","34002b")]
internal sealed class Force : CardScript
{
    internal static string? Find(GameState s)=>s.Zones[Zone.Upgrades].FirstOrDefault(c=>s.Cards[c].DefinitionId is "34002a" or "34002b");
    internal static bool Free(GameState s)=>Find(s) is {} f && s.Cards[f].DefinitionId=="34002b";
    internal static int Power(GameState s)=>Find(s) is {} f?s.Cards[f].Counters.GetValueOrDefault("power"):0;
    internal static void Change(GameState s,int amount,string? force=null)
    {
        if((force??Find(s)) is not {} id)return;
        var card=s.Cards[id];
        var n=card.Counters["power"]=Math.Max(0,card.Counters.GetValueOrDefault("power")+amount);
        var face=n==0 && amount<0?"34002b":n>=4 && amount>0?"34002a":card.DefinitionId;
        if(face!=card.DefinitionId)
        {
            s.Cards[id]=card with {DefinitionId=face};
            Emit(s,"Flip",face=="34002b"?"Phoenix is Unleashed.":"Phoenix is Restrained.",id);
        }
    }
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>
        target==s.Player.IdentityId?[Free(s)?"Unleashed":"Restrained"]:[];
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        target==s.Player.IdentityId && Free(s) && s.Player.Form==Form.Hero?stat switch{Stat.Attack=>2,Stat.Thwart=>-2,_=>0}:0;
}

[Card("34001b")]
internal sealed class JeanGrey : CardScript
{
    public override void SetupBeforeDraw(GameEngine e,GameState s,string id)=>
        Move(s,s.Zones[Zone.PlayerDeck].Single(c=>s.Cards[c].DefinitionId=="34002a"),Zone.SetAside);
    public override void PlayerSetup(GameEngine e,GameState s,string id)
    {
        var f=s.Zones[Zone.SetAside].Single(c=>s.Cards[c].DefinitionId=="34002a" && s.Cards[c].OwnerId==s.Player.Id);
        Move(s,f,Zone.Upgrades);Force.Change(s,4);e.EntersPlay(s,f);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.Recovered && ev.SourceId==id)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)],Offer:("Place a power counter on Phoenix Force?","use","Place counter"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)=>Force.Change(s,1);
}

[Card("34001a")]
internal sealed class PsionicBond : CardScript
{
    static string Key(GameState s,string id)=>DoctorStrange.Mystic.PhaseKey(s,"bond:"+id);
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>
        id==s.Player.IdentityId && Force.Power(s)>0 && !s.RoundUses.ContainsKey(Key(s,id))?["Wild"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)
    {
        UseLimit(s.RoundUses,Key(s,id));Force.Change(s,-1);
    }
    public override CardPresentation Presentation=>new(ResourceAbility:new("Wild","Psionic Bond","Spend 1 power counter."));
}

[Card("34005")]
internal sealed class Suit : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>
        target==s.Player.IdentityId && s.Player.Form==Form.Hero?["Aerial"]:[];
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        target==s.Player.IdentityId && keyword==(Force.Free(s)?Keyword.Retaliate:Keyword.Steady)?1:0;
}

[Card("34004")]
internal sealed class WhiteHotRoom : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo && s.Cards[id].Ready;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        if(s.Player.Health==s.Player.MaxHealth){Force.Change(s,1);return;}
        e.Pause(s,id,"White Hot Room",[
            ("power","Place 1 power counter",[new(EffectKind.Chosen,id)]),
            ("heal","Heal 2 damage",[new(EffectKind.Heal,id,s.Player.IdentityId,2)])]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)=>Force.Change(s,1);
}

[Card("34003")]
internal sealed class Scott : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,Amount:2)],Offer:("Place 2 power counters?","use","Place counters"));
    }
    public override void BeforeLeavingPlay(GameEngine e,GameState s,string id)
    {
        if(Force.Power(s)>=2)e.QueueTriggers(s,[new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,Amount:-2)],Offer:("Remove 2 power counters?","use","Remove counters"))],prepend:true);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)=>Force.Change(s,x.Amount);
}

[Card("34006")]
internal sealed class Rise : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.CharacterDefeat && w.TargetId==s.Player.IdentityId && s.Zones[Zone.Upgrades].Contains(id);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        Move(s,id,Zone.Removed);w.Cancelled=true;Ready(s,s.Player.IdentityId);
        s.Player.Health=Math.Min(s.Player.MaxHealth,e.Definition(s,s.Player.IdentityId).Health);
        Force.Change(s,-Force.Power(s));return false;
    }
}

[Card("34007")]
internal sealed class Shield : Cyclops.EnemyUpgrade
{
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>GameEngine.FriendlyCharacters(s).ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)=>[];
    public override bool ReplacesAttackDamage(GameEngine e,GameState s,string id,string target,int amount)
    {
        s.Cards[id].Damage+=amount;
        if(s.Cards[id].Damage>=5)e.Discard(s,id);
        return true;
    }
}

[Card("34008","34009")]
internal sealed class Mind : Cyclops.EnemyUpgrade
{
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>
        s.Zones[Zone.Minions].Where(m=>!e.HasTrait(s,m,"Elite")).ToList();
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>s.Cards[id].DefinitionId=="34009" || s.Player.Form==Form.Hero;
    public override bool BlocksActivation(GameState s,string id,string enemy)=>s.Cards[id].DefinitionId=="34008";
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.FormChanged && s.Player.Form==Form.AlterEgo && ev.SourceId==s.Player.IdentityId && s.Cards[id].DefinitionId=="34008")
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Discard,id,id)]);
    }
    public override CardDefinition AllyDefinition(CardDefinition card)=>card with
    {
        Type="ally",Thwart=card.Scheme,AttackConsequence=1,ThwartConsequence=1,Text="",Printed=null,Traits=[..card.Traits,"Controlled"]
    };
    public override void OnDetached(GameEngine e,GameState s,string id,string host)
    {
        var ally = s.Cards[host];
        // When the ally itself is leaving, its pending departure owns the destination.
        if (ally.Zone != Zone.Allies || ally.AllySourceId != id || ally.Counters.ContainsKey("internal:leaving-play")) return;
        AsPlayer(s, PlayerIndex(s, ally.ControllerId ?? s.Cards[id].OwnerId) ?? s.CurrentPlayer,
            () => Move(s, host, Zone.Minions));
    }
    public override void OnUpgradeAttached(GameEngine e,GameState s,string id,string target)
    {
        if(s.Cards[id].DefinitionId!="34009")return;
        Move(s,target,Zone.Allies);s.Cards[target].AllySourceId=id;s.Cards[target].ControllerId=s.Player.Id;
        e.Prepend(s,new Effect(EffectKind.AllyLimit,id));
    }
}

[Card("34010","34011","34012","34013","34032")]
internal sealed class PsionicEvent : CardScript
{
    public override bool RequiresPlayTarget=>false;
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>s.Cards[id].DefinitionId!="34032" || e.HasTrait(s,s.Player.IdentityId,"Psionic");
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>s.Cards[id].DefinitionId switch
    {
        "34010" or "34032"=>e.EnemyTargets(s,true),
        "34012"=>e.SchemeTargets(s,id),
        _=>[]
    };
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        bool free=Force.Free(s);
        switch(s.Cards[id].DefinitionId)
        {
            case "34010":e.QueueTarget(s,id,EffectKind.Damage,free?9:7,free?"attack-overkill":"attack",target);break;
            case "34011":
                s.Queue.Add(new(EffectKind.Damage,id,s.Villain.CardId,4));
                if(free)foreach(var m in s.Zones[Zone.Minions].Where(m=>GameEngine.EngagedPlayer(s,m)==s.Player))
                    s.Queue.Add(new(EffectKind.Damage,id,m,4));
                break;
            case "34012":
                e.QueueTarget(s,id,EffectKind.RemoveThreat,4,target is null?"scheme":GameEngine.Thwarting,target);
                if(free)s.Queue.Add(new(EffectKind.Chosen,id,Detail:"choose"));break;
            case "34013":
                if(Force.Power(s)==0 || s.Cards[s.Player.IdentityId].Ready){Force.Change(s,2);break;}
                e.Pause(s,id,"Phoenix Firebird",[
                    ("ready","Spend a counter to ready Phoenix",[new(EffectKind.Chosen,id,Detail:"ready")]),
                    ("power","Place 2 power counters",[new(EffectKind.Chosen,id,Detail:"power")])]);break;
            default:
                if(target==null)Cyclops.Team.Choose(e,s,id,e.EnemyTargets(s,true),"assault","choose an enemy.");
                else s.Queue.Add(new(EffectKind.Chosen,id,target,Detail:"assault"));
                break;
        }
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        switch(x.Detail)
        {
            case "choose":Cyclops.Team.Choose(e,s,x.SourceId,e.EnemyTargets(s),"both","stun and confuse an enemy.");break;
            case "ready":Force.Change(s,-1);Ready(s,s.Player.IdentityId);break;
            case "power":Force.Change(s,2);break;
            case "assault":e.Prepend(s,new Effect(EffectKind.Damage,x.SourceId,x.TargetId,3,Detail:"attack"),x with {Detail="confuse"});break;
            default:
                if(!e.EnemyTargets(s).Contains(x.TargetId!)||e.HasKeyword(s,x.TargetId!,Keyword.Stalwart))return;
                var status=e.EnemyStatus(s,x.TargetId!);status.Confused=1;if(x.Detail=="both")status.Stunned=1;
                break;
        }
    }
}
