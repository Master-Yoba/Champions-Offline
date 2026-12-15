using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.Cyclops;
namespace MarvelChampions.Local.Engine.Content.Storm;

[Card("36001a","36001b","36009")]
internal sealed class Control : CardScript
{
    static string Key(string id)=>"weather:"+id;
    public override void PlayerSetup(GameEngine e,GameState s,string id)=>Select(e,s,id,"setup");
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero && s.Player.IdentityId==id && !s.RoundUses.ContainsKey(Key(id));
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index)=>"Weather Control";
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        UseLimit(s.RoundUses,Key(id));Select(e,s,id,"swap");
    }
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>Select(e,s,id,"swap");
    static void Select(GameEngine e,GameState s,string id,string action)=>
        Team.Choose(e,s,id,s.Zones[Zone.WeatherDeck].OrderBy(c=>s.Cards[c].DefinitionId),action,"choose a Weather support.");
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(Weather.Active(s) is {} prior)Move(s,prior,Zone.WeatherDeck);
        var next=x.TargetId!;Move(s,next,Zone.Supports);e.EntersPlay(s,next);
        Emit(s,"Weather","Weather changed to "+e.DisplayName(s,next)+".",x.SourceId,next);
        if(x.Detail=="swap")Weather.Special(e,s);
    }
}

[Card("36002","36003","36004","36005")]
internal sealed class Weather : CardScript
{
    internal static string? Active(GameState s)=>s.Zones[Zone.Supports].FirstOrDefault(c=>GameEngine.Script(s,c) is Weather);
    static bool Character(GameState s,string id)=>s.Cards[id].Zone is Zone.Identity or Zone.Allies or Zone.Villain or Zone.Minions;
    public override bool SharedSupportModifiers=>true;
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        stat==Stat.Attack && Character(s,target)?s.Cards[source].DefinitionId switch{"36004"=>1,"36005"=>-1,_=>0}:0;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        Character(s,target) && (s.Cards[source].DefinitionId,keyword) is ("36002",Keyword.Stalwart) or ("36003",Keyword.Retaliate)?1:0;
    internal static void Special(GameEngine e,GameState s,string? required=null)
    {
        if(Active(s) is {} w && (required==null || s.Cards[w].DefinitionId==required))
            e.Prepend(s,new Effect(EffectKind.Chosen,w,Detail:"special"),new Effect(EffectKind.Chosen,w,Detail:"finished"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;
        if(x.Detail=="finished"){e.QueueTriggers(s,e.CollectTriggers(s,new(EventKind.AbilityResolved,id)),prepend:true);return;}
        if(x.Detail=="blank"){s.RoundUses[GameEngine.BlankedThisRound+x.TargetId]=1;return;}
        switch(s.Cards[id].DefinitionId)
        {
            case "36002":e.Prepend(s,new Effect(EffectKind.Draw,id,Amount:1));break;
            case "36003":e.Prepend(s,new Effect(EffectKind.Target,id,Amount:2,Detail:"scheme"));break;
            case "36004":e.Prepend(s,new Effect(EffectKind.Target,id,Amount:2,Detail:"damage"));break;
            case "36005":Team.Choose(e,s,id,s.Zones[Zone.Minions].Where(m=>!e.HasTrait(s,m,"Elite")),"blank","blank a non-Elite minion.");break;
        }
    }
}

[Card("36006")]
internal sealed class Crown : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId && stat==Stat.Thwart && s.Player.Form==Form.Hero?1:0;
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>
        s.Cards[id].Ready && s.Player.Form==Form.Hero && Weather.Active(s) is {} w?e.Definition(s,w).Resources.Select(r=>r.Symbol):[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)=>Exhaust(s,id);
}

[Card("36007")]
internal sealed class Cape : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId && stat==Stat.Defense && s.Player.Form==Form.Hero?1:0;
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>target==s.Player.IdentityId && s.Player.Form==Form.Hero?["Aerial"]:[];
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.AbilityResolved && ev.SourceId==Weather.Active(s) && s.Player.Form==Form.Hero && s.Cards[id].Ready && !s.Cards[s.Player.IdentityId].Ready)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)],Offer:("Exhaust Storm's Cape?","use","Ready Storm"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x){Exhaust(s,x.SourceId);Ready(s,s.Player.IdentityId);}
}

[Card("36008")]
internal sealed class Garden : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Cards[id].Ready && s.Player.Form==Form.AlterEgo && e.HealTargets(s).Contains(s.Player.IdentityId);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>e.Prepend(s,new Effect(EffectKind.Heal,id,s.Player.IdentityId,2));
}

[Card("36010","36011","36013")]
internal sealed class WeatherEvent : CardScript
{
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>s.Cards[id].DefinitionId=="36011"?e.EnemyTargets(s,true):[];
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>s.Cards[id].DefinitionId switch
    {
        "36010"=>e.SchemeTargets(s,id).Count>0,"36011"=>PlayTargets(e,s,id).Count>0,_=>true
    };
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        switch(s.Cards[id].DefinitionId)
        {
            case "36010":e.Divide(s,id,3,Wasp.Sting.Each(e.SchemeTargets(s,id),EffectKind.RemoveThreat,id,null),"Torrential Rain: divide 3 threat removal.");break;
            case "36011":e.QueueTarget(s,id,EffectKind.Damage,8,"attack",target);break;
            default:Team.Choose(e,s,id,GameEngine.AreaPlayers(s).Select(p=>p.IdentityId),"blast","choose a player.");break;
        }
        s.Queue.Add(new(EffectKind.Chosen,id,Detail:"special"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="blast")
        {
            var targets=s.Zones[Zone.Minions].Where(m=>GameEngine.EngagedPlayer(s,m).IdentityId==x.TargetId).Prepend(s.Villain.CardId);
            e.Prepend(s,[..targets.Select(t=>new Effect(EffectKind.Damage,x.SourceId,t,3))]);return;
        }
        Weather.Special(e,s,s.Cards[x.SourceId].DefinitionId switch{"36010"=>"36003","36011"=>"36004",_=>null});
    }
}

[Card("36012")]
internal sealed class FlashFreeze : CardScript
{
    public override bool UsesAttackInitiationWindow=>true;
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.AttackInitiated && s.Player.Form==Form.Hero && GameEngine.IsVillain(s,w.SourceId) && s.Activation is {Attack:true,AtAlly:false};
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        var a=s.Activation!;a.Amount=Math.Max(0,a.Amount-3);
        s.LastingEffects.Add(new(LastingKind.Ability,id,3,Expiry.EndOfPhase,s.Player.IdentityId,CardType:"attack-reduction"));
        Weather.Special(e,s,"36005");return false;
    }
}
