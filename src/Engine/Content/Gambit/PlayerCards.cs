using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.Cyclops;
namespace MarvelChampions.Local.Engine.Content.Gambit;

[Card("37011")]
internal sealed class Bishop : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyAttacked && ConcernsYou(s) && Controls(s,id))
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)],Offer:("Place an energy counter on Bishop?","use","Place counter"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var c=s.Cards[x.SourceId].Counters;c["energy"]=c.GetValueOrDefault("energy")+1;
    }
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.AllyAttacking && w.SourceId==id && s.Cards[id].Counters.GetValueOrDefault("energy")>0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        s.Cards[id].Counters.Remove("energy",out var n);w.Amount+=Math.Min(6,2*n);return false;
    }
}

[Card("37012")]
internal sealed class Dazzler : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)],Offer:("Use Dazzler?","use","Confuse an enemy"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId==null)Team.Choose(e,s,x.SourceId,e.EnemyTargets(s).Where(m=>!e.HasKeyword(s,m,Keyword.Stalwart) && e.EnemyStatus(s,m).Confused==0),"confuse","choose an enemy.");
        else e.EnemyStatus(s,x.TargetId).Confused=1;
    }
}

[Card("37013")]
internal sealed class OperativeSkill : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        s.Cards[id].Counters.GetValueOrDefault("operative")>0 && (w.Kind==WindowKind.BasicPower && w.Detail=="thwart" || w.Kind==WindowKind.EventPlaying && e.HasTrait(s,w.SourceId,"Thwart"));
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.SpendCounter(s,id,"operative");
        if(w.Kind==WindowKind.EventPlaying)s.Cards[w.SourceId].Counters["event:threat"]=s.Cards[w.SourceId].Counters.GetValueOrDefault("event:threat")+1;
        else w.Amount++;
        return false;
    }
}

[Card("37021","37031")]
internal sealed class Education : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"Mutant");
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>HandleEffect(e,s,new(EffectKind.Chosen,id));
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;
        if(x.TargetId!=null)Move(s,x.TargetId,Zone.PlayerDeck);
        if(x.Amount<2 && x.Detail!="done")
        {
            var options=s.Zones[Zone.PlayerDiscard].Where(c=>s.Cards[id].DefinitionId=="37021"
                ?e.Definition(s,c).SetCode==e.Definition(s,s.Player.IdentityId).SetCode:e.Definition(s,c).Type=="ally" && e.HasTrait(s,c,"X-Men"))
                .Select(c=>(c,e.DisplayName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,x.Amount+1)})).ToList();
            if(options.Count>0)
            {
                options.Add(("done","Done",[new(EffectKind.Chosen,id,Detail:"done")]));
                e.Pause(s,id,"Choose up to two cards to shuffle into your deck.",options);return;
            }
        }
        Shuffle(s,Zone.PlayerDeck,e.Rng);
        if(GameEngine.AreaPlayers(s).Any(p=>s.ZonesOf(s.Players.IndexOf(p))[Zone.Supports].Any(c=>e.Definition(s,c).Name=="X-Mansion")))
            e.Prepend(s,new Effect(EffectKind.Draw,id,Amount:1));
    }
}

[Card("37030")]
internal sealed class WarRoom : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.AttackResolved && !ev.ByIdentity && ev.Amount>0 && ev.TargetId is {} target && e.Definition(s,target).Type=="minion" && s.Cards[id].Ready && e.SchemeTargets(s,id).Count>0)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)],Offer:("Exhaust War Room?","use","Remove 1 threat"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        Exhaust(s,x.SourceId);e.Prepend(s,new Effect(EffectKind.Target,x.SourceId,Amount:1,Detail:"scheme"));
    }
}
