using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

internal static class Drones
{
    public const string Environment="01140";
    public static List<string> InPlay(GameEngine e,GameState s)=>s.Zones[Zone.Minions].Where(id=>e.HasTrait(s,id,"Drone")).ToList();
    public static IEnumerable<string> Engaged(GameEngine e,GameState s,PlayerState player)=>InPlay(e,s).Where(id=>GameEngine.EngagedPlayer(s,id)==player);
    // The Drones engaged with the player an attack was initiated against (another player may be defending).
    public static int EngagedWithAttacked(GameEngine e,GameState s)
    {
        var attacked=s.Players[s.Activation?.Home??s.CurrentPlayer];
        return Engaged(e,s,attacked).Count();
    }
    public static void Put(GameEngine e,GameState s)
    {
        var environment=s.Zones[Zone.Environments].Single(id=>s.Cards[id].DefinitionId==Environment);
        e.PutFacedownMinion(s,environment);
    }
    // "Each player puts the top card of their deck into play facedown, engaged with them" (M1.4).
    public static void PutEach(GameEngine e,GameState s,string source)=>GameEngine.EachPlayer(s,source,()=>Put(e,s));
    public static void Choice(GameEngine e,GameState s,string id,string scheme,int threat)=>e.Pause(s,id,"Choose threat or a Drone minion.",
        [("threat",$"Place {threat} threat on the main scheme",[new(EffectKind.AddThreat,id,scheme,threat)]),
         ("drone","Put the top card of your deck into play as a Drone",[new(EffectKind.Chosen,id,Detail:"drone")])]);
}
[Card("01134")]
internal sealed class UltronI : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyAttacked&&ev.SourceId==id&&!ev.AtAlly)yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,Detail:"choice")]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail=="drone")Drones.Put(e,s);else Drones.Choice(e,s,effect.SourceId,s.MainScheme.CardId,1);
    }
}
[Card("01135")]
internal sealed class UltronII : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.AttackInitiated&&ev.SourceId==id&&!ev.AtAlly)yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>Drones.Put(e,s));
    }
    // RR Ultron II FAQ: the bonus counts the Drones engaged with the player the attack was initiated against, and changes if
    // that count changes during the attack (Q3.3 E13: not every Drone in the game area).
    public override int ActivationAttackBonus(GameEngine e,GameState s,string id)=>Drones.EngagedWithAttacked(e,s);
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==source&&stat==Stat.Attack&&s.Activation is {Attack:true} a&&a.EnemyId==source?Drones.EngagedWithAttacked(e,s):0;
}
[Card("01136")]
internal sealed class UltronIII : CardScript
{
    public override bool PreventsDamage(GameEngine e,GameState s,string id,string source)=>Drones.InPlay(e,s).Count>0;
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>s.Zones[Zone.Minions].Contains(target)&&e.Definition(s,target).Traits.Contains("Drone")&&stat is Stat.Attack or Stat.HitPoints?1:0;
    public override void OnStageEntered(GameEngine e,GameState s,string id)=>e.SearchAndReveal(s,d=>d.Id=="01150",true);
}
[Card("01137a")]
internal sealed class CrimsonCowlSetup : CardScript
{
    public override void SchemeSetup(GameEngine e,GameState s,string id)
    {
        var environment=s.Zones[Zone.EncounterDeck].Single(c=>s.Cards[c].DefinitionId==Drones.Environment);
        Move(s,environment,Zone.Environments);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}
[Card("01137b","01138a","01139a")]
internal sealed class DroneSchemeReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e,GameState s,string id)=>Drones.PutEach(e,s,id);
}
[Card("01138b")]
internal sealed class AssaultOnNorad : CardScript
{
    // Each player chooses, in player order (M1.4).
    public override void AfterPhaseThreat(GameEngine e,GameState s,string id)=>e.Prepend(s,[.. GameEngine.EachPlayerEffects(s,id,()=>[new Effect(EffectKind.Chosen,id,Detail:"choice")])]);
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail=="drone")Drones.Put(e,s);else Drones.Choice(e,s,effect.SourceId,effect.SourceId,2);
    }
}
[Card("01139b")]
internal sealed class CountdownToOblivion : CardScript
{
    public override bool PreventsThreatRemoval=>true;
}
[Card("01140","26031")]
internal sealed class UltronDrones : CardScript
{
    private static readonly CardDefinition Drone=new("facedown-minion","Drone","minion","encounter",0,false,1,1,0,0,0,0,"",["Drone"],[],Scheme:1);
    public override CardDefinition? FacedownMinionDefinition=>Drone;
}
[Card("01141")]
internal sealed class ProgramTransmitter : ExhaustHeroAttachment
{
    protected override string Symbol=>"Mental";
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemySchemed&&ev.SourceId==s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.ForcedResponse,Effects:s.Zones[Zone.SideSchemes].Select(t=>new Effect(EffectKind.AddThreat,id,t,1)).ToList());
    }
}
[Card("01142")]
internal sealed class UpgradedDrones : KlawAttachment
{
    public override string? AttachmentTarget(GameEngine e,GameState s,string id)=>s.Zones[Zone.Environments].FirstOrDefault(c=>s.Cards[c].DefinitionId==Drones.Environment);
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>s.Cards[target].FacedownSourceId==s.Cards[source].AttachedTo&&s.Cards[target].FacedownSourceId is not null&&stat is Stat.Attack or Stat.HitPoints?1:0;
}
[Card("01143")]
internal sealed class AdvancedUltronDrone : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind!=EventKind.EnemyDefeated||ev.TargetId!=id)yield break;
        var engaged=s.Players.IndexOf(GameEngine.EngagedPlayer(s,id));
        yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>GameEngine.AsPlayerFor(s,engaged,id,()=>Drones.Put(e,s)));
    }
}
[Card("01144","01144a","01144b","01144c")]
internal sealed class AndroidEfficiency : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>Drones.PutEach(e,s,id);
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"boost"));
    private static void OfferBoost(GameEngine e,GameState s,string id)
    {
        var symbol=s.Cards[id].DefinitionId switch {"01144a"=>"Energy","01144b"=>"Mental","01144c"=>"Physical",_=>null};
        if(symbol is null)return;
        var sources=s.Zones[Zone.Hand].Where(c=>e.CanSpendFromHand(s,c)&&e.Definition(s,c).Resources.Any(r=>r.Symbol==symbol||r.Symbol=="Wild"))
            .Concat(e.ResourceAbilities(s).Where(r=>r.Symbol==symbol||r.Symbol=="Wild").Select(r=>r.Id)).Distinct();
        var choices=sources.Select(c=>(c,$"Spend {symbol.ToLowerInvariant()} from {e.TargetName(s,c)}",new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"pay")})).ToList();
        choices.Add(("drone","Put the top card of your deck into play as a Drone",[new(EffectKind.Chosen,id,Detail:"drone")]));
        e.Pause(s,id,$"Android Efficiency: spend [{symbol.ToLowerInvariant()}] or create a Drone.",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail=="boost"){OfferBoost(e,s,effect.SourceId);return;}
        if(effect.Detail=="drone"){Drones.Put(e,s);return;}
        var source=effect.TargetId!;
        if(s.Zones[Zone.Hand].Contains(source)){Move(s,source,Zone.PlayerDiscard);Emit(s,"Discard","Spent "+e.TargetName(s,source)+" for Android Efficiency.",source);}
        else e.SpendAbilityResource(s,source);
    }
}
[Card("01145")]
internal sealed class RageOfUltron : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:s.Player.Form==Form.Hero?"attack":"scheme"));
    public override void AfterActivation(GameEngine e,GameState s,string id,Activation a,bool asBoost)
    {
        if(asBoost)return;
        var discarded=e.DiscardTopOfDeck(s,a.Attack?a.DamageDealt:a.ThreatPlaced);
        if(discarded.Count>0)e.Notify(s,"PlayerDiscard","Rage of Ultron discarded cards.",discarded.ToArray());
    }
}
[Card("01146")]
internal sealed class RepairSequence : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var amount=Math.Min(s.Villain.MaxHealth-s.Villain.Health,2*Drones.Engaged(e,s,s.Player).Count());
        if(amount==0)e.Surge(s,id);else e.Heal(s,s.Villain.CardId,amount);
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        var amount=Math.Min(s.Villain.MaxHealth-s.Villain.Health,Drones.Engaged(e,s,s.Player).Count());
        if(amount>0)e.Heal(s,s.Villain.CardId,amount);
    }
}
[Card("01147")]
internal sealed class SwarmAttack : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        s.Cards[id].Counters.Remove("internal:attacks");
        var drones=s.Player.Form==Form.Hero?Drones.Engaged(e,s,s.Player):[];
        e.Prepend(s,drones.Select(d=>new Effect(EffectKind.Activate,d,id,Detail:"attack")).Append(new Effect(EffectKind.Chosen,id)).ToArray());
    }
    public override void AfterActivation(GameEngine e,GameState s,string id,Activation a,bool asBoost){if(!asBoost)s.Cards[id].Counters["internal:attacks"]=1;}
    public override void HandleEffect(GameEngine e,GameState s,Effect effect){if(!s.Cards[effect.SourceId].Counters.Remove("internal:attacks"))Drones.Put(e,s);}
}
[Card("01148")]
internal sealed class DroneFactory : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        e.Prepend(s,new Effect(EffectKind.Chosen,id));Drones.PutEach(e,s,id);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>e.Prepend(s,new Effect(EffectKind.AddThreat,effect.SourceId,effect.SourceId,Drones.InPlay(e,s).Count));
}
[Card("01149")]
internal sealed class InvasiveAi : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)=>GameEngine.EachPlayer(s,id,()=>e.DiscardTopOfDeck(s,3));
}
[Card("01150")]
internal sealed class UltronsImperative : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        // The first player puts the top 2 cards of their deck into play as Drones (M1.4).
        GameEngine.AsFirstPlayer(s,id,()=>{e.Prepend(s,new Effect(EffectKind.Chosen,id));Drones.Put(e,s);});
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>Drones.Put(e,s);
}
