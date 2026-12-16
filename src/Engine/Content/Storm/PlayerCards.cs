using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.Cyclops;
namespace MarvelChampions.Local.Engine.Content.Storm;

[Card("36014")]
internal sealed class Havok : CardScript
{
    const string Key="internal:havok";
    public override int AllyPowerBonus(GameEngine e,GameState s,string id,bool attack)
    {
        if(!attack || e.DiscardEncounterCards(s,1).FirstOrDefault() is not {} card)return 0;
        return s.Cards[id].Counters[Key]=e.BoostIcons(s,card);
    }
    public override int ExtraAttackConsequence(GameState s,string id,string enemy)=>s.Cards[id].Counters.Remove(Key,out var n)?n:0;
}

[Card("36016")]
internal sealed class Gentle : CardScript
{
    public override int ExtraAttackConsequence(GameState s,string id,string enemy)=>GameEngine.IsVillain(s,enemy)?1:0;
}

[Card("36015","36017","36022")]
internal sealed class Arrival : CardScript
{
    static IEnumerable<string> Choices(GameEngine e,GameState s,string id)=>s.Cards[id].DefinitionId switch
    {
        "36015"=>e.EnemyTargets(s).Where(m=>e.Value(s,m,Stat.Scheme)<e.Value(s,id,Stat.Thwart) && !e.HasKeyword(s,m,Keyword.Stalwart) && e.EnemyStatus(s,m).Stunned==0),
        "36017"=>s.Zones[Zone.PlayerDiscard].Where(a=>e.Definition(s,a).Type=="ally" && e.HasTrait(s,a,"X-Men")),
        _=>s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c=>e.Definition(s,c).Type=="support" && (e.HasTrait(s,c,"X-Men") || e.HasTrait(s,c,"X-Force")))
    };
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id && (ev.Amount==1 || s.Cards[id].DefinitionId!="36017") && Choices(e,s,id).Any())
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)],Offer:($"Use {e.DisplayName(s,id)}?","use","Use response"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;
        if(x.TargetId==null)Team.Choose(e,s,id,Choices(e,s,id),"select","choose a card.");
        else if(s.Cards[id].DefinitionId=="36015")e.Prepend(s,new Effect(EffectKind.Stun,id,x.TargetId));
        else Team.Take(e,s,id,x.TargetId,s.Cards[id].DefinitionId=="36022");
    }
}

[Card("36018")]
internal sealed class Uncanny : CardScript
{
    public override bool CanControl(GameEngine e,GameState s,string id)=>!s.Zones[Zone.Supports].Any(c=>c!=id&&e.HasTrait(s,c,"Team"));
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>CanControl(e,s,id);
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        stat==Stat.HitPoints && s.Zones[Zone.Allies].Contains(target) && e.HasTrait(s,target,"X-Men")?1:0;
    public override int PlayCostModifier(GameEngine e,GameState s,string source,string card)=>
        e.Definition(s,card).Type=="ally" && e.HasTrait(s,card,"X-Men") && s.Zones[Zone.Allies].Append(s.Player.IdentityId).All(c=>e.HasTrait(s,c,"X-Men"))?-1:0;
}

[Card("36019")]
internal sealed class LeadershipSkill : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind is WindowKind.AllyAttacking or WindowKind.AllyThwarting && s.Cards[id].Counters.GetValueOrDefault("leadership")>0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.SpendCounter(s,id,"leadership");w.Amount++;return false;
    }
}

[Card("36020")]
internal sealed class ToMe : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"X-Men") && s.Zones[Zone.PlayerDeck].Count>0;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        var allies=s.Zones[Zone.PlayerDeck].Take(5).Where(c=>e.Definition(s,c).Type=="ally" && e.HasTrait(s,c,"X-Men") && e.CanPutAlly(s,c)).ToList();
        if(allies.Count==0)Shuffle(s,Zone.PlayerDeck,e.Rng);
        else Team.Choose(e,s,id,allies,"enter","choose an X-Men ally.");
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var ally=x.TargetId!;
        if(x.Detail=="return")
        {
            if(s.Zones[Zone.Allies].Contains(ally))e.ReturnToHand(s,ally);
            return;
        }
        e.PutAlly(s,ally);Shuffle(s,Zone.PlayerDeck,e.Rng);
        s.LastingEffects.Add(new(LastingKind.Ability,x.SourceId,1,Expiry.EndOfPhase,ally,CardType:"return-ally"));
    }
}

[Card("36035")]
internal sealed class HangarBay : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyAttacked && !ev.Undefended && ev.TargetId is {} ally && s.Zones[Zone.Allies].Contains(ally) && !s.Cards[ally].Ready && s.Cards[id].Ready)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,ally)],Offer:("Exhaust Hangar Bay?","use","Ready ally"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x){Exhaust(s,x.SourceId);Ready(s,x.TargetId!);}
}
