using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.WinterSoldier;

[Card("54007")]
internal sealed class SafeHouse : CardScript
{
    static IEnumerable<string> Minions(GameEngine e,GameState s)=>s.Zones[Zone.EncounterDeck].Where(c=>e.Definition(s,c).Type=="minion");
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo&&s.Cards[id].Ready&&Minions(e,s).Any();
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>
        e.Pause(s,id,"Choose a minion.",Minions(e,s).Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        e.Prepend(s,new Effect(EffectKind.Draw,x.SourceId,Amount:1));
        e.PutMinionIntoPlay(s,x.TargetId!);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}

[Card("54009","54033")]
internal sealed class Protection : CardScript
{
    static bool Deputy(GameState s,string id)=>s.Cards[id].DefinitionId=="54033";
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>!Deputy(s,id)||e.HasTrait(s,s.Player.IdentityId,"S.H.I.E.L.D")&&PlayTargets(e,s,id).Count>0;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>Deputy(s,id)?Weapon.Hosts(e,s,id,true):[];
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(Deputy(s,id))e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    }
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        stat!=Stat.HitPoints?0:Deputy(s,source)?s.Cards[source].AttachedTo==target?1:0:target==s.Player.IdentityId?3:0;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        !Deputy(s,source)&&target==s.Player.IdentityId&&keyword==Keyword.Steady?1:0;
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>
        Deputy(s,source)&&s.Cards[source].AttachedTo==target?["S.H.I.E.L.D"]:[];
}

[Card("54011","54018","54020")]
internal sealed class Weapon : CardScript
{
    internal static List<string> Hosts(GameEngine e,GameState s,string id,bool any=false)=>GameEngine.FriendlyCharacters(s)
        .Where(c=>(any||e.HasTrait(s,c,"S.H.I.E.L.D"))&&!s.Cards.Values.Any(u=>u.Zone==Zone.Upgrades&&u.AttachedTo==c&&e.Definition(s,u.Id).Name==e.Definition(s,id).Name)).ToList();
    static bool Rifle(GameState s,string id)=>s.Cards[id].DefinitionId=="54011";
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>Rifle(s,id)?[]:Hosts(e,s,id);
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>Rifle(s,id)||Hosts(e,s,id).Count>0;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(Rifle(s,id))return;
        s.Cards[id].Counters["ammo"]=3;
        e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    }
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        source==target&&keyword==Keyword.Restricted&&s.Cards[source].DefinitionId=="54018"&&s.Cards[source].AttachedTo is {} c&&s.Cards[c].Zone==Zone.Identity?1:0;
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        var card=s.Cards[id];
        var basic=w.Kind==WindowKind.BasicPower&&w.Detail=="attack";
        if(Rifle(s,id))return basic&&card.Ready;
        return (basic||w.Kind==WindowKind.AllyAttacking)&&card.AttachedTo==w.SourceId&&card.Counters.GetValueOrDefault("ammo")>0&&(card.Ready||card.DefinitionId=="54018");
    }
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        var card=s.Cards[id];
        if(card.DefinitionId!="54018")Exhaust(s,id);
        if(Rifle(s,id)){w.Amount+=2;w.Piercing=w.Ranged=true;return false;}
        if(card.DefinitionId=="54018"){w.Amount+=3;w.Overkill=true;}
        else e.Prepend(s,new Effect(EffectKind.Target,id,Amount:1,Detail:"damage"));
        if(--card.Counters["ammo"]==0)e.Discard(s,id);
        return false;
    }
}

[Card("54019")]
internal sealed class Wall : CardScript
{
    static int Count(GameState s)=>s.Zones[Zone.Minions].Count(c=>GameEngine.EngagedWithYou(s,c));
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"Soldier");
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&s.Cards[id].Ready&&Count(s)>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>
        GameEngine.AddLastingEffect(s,new(LastingKind.CostReduction,id,Count(s),Expiry.EndOfPhase,ConsumeOnPlay:true){Player=s.Player.Id});
}
