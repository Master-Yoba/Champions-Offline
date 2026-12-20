using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.WinterSoldier;

[Card("54001b")]
internal sealed class Bucky : CardScript
{
    public override bool AbilityExhausts=>false;
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id)=>1;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>CanResolvePaidAbility(e,s,id)&&e.CanAfford(s,id,1);
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>Find(s)!=null;
    static string? Find(GameState s)=>s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId=="54002");
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)
    {
        if(Find(s) is {} arm)e.PutPlayerCard(s,arm);
        Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
}

[Card("54002")]
internal sealed class Arm : CardScript
{
    internal static bool Attack(GameEngine e,GameState s,string c)=>e.Definition(s,c).Type=="event"&&e.HasTrait(s,c,"Attack");
    public override bool ResourceFor(GameEngine e,GameState s,string id,string? payingFor)=>payingFor!=null&&Attack(e,s,payingFor);
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>s.Cards[id].Ready?["Wild"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)=>Exhaust(s,id);
    public override void PaidWithAbility(GameEngine e,GameState s,string source,string card)
    {
        var counters=s.Cards[card].Counters;
        counters["event:damage"]=counters.GetValueOrDefault("event:damage")+1;
        counters["event:attack-resource"]=1;
    }
}

[Card("54004")]
internal sealed class ArmBlock : CardScript
{
    public override bool UsesAttackInitiationWindow=>true;
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.AttackInitiated&&s.Player.Form==Form.Hero&&e.EnemyTargets(s,true).Contains(w.SourceId);
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return false;}
        if(s.Cards[id].Counters.ContainsKey("event:attack-resource")&&s.Activation is {} a)a.PreventAll=true;
        e.Prepend(s,new DamageSpec(DamageOrigin.Ability).Packet(id,w.SourceId,3));
        return false;
    }
}

[Card("54005","54006")]
internal sealed class ArmAttack : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}
        var punch=s.Cards[id].DefinitionId=="54005";
        var hit=new Effect(EffectKind.Chosen,id,target,punch?7:4,Optional:!punch&&symbols.Any(x=>x is "Energy" or "Wild"));
        if(target!=null)HandleEffect(e,s,hit);
        else e.Pause(s,id,"Choose an enemy.",PlayTargets(e,s,id).Select(t=>(t,e.TargetName(s,t),new List<Effect>{hit with {TargetId=t}})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Optional&&!e.HasKeyword(s,x.TargetId!,Keyword.Stalwart))e.Prepend(s,new Effect(EffectKind.Stun,x.SourceId,x.TargetId,Optional:true));
        e.Prepend(s,new DamageSpec(DamageOrigin.Ability,Overkill:x.Amount==7&&s.Cards[x.SourceId].Counters.ContainsKey("event:attack-resource")).Packet(x.SourceId,x.TargetId!,x.Amount));
    }
}

[Card("54001a","54008","54010")]
internal sealed class Protector : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>
        s.Cards[source].DefinitionId=="54010"&&target==s.Player.IdentityId?["Spy"]:[];
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind!=EventKind.EnemyDefeated||!ev.Attack||!ev.ByIdentity||!ConcernsYou(s)||s.Player.Form!=Form.Hero)yield break;
        var card=s.Cards[id];
        if(card.DefinitionId=="54010"&&!card.Ready)yield break;
        else yield return new(id,AbilityType.Response,Offer:(e.TargetName(s,id)+"?","use","Use"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;
        if(x.TargetId is {} t){e.EnemyStatus(s,t).Confused++;return;}
        if(s.Cards[id].DefinitionId=="54010"){Exhaust(s,id);e.Prepend(s,new Effect(EffectKind.Draw,id,Amount:1));return;}
        var silent=s.Cards[id].DefinitionId=="54008";
        if(silent){e.Discard(s,id);Ready(s,s.Player.IdentityId);e.Prepend(s,BlackWidow.Preparation.Resolved(id));}
        var choices=silent?e.EnemyTargets(s).Where(c=>!e.HasKeyword(s,c,Keyword.Stalwart)&&e.EnemyStatus(s,c).Confused<(e.HasKeyword(s,c,Keyword.Steady)?2:1)):e.SchemeTargets(s,id);
        var opts=choices.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(silent?EffectKind.Chosen:EffectKind.RemoveThreat,id,c,2)})).ToList();
        if(opts.Count>0)e.Pause(s,id,silent?"Confuse an enemy.":"Remove 2 threat.",opts);
    }
}
