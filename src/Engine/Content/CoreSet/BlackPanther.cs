using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

internal static class Panther
{
    public static List<string> Upgrades(GameEngine e,GameState s) => s.Zones[Zone.Upgrades].Where(id=>e.HasTrait(s,id,"Black Panther")).ToList();
    public static void Search(GameEngine e,GameState s,string source,bool pantherOnly)
    {
        var options=s.Zones[Zone.PlayerDeck].Where(id=>e.Definition(s,id).Type=="upgrade"&&(!pantherOnly||e.HasTrait(s,id,"Black Panther")))
            .Select(id=>(id,e.Definition(s,id).Name,new List<Effect>{new(EffectKind.Chosen,source,id,Detail:"take")})).ToList();
        options.Add(("done","Finish search",[new(EffectKind.Chosen,source,Detail:"shuffle")]));
        e.Pause(s,source,"Search your deck for "+(pantherOnly?"a Black Panther upgrade.":"an upgrade."),options);
    }
    public static void FinishSearch(GameEngine e,GameState s,Effect effect)
    {
        if(effect.TargetId is {} card)Move(s,card,Zone.Hand);
        Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
}

[Card("01040b")]
internal sealed class TChalla : CardScript
{
    public override void PlayerSetup(GameEngine e,GameState s,string id)=>Panther.Search(e,s,id,true);
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>Panther.FinishSearch(e,s,effect);
}

[Card("01041")]
internal sealed class Shuri : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay&&ev.SourceId==id)yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,Detail:"offer")]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail=="offer")
        {
            if(s.Zones[Zone.Allies].Contains(effect.SourceId))e.Pause(s,effect.SourceId,"Shuri: search your deck for an upgrade?",[("search","Search deck",[effect with {Detail="search"}])],true);
        }
        else if(effect.Detail=="search")Panther.Search(e,s,effect.SourceId,false);
        else Panther.FinishSearch(e,s,effect);
    }
}

[Card("01042")]
internal sealed class AncestralKnowledge : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>s.Zones[Zone.PlayerDiscard].Where(c=>c!=id).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>Choose(e,s,id,[]);
    private static void Choose(GameEngine e,GameState s,string id,List<string> selected)
    {
        var names=selected.Select(c=>e.Definition(s,c).Name).ToHashSet();
        var options=s.Zones[Zone.PlayerDiscard].Where(c=>c!=id&&!names.Contains(e.Definition(s,c).Name)).GroupBy(c=>e.Definition(s,c).Name).Select(g=>g.First())
            .Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c,Cards:selected)})).ToList();
        if(selected.Count==3||options.Count==0){Finish(e,s,selected);return;}
        // "Up to 3" may choose none (user's decision, 2026-10-22; Q3.3 P20).
        options.Add(("done",selected.Count>0?"Shuffle selected cards into deck":"Choose none",[new(EffectKind.Chosen,id,Detail:"done",Cards:selected)]));
        e.Pause(s,id,$"Ancestral Knowledge: choose up to 3 different titles ({selected.Count} chosen).",options);
    }
    private static void Finish(GameEngine e,GameState s,List<string> cards){foreach(var id in cards)Move(s,id,Zone.PlayerDeck);Shuffle(s,Zone.PlayerDeck,e.Rng);}
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var chosen=effect.Cards?.ToList()??[];
        if(effect.Detail=="done"){Finish(e,s,chosen);return;}
        chosen.Add(effect.TargetId!);Choose(e,s,effect.SourceId,chosen);
    }
}

[Card("01043a","01043b","01043c","01043d")]
internal sealed class WakandaForever : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>Panther.Upgrades(e,s).Where(u=>CardRegistry.For(s.Cards[u].DefinitionId) is PantherUpgrade p&&p.CanResolve(e,s,u)).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>Next(e,s,id,Panther.Upgrades(e,s));
    private static void Next(GameEngine e,GameState s,string id,List<string> remaining)
    {
        remaining=remaining.Where(s.Zones[Zone.Upgrades].Contains).ToList();
        e.Pause(s,id,$"Wakanda Forever! Choose the {(remaining.Count==1?"final ":"")}Special to resolve.",remaining.Select(u=>(u,e.Definition(s,u).Name+(remaining.Count==1?" (final step)":""),new List<Effect>{new(EffectKind.Chosen,id,u,Detail:"special",Cards:remaining.Where(x=>x!=u).ToList())})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var remaining=effect.Cards??[];
        if(effect.Detail=="next"){Next(e,s,effect.SourceId,remaining);return;}
        e.Prepend(s,new Effect(EffectKind.Chosen,effect.SourceId,Detail:"next",Cards:remaining));
        if(s.Zones[Zone.Upgrades].Contains(effect.TargetId!)&&CardRegistry.For(s.Cards[effect.TargetId!].DefinitionId) is PantherUpgrade upgrade)
            upgrade.Special(e,s,effect.TargetId!,remaining.Count==0);
    }
}

[Card("01045")]
internal sealed class GoldenCity : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Cards[id].Ready&&s.Player.Form==Form.AlterEgo&&s.Zones[Zone.PlayerDeck].Count+s.Zones[Zone.PlayerDiscard].Count>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>e.DrawCards(s,2);
}

internal abstract class PantherUpgrade : CardScript
{
    public virtual bool CanResolve(GameEngine e,GameState s,string id)=>e.EnemyTargets(s).Count>0;
    public abstract void Special(GameEngine e,GameState s,string id,bool final);
}
[Card("01046")]
internal sealed class EnergyDaggers : PantherUpgrade
{
    // "The villain" is the active villain when there are several (FFG ruling; Wrecking Crew insert).
    // Choose a player: the villain and each enemy engaged with that player (M1.4).
    public override void Special(GameEngine e,GameState s,string id,bool final)
    {
        if(s.Players.Count==1){e.Prepend(s,e.EnemyTargets(s).Where(t=>!GameEngine.IsVillain(s,t)||t==s.Villain.CardId).Select(t=>new Effect(EffectKind.Damage,id,t,final?2:1,Detail:"damage")).ToArray());return;}
        var targets=e.EnemyTargets(s).Where(t=>t==s.Villain.CardId).ToList();var minions=e.EnemyTargets(s).Where(t=>!GameEngine.IsVillain(s,t)).ToList();
        e.ChoosePlayer(s,id,"Energy Daggers: choose a player.",()=>[.. targets.Concat(minions.Where(m=>GameEngine.EngagedPlayer(s,m)==s.Player)).Select(t=>new Effect(EffectKind.Damage,id,t,final?2:1,Detail:"damage"))]);
    }
}
[Card("01047")]
internal sealed class PantherClaws : PantherUpgrade
{
    public override bool CanResolve(GameEngine e,GameState s,string id)=>PlayTargets(e,s,id).Count>0;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true).Where(t=>e.CanDamage(s,id,t)).ToList();
    public override void Special(GameEngine e,GameState s,string id,bool final)
    {
        if(!CanResolve(e,s,id))return;
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}
        e.Prepend(s,new Effect(EffectKind.Target,id,Amount:final?4:2,Detail:"attack"));
    }
}
[Card("01048")]
internal sealed class TacticalGenius : PantherUpgrade
{
    public override bool CanResolve(GameEngine e,GameState s,string id)=>e.SchemeTargets(s, id).Count>0;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.SchemeTargets(s, id);
    public override void Special(GameEngine e,GameState s,string id,bool final)
    {
        if(!CanResolve(e,s,id))return;
        if(s.Player.Status.Confused>0){s.Player.Status.Confused--;return;}
        e.Prepend(s,new Effect(EffectKind.Target,id,Amount:final?2:1,Detail:"scheme"));
    }
}
[Card("01049")]
internal sealed class VibraniumSuit : PantherUpgrade
{
    public override bool CanResolve(GameEngine e,GameState s,string id)=>PlayTargets(e,s,id).Count>0;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>s.Player.Health<s.Player.MaxHealth?e.EnemyTargets(s,true).Where(t=>e.CanDamage(s,id,t)).ToList():[];
    public override void Special(GameEngine e,GameState s,string id,bool final)
    {
        if(!CanResolve(e,s,id))return;
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}
        var amount=Math.Min(final?2:1,s.Player.MaxHealth-s.Player.Health);
        e.Pause(s,id,"Vibranium Suit: move damage to an enemy.",PlayTargets(e,s,id).Select(t=>(t,e.Definition(s,t).Name,new List<Effect>{new(EffectKind.Chosen,id,t,amount)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        // RR Move / FAQ: moved damage heals the source and is dealt to the destination; Tough absorbs it.
        e.Heal(s,s.Player.IdentityId,effect.Amount);
        e.Prepend(s,new Effect(EffectKind.Damage,effect.SourceId,effect.TargetId,effect.Amount,Detail:"attack"));
    }
}
[Card("01155")]
internal sealed class AffairsOfState : ObligationCard
{
    protected override string ConsequenceLabel=>"Discard a Black Panther upgrade";
    protected override bool ConsequenceAvailable(GameEngine e,GameState s)=>Panther.Upgrades(e,s).Count>0;
    protected override void Consequence(GameEngine e,GameState s,string id)=>e.Pause(s,id,"Affairs of State: choose an upgrade to discard.",Panther.Upgrades(e,s).Select(u=>(u,e.Definition(s,u).Name,new List<Effect>{new(EffectKind.Discard,id,u)})).ToList());
}
