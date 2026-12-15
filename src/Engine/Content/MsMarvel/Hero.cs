using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MsMarvel;

[Card("05001a")]
internal sealed class MsMarvel : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.EventPlayed&&s.Cards[id].Ready&&s.Zones[Zone.PlayerDiscard].Contains(w.SourceId)&&new[]{"Attack","Thwart","Defense"}.Any(t=>e.HasTrait(s,w.SourceId,t));
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){Exhaust(s,id);Move(s,w.SourceId,Zone.Hand);return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Exhaust Ms. Marvel to return the event to your hand.");
}
[Card("05001b")]
internal sealed class KamalaKhan : CardScript
{
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.RoundUses.GetValueOrDefault("teen-spirit")==0&&s.Zones[Zone.PlayerDeck].Count>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        UseLimit(s.RoundUses,"teen-spirit");
        foreach(var c in s.Zones[Zone.PlayerDeck].ToArray())
        {Move(s,c,Zone.PlayerDiscard);if(e.Definition(s,c).SetCode=="ms_marvel"){Move(s,c,Zone.Hand);break;}}
        e.EnsurePlayerDeck(s);
    }
}
[Card("05002")]
internal sealed class RedDagger : CardScript
{
    public override int WindowAbilityCost=>2;
    public override string WindowAbilityRequiredSymbol=>"Different";
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.CharacterDefeat&&w.TargetId==id&&e.CanPayDifferent(s);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        // The return happens after damage and its consequences, while defeat is suspended.
        e.Prepend(s,new Effect(EffectKind.Target,id,Amount:2,Detail:"damage"),new Effect(EffectKind.Chosen,id));return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>e.ReturnToHand(s,effect.SourceId);
    public override CardPresentation Presentation=>new(OfferDescription:"Spend 2 different resource types: deal 2 damage, then return Red Dagger to your hand.");
}
[Card("05003")]
internal sealed class BigHands : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}e.QueueTarget(s,id,EffectKind.Damage,4,"attack",target);}
}
[Card("05004")]
internal sealed class SneakBy : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {if(s.Player.Status.Confused>0){s.Player.Status.Confused--;return;}e.QueueTarget(s,id,EffectKind.RemoveThreat,3,"scheme",target);}
}
[Card("05005")]
internal sealed class WiggleRoom : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>s.Player.Form==Form.Hero&&w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage&&w.TargetId==s.Player.IdentityId&&w.Amount>0;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w){w.Amount=Math.Max(0,w.Amount-3);e.DrawCards(s,1);return false;}
}
[Card("05006")]
internal sealed class AamirKhan : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo&&s.Cards[id].Ready&&s.Zones[Zone.PlayerDiscard].Count>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>e.Pause(s,id,"Aamir Khan: choose a card for the bottom of your deck.",s.Zones[Zone.PlayerDiscard].Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    public override void HandleEffect(GameEngine e,GameState s,Effect effect){Move(s,effect.TargetId!,Zone.PlayerDeck);e.DrawCards(s,1);}
}
[Card("05007")]
internal sealed class BrunoCarrelli : CardScript
{
    public override bool DiscardCapturedOnLeave=>true;
    public override int AbilityCount=>2;
    public override bool CanUseAbility(GameEngine e,GameState s,string id,int index)=>s.Cards[id].Ready&&(index==0?s.Player.Form==Form.AlterEgo&&s.Zones[Zone.Hand].Count>0:index==1&&s.Zones[Zone.Captured].Any(c=>s.Cards[c].AttachedTo==id));
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index)=>index==0?"Store a card facedown":"Return up to 3 stored cards";
    public override void ActivateAbility(GameEngine e,GameState s,string id,int index,string? target)
    {
        if(target is not null)throw new RuleViolation("Unexpected target");Exhaust(s,id);
        if(index==0)e.Pause(s,id,"Bruno Carrelli: attach a card facedown.",s.Zones[Zone.Hand].Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"store")})).ToList());
        else {var held=s.Zones[Zone.Captured].Where(c=>s.Cards[c].AttachedTo==id).ToList();e.PauseMulti(s,id,"Bruno Carrelli: return up to 3 cards.",held.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"return")})).ToList(),0,Math.Min(3,held.Count));}
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {if(effect.TargetId is {} c){Move(s,c,effect.Detail=="store"?Zone.Captured:Zone.Hand);s.Cards[c].AttachedTo=effect.Detail=="store"?effect.SourceId:null;}}
}
[Card("05008")]
internal sealed class NakiaBahadir : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo&&s.Cards[id].Ready;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>GameEngine.AddLastingEffect(s,new(LastingKind.CostReduction,id,1,Expiry.EndOfPhase,ConsumeOnPlay:true){Player=s.Player.Id});
}
[Card("05009")]
internal sealed class PolymerSuit : CardScript
{
    public override bool ResourceFor(GameEngine e,GameState s,string id,string? payingFor)=>payingFor is not null&&e.Definition(s,payingFor).Type=="event";
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&s.Cards[id].Ready?["Wild"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)=>Exhaust(s,id);
    public override CardPresentation Presentation=>new(ResourceAbility:new("Wild","Generate a wild resource for an event.","Requires hero form, an event payment, and a ready suit."));
}
internal abstract class EventAmplifier : CardScript
{
    protected abstract string Trait{get;}protected abstract string Counter{get;}
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>s.Player.Form==Form.Hero&&s.Cards[id].Ready&&w.Kind==WindowKind.EventPlaying&&e.HasTrait(s,w.SourceId,Trait);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){Exhaust(s,id);s.Cards[w.SourceId].Counters[Counter]=s.Cards[w.SourceId].Counters.GetValueOrDefault(Counter)+2;return false;}
}
[Card("05010")]internal sealed class Embiggen : EventAmplifier{protected override string Trait=>"Attack";protected override string Counter=>"event:damage";}
[Card("05011")]internal sealed class Shrink : EventAmplifier{protected override string Trait=>"Thwart";protected override string Counter=>"event:threat";}
