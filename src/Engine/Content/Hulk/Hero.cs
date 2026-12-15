using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.Hulk;

internal static class Gamma
{
    // "Using only physical resources" needs at least one resource; a free play does not qualify.
    public static bool Physical(List<string> symbols)=>symbols.Count>0&&symbols.All(v=>v is "Physical" or "Wild");
}
[Card("10001a")]
internal sealed class Hulk : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.PlayerTurnEnded&&ev.SourceId==id)
            yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>
            {
                foreach(var card in s.Zones[Zone.Hand].ToArray()){Move(s,card,Zone.PlayerDiscard);Emit(s,"Discard","Enraged discarded "+e.Definition(s,card).Name+".",card);}
            });
    }
}
[Card("10001b")]
internal sealed class BruceBanner : CardScript
{
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.RoundUses.GetValueOrDefault("experimental-research")==0&&s.Zones[Zone.PlayerDeck].Count+s.Zones[Zone.PlayerDiscard].Count>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        UseLimit(s.RoundUses,"experimental-research");e.DrawCards(s,1);
        e.Pause(s,id,"Experimental Research: discard a card from your hand.",s.Zones[Zone.Hand].Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.DiscardFromHand,id,c)})).ToList());
    }
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index)=>"Experimental Research: draw 1, discard 1";
}
[Card("10002")]
internal sealed class CrushingBlow() : AttackEvent(0)
{
    public override string SpendOnlySymbol=>"Physical";
    protected override int Damage(GameEngine e,GameState s,string id)=>e.Value(s,s.Player.IdentityId,Stat.Attack);
}
[Card("10003")]
internal sealed class HulkSmash : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>s.Player.Form==Form.Hero&&w.Kind==WindowKind.BasicPower&&w.Detail=="attack";
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w,List<string> symbols)
    {w.Amount+=10;w.Overkill|=Gamma.Physical(symbols);return false;}
}
[Card("10004")]
internal sealed class SubOrbitalLeap : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.SchemeTargets(s,id);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Player.Status.Confused>0){s.Player.Status.Confused--;return;}
        e.QueueTarget(s,id,EffectKind.RemoveThreat,Gamma.Physical(symbols)?5:3,"scheme",target);
    }
}
[Card("10005")]
internal sealed class Thunderclap : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>
        e.PauseMulti(s,id,"Thunderclap: choose up to 3 different enemies.",e.EnemyTargets(s).Select(t=>(t,e.DisplayName(s,t),new List<Effect>{new(EffectKind.Damage,id,t,3,Detail:"damage")})).ToList(),0,3);
    public override void HandleEffect(GameEngine e,GameState s,Effect effect) { } // Multi-pick completion.
}
[Card("10006")]
internal sealed class UnstoppableForce : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>!s.Cards[s.Player.IdentityId].Ready&&CanReady(s,s.Player.IdentityId)||
        s.Zones[Zone.Hand].Where(c=>c!=id).Sum(c=>e.ResourceValue(s,c,id)>0?e.Definition(s,c).Resources.Where(r=>r.Symbol is "Physical" or "Wild").Sum(r=>r.Amount):0)+e.ResourceAbilities(s,id).Count(r=>r.Symbol is "Physical" or "Wild")>=Math.Max(1,e.Cost(s,id));
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {if(CanReady(s,s.Player.IdentityId))Ready(s,s.Player.IdentityId);if(Gamma.Physical(symbols))e.DrawCards(s,1);}
}
[Card("10007")]
internal sealed class LimitlessStrength : CardScript
{
    public override bool CanSpendFromHand(GameState s)=>s.Player.Form==Form.Hero;
}
[Card("10008")]
internal sealed class BannersLaboratory : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId&&s.Player.Form==Form.AlterEgo&&stat==Stat.Recovery?2:0;
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo&&s.Cards[id].Ready?["Mental"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)=>Exhaust(s,id);
    public override CardPresentation Presentation=>new(ResourceAbility:new("Mental","Exhaust to generate a mental resource.","Requires alter-ego form and a ready laboratory."));
}
[Card("10009")]
internal sealed class BoundlessRage : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId&&s.Player.Form==Form.Hero&&stat==Stat.Attack?1:0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {if(ev.Kind==EventKind.FormChanged&&ev.SourceId==s.Player.IdentityId)yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.Discard(s,id));}
}
[Card("10010")]
internal sealed class ImmovableObject : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId&&stat==Stat.HitPoints?4:0;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>target==s.Player.IdentityId&&s.Player.Form==Form.Hero&&keyword==Keyword.Retaliate?1:0;
}
