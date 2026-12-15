using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.Cyclops;
namespace MarvelChampions.Local.Engine.Content.Gambit;

[Card("37001a")]
internal sealed class Charge : CardScript
{
    internal static int Count(GameState s)=>s.Cards[s.Player.IdentityId].Counters.GetValueOrDefault("charge");
    internal static void Add(GameState s,int n=1)=>s.Cards[s.Player.IdentityId].Counters["charge"]=Count(s)+n;
    public override bool AbilityExhausts=>false;
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index)=>"Charge de Card";
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>id==s.Player.IdentityId && !s.RoundUses.ContainsKey("charge:"+id);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target){UseLimit(s.RoundUses,"charge:"+id);Add(s);}
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.EventPlaying && id==s.Player.IdentityId && Count(s)>0 && e.HasTrait(s,w.SourceId,"Attack");
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Pause(s,id,"Throw de Card: spend up to 3 charge counters.",Enumerable.Range(0,Math.Min(3,Count(s))+1)
            .Select(n=>(n.ToString(),"Spend "+n,new List<Effect>{new(EffectKind.Chosen,id,w.SourceId,n)})).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        Add(s,-x.Amount);var counters=s.Cards[x.TargetId!].Counters;
        counters["event:charges"]=x.Amount;counters["event:damage"]=counters.GetValueOrDefault("event:damage")+x.Amount;
    }
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        s.Cards[target].DefinitionId=="37006" && s.Cards[target].Counters.GetValueOrDefault("event:charges")>=(keyword switch
        {Keyword.Ranged=>1,Keyword.Piercing=>2,Keyword.Overkill=>3,_=>4})?1:0;
}

[Card("37001b")]
internal sealed class Remy : CardScript
{
    static IEnumerable<string> Top(GameState s)=>GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).Take(2);
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Cards[id].Ready && Top(s).Any() && e.SchemeTargets(s,id).Count>0;
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index)=>"Thief Extraordinaire";
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        if(s.Player.Status.Confused>0){s.Player.Status.Confused--;return;}
        Team.Choose(e,s,id,Top(s),"discard","discard one of the top two encounter cards.");
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="done"){e.QueueTriggers(s,e.CollectTriggers(s,new(EventKind.AbilityResolved,x.SourceId)),prepend:true);return;}
        var n=e.BoostIcons(s,x.TargetId!);Move(s,x.TargetId!,Zone.EncounterDiscard);
        e.Prepend(s,x with {Detail="done"});
        if(n>0)e.Prepend(s,new Effect(EffectKind.Target,x.SourceId,Amount:n,Detail:"scheme"));
    }
    public override string? TargetDetail(string? category)=>GameEngine.Thwarting;
}

[Card("37002")]
internal sealed class RogueAlly : CardScript
{
    public override int OwnCostModifier(GameEngine e,GameState s,string id)=>-Charge.Count(s);
}

[Card("37003")]
internal sealed class Guild : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.AbilityResolved && ev.SourceId==s.Player.IdentityId && s.Player.Form==Form.AlterEgo && s.Cards[id].Ready && e.SchemeTargets(s,id).Count>0)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)],Offer:("Exhaust The Thieves Guild?","use","Remove 1 threat"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId==null){Exhaust(s,x.SourceId);Team.Choose(e,s,x.SourceId,e.SchemeTargets(s,x.SourceId),"remove","choose a scheme.");}
        else Charm.Remove(e,s,x,1);
    }
}

[Card("37004","37005")]
internal sealed class Equipment : CardScript
{
    public override bool UsesAttackInitiationWindow=>true;
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        s.Player.Form==Form.Hero && s.Cards[id].Ready && (s.Cards[id].DefinitionId=="37004"
            ?w.Kind==WindowKind.AttackInitiated && e.EnemyTargets(s).Contains(w.SourceId)
            :w.Kind==WindowKind.HeroDefended && w.TargetId==s.Player.IdentityId && w.Detail?.EndsWith("undamaged")==true && !s.Cards[s.Player.IdentityId].Ready);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        Exhaust(s,id);
        if(w.Kind==WindowKind.AttackInitiated)e.Prepend(s,new Effect(EffectKind.Damage,id,w.SourceId,1));
        else Ready(s,s.Player.IdentityId);
        return false;
    }
}

[Card("37006","37007")]
internal sealed class Cards : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override bool OverkillAgainst(GameEngine e,GameState s,string id,string target)=>s.Cards[id].DefinitionId=="37006" && s.Cards[id].Counters.GetValueOrDefault("event:charges")==3;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Cards[id].DefinitionId=="37006"){e.QueueTarget(s,id,EffectKind.Damage,4,"attack",target);return;}
        Charge.Add(s);
        for(int i=0;i<3;i++)e.QueueTarget(s,id,EffectKind.Damage,0,"attack",i==0?target:null);
    }
}

[Card("37008")]
internal sealed class Agility : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.HeroDefending && s.Player.Form==Form.Hero && s.Activation?.DefenderId==s.Player.IdentityId;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        Charge.Add(s);var a=s.Activation!;a.DefenseBonus+=Charge.Count(s);a.Defense+=Charge.Count(s);return false;
    }
}

[Card("37009","37015")]
internal sealed class Charm : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.SchemeTargets(s,id);
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>s.Cards[id].DefinitionId=="37009" || e.Traits(s,s.Player.IdentityId).Any(t=>t is "Spy" or "Thief");
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(target==null)Team.Choose(e,s,id,PlayTargets(e,s,id),"remove","choose a scheme.");
        else Remove(e,s,new(EffectKind.Chosen,id,target,Detail:"remove"),3);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)=>Remove(e,s,x,3);
    internal static void Remove(GameEngine e,GameState s,Effect x,int n)
    {
        var t=x.TargetId!;var id=x.SourceId;
        if(x.Detail=="remove")
        {
            e.Prepend(s,new Effect(EffectKind.RemoveThreat,id,t,n,Detail:n==3?GameEngine.Thwarting:null),x with {Detail="check"});return;
        }
        if((GameEngine.MainSchemeOf(s,t)?.Threat??s.Cards[t].Counters.GetValueOrDefault("threat"))>0)return;
        if(n==1)e.Prepend(s,new Effect(EffectKind.Draw,id,Amount:1));
        else if(s.Cards[id].DefinitionId=="37009" && !e.HasKeyword(s,s.Villain.CardId,Keyword.Stalwart))s.Villain.Status.Confused=1;
    }
}

[Card("37010")]
internal sealed class Molecular : CardScript
{
    public override void OnSpent(GameEngine e,GameState s,string id,string payingFor)
    {
        if(s.Player.Form==Form.Hero)e.Prepend(s,new Effect(EffectKind.OfferTriggers,id,payingFor,Detail:"single",
            Offers:[new(id,"Molecular Acceleration: place a charge counter?","use","Charge",[new(EffectKind.Chosen,id)])]));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)=>Charge.Add(s);
}
