using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.GreenGoblin;
namespace MarvelChampions.Local.Engine.Content.RedSkull;

internal static class Absorbing
{
    public static int Delay(GameState s) => s.Cards[s.MainScheme.CardId].Counters.GetValueOrDefault("delay");
    public static int Improved(GameState s) => Delay(s) >= 5 ? 2 : 1;
    public static string? Villain(GameEngine e, GameState s) => s.Zones[Zone.Villain].FirstOrDefault(c => e.Definition(s,c).SetCode == "absorbing_man");
    public static bool Has(GameEngine e, GameState s, string trait) => Villain(e,s) is {} id && e.HasTrait(s,id,trait);
}

internal class AbsorbingVillain : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        source == target ? s.Zones[Zone.Environments].SelectMany(c => e.Definition(s,c).Traits) : [];
}
[Card("04076")] internal sealed class AbsorbingManI : AbsorbingVillain;
[Card("04077")]
internal sealed class AbsorbingManII : AbsorbingVillain
{
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if(s.Zones[Zone.SideSchemes].Any(c => e.Definition(s,c).Id == "04092"))
        {
            var acting=s.CurrentPlayer;
            foreach(var player in s.Players.Where(p=>!p.Eliminated)) { s.CurrentPlayer=s.Players.IndexOf(player); e.DealEncounter(s); }
            s.CurrentPlayer=acting;
            return;
        }
        // Searching the encounter deck and discard pile searched the deck, so it is shuffled wherever
        // the card was found (or not found).
        var card=s.Zones[Zone.EncounterDiscard].Concat(s.Zones[Zone.EncounterDeck].Where(c=>s.Cards[c].Pile==null)).FirstOrDefault(c=>e.Definition(s,c).Id=="04092");
        if(card is not null&&s.Cards[card].Zone==Zone.EncounterDeck)Move(s,card,Zone.Resolving);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
        if(card is not null)
        {
            if(s.Phase==Phase.Mulligan)e.RevealEffects(s,card);
            else e.Prepend(s,new Effect(EffectKind.RevealCard,card));
        }
    }
}
[Card("04078")]
internal sealed class AbsorbingManIII : AbsorbingVillain
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if(ev.SourceId!=id || ev.AtAlly || ev.Kind is not (EventKind.EnemyAttacked or EventKind.EnemySchemed))yield break;
        var effects=new List<Effect>();
        if(e.HasTrait(s,id,"Ice") || e.HasTrait(s,id,"Stone"))effects.Add(new(EffectKind.AddThreat,id,s.MainScheme.CardId,1));
        if(e.HasTrait(s,id,"Metal") || e.HasTrait(s,id,"Wood"))effects.Add(new(EffectKind.IndirectDamage,id,Amount:1));
        if(effects.Count>0)yield return new(id,AbilityType.ForcedResponse,Effects:effects);
    }
}
[Card("04079a")]
internal sealed class NoneShallPassSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if(e.DiscardUntil(s,d=>d.Type=="environment") is {} environment)e.PutEnvironmentIntoPlay(s,environment);
        foreach(var card in s.Zones[Zone.EncounterDiscard].ToArray())Move(s,card,Zone.EncounterDeck);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}
[Card("04079b")]
internal sealed class NoneShallPass : CardScript
{
    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id)
    {
        var count=s.Cards[id].Counters["delay"]=Absorbing.Delay(s)+1;
        Emit(s,"Counter",$"None Shall Pass: {count} delay counters.",id);
    }
    public override void BeforeEnvironmentEntered(GameEngine e, GameState s, string id, string environment)
    { foreach(var other in s.Zones[Zone.Environments].Where(c=>c!=environment).ToArray())e.Discard(s,other); }
}

internal abstract class AbsorbingEnvironment : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.PutEnvironmentIntoPlay(s,id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyAttacked && ev.SourceId==Absorbing.Villain(e,s) && ev.Undefended && !ev.AtAlly)
            yield return new(id,AbilityType.ForcedResponse,Effects:Response(s,id,ev.SourceId!,Absorbing.Improved(s)));
    }
    protected abstract List<Effect> Response(GameState s,string id,string villain,int amount);
}
[Card("04080")]
internal sealed class DenseForest : AbsorbingEnvironment
{
    protected override List<Effect> Response(GameState s,string id,string villain,int amount)=>[new(EffectKind.IndirectDamage,id,Amount:amount)];
}
[Card("04081")]
internal sealed class SnowyHillside : AbsorbingEnvironment
{
    protected override List<Effect> Response(GameState s,string id,string villain,int amount)=>[new(EffectKind.AddThreat,id,s.MainScheme.CardId,amount)];
}
[Card("04082")]
internal sealed class RockyOutcrop : AbsorbingEnvironment
{
    protected override List<Effect> Response(GameState s,string id,string villain,int amount)=>[new(EffectKind.Chosen,id,villain,amount)];
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    { if(effect.TargetId is {} target && e.HealTargets(s).Contains(target))e.Heal(s,target,effect.Amount); }
}
[Card("04083")]
internal sealed class AbandonedFacility : AbsorbingEnvironment
{
    protected override List<Effect> Response(GameState s,string id,string villain,int amount)=>[new(EffectKind.Chosen,id,Amount:amount)];
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Amount<=0)return;
        var choices=s.Zones[Zone.Hand].Where(c=>e.Definition(s,c).Resources.Sum(r=>r.Amount)>0).Select(c=>(c,e.Definition(s,c).Name,
            new List<Effect>{new(EffectKind.DiscardFromHand,effect.SourceId,c),new(EffectKind.Chosen,effect.SourceId,Amount:effect.Amount-e.Definition(s,c).Resources.Sum(r=>r.Amount))})).ToList();
        e.Pause(s,effect.SourceId,$"Abandoned Facility: discard {effect.Amount} more resource icons from your hand.",choices);
    }
}
[Card("04084")]
internal sealed class BallAndChain : RemoveAttachment
{
    protected override string Symbols=>"Physical";
    public override void InitializeInPlay(GameEngine e,GameState s,string id)
    {
        // The attachment revealed as a boost changes this activation as soon as it attaches.
        if(s.Activation is {} a && a.EnemyId==s.Cards[id].AttachedTo)
            a.Amount+=a.Attack?e.Definition(s,id).Attack:e.Definition(s,id).Scheme;
    }
    public override string? AttachmentTarget(GameEngine e,GameState s,string id)=>Absorbing.Villain(e,s);
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)
    { e.Discard(s,id); Move(s,id,Zone.EncounterDeck); Shuffle(s,Zone.EncounterDeck,e.Rng); }
    public override bool BoostRevealsCard => true;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>e.Prepend(s,new Effect(EffectKind.RevealCard,id));
}
[Card("04085")]
internal sealed class StallTactics : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        // Count actual threat placed, including prevention windows, before testing "if no threat".
        e.Prepend(s,new Effect(EffectKind.Chosen,id,Amount:s.MainScheme.Threat,Detail:"after"));
        if(Absorbing.Delay(s)/2 is var amount && amount>0)e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,amount));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    { if(s.MainScheme.Threat==effect.Amount)e.Surge(s,effect.SourceId); }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    { if(Absorbing.Delay(s)>=5)e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:1)); }
}
[Card("04086")]
internal sealed class SwingingStone : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    { if(Absorbing.Villain(e,s) is {} villain)e.Prepend(s,new Effect(EffectKind.Activate,villain,id,Absorbing.Has(e,s,"Stone")?1:0,Detail:"normal")); }
}
[Card("04087")]
internal sealed class SteelKick : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>e.Prepend(s,s.Player.Form==Form.Hero
        ?new Effect(EffectKind.IndirectDamage,id,Amount:Absorbing.Has(e,s,"Metal")?4:3)
        :new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,Absorbing.Has(e,s,"Metal")?3:2));
}
[Card("04088")]
internal sealed class PiercingThorns : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        e.RandomDiscard(s);
        if(!Absorbing.Has(e,s,"Wood"))return;
        // "A card you control" means a card in play under the player's control (RR Ownership and
        // Control, last bullet), so hand cards are not offered; a permanent card cannot leave play.
        var cards=s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades]).Where(c=>!e.Definition(s,c).Permanent).ToList();
        e.Pause(s,id,"Piercing Thorns: discard a card you control.",cards.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Discard,id,c)})).ToList());
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    { if(Absorbing.Has(e,s,"Stone")||Absorbing.Has(e,s,"Wood"))s.Player.Status.Stunned=1; }
}
[Card("04089")]
internal sealed class OmniMorphDuplication : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(Absorbing.Villain(e,s) is not {} villain)return;
        if(Absorbing.Has(e,s,"Ice")&&s.Cards[s.Player.IdentityId].Ready)Exhaust(s,s.Player.IdentityId);
        if(Absorbing.Has(e,s,"Metal")) { e.EnemyStatus(s,villain).Tough=1; if(e.HealTargets(s).Contains(villain))e.Heal(s,villain,1); }
        if(Absorbing.Has(e,s,"Stone"))e.GiveFacedownBoost(s);
        if(Absorbing.Has(e,s,"Wood"))e.RandomDiscard(s);
    }
}
[Card("04090")]
internal sealed class IcyGrip : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    { s.Player.Status.Stunned=1; if(Absorbing.Has(e,s,"Ice"))e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:2)); }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    { if((Absorbing.Has(e,s,"Ice")||Absorbing.Has(e,s,"Metal"))&&Absorbing.Villain(e,s) is {} villain)e.EnemyStatus(s,villain).Tough=1; }
}
[Card("04091")]
internal sealed class Avalanche : EncounterPayment
{
    protected override string[] Required=>["Energy"];
    protected override string AlternativeLabel=>"Take indirect damage";
    protected override List<Effect> Alternative(GameState s,string id)=>[new(EffectKind.IndirectDamage,id,Amount:Absorbing.Improved(s)+1)];
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)=>OfferEach(e,s,id);
}
[Card("04092")]
internal sealed class SuperAbsorbingPower : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>
        target==Absorbing.Villain(e,s)?["Ice","Metal","Stone","Wood"]:[];
    public override bool BoostRevealsCard => true;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>e.Prepend(s,new Effect(EffectKind.RevealCard,id));
}
