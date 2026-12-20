using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Rogue;

[Card("38010")]
internal sealed class Iceman : CardScript
{
    public override void InitializeInPlay(GameEngine e,GameState s,string id)=>s.Cards[id].Counters["freeze"]=3;
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.MinionEntered && s.Zones[Zone.Minions].Contains(w.SourceId) && s.Cards[id].Counters.GetValueOrDefault("freeze")>0 &&
        !e.HasKeyword(s,w.SourceId,Keyword.Stalwart) && e.EnemyStatus(s,w.SourceId).Stunned==0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {e.SpendCounter(s,id,"freeze",false);e.EnemyStatus(s,w.SourceId).Stunned=1;return false;}
}

[Card("38011")]
internal sealed class Karma : CardScript
{
    static IEnumerable<string> Eligible(GameEngine e,GameState s)=>s.Zones[Zone.Minions].Where(m=>!e.HasTrait(s,m,"Elite") && s.Cards[m].MinionSourceId==null);
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id && ev.Amount==1 && !s.PlayingOutsideHand && Eligible(e,s).Any())
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)],Offer:("Use Karma?","use","Control a non-Elite minion"));
    }
    public override CardDefinition AllyDefinition(CardDefinition card)=>card with
    {Type="ally",Thwart=card.Scheme,AttackConsequence=2,ThwartConsequence=2,Text="",Printed=null,Traits=[..card.Traits,"Controlled"]};
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId is not {} m){Cyclops.Team.Choose(e,s,x.SourceId,Eligible(e,s),"control","choose a minion.");return;}
        Move(s,m,Zone.Allies);s.Cards[m].AllySourceId=x.SourceId;s.Cards[m].ControllerId=s.Player.Id;
        e.Prepend(s,new Effect(EffectKind.AllyLimit,x.SourceId));
    }
    public override void BeforeLeavingPlay(GameEngine e,GameState s,string id)
    {
        foreach(var m in s.Zones[Zone.Allies].Where(c=>s.Cards[c].AllySourceId==id).ToList())Move(s,m,Zone.Minions);
    }
}

[Card("38012")]
internal sealed class Armor : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"X-Men");
}

[Card("38014")]
internal sealed class Judoka : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.HeroDefending && s.Activation?.DefenderId==s.Player.IdentityId && s.Cards[id].Counters.GetValueOrDefault("judo")>0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {e.SpendCounter(s,id,"judo");s.Activation!.Amount=Math.Max(0,s.Activation.Amount-2);return false;}
}

[Card("38016","52015")]
internal sealed class NotToday : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.HeroDefending && s.Player.Form==Form.Hero && s.Activation?.DefenderId==s.Player.IdentityId;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        var a=s.Activation!;a.DefenseBonus+=2;a.Defense+=2;
        a.ThwartIfUndamaged=id;return false;
    }
}

[Card("38018","48022")]
internal sealed class Moira : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"Mutant");
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind!=EventKind.FormChanged || ev.Amount!=0 || ev.SourceId is not {} hero || !s.Cards[id].Ready)return [];
        var p=s.Players.FirstOrDefault(p=>p.IdentityId==hero);
        if(p?.Form!=Form.Hero || !e.Catalog.Definitions[e.Catalog.Identities[p.Identity??s.Setup.Identity].AlterEgoFace].Traits.Contains("Mutant"))return [];
        return [new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,hero)],Offer:("Exhaust Moira MacTaggert?","use","Draw 1 card"))];
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {Exhaust(s,x.SourceId);e.Prepend(s,GameEngine.AsCharacterPlayer(s,x.TargetId!,new Effect(EffectKind.Draw,x.SourceId,Amount:1)).ToArray());}
}

[Card("38019", "47020")]
internal sealed class XGene : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"Mutant");
    public override bool ResourceFor(GameEngine e,GameState s,string id,string? payingFor)=>payingFor!=null && e.Definition(s,payingFor) is {Type:"event",Aspect:"hero"};
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>s.Cards[id].Ready?["Wild"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)=>Exhaust(s,id);
}

[Card("38028")]
internal sealed class MedLab : CardScript
{
    static string? Held(GameState s,string id)=>s.Zones[Zone.Captured].FirstOrDefault(c=>s.Cards[c].AttachedTo==id);
    public override bool AttachedAllyEntersExhausted=>true;
    public override bool DiscardCapturedOnLeave=>true;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.AllyDefeated && ev.Amount==1 && s.Cards[id].Ready && Held(s,id)==null && s.Zones[Zone.PlayerDiscard].Contains(ev.SourceId!))
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,ev.SourceId)],Offer:("Exhaust Med Lab?","use","Place ally here"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        Exhaust(s,x.SourceId);Move(s,x.TargetId!,Zone.Captured);s.Cards[x.TargetId!].AttachedTo=x.SourceId;
    }
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo && s.Cards[id].Ready && Held(s,id) is {} ally && e.CanPutAlly(s,ally) && GameEngine.Script(s,ally).CanPlayExtra(e,s,ally) && e.CanAfford(s,ally);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>e.OpenPayment(s,Held(s,id)!,0);
    public override bool PlaysAttachedCard(GameEngine e,GameState s,string holder,string card)=>s.Payment?.CardId==card;
    public override void PaymentCancelled(GameEngine e,GameState s,string holder,string card)=>s.Cards[holder].Ready=true;
}
