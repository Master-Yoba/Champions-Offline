using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

[Card("01075")]
internal sealed class BlackWidow : CardScript
{
    public override int WindowAbilityCost=>1;
    public override string? WindowAbilityRequiredSymbol=>"Mental";
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.EncounterReveal&&s.Cards[id].Ready&&e.CanPaySymbol(s, "Mental", id);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        Exhaust(s,id);
        // Cancel the whole card (including Surge), not just its When Revealed ability.
        s.Queue.RemoveAll(x=>x.Kind==EffectKind.FinishReveal&&x.SourceId==w.SourceId);
        e.Discard(s,w.SourceId);w.Cancelled=true;e.FinishWindow(s);
        if(e.TakeEncounter(s,Zone.Resolving) is {} next)e.Prepend(s,new Effect(EffectKind.RevealCard,next));
        return true;
    }
    public override CardPresentation Presentation=>new(OfferDescription:"Exhaust Black Widow and spend a mental resource to cancel this card, then reveal another.");
}

[Card("01077","19014","21062")]
internal sealed class CounterPunch : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.HeroDefended&&s.Player.Form==Form.Hero&&e.EnemyTargets(s,true).Contains(w.SourceId);
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        if(s.Player.Status.Stunned>0)s.Player.Status.Stunned--;
        else e.Prepend(s,new Effect(EffectKind.Damage,id,w.SourceId,e.Value(s,s.Player.IdentityId,Stat.Attack),Detail:"attack"));
        return false;
    }
}
[Card("01078","05013","26020")]
internal sealed class GetBehindMe : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.Treachery&&s.Player.Form==Form.Hero;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        w.Cancelled=true;e.FinishWindow(s);
        e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));return true;
    }
}
[Card("01079","48019","05016","09017","16015")]
internal sealed class PowerOfProtection : CardScript
{
    public override (string Aspect,int Multiplier)? ResourceBonus=>("protection",2);
}
[Card("01080","09018")]
internal sealed class MedTeam : CardScript
{
    // A friendly character: any player's (RR "Friendly"; Q2 LC-80).
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>GameEngine.FriendlyCharacters(s).Where(t=>GameEngine.OfCharacter(s,t,()=>e.HealTargets(s).Contains(t))).ToList();
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Cards[id].Ready&&s.Cards[id].Counters.GetValueOrDefault("medical")>0&&PlayTargets(e,s,id).Count>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        var targets=PlayTargets(e,s,id);e.SpendCounter(s,id,"medical");
        e.Pause(s,id,"Med Team: heal a friendly character.",targets.Select(t=>(t,e.Definition(s,t).Name,GameEngine.AsCharacterPlayer(s,t,new Effect(EffectKind.Heal,id,t,2)))).ToList());
    }
}
[Card("01081", "14016","21063")]
internal sealed class ArmoredVest : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId&&s.Player.Form==Form.Hero&&stat==Stat.Defense?1:0;
}
[Card("01082","16018","19019","26017")]
internal sealed class Indomitable : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.HeroDefended&&s.Player.Form==Form.Hero&&!s.Cards[s.Player.IdentityId].Ready;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){e.Discard(s,id);Ready(s,s.Player.IdentityId);return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Discard Indomitable to ready your hero.");
}
