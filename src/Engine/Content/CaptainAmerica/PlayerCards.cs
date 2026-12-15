using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CaptainAmerica;

[Card("03011", "23014")]
internal sealed class Falcon : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"offer"));
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail=="offer")
        {
            if(!s.Zones[Zone.Allies].Contains(effect.SourceId))return;
            var cards=GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).Take(3).ToList();var count=cards.Count(c=>e.Definition(s,c).Type=="treachery");
            e.Pause(s,effect.SourceId,"Falcon: look at the top encounter cards?",[("look","Look at the top 3 encounter cards",[new(EffectKind.Chosen,effect.SourceId,Amount:count,Cards:cards)])],true);return;
        }
        for(var i=0;i<effect.Amount;i++)e.Prepend(s,new Effect(EffectKind.Target,effect.SourceId,Amount:1,Detail:"scheme"));
        e.Notify(s,"LookAtCards","Falcon looked at the top encounter cards.",(effect.Cards??[]).ToArray());
    }
}
[Card("03013")]
internal sealed class SquirrelGirl : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>e.Prepend(s,new Effect(EffectKind.Chosen,id));
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;if(!s.Zones[Zone.Allies].Contains(id))return;
        e.Pause(s,id,"Squirrel Girl: deal 1 damage to each enemy?",[("damage","Deal 1 damage to each enemy",e.EnemyTargets(s).Select(t=>new Effect(EffectKind.Damage,id,t,1)).ToList())],true);
    }
}
[Card("03014")]
internal sealed class WonderMan : CardScript
{
    public override bool CanAttack(GameEngine e,GameState s,string id)=>s.Zones[Zone.Hand].Count>0;
    public override bool PayAttackCost(GameEngine e,GameState s,string id,string target)
    {
        e.Pause(s,id,"Wonder Man: discard a card to attack.",s.Zones[Zone.Hand].Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.DiscardFromHand,id,c),new(EffectKind.AllyAttackPaid,id,target)})).ToList());return true;
    }
}
[Card("03015")]
internal sealed class AvengersAssemble : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&s.RoundUses.GetValueOrDefault("avengers-assemble")==0;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        UseLimit(s.RoundUses,"avengers-assemble");
        foreach(var t in s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(t=>e.HasTrait(s,t,"Avenger")))
        Ready(s,t);
        // "Each Avenger character in play": every player's (Q2 LC-82).
        foreach(var stat in new[]{Stat.Attack,Stat.Thwart})GameEngine.AddLastingEffect(s,new(LastingKind.StatModifier,id,1,Expiry.EndOfPhase,Stat:stat,FriendlyCharacters:true,Trait:"Avenger"){Player=GameEngine.AnyPlayer});
    }
}
[Card("03017")]
internal sealed class StrengthInNumbers : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>s.Zones[Zone.Allies].Any(a=>s.Cards[a].Ready);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>e.PauseMulti(s,id,"Strength In Numbers: choose allies to exhaust.",s.Zones[Zone.Allies].Where(a=>s.Cards[a].Ready).Select(a=>(a,e.Definition(s,a).Name,new List<Effect>{new(EffectKind.Chosen,id,a,Detail:"exhaust")})).ToList(),0,s.Zones[Zone.Allies].Count);
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {if(effect.Detail=="exhaust")Exhaust(s,effect.TargetId!);else e.DrawCards(s,effect.Amount);}
}
[Card("03019")]
internal sealed class Quinjet : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {if(ev.Kind==EventKind.PlayerTurnBegan)yield return new(id,AbilityType.Response,Offer:("Place a time counter on Quinjet?","time","Place a time counter"),Effects:[new(EffectKind.Chosen,id,Detail:"time")]);}
    private static List<string> Allies(GameEngine e,GameState s,string id)=>s.Zones[Zone.Hand].Where(c=>e.Definition(s,c).Type=="ally"&&e.HasTrait(s,c,"Avenger")&&e.Definition(s,c).Cost<=s.Cards[id].Counters.GetValueOrDefault("time")&&e.CanPutAlly(s,c)).ToList();
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>Allies(e,s,id).Count>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>e.Pause(s,id,"Quinjet: choose an Avenger ally.",Allies(e,s,id).Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"put")})).ToList());
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {if(effect.Detail=="time")s.Cards[effect.SourceId].Counters["time"]=s.Cards[effect.SourceId].Counters.GetValueOrDefault("time")+1;else {e.PutAlly(s,effect.TargetId!);e.Discard(s,effect.SourceId);}}
}
[Card("03024","04021","21020")]
internal sealed class AvengersTower : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>stat==Stat.AllyLimit&&target==s.Player.IdentityId&&s.Zones[Zone.Allies].All(a=>e.HasTrait(s,a,"Avenger"))?1:0;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Cards[id].Ready;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>GameEngine.AddLastingEffect(s,new(LastingKind.CostReduction,id,1,Expiry.EndOfPhase,Trait:"Avenger",CardType:"ally",ConsumeOnPlay:true));
}
[Card("03025")]
internal sealed class HonoraryAvenger : CardScript
{
    public override bool RequiresPlayTarget=>true;
    // "Attach to a friendly character": any player's (RR "Friendly"; Q2 LC-80); max 1 per character, whoever's.
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"Avenger")?GameEngine.FriendlyCharacters(s).Where(t=>!s.Cards.Values.Any(a=>a.Zone==Zone.Upgrades&&a.AttachedTo==t&&e.Definition(s,a.Id).Name=="Honorary Avenger")).ToList():[];
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>s.Cards[source].AttachedTo==target&&stat==Stat.HitPoints?1:0;
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>s.Cards[source].AttachedTo==target?["Avenger"]:[];
}
[Card("03031")]
internal sealed class Enraged : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>s.Zones[Zone.Allies].Where(t=>!s.Zones[Zone.Upgrades].Any(a=>s.Cards[a].AttachedTo==t&&e.Definition(s,a).Name=="Enraged")).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>s.Cards[source].AttachedTo==target?(stat==Stat.Attack?2:stat==Stat.AttackConsequence?1:0):0;
}
[Card("03032","30018")]
internal sealed class Followed : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>s.Zones[Zone.SideSchemes].Where(t=>!s.Zones[Zone.Upgrades].Any(a=>s.Cards[a].AttachedTo==t&&e.Definition(s,a).Name=="Followed")).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {if(ev.Kind==EventKind.SchemeDefeated&&ev.TargetId==s.Cards[id].AttachedTo)yield return new(id,AbilityType.Interrupt,Offer:("Followed: deal 4 damage to an enemy?","damage","Deal 4 damage"),Effects:[new(EffectKind.Target,id,Amount:4,Detail:"damage")]);}
}
[Card("03033")]
internal sealed class ExpertDefense : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.HeroDefending&&s.Player.Form==Form.Hero;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {if(s.Activation is {} a){if(a.Defense>0)a.Defense+=3;a.DefenseBonus+=3;}return false;}
}
[Card("03034", "17031")]
internal sealed class EnhancedAwareness : CardScript
{
    public override CardPresentation Presentation=>new(ResourceAbility:new("Mental","Exhaust and spend 1 mental counter.","Requires hero form, a ready card and a mental counter."));
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&s.Cards[id].Ready&&s.Cards[id].Counters.GetValueOrDefault("mental")>0?["Mental"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id){Exhaust(s,id);e.SpendCounter(s,id,"mental");}
}

// Printed resource values and deck limits are handled by the engine.
[Card("03021","03022","03023")] internal sealed class BasicResources : CardScript;
