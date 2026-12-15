using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GreenGoblin;

internal static class Business
{
    public static string? Environment(GameState s,string face)=>s.Zones[Zone.Environments].FirstOrDefault(id=>s.Cards[id].DefinitionId==face);
    public static bool Norman(GameState s)=>Environment(s,"02006a") is not null;
    public static int Infamy(GameState s)=>Environment(s,"02006a") is {} id?s.Cards[id].Counters.GetValueOrDefault("infamy"):0;
    public static void Change(GameEngine e,GameState s,int infamy,int madness)
    {
        var id=Environment(s,"02006a")??Environment(s,"02006b");if(id is null)return;
        var norman=Norman(s);var key=norman?"infamy":"madness";
        s.Cards[id].Counters[key]=Math.Max(0,s.Cards[id].Counters.GetValueOrDefault(key)+(norman?infamy:madness));
        if(s.Cards[id].Counters[key]!=0)return;
        s.Cards[id].Counters.Remove(key);
        e.FlipEncounter(s,id,norman?"02006b":"02006a");
        s.Cards[id].Counters[norman?"madness":"infamy"]=2*GameEngine.PlayerCount(s);
        var villain=s.Villain.CardId;var code=s.Cards[villain].DefinitionId;
        e.FlipEncounter(s,villain,code[..^1]+(norman?"b":"a"));
        if(norman)e.Prepend(s,new Effect(EffectKind.StageSetup,villain));
    }
}
[Card("02001a","02002a","02003a","02001b","02002b","02003b")]
internal sealed class RiskyVillain : CardScript
{
    public override bool HasStat(GameState s,string id,Stat stat)=>!(s.Cards[id].DefinitionId.EndsWith('a')?stat==Stat.Attack:stat==Stat.Scheme);
    public override string NextStageFace(string current,string next)=>next[..^1]+current[^1];
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        var norman=s.Cards[id].DefinitionId.EndsWith('a');var stage=e.Definition(s,id).Stage switch {"I"=>1,"II"=>2,_=>3};
        if(norman&&ev.Kind==EventKind.AttackInitiated&&ev.SourceId==id)
            yield return new(id,AbilityType.ForcedInterrupt,Replaces:true,Resolve:()=>Business.Change(e,s,stage,0));
        if(norman&&ev.Kind==EventKind.DamageWouldBeDealt&&ev.TargetId==id&&ev.Amount>0)
            yield return new(id,AbilityType.ForcedInterrupt,Replaces:true,Resolve:()=>Business.Change(e,s,-ev.Amount,0));
        if(!norman&&ev.Kind==EventKind.SchemeInitiated&&ev.SourceId==id)
            yield return new(id,AbilityType.ForcedInterrupt,Replaces:true,Resolve:()=>Business.Change(e,s,0,stage==3?-2:-1));
    }
    public override void OnStageEntered(GameEngine e,GameState s,string id)
    {
        if(s.Cards[id].DefinitionId.EndsWith('a'))return;
        // Each player (in hero form for stage I), M1.4: 3 indirect damage (I), 4 indirect (II, as printed; MarvelCDB has 3),
        // 4 damage (III).
        var stage=e.Definition(s,id).Stage;
        e.Prepend(s,[.. GameEngine.EachPlayerEffects(s,id,()=>stage=="I"&&s.Player.Form!=Form.Hero?[]:[new Effect(stage=="III"?EffectKind.DamageFriendly:EffectKind.IndirectDamage,id,s.Player.IdentityId,stage=="I"?3:4)])]);
    }
}
[Card("02004a")]
internal sealed class HostileSetup : CardScript
{
    public override void SchemeSetup(GameEngine e,GameState s,string id)
    {
        var environment=s.Zones[Zone.EncounterDeck].Single(c=>s.Cards[c].DefinitionId=="02006a");
        Move(s,environment,Zone.Environments);s.Cards[environment].Counters["infamy"]=2*GameEngine.PlayerCount(s);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}
[Card("02004b")]
internal sealed class HostileTakeover : CardScript
{
    public override void MainSchemeCompleted(GameEngine e,GameState s,string id)
    {Business.Change(e,s,GameEngine.PlayerCount(s),0);GameEngine.EachPlayer(s,id,()=>e.DiscardTopOfDeck(s,Business.Infamy(s)));}
}
[Card("02005a","02005b","02006a","02006b")]
internal sealed class BusinessPrinted : CardScript;
internal class BusinessBoost : CardScript
{
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>Business.Change(e,s,1,-1);
}
[Card("02007")]
internal sealed class HiredGun : BusinessBoost
{
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        var choices=new List<(string,string,List<Effect>)>{("boost","Give the villain a facedown boost card",[new(EffectKind.Chosen,id,Detail:"boost")])};
        if(Business.Norman(s))choices.Add(("infamy","Place 2 infamy counters",[new(EffectKind.Chosen,id,Detail:"infamy")]));
        e.Pause(s,id,"Hired Gun: choose a consequence.",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {if(effect.Detail=="boost")e.GiveFacedownBoost(s);else Business.Change(e,s,2,0);}
}
[Card("02008","02009","02011")] internal sealed class BusinessBoostCards : BusinessBoost;
[Card("02010")]
internal sealed class OscorpManufacturing : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {if(Business.Norman(s))s.Cards[id].Counters["threat"]+=GameEngine.PlayerCount(s);}
}
[Card("02012")]
internal sealed class DaysWork : BusinessBoost
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>Business.Change(e,s,2,-2);
}
[Card("02013")]
internal sealed class MadGenius : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(Business.Norman(s))e.DiscardTopOfDeck(s,Business.Infamy(s));
        else if(s.Player.Form==Form.Hero)e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"attack"));
        else e.Surge(s,id);
    }
}
