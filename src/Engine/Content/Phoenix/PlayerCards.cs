using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.Cyclops;
namespace MarvelChampions.Local.Engine.Content.Phoenix;

[Card("34014")]
internal sealed class Banshee : CardScript
{
    static IEnumerable<string> Targets(GameEngine e,GameState s)=>s.Zones[Zone.Minions].Where(m=>!e.HasKeyword(s,m,Keyword.Stalwart) && e.EnemyStatus(s,m).Confused==0);
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.AllyThwarted && ev.SourceId==id && Targets(e,s).Any())
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)],Offer:("Confuse a minion?","use","Confuse"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId==null)Team.Choose(e,s,x.SourceId,Targets(e,s),"confuse","choose a minion.");
        else e.EnemyStatus(s,x.TargetId).Confused=1;
    }
}

[Card("34015")]
internal sealed class MarvelGirl : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.AllyAttacking && w.SourceId==id && s.Zones[Zone.Minions].Contains(w.TargetId) && e.SchemeTargets(s,id).Contains(s.MainScheme.CardId);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Prepend(s,new Effect(EffectKind.RemoveThreat,id,s.MainScheme.CardId,e.Definition(s,w.TargetId).Scheme));return false;
    }
}

[Card("34016")]
internal sealed class MissionTraining : Training
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        s.Cards[source].AttachedTo==target?stat switch{Stat.Thwart=>1,Stat.HitPoints=>2,_=>0}:0;
}

[Card("34017","34033")]
internal sealed class PsionicInterrupt : CardScript
{
    public override bool UsesAttackInitiationWindow=>true;
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        e.HasTrait(s,s.Player.IdentityId,"Psionic") && (s.Cards[id].DefinitionId=="34017"
            ?w.Kind==WindowKind.VillainScheme && w.Amount>0
            :w.Kind==WindowKind.AttackInitiated && s.Player.Form==Form.Hero && s.Activation is {Attack:true,AtAlly:false} && e.EnemyTargets(s).Any(m=>m!=w.SourceId));
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        if(e.CancelLabelled(s,id))return false;
        if(w.Kind==WindowKind.VillainScheme)
        {
            if(e.SchemeTargets(s,id).Contains(w.TargetId))e.Prepend(s,new Effect(EffectKind.RemoveThreat,id,w.TargetId,w.Amount,Detail:GameEngine.Thwarting));
            w.Amount=0;
        }
        else e.Prepend(s,new Effect(EffectKind.Chosen,id,w.SourceId,Detail:"redirect"));
        return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="redirect")Team.Choose(e,s,x.SourceId,e.EnemyTargets(s).Where(m=>m!=x.TargetId),"enemy","redirect the damage.");
        else if(s.Activation is {} a)a.RedirectDamageTo=x.TargetId;
    }
}

[Card("34018")]
internal sealed class Peacekeepers : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>
        e.HasTrait(s,s.Player.IdentityId,"X-Men") && s.Cards[s.Player.IdentityId].Ready && e.SchemeTargets(s,id).Count>0;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>
        e.Prepend(s,new Effect(EffectKind.Chosen,id,s.Player.IdentityId));
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var n=x.Amount;var id=x.SourceId;
        if(x.TargetId is {} ally)
        {
            Exhaust(s,ally);n+=e.Value(s,ally,Stat.Thwart);
            var choices=s.Zones[Zone.Allies].Where(c=>s.Cards[c].Ready && e.HasTrait(s,c,"X-Men"))
                .Select(c=>(c,"Exhaust "+e.DisplayName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,n)})).ToList();
            if(choices.Count>0)
            {
                choices.Add(("done","Remove threat",[new(EffectKind.Chosen,id,Amount:n)]));
                e.Pause(s,id,"Mutant Peacekeepers: exhaust another X-Men ally?",choices);return;
            }
        }
        e.Divide(s,id,n,Wasp.Sting.Each(e.SchemeTargets(s,id),EffectKind.RemoveThreat,id,null),"Divide threat removal among schemes.");
    }
}

[Card("34020","37016")]
internal sealed class Passion : CardScript
{
    public override void OnSpent(GameEngine e,GameState s,string id,string payingFor)
    {
        if(e.Definition(s,payingFor).Type=="event" && e.HasTrait(s,payingFor,"Thwart"))
            s.Cards[payingFor].Counters["event:threat"]=1+s.Cards[payingFor].Counters.GetValueOrDefault("event:threat");
    }
}

[Card("34021")]
internal sealed class StormAlly : CardScript
{
    public override int OwnCostModifier(GameEngine e,GameState s,string id)=>e.Traits(s,s.Player.IdentityId).Any(t=>t is "Mutant" or "X-Men")?-1:0;
    public override void QueueThwartInterrupt(GameEngine e,GameState s,string id)=>s.Queue.Add(new(EffectKind.Chosen,id));
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var source=s.Queue.FirstOrDefault(q=>q.SourceId==x.SourceId && q.Kind==EffectKind.RemoveThreat)?.TargetId;
        if(source==null)return;
        var available=GameEngine.MainSchemeOf(s,source)?.Threat??s.Cards[source].Counters.GetValueOrDefault("threat");
        var amount=Math.Min(2,available);
        if(amount<=0)return;
        if(x.TargetId!=null)
        {
            if(amount==available)s.Queue.RemoveAll(q=>q.SourceId==x.SourceId && q.Kind==EffectKind.RemoveThreat && q.TargetId==source);
            e.Prepend(s,new Effect(EffectKind.RemoveThreat,x.SourceId,source,amount),new Effect(EffectKind.AddThreat,x.SourceId,x.TargetId,amount));return;
        }
        var options=s.Zones[Zone.MainScheme].Concat(s.Zones[Zone.SideSchemes]).Where(c=>c!=source)
            .Select(c=>(c,e.DisplayName(s,c),new List<Effect>{new(EffectKind.Chosen,x.SourceId,c)})).ToList();
        if(options.Count==0)return;
        options.Add(("pass","Pass",[]));e.Pause(s,x.SourceId,"Storm: move threat to another scheme?",options);
    }
}

[Card("34022")]
internal sealed class Cerebro : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"Mutant");
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Cards[id].Ready && s.Player.Form==Form.AlterEgo && s.Zones[Zone.PlayerDeck].Count>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        var count=s.Zones[Zone.Allies].Append(s.Player.IdentityId).Any(c=>e.HasTrait(s,c,"Psionic"))?int.MaxValue:5;
        var matches=s.Zones[Zone.PlayerDeck].Take(count).Where(c=>e.Definition(s,c).Type=="ally" && e.HasTrait(s,c,"X-Men")).ToList();
        if(matches.Count==0)Shuffle(s,Zone.PlayerDeck,e.Rng);
        else Team.Choose(e,s,id,matches,"take","choose an X-Men ally.");
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)=>Team.Take(e,s,x.SourceId,x.TargetId!,true);
}

[Card("34034")]
internal sealed class Kicker : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"Psionic");
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>GameEngine.FriendlyCharacters(s).Where(c=>s.Cards[c].Zone==Zone.Allies).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(target==null)Team.Choose(e,s,id,PlayTargets(e,s,id),"ready","choose an ally.");
        else HandleEffect(e,s,new(EffectKind.Chosen,id,target));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        Ready(s,x.TargetId!);
        foreach(var stat in new[]{Stat.Attack,Stat.Thwart})
            s.LastingEffects.Add(new(LastingKind.StatModifier,x.SourceId,2,Expiry.EndOfPhase,x.TargetId,stat,CardType:"next-ally-power"));
    }
}

[Card("34035")]
internal sealed class SoulSisters : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        foreach(var c in GameEngine.FriendlyCharacters(s).Where(c=>e.Definition(s,c).Name is "Phoenix" or "Storm"))
        {Ready(s,c);if(e.HealTargets(s).Contains(c))s.Queue.Add(new(EffectKind.Heal,id,c,2));}
    }
}
