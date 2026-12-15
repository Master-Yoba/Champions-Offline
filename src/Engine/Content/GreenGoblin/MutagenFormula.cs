using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GreenGoblin;

internal static class Goblins
{
    public static bool Minion(GameEngine e,GameState s,string id)=>e.Definition(s,id).Type=="minion"&&e.HasTrait(s,id,"Goblin");
    public static int Stage(GameEngine e,GameState s)=>e.Definition(s,s.Villain.CardId).Stage switch {"I"=>1,"II"=>2,_=>3};
    public static void DiscardAndPut(GameEngine e,GameState s,int count,bool first=false)
    {
        var found=e.DiscardEncounterCards(s,count).Where(id=>Minion(e,s,id)).ToList();
        foreach(var id in first?found.Take(1):found)e.PutMinionIntoPlay(s,id);
    }
}
[Card("02014","02015","02016")]
internal sealed class MutagenVillain : CardScript
{
    public override void OnStageEntered(GameEngine e,GameState s,string id)
    {var count=Goblins.Stage(e,s);if(count>1)GameEngine.EachPlayer(s,id,()=>{for(var i=0;i<count;i++)e.DealEncounter(s);});}
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyAttacked&&ev.SourceId==id&&ev.TargetId==s.Player.IdentityId&&ev.Amount>0)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.AddThreat,id,s.MainScheme.CardId,e.Definition(s,id).Stage=="III"?2:1)]);
    }
}
[Card("02017a")]
internal sealed class MutagenSetup : CardScript
{
    public override void SchemeSetup(GameEngine e,GameState s,string id)
    {
        // A Goblin Thrall engaged with each player (M1.4).
        GameEngine.EachPlayer(s,id,()=>{if(s.Zones[Zone.EncounterDeck].FirstOrDefault(c=>s.Cards[c].DefinitionId=="02024") is {} thrall)e.PutMinionIntoPlay(s,thrall);});
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}
[Card("02017b")]
internal sealed class Unleashing : CardScript
{
    public override void MainSchemeCompleted(GameEngine e,GameState s,string id)
    // In player order, each player not engaged with a Goblin minion (M1.4).
    =>GameEngine.EachPlayer(s,id,()=>{if(!s.Zones[Zone.Minions].Any(m=>Goblins.Minion(e,s,m)&&GameEngine.EngagedPlayer(s,m)==s.Player))Goblins.DiscardAndPut(e,s,3,true);});
}
[Card("02018a")] internal sealed class CloudFront : CardScript;
[Card("02018b")]
internal sealed class MutagenCloud : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>source==target&&stat==Stat.EscalationThreat?e.EnemyTargets(s).Count(id=>e.HasTrait(s,id,"Goblin")):0;
}
internal abstract class RemoveAttachment : CardScript
{
    protected abstract string Symbols {get;}
    protected virtual bool FormAllowed(GameState s)=>s.Player.Form==Form.Hero;
    // Attached to an identity, only that identity's player may use it (RR Attachment; Q3.4 a), unless its text says any
    // player can (Obedience Potion, The Poison); attached to an enemy, any player.
    protected virtual bool AnyPlayer=>false;
    bool MayUse(GameState s,string id)=>AnyPlayer||s.Cards[id].AttachedTo is not {} host||!s.Players.Any(p=>p.IdentityId==host)||host==s.Player.IdentityId;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>FormAllowed(s)&&MayUse(s,id)&&e.CanPaySymbols(s,Symbols.Split(',').ToList());
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id)=>Symbols.Split(',').Length;
    public override string? AbilityRequiredSymbol=>Symbols;
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>FormAllowed(s)&&s.Zones[Zone.Attachments].Contains(id);
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)=>e.Discard(s,id);
}
[Card("02019","02033")]
internal sealed class GoblinGlider : RemoveAttachment
{
    protected override string Symbols=>"Energy,Energy";
    public override List<string> AttachmentTargets(GameEngine e,GameState s,string id)
    {
        var eligible=e.EnemyTargets(s).Where(t=>!s.Zones[Zone.Attachments].Any(a=>s.Cards[a].AttachedTo==t&&e.Definition(s,a).Name=="Goblin Glider")).ToList();
        if(eligible.Count==0)return [];
        var highest=eligible.Max(t=>e.Definition(s,t).Health);return eligible.Where(t=>e.Definition(s,t).Health==highest).ToList();
    }
}
[Card("02020")]
internal sealed class Hysteria : RemoveAttachment
{
    protected override string Symbols=>"Mental,Mental";
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.SourceId==s.Cards[id].AttachedTo&&ev.Kind is EventKind.AttackInitiated or EventKind.SchemeInitiated)
            // Not when the activation gets no boost cards (I See You in alter-ego form; FFG ruling).
            yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>{if(s.Activation is {SkipBaseBoost:false} a)e.GiveBoostCard(s,a);});
    }
}
[Card("02021","02034")]
internal sealed class PumpkinBombs : RemoveAttachment
{
    protected override string Symbols=>"Physical,Physical";
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyAttacked&&ev.SourceId==s.Cards[id].AttachedTo&&!ev.AtAlly)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Discard,id,id),new(EffectKind.IndirectDamage,id,Amount:2)]);
    }
}
internal class ShuffleBoost : CardScript
{
    public override void AfterActivation(GameEngine e,GameState s,string id,Activation a,bool asBoost)
    {if(asBoost)e.ShuffleEncounterCard(s,id);}
}
[Card("02022")]
internal sealed class GoblinKnight : ShuffleBoost
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {if(ev.Kind==EventKind.EnemyAttacked&&ev.SourceId==id&&!ev.AtAlly)yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);}
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>Goblins.DiscardAndPut(e,s,1);
}
[Card("02023")]
internal sealed class GoblinSoldier : CardScript
{
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>e.PutMinionIntoPlay(s,id);
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        // RR When Defeated: "the engaged player" is the one it was engaged with as it was defeated (Q3.3 E8).
        if(ev.Kind==EventKind.EnemyDefeated&&ev.TargetId==id&&GameEngine.EngagedPlayer(s,id).IdentityId is var engaged)
            yield return new(id,AbilityType.ForcedResponse,Effects:GameEngine.AsCharacterPlayer(s,engaged,new Effect(EffectKind.DamageFriendly,id,engaged,1)));
    }
}
[Card("02024")]
internal sealed class GoblinThrall : CardScript
{
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>e.PutMinionIntoPlay(s,id);
}
[Card("02025")]
internal sealed class Monster : ShuffleBoost
{
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {if(s.Player.Status.Stunned>0)e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,2));else s.Player.Status.Stunned=1;}
}
[Card("02026")]
internal sealed class Reinforcements : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)=>s.Cards[id].Counters["threat"]+=s.Zones[Zone.Minions].Count(m=>Goblins.Minion(e,s,m));
}
[Card("02027")]
internal sealed class GoblinNation : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>stat==Stat.Attack&&e.EnemyTargets(s).Contains(target)&&e.HasTrait(s,target,"Goblin")?1:0;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        var before=e.Value(s,a.EnemyId,Stat.Attack);
        Move(s,id,Zone.SideSchemes);s.Cards[id].Counters["threat"]=e.SideSchemeStartingThreat(s,id);
        if(a.Attack)a.Amount+=e.Value(s,a.EnemyId,Stat.Attack)-before;
    }
}
[Card("02028")]
internal sealed class Overrun : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {if(ev.Kind==EventKind.SchemeDefeated&&ev.TargetId==id)yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);}
    // In player order, each player (M1.4).
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>GameEngine.EachPlayer(s,effect.SourceId,()=>Goblins.DiscardAndPut(e,s,2));
}
[Card("02029")]
internal sealed class DeathFromAbove : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Goblins.Stage(e,s),Detail:"normal"));
}
[Card("02030")]
internal sealed class ISeeYou : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"attack",Optional:s.Player.Form==Form.AlterEgo));
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {if(s.Zones[Zone.Minions].Any(m=>Goblins.Minion(e,s,m)))a.Amount++;}
}
[Card("02031")]
internal sealed class Overconfidence : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"normal"));
    public override void AfterActivation(GameEngine e,GameState s,string id,Activation a,bool asBoost)
    {if(!asBoost&&(a.Attack?a.DamageDealt:a.ThreatPlaced)>=3)e.Surge(s,id);}
}
[Card("02032")]
internal sealed class WickedAmbitions : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var goblins=e.DiscardEncounterCards(s,2*Goblins.Stage(e,s)).Where(c=>Goblins.Minion(e,s,c)).ToList();
        e.Prepend(s,goblins.Select(c=>new Effect(EffectKind.Chosen,id,c,Detail:"choice")).ToArray());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail=="put"){e.PutMinionIntoPlay(s,effect.TargetId!);return;}
        e.Pause(s,effect.SourceId,"Wicked Ambitions: take 3 damage or put "+e.Definition(s,effect.TargetId!).Name+" into play.",
            [("damage","Take 3 damage",[new(EffectKind.DamageFriendly,effect.SourceId,s.Player.IdentityId,3)]),
             ("minion","Put the minion into play",[effect with {Detail="put"}])]);
    }
}
