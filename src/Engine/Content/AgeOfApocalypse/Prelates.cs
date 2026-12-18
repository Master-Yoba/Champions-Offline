using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45179b","45180b","45181b","45182b","45183b")]
internal sealed class Prelate : CardScript
{
    public override bool EngagesFirstPlayer => true;
    public override bool DiscardCapturedOnLeave => true;
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        stat==Stat.HitPoints && source==target && s.Cards[source].DefinitionId=="45181b"
            ? 2*s.Zones[Zone.Captured].Count(c=>s.Cards[c].AttachedTo==source) : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (s.Cards[id].DefinitionId=="45182b" && ev.Kind==EventKind.AllyDefeated &&
            s.Activation is {Attack:true} a && a.EnemyId==id && a.TargetId==ev.SourceId && e.HealTargets(s).Contains(id))
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.Heal(s,id,5));
        if (ev.SourceId!=id) yield break;
        switch (s.Cards[id].DefinitionId,ev.Kind)
        {
            case ("45180b",EventKind.EnemyAttacked):
                yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
                break;
            case ("45181b",EventKind.EnemyAttacked or EventKind.EnemySchemed):
                yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{
                    if (!e.EnsurePlayerDeck(s)) return;
                    Ruler.Hold(s,id,s.Zones[Zone.PlayerDeck][0]);
                    if (s.Zones[Zone.PlayerDeck].Count==0) e.EnsurePlayerDeck(s);
                });
                break;
            case ("45182b",EventKind.AttackInitiated):
                yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>s.Activation!.Piercing=true);
                break;
            case ("45183b",EventKind.AttackInitiated):
                yield return new(id,AbilityType.ForcedInterrupt,Effects:[new(EffectKind.DamageFriendly,id,s.Player.IdentityId,1)]);
                break;
        }
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var top=s.Zones[Zone.Allies].GroupBy(c=>e.Value(s,c,Stat.Thwart)).OrderByDescending(g=>g.Key).FirstOrDefault();
        if (top==null) return;
        var options=new List<(string,string,List<Effect>)>();
        foreach(var c in top.Where(c=>e.CanLeavePlay(s,c)))
            options.Add((c,"Discard "+e.TargetName(s,c),[new(EffectKind.Discard,x.SourceId,c)]));
        options.Add(("threat",$"Place {top.Key} threat on the main scheme",[new(EffectKind.AddThreat,x.SourceId,s.MainScheme.CardId,top.Key)]));
        e.Pause(s,x.SourceId,"Resolve The Shadow King.",options);
    }
}

[Card("45112","45113","45114","45115","45116")]
internal sealed class DarkRider : CardScript
{
    public override void AfterAttacking(GameEngine e,GameState s,string id,Activation a)
    {
        if (a.AtAlly) return;
        switch (s.Cards[id].DefinitionId)
        {
            case "45112":
                var choices=s.Zones[Zone.Upgrades].Where(c=>Controls(s,c) && e.CanLeavePlay(s,c)).ToList();
                if (choices.Count==1) e.Discard(s,choices[0]);
                if (choices.Count>1) e.Pause(s,id,"Discard an upgrade.",choices.Select(c=>
                    (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Discard,id,c)})).ToList());
                break;
            case "45113":
                e.Prepend(s,[..s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(c=>new Effect(EffectKind.DamageFriendly,id,c,1))]);
                break;
            case "45114":
                e.Prepend(s,[..s.Zones[Zone.MainScheme].Concat(s.Zones[Zone.SideSchemes]).Select(c=>new Effect(EffectKind.AddThreat,id,c,1))]);
                break;
            default: OnBoostRevealed(e,s,id,a); break;
        }
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if (s.Cards[id].DefinitionId=="45115") s.Player.Status.Stunned=1;
        if (s.Cards[id].DefinitionId=="45116") s.Player.Status.Confused=1;
    }
}

[Card("45117")]
internal sealed class DarkRiders : CardScript
{
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        keyword==Keyword.Toughness && s.Zones[Zone.Minions].Contains(target) && e.HasTrait(s,target,"Dark Riders") ? 1 : 0;
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        if (e.DiscardUntil(s,d=>d.Type=="minion" && d.Traits.Contains("Dark Riders")) is {} m)
            e.Prepend(s,new Effect(EffectKind.RevealCard,m));
    }
}
