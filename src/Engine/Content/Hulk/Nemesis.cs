using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Hulk;

[Card("10025")]
internal sealed class InnerDemons : CardScript
{
    // RR v1.8 errata removes "Then": the appropriate branch still resolves when a form lock
    // prevents the flip (All Tied Up). This is not the older conditional ruling.
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {e.SetForm(s,s.Player.Form==Form.Hero?Form.AlterEgo:Form.Hero);e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"branch"));}
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail!="branch")return; // Multi-pick completion.
        // Exhausting an already exhausted hero does nothing (Bitter Rival can exhaust it first).
        if(s.Player.Form==Form.Hero){if(s.Cards[s.Player.IdentityId].Ready)Exhaust(s,s.Player.IdentityId);return;}
        var count=Math.Min(2,s.Zones[Zone.Hand].Count);
        if(count==0)return;
        e.PauseMulti(s,effect.SourceId,"Inner Demons: discard 2 cards from your hand.",s.Zones[Zone.Hand].Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.DiscardFromHand,effect.SourceId,c)})).ToList(),count,count);
    }
}
[Card("10026")]
internal sealed class Abomination : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        // A wild printed resource is not a physical printed resource (RR Printed). An attack that
        // Clash of the Titans directs at an ally is not an attack against you.
        if(ev.Kind==EventKind.EnemyAttacked&&ev.SourceId==id&&!ev.AtAlly)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {var cards=e.DiscardTopOfDeck(s,1);if(e.PrintedResources(s,cards,"Physical")>0)e.Prepend(s,new Effect(EffectKind.DamageFriendly,effect.SourceId,s.Player.IdentityId,2));}
}
[Card("10027")]
internal sealed class TotalDestruction : CardScript
{
    public override bool ThreatRemovalBlocked(GameEngine e,GameState s,string id)=>s.Zones[Zone.Minions].Any(m=>e.Definition(s,m).Id=="10026");
}
[Card("10028")]
internal sealed class ClashOfTheTitans : CardScript
{
    private static List<string> Highest(GameEngine e,GameState s,IEnumerable<string> ids)
    {var all=ids.ToList();return all.Count==0?[]:all.Where(t=>e.Value(s,t,Stat.Attack)==all.Max(c=>e.Value(s,c,Stat.Attack))).ToList();}
    // Every player's hero and allies (M1.4), each ATK as its own player's.
    private static List<string> HighestFriendly(GameEngine e,GameState s)
    {
        var all=new List<(string Id,int Attack)>();
        GameEngine.EachPlayer(s,"",()=>all.AddRange((s.Player.Form==Form.Hero?s.Zones[Zone.Allies].Prepend(s.Player.IdentityId):s.Zones[Zone.Allies]).Select(t=>(t,e.Value(s,t,Stat.Attack)))));
        return all.Count==0?[]:all.Where(t=>t.Attack==all.Max(c=>c.Attack)).Select(t=>t.Id).ToList();
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var enemies=Highest(e,s,e.EnemyTargets(s));var friendly=HighestFriendly(e,s);
        if(enemies.Count==0||friendly.Count==0){e.Surge(s,id);return;}
        var choices=enemies.SelectMany(enemy=>friendly.Select(target=>(enemy+":"+target,e.DisplayName(s,enemy)+" attacks "+e.DisplayName(s,target),new List<Effect>{new(EffectKind.Chosen,id,target,Detail:enemy)}))).ToList();
        if(choices.Count==1)e.Prepend(s,choices[0].Item3.ToArray());else e.Pause(s,id,"Clash of the Titans: choose tied characters with the highest ATK.",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail=="finished")
        {if(!s.Cards[effect.SourceId].Counters.Remove("internal:clash-attacked"))e.Surge(s,effect.SourceId);return;}
        // The attack is against the target's player (M1.4).
        var owner=PlayerIndex(s,s.Cards[effect.TargetId!].ControllerId??s.Cards[effect.TargetId!].OwnerId)??s.CurrentPlayer;var attack=new Effect(EffectKind.Activate,effect.Detail!,effect.SourceId,Detail:"attack",Cards:[effect.TargetId!]);
        if(owner==s.CurrentPlayer)e.Prepend(s,attack,new Effect(EffectKind.Chosen,effect.SourceId,Detail:"finished"));
        else e.Prepend(s,GameEngine.AsPerspective(owner,effect.SourceId),attack,GameEngine.EndPerspective(effect.SourceId),new Effect(EffectKind.Chosen,effect.SourceId,Detail:"finished"));
    }
    public override void AfterActivation(GameEngine e,GameState s,string id,Activation a,bool asBoost)=>s.Cards[id].Counters["internal:clash-attacked"]=1;
}
