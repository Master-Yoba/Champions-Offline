using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Wolverine;

[Card("35013")]
internal sealed class Psylocke : CardScript
{
    public override void InitializeInPlay(GameEngine e,GameState s,string id)=>s.Cards[id].Counters["psionic"]=2;
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.AllyAttacking && w.SourceId==id && s.Cards[id].Counters.GetValueOrDefault("psionic")>0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.SpendCounter(s,id,"psionic",false);
        if(!e.HasKeyword(s,w.TargetId,Keyword.Stalwart))e.EnemyStatus(s,w.TargetId).Confused=1;
        e.Prepend(s,new Effect(EffectKind.Damage,id,w.TargetId,1));return false;
    }
}

[Card("35014")]
internal sealed class Sunfire : CardScript
{
    static IEnumerable<string> Choices(GameEngine e,GameState s)=>s.Zones[Zone.Attachments].Where(c=>
        e.Definition(s,c).Text.Contains("Hero Action")||e.Definition(s,c).Text.Contains("Hero Response"));
    public override int WindowAbilityCost=>1;
    public override string? WindowAbilityRequiredSymbol=>"Energy";
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.AllyPlayed && (w.SourceId==id || w.TargetId==id) && Choices(e,s).Any() && e.CanPaySymbol(s,"Energy",id);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Prepend(s,new Effect(EffectKind.Chosen,id));return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId==null)Cyclops.Team.Choose(e,s,x.SourceId,Choices(e,s),"discard","discard an attachment.");
        else e.Discard(s,x.TargetId);
    }
}

[Card("35016")]
internal sealed class WarriorSkill : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        s.Player.Form==Form.Hero && s.Cards[id].Counters.GetValueOrDefault("warrior")>0 &&
        (w.Kind==WindowKind.BasicPower && w.Detail=="attack" || w.Kind==WindowKind.EventPlaying && e.HasTrait(s,w.SourceId,"Attack") || w.Kind==WindowKind.AbilityAttack);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.SpendCounter(s,id,"warrior");
        if(w.Kind==WindowKind.EventPlaying)s.Cards[w.SourceId].Counters["event:damage"]=s.Cards[w.SourceId].Counters.GetValueOrDefault("event:damage")+1;
        else w.Amount++;
        return false;
    }
}

[Card("35022")]
internal sealed class WeaponX : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"Mutant");
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo && s.Player.Health>1 && s.Cards[id].Ready && s.Zones[Zone.PlayerDeck].Count>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        e.Prepend(s,new Effect(EffectKind.Chosen,id));e.DamageCharacter(s,s.Player.IdentityId,1);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var count=s.Zones[Zone.PlayerDeck].Count;
        for(var i=0;i<count;i++)
        {
            var c=e.DiscardTopOfDeck(s,1).FirstOrDefault();if(c==null)return;
            if(e.Definition(s,c).SetCode==e.Definition(s,s.Player.IdentityId).SetCode){Move(s,c,Zone.Hand);return;}
        }
    }
}

[Card("35032")]
internal sealed class CommandCenter : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.SchemeDefeated && ev.SourceId is {} ally && e.Definition(s,ally).Type=="ally" && s.Cards[id].Ready)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)],Offer:("Exhaust Command Center?","use","Deal 2 damage"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        Exhaust(s,x.SourceId);e.Prepend(s,new Effect(EffectKind.Target,x.SourceId,Amount:2,Detail:"damage"));
    }
}

[Card("35033")]
internal sealed class Longshot : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"X-Men");
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.AttackResolved && ev.SourceId==id && ev.TargetId is {} m && s.Zones[Zone.Minions].Contains(m) && !e.HasTrait(s,m,"Elite"))
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,m)],Offer:("Discard the top encounter card for Longshot?","use","Discard"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(e.DiscardEncounterCards(s,1).FirstOrDefault() is {} c && e.Definition(s,c).BoostStar && s.Zones[Zone.Minions].Contains(x.TargetId!))
            e.DefeatByAbility(s,x.TargetId!,x.SourceId);
    }
}
