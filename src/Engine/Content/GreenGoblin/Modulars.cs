using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GreenGoblin;

// An encounter's resource choice commits only after all selected sources cover its cost.
// Cards generate all their symbols together; Wild allocation is recomputed at each step.
internal abstract class EncounterPayment : CardScript
{
    protected abstract string[] Required {get;}
    protected abstract List<Effect> Alternative(GameState s,string id);
    protected abstract string AlternativeLabel {get;}
    private static List<(string Id,List<string> Symbols)> Sources(GameEngine e,GameState s)=>s.Zones[Zone.Hand].Where(id=>e.CanSpendFromHand(s,id))
        .Select(id=>(id,e.Definition(s,id).Resources.SelectMany(r=>Enumerable.Repeat(r.Symbol,r.Amount)).ToList()))
        .Concat(e.ResourceAbilities(s).GroupBy(a=>a.Id).Select(g=>(g.Key,g.Select(a=>a.Symbol).ToList()))).Where(p=>p.Item2.Count>0).ToList();
    private int Missing(IEnumerable<string> symbols)
    {
        var available=symbols.ToList();var missing=0;
        foreach(var required in Required.Where(r=>r!="Any"))
            if(!available.Remove(required)&&!available.Remove("Wild"))missing++;
        return missing+Math.Max(0,Required.Count(r=>r=="Any")-available.Count);
    }
    protected void Offer(GameEngine e,GameState s,string id)
    {
        var choices=new List<(string,string,List<Effect>)>{("alternative",AlternativeLabel,Alternative(s,id))};
        if(OffersPlainPayment&&CanPay(e,s))choices.Insert(0,("pay","Spend resources",[new(EffectKind.Chosen,id,Detail:"payment",Cards:[])]));
        choices.InsertRange(0,OtherChoices(e,s,id));
        e.Pause(s,id,e.Definition(s,id).Name+": choose a consequence.",choices);
    }
    // "Each player must choose" (M1.4): the offer goes to each player in player order, as that player.
    protected void OfferEach(GameEngine e,GameState s,string id)=>e.Prepend(s,[.. GameEngine.EachPlayerEffects(s,id,()=>[new Effect(EffectKind.Chosen,id,Detail:"offer")])]);
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail=="offer"){Offer(e,s,effect.SourceId);return;}
        if(effect.Detail!="payment"){ResolveAlternative(e,s,effect);return;}
        var selected=effect.Cards??[];
        if(effect.TargetId is {} picked)selected=selected.Append(picked).ToList();
        var sources=Sources(e,s);var generated=sources.Where(p=>selected.Contains(p.Id)).SelectMany(p=>p.Symbols).ToList();
        if(Missing(generated)==0)
        {
            foreach(var id in selected.OrderBy(id=>s.Zones[Zone.Hand].Contains(id)?1:0))
                if(s.Zones[Zone.Hand].Contains(id))Move(s,id,Zone.PlayerDiscard);else e.SpendAbilityResource(s,id);
            return;
        }
        var missing=Missing(generated);
        e.Pause(s,effect.SourceId,"Choose a resource source to complete payment.",sources.Where(p=>!selected.Contains(p.Id)&&Missing(generated.Concat(p.Symbols))<missing)
            // A source spent one resource at a time ("card#n": Spider-Ham's toon counters) is named by its card.
            .Select(p=>(p.Id,e.TargetName(s,p.Id),new List<Effect>{effect with {TargetId=p.Id,Cards=selected}})).ToList());
    }
    protected virtual void ResolveAlternative(GameEngine e,GameState s,Effect effect) { }
    // The resources can be spent now; false when the payment is only part of another choice (Now or Never: "exhaust a
    // character you control and spend 1 resource"), whose Chosen effect continues with Detail "payment".
    protected bool CanPay(GameEngine e,GameState s)=>Missing(Sources(e,s).SelectMany(p=>p.Symbols))==0;
    protected virtual bool OffersPlainPayment=>true;
    // Further options offered first (Ship Command: "Exhaust the Milano"); their Chosen effects reach ResolveAlternative.
    protected virtual IEnumerable<(string,string,List<Effect>)> OtherChoices(GameEngine e,GameState s,string id)=>[];
}
[Card("02035")]
internal sealed class Intimidation : EncounterPayment
{
    protected override string[] Required=>["Any","Any"];
    protected override string AlternativeLabel=>"Give the villain a facedown boost card";
    protected override List<Effect> Alternative(GameState s,string id)=>[new(EffectKind.Chosen,id,Detail:"boost")];
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>Offer(e,s,id);
    protected override void ResolveAlternative(GameEngine e,GameState s,Effect effect)=>e.GiveFacedownBoost(s);
    // The villain's activation only, not a villainous minion's (FFG ruling, Feb 2026).
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a){if(GameEngine.IsVillain(s,a.EnemyId))e.GiveBoostCard(s,a);}
}
[Card("02036")]
internal sealed class RegenerativeHealing : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {if(s.Villain.Health<s.Villain.MaxHealth)e.Heal(s,s.Villain.CardId,2*Goblins.Stage(e,s));else e.Surge(s,id);}
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {if(s.Villain.Health<s.Villain.MaxHealth)e.Heal(s,s.Villain.CardId,2);}
}
[Card("02037")]
internal sealed class MessOfThings : CardScript
{
    // Each stunned friendly character: every player's (RR "Friendly", D039).
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)=>s.Cards[id].Counters["threat"]+=2*GameEngine.FriendlyCharacters(s).Count(c=>GameEngine.CharacterStatus(s,c).Stunned>0);
}
[Card("02038")]
internal sealed class Scorpion : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyAttacked&&ev.SourceId==id&&ev.Amount>0)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{if(ev.TargetId==s.Player.IdentityId)s.Player.Status.Stunned=1;else if(s.Zones[Zone.Allies].Contains(ev.TargetId!))s.Cards[ev.TargetId!].Status.Stunned=1;});
    }
}
[Card("02040")]
internal sealed class TailSweep : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var scorpion=s.Zones[Zone.Minions].FirstOrDefault(m=>s.Cards[m].DefinitionId=="02038");
        if(scorpion is not null&&s.Player.Form==Form.Hero&&s.Cards[scorpion].Status.Stunned==0)e.Prepend(s,new Effect(EffectKind.Activate,scorpion,id,Detail:"attack"));
        else {if(scorpion is not null&&s.Player.Form==Form.Hero)s.Cards[scorpion].Status.Stunned=0;s.Player.Status.Stunned=1;}
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>s.Player.Status.Stunned=1;
}
internal class DrainBoost : CardScript
{
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>e.DiscardEncounterCards(s,3);
    // Discard, count each card's boost icons in its window, then this card's continuation with Detail.
    protected static void Count(GameEngine e,GameState s,string id,int count,string detail)=>e.CountBoostIconsThen(s,id,e.DiscardEncounterCards(s,count),detail);
}
[Card("02041")]
internal sealed class PowerDrain : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {if(ev.Kind==EventKind.SchemeDefeated&&ev.TargetId==id)yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,Detail:"discard")]);}
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        // Each player discards for each boost icon (M1.4).
        if(effect.Detail=="discard")
        {
            e.CountBoostIconsThen(s,effect.SourceId,e.DiscardEncounterCards(s,2),"drain");
            return;
        }
        if(effect.Detail=="drain")
        {
            var boost=e.CountedIcons(s,effect.Cards);
            if(boost>0)e.Prepend(s,[.. GameEngine.EachPlayerEffects(s,effect.SourceId,()=>[new Effect(EffectKind.Chosen,effect.SourceId,Amount:boost,Detail:"continue")])]);
            return;
        }
        var left=effect.Amount;
        if(left<=0)return;
        var choices=s.Zones[Zone.Hand].Where(id=>e.Definition(s,id).Resources.Length>0).Select(id=>(id,e.Definition(s,id).Name,
            new List<Effect>{new(EffectKind.DiscardFromHand,effect.SourceId,id),new(EffectKind.Chosen,effect.SourceId,Amount:left-e.Definition(s,id).Resources.Sum(r=>r.Amount),Detail:"continue")})).ToList();
        if(choices.Count==0)return;
        e.Pause(s,effect.SourceId,"Power Drain: discard resources from your hand ("+left+" remaining).",choices);
    }
}
[Card("02042")]
internal sealed class Electro : DrainBoost
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {if(ev.Kind==EventKind.EnemyAttacked&&ev.SourceId==id&&!ev.AtAlly)yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);}
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail=="electro")e.Prepend(s,new Effect(EffectKind.IndirectDamage,effect.SourceId,Amount:e.CountedIcons(s,effect.Cards)));
        else Count(e,s,effect.SourceId,1,"electro");
    }
}
[Card("02043")]
internal sealed class ElectromagneticPulse : DrainBoost
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var electro=e.DiscardEncounterCards(s,7).FirstOrDefault(c=>s.Cards[c].DefinitionId=="02042");
        if(electro is not null)e.PutMinionIntoPlay(s,electro);else e.Surge(s,id);
    }
}
[Card("02044")]
internal sealed class LightningBolt : DrainBoost
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>Count(e,s,id,2,"bolt");
    public override void HandleEffect(GameEngine e,GameState s,Effect effect){if(effect.Detail=="bolt")e.Prepend(s,new Effect(EffectKind.IndirectDamage,effect.SourceId,Amount:e.CountedIcons(s,effect.Cards)));}
}
[Card("02045")]
internal sealed class ShockTherapy : DrainBoost
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
        =>Count(e,s,id,GameEngine.PlayerCount(s),"heal");
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {if(effect.Detail=="heal"&&e.CountedIcons(s,effect.Cards) is var heal and >0&&s.Villain.Health<s.Villain.MaxHealth)e.Heal(s,s.Villain.CardId,heal);}
}
[Card("02046")]
internal sealed class RunningInterference : EncounterPayment
{
    protected override string[] Required=>["Mental","Physical"];
    protected override string AlternativeLabel=>"Place 2 threat on this scheme";
    protected override List<Effect> Alternative(GameState s,string id)=>[new(EffectKind.AddThreat,id,id,2)];
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)=>OfferEach(e,s,id);
}
[Card("02047")]
internal sealed class Tombstone : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {if(ev.Kind==EventKind.EnemyAttacked&&ev.SourceId==id&&ev.TargetId==s.Player.IdentityId&&ev.Amount>0)yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);}
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>e.Pause(s,effect.SourceId,"Tombstone: discard a mental or physical resource.",
        s.Zones[Zone.Hand].Where(id=>e.Definition(s,id).Resources.Any(r=>r.Symbol is "Mental" or "Physical" or "Wild")).Select(id=>(id,e.Definition(s,id).Name,new List<Effect>{new(EffectKind.DiscardFromHand,effect.SourceId,id)})).ToList());
}
[Card("02048")]
internal sealed class AllTiedUp : RemoveAttachment
{
    protected override string Symbols=>"Mental,Physical";
    protected override bool FormAllowed(GameState s)=>true;
    public override string? AttachmentTarget(GameEngine e,GameState s,string id)=>s.Player.IdentityId;
    public override bool PreventsReadyAndFormChange=>true;
}
[Card("02049")]
internal sealed class MediaCoverage : RemoveAttachment
{
    protected override string Symbols=>"Mental";
    protected override bool FormAllowed(GameState s)=>s.Player.Form==Form.AlterEgo;
    public override string? AttachmentTarget(GameEngine e,GameState s,string id)=>s.Player.IdentityId;
    public override int ExtraWhenRevealed=>1;
}
