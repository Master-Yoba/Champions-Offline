using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.Cyclops;
namespace MarvelChampions.Local.Engine.Content.Wolverine;

[Card("35001b")]
internal sealed class Logan : CardScript
{
    public override void SetupBeforeDraw(GameEngine e,GameState s,string id)=>
        Move(s,s.Zones[Zone.PlayerDeck].Single(c=>s.Cards[c].DefinitionId=="35002"),Zone.SetAside);
    public override void PlayerSetup(GameEngine e,GameState s,string id)
    {
        var claws=s.Zones[Zone.SetAside].Single(c=>s.Cards[c].DefinitionId=="35002" && s.Cards[c].OwnerId==s.Player.Id);
        Move(s,claws,Zone.Upgrades);e.EntersPlay(s,claws);
    }
}

[Card("35001a")]
internal sealed class HealingFactor : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.PlayerPhaseBegan && s.Player.Health<s.Player.MaxHealth)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Heal,id,id,2)],Offer:("Use Healing Factor?","use","Heal 2 damage"));
    }
}

[Card("35002")]
internal sealed class Claws : CardScript
{
    static IEnumerable<string> Attacks(GameEngine e,GameState s)=>s.Zones[Zone.Hand].Where(c=>
        e.Definition(s,c) is {Type:"event",Cost:>=0} d && d.Cost<s.Player.Health && e.HasTrait(s,c,"Attack")
        && !d.Rules.Has(Keyword.Requirement) && e.CanPlay(s,c,out _,waiveResourceCost:true));
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero && s.Cards[id].Ready && Attacks(e,s).Any();
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        var options=Attacks(e,s).Select(c=>(c,$"{e.DisplayName(s,c)} (take {e.Definition(s,c).Cost} damage)",
            new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"pay")})).ToList();
        options.Add(("cancel","Cancel",[]));e.Pause(s,id,"Wolverine's Claws: choose an attack event.",options);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var card=x.TargetId!;
        if(x.Detail=="pay")
        {
            Exhaust(s,x.SourceId);
            e.Prepend(s,x with {Detail="play"});
            e.DamageCharacter(s,s.Player.IdentityId,e.Definition(s,card).Cost);
        }
        else if(s.Zones[Zone.Hand].Contains(card))
        {
            s.Cards[card].Counters["event:pierce-first"]=1;
            e.PlayWithoutResourceCost(s,card);
            if(s.Cards[card].Zone!=Zone.Resolving)s.Cards[card].Counters.Remove("event:pierce-first");
        }
    }
}

[Card("35003")]
internal sealed class Jubilee : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)],Offer:("Choose an enemy for Jubilee?","use","Choose enemy"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId==null)Team.Choose(e,s,x.SourceId,e.EnemyTargets(s),"enemy","choose an enemy.");
        else s.LastingEffects.Add(new(LastingKind.StatModifier,x.SourceId,0,Expiry.EndOfPhase,x.TargetId,CardType:"jubilee"));
    }
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        stat==Stat.Attack && (target==source || target==s.Player.IdentityId && s.Player.Form==Form.Hero)
        && s.AttackingTarget is {} enemy && s.LastingEffects.Any(l=>l.SourceId==source && l.TargetId==enemy && l.CardType=="jubilee")?2:0;
}

[Card("35004")]
internal sealed class Skeleton : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        target!=s.Player.IdentityId?0:stat==Stat.HitPoints?4:stat==Stat.Attack && s.Player.Form==Form.Hero?1:0;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        keyword==Keyword.Piercing && target==s.Player.IdentityId && s.Player.Form==Form.Hero?1:0;
}

[Card("35005")]
internal sealed class Frenzy : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.FormChanged && ev.SourceId==s.Player.IdentityId && s.Player.Form==Form.AlterEgo)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Discard,id,id)]);
    }
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.EnemyAttackResolved && w.TargetId==s.Player.IdentityId && w.Amount>0 && s.Player.Form==Form.Hero;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Prepend(s,new Effect(EffectKind.Draw,id,Amount:1));return false;
    }
}

[Card("35006")]
internal sealed class Better : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.CharacterDefeat && w.TargetId==s.Player.IdentityId && s.Activation is {Attack:true};
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        w.Cancelled=true;s.Player.Health=Math.Min(5,s.Player.MaxHealth);Ready(s,s.Player.IdentityId);e.Discard(s,id);return false;
    }
}

[Card("35007")]
internal sealed class Cabin : CardScript
{
    static IEnumerable<string> Choices(GameEngine e,GameState s)=>s.Zones[Zone.PlayerDiscard].Where(c=>e.Definition(s,c).SetCode=="wolverine");
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo && s.Cards[id].Ready && Choices(e,s).Any();
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>Team.Choose(e,s,id,Choices(e,s),"shuffle","choose a Wolverine card.");
    public override void HandleEffect(GameEngine e,GameState s,Effect x){Move(s,x.TargetId!,Zone.PlayerDeck);Shuffle(s,Zone.PlayerDeck,e.Rng);}
}

[Card("35008","35009","35010","35017","35018","35023")]
internal sealed class Attack : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        var code=s.Cards[id].DefinitionId;
        if(code=="35023")s.Cards[id].Counters["event:pierce-first"]=1;
        if(code=="35017" && target==null){Team.Choose(e,s,id,PlayTargets(e,s,id),"outta","choose an enemy.");return;}
        var amount=code switch
        {
            "35008"=>4,"35009"=>3,"35010"=>8,"35018"=>2,
            "35017"=>e.HasKeyword(s,target!,Keyword.Guard)||e.HasKeyword(s,target!,Keyword.Patrol)?5:3,
            _=>s.Zones[Zone.Allies].Append(s.Player.IdentityId).Where(c=>e.Definition(s,c).Name is "Wolverine" or "Colossus").Sum(c=>e.Value(s,c,Stat.Attack))
        };
        var detail=code=="35010" && s.Cards[id].Counters.ContainsKey("event:pierce-first")?"attack-overkill":"attack";
        e.QueueTarget(s,id,EffectKind.Damage,amount,detail,target);
        if(code=="35009")s.Queue.Add(new(EffectKind.Chosen,id,Detail:"second"));
    }
    public override bool OverkillAgainst(GameEngine e,GameState s,string id,string target)=>s.Cards[id].DefinitionId=="35023";
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind!=EventKind.AttackResolved || ev.SourceId!=id || ev.Amount==0)yield break;
        if(s.Cards[id].DefinitionId=="35018" && e.HealTargets(s).Contains(s.Player.IdentityId))
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Heal,id,s.Player.IdentityId,2)]);
        if(s.Cards[id].DefinitionId=="35008" && s.Player.Health>2 && PlayTargets(e,s,id).Count>0)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.DamageFriendly,id,s.Player.IdentityId,2),new(EffectKind.Chosen,id,Detail:"repeat")],
                Offer:("Take 2 damage to repeat Berserker Barrage?","use","Repeat"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="outta")
        {
            var n=e.HasKeyword(s,x.TargetId!,Keyword.Guard)||e.HasKeyword(s,x.TargetId!,Keyword.Patrol)?5:3;
            e.Prepend(s,new Effect(EffectKind.Damage,x.SourceId,x.TargetId,n,Detail:"attack"));return;
        }
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}
        e.Prepend(s,new Effect(EffectKind.Target,x.SourceId,Amount:x.Detail=="second"?3:4,Detail:"attack"));
    }
}

[Card("35011")]
internal sealed class Scent : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.SchemeTargets(s,id);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(target==null)Team.Choose(e,s,id,PlayTargets(e,s,id),"scheme","choose a scheme.");
        else HandleEffect(e,s,new(EffectKind.Chosen,id,target,Detail:"scheme"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var t=x.TargetId!;
        if(x.Detail=="scheme")e.Prepend(s,new Effect(EffectKind.RemoveThreat,x.SourceId,t,3,Detail:GameEngine.Thwarting),x with {Detail="check"});
        else if((GameEngine.MainSchemeOf(s,t)?.Threat??s.Cards[t].Counters.GetValueOrDefault("threat"))==0)
            e.Prepend(s,new Effect(EffectKind.Draw,x.SourceId,Amount:2));
    }
}

[Card("35012")]
internal sealed class Regeneration : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>s.Player.Health<s.Player.MaxHealth || s.Player.Status.StunCards+s.Player.Status.ConfuseCards>0;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        var choices=new List<(string,string,List<Effect>)>();
        if(s.Player.Health<s.Player.MaxHealth)choices.Add(("heal","Heal 4 damage",[new(EffectKind.Heal,id,s.Player.IdentityId,4)]));
        if(s.Player.Status.StunCards+s.Player.Status.ConfuseCards>0)choices.Add(("status","Discard stunned and confused",[new(EffectKind.Chosen,id)]));
        e.Pause(s,id,"Regenerative Healing",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        s.Player.Status.Stunned=s.Player.Status.Confused=0;
    }
}
