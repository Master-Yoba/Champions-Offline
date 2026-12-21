using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Silk;

[Card("52013")]
internal sealed class ScarletSpider : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.Amount>0 && w.TargetId!=id &&
        e.HasTrait(s,w.TargetId,"Web-Warrior") && s.Zones[Zone.Allies].Contains(id);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        var n=w.Amount;w.Amount=0;
        e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,id,n));
        return false;
    }
}

[Card("52014")]
internal sealed class SpiderByte : CardScript
{
    public override int OwnCostModifier(GameEngine e,GameState s,string id)=>
        -s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Allies]).Count(c=>e.HasTrait(s,c,"Tech"));
}

[Card("52016")]
internal sealed class Counter : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.HeroDefended && w.Detail=="undamaged" && s.Player.Form==Form.Hero && e.EnemyTargets(s).Contains(w.SourceId);
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.QueueAttack(s,id,e.Value(s,s.Player.IdentityId,Stat.Defense)+w.Amount,new(DamageOrigin.Ability),w.SourceId);
        return false;
    }
}

[Card("52017")]
internal sealed class Sinclair : CardScript
{
    public override bool SharedAction=>true;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>CanResolvePaidAbility(e,s,id) && e.CanPaySymbol(s,"Mental",id);
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id)=>1;
    public override string AbilityRequiredSymbol=>"Mental";
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>
        s.Cards[id].Ready && s.Player.Form==Form.AlterEgo && (s.Player.Health<s.Player.MaxHealth ||
            s.Player.Status.Stunned+s.Player.Status.Confused+s.Player.Status.Tough>0);
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)
    {
        Exhaust(s,id);
        e.Prepend(s,new Effect(EffectKind.Heal,id,s.Player.IdentityId,e.Value(s,s.Player.IdentityId,Stat.Recovery),Optional:true),
            new(EffectKind.Chosen,id));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var status=s.Player.Status;
        if(x.Detail=="stun"){status.Stunned--;return;}
        if(x.Detail=="confuse"){status.Confused--;return;}
        if(x.Detail=="tough"){status.Tough--;return;}
        var options=new List<(string,string,List<Effect>)>();
        foreach(var (n,key) in new[]{(status.Stunned,"stun"),(status.Confused,"confuse"),(status.Tough,"tough")})
            if(n>0)options.Add((key,"Discard "+key,[new(EffectKind.Chosen,x.SourceId,Detail:key)]));
        if(options.Count>0)e.Pause(s,x.SourceId,"Discard one status?",options,true);
    }
}

[Card("52018")]
internal sealed class EnergyShield : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>GameEngine.FriendlyCharacters(s)
        .Where(c=>!s.Cards.Values.Any(u=>u.Zone==Zone.Upgrades && u.AttachedTo==c && u.DefinitionId=="52018")).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>
        e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override int WindowAbilityCost=>1; // Minimum payment for X.
    public override bool VariableAbilityCost=>true;
    public override string WindowAbilityRequiredSymbol=>"Energy";
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.TargetId==s.Cards[id].AttachedTo &&
        w.Amount>0 && e.CanPaySymbol(s,"Energy",id);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w,List<string> symbols)
    {
        w.Amount=Math.Max(0,w.Amount-symbols.Count);
        return false;
    }
}

[Card("52019","52024")]
internal sealed class SchemeInterrupt : CardScript
{
    private static bool Scheme(GameState s,InterruptWindow w)=>w.Kind==WindowKind.EnemyActivating && !w.Cancelled &&
        w.TargetId==s.Player.IdentityId && w.After.FirstOrDefault() is {} a &&
        (a.Detail=="scheme" || a.Detail=="normal" && s.Player.Form==Form.AlterEgo);
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        s.Cards[id].Zone==Zone.Upgrades && Scheme(s,w) && s.Player.Form==Form.AlterEgo && GameEngine.CanChangeFormByEffect(s);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Discard(s,id);
        e.SetForm(s,Form.Hero);
        w.After[0]=w.After[0] with {Detail="attack"};
        return false;
    }
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        s.Cards[id].DefinitionId=="52024" && Scheme(s,w) && s.Player.Form==Form.AlterEgo;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        w.Cancelled=true;
        s.Cards[w.SourceId].Counters.Remove(GameEngine.ActivatingOffered);
        e.EnemyStatus(s,w.SourceId).Confused=1;
        return false;
    }
}

[Card("52020")]
internal sealed class StunGun : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>s.Cards[id].Counters["charge"]=2;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero &&
        s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault("charge")>0 &&
        (s.Cards[id].Counters["charge"]>=2 || s.Zones[Zone.Minions].Count>0);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        var options=e.EnemyTargets(s).Where(t=>s.Cards[t].Zone==Zone.Minions || s.Cards[id].Counters["charge"]>=2)
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList();
        if(options.Count>0)e.Pause(s,id,"Spend one charge for a minion or two for a villain.",options);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;var t=x.TargetId!;
        s.Cards[id].Counters["charge"]-=GameEngine.IsVillain(s,t)?2:1;
        if(s.Cards[id].Counters["charge"]==0)e.Discard(s,id);
        e.EnemyStatus(s,t).Stunned=1;
    }
}
