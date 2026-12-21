using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MsMarvel;

[Card("05012")]
internal sealed class Nova : CardScript
{
    public override bool UsesAttackInitiationWindow=>true;
    public override int WindowAbilityCost=>1;
    public override string WindowAbilityRequiredSymbol=>"Energy";
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.AttackInitiated&&ConcernsYou(s)&&e.CanPaySymbol(s, "Energy", id);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){e.Prepend(s,new Effect(EffectKind.Damage,id,w.SourceId,2));return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Spend an energy resource to deal 2 damage to the attacking enemy.");
}
[Card("05014","38015")]
internal sealed class PreemptiveStrike : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>s.Player.Form==Form.Hero&&w.Kind==WindowKind.BoostRevealed&&w.Detail=="attack"&&w.Amount>0;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        var damage=w.Amount;
        w.Amount=0;
        s.Cards[w.SourceId].Counters["boost:cancelled"]=1;
        // A villain held at zero hit points can still activate and have its boost icons cancelled.
        var attacker=s.Activation?.EnemyId??s.Villain.CardId;
        if(e.EnemyTargets(s).Contains(attacker)) e.Prepend(s,new Effect(EffectKind.Damage,id,attacker,damage));
        return false;
    }
}
internal abstract class PaidStatus : CardScript
{
    protected abstract bool Confuse{get;}
    public override bool RequiresPlayTarget=>true;
    // The enemy must be able to take the status: not already stunned (Tackle) or confused (FFG ruling).
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true).Where(t=>Confuse?e.EnemyStatus(s,t).Confused==0:e.EnemyStatus(s,t).Stunned==0).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}
        e.Pause(s,id,e.Definition(s,id).Name+": choose an enemy.",(target is null?PlayTargets(e,s,id):new List<string>{target}).Select(t=>(t,e.Definition(s,t).Name,new List<Effect>{new(EffectKind.Chosen,id,t),new(EffectKind.Chosen,id,t,symbols.Any(v=>v is "Physical" or "Wild")?3:0,Detail:"damage")})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {if(effect.Detail=="damage"){if(effect.Amount>0&&e.EnemyTargets(s).Contains(effect.TargetId!))e.Prepend(s,new Effect(EffectKind.Damage,effect.SourceId,effect.TargetId,effect.Amount,Detail:"attack"));}else if(Confuse)e.EnemyStatus(s,effect.TargetId!).Confused=1;else e.EnemyStatus(s,effect.TargetId!).Stunned=1;}
}
[Card("05015", "56049")]internal sealed class Tackle : PaidStatus{protected override bool Confuse=>false;}
[Card("05031","41014")]internal sealed class ConcussiveBlow : PaidStatus{protected override bool Confuse=>true;}
[Card("05017", "31018")]
internal sealed class EnergyBarrier : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage&&w.TargetId==s.Player.IdentityId&&w.Amount>0&&s.Cards[id].Counters.GetValueOrDefault("reflection")>0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){e.SpendCounter(s,id,"reflection");w.Amount--;e.Prepend(s,new Effect(EffectKind.Target,id,Amount:1,Detail:"damage"));return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Spend 1 reflection counter: prevent 1 damage and deal 1 damage to an enemy.");
}
[Card("05018")]internal sealed class Lockjaw : CardScript{public override bool PlayFromDiscard=>true;}
[Card("05019","05020","05021")]internal sealed class Resources : CardScript;
[Card("05023","36026","43027")]
internal sealed class Endurance : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId&&stat==Stat.HitPoints?3:0;
}
[Card("05024","18032")]
internal sealed class EnhancedReflexes : CardScript
{
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&s.Cards[id].Ready&&s.Cards[id].Counters.GetValueOrDefault("energy")>0?["Energy"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id){Exhaust(s,id);e.SpendCounter(s,id,"energy");}
    public override CardPresentation Presentation=>new(ResourceAbility:new("Energy","Exhaust and spend 1 energy counter.","Requires hero form, a ready card and an energy counter."));
}
[Card("05030")]
internal sealed class Melee : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}
        e.Pause(s,id,"Melee: choose the first enemy.",(target is null?PlayTargets(e,s,id):new List<string>{target}).Select(t=>(t,e.Definition(s,t).Name,new List<Effect>{new(EffectKind.Damage,id,t,3,Detail:"attack"),new(EffectKind.Chosen,id,t,s.Villains.FindIndex(v=>v.CardId==t))})).ToList());
    }
    // Another enemy: not the first, nor that villain's next stage (the same enemy); a non-active first villain leaves the active
    // one available (Q3.3 P15). Amount: the first target's villain index, or -1.
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>e.Pause(s,effect.SourceId,"Melee: choose another enemy.",e.EnemyTargets(s,true).Where(t=>t!=effect.TargetId&&!(effect.Amount>=0&&effect.Amount<s.Villains.Count&&t==s.Villains[effect.Amount].CardId)).Select(t=>(t,e.Definition(s,t).Name,new List<Effect>{new(EffectKind.Damage,effect.SourceId,t,3,Detail:"attack")})).ToList());
}
[Card("05032","29019")]
internal sealed class MoraleBoost : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {foreach(var stat in new[]{Stat.Attack,Stat.Thwart,Stat.Defense})GameEngine.AddLastingEffect(s,new(LastingKind.StatModifier,id,1,Expiry.EndOfRound,s.Player.IdentityId,stat));}
}
[Card("05033","34024")]
internal sealed class DownTime : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId&&stat==Stat.Recovery&&s.Player.Form==Form.AlterEgo?2:0;
}
