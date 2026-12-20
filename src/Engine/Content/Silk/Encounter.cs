using static MarvelChampions.Local.Engine.Operations;
using static MarvelChampions.Local.Engine.Content.Silk.SilkSense;
namespace MarvelChampions.Local.Engine.Content.Silk;

[Card("52028")]
internal sealed class Overload : CardScript
{
    public override bool HoldsFaceUp=>true;
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        Move(s,id,Zone.Supports);
        e.EntersPlay(s,id);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var remove=Held(s,x.SourceId).Count>=3;
        e.Discard(s,x.SourceId);
        if(remove) Move(s,x.SourceId,Zone.Removed);
    }
}

[Card("52029","52030","52031")]
internal sealed class Hunt : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)=>WhenRevealed(e,s,id);
    private static List<string> All(GameState s)=>s.Players.SelectMany(p=>Held(s,p.IdentityId)).ToList();
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        source==target && stat is Stat.Attack or Stat.Scheme?All(s).Count:0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        foreach(var c in All(s).Where(c=>s.Cards[c].DefinitionId=="52031"))
        {
            s.Cards[c].AttachedTo=null;
            e.Discard(s,c);
        }
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(s.Cards[id].DefinitionId=="52030")
            e.Prepend(s,new Effect(EffectKind.AddThreat,id,id,All(s).Count));
        if(s.Cards[id].DefinitionId!="52031")return;
        var held=Held(s);
        if(held.Count==4)
        {
            var c=held[e.Rng.Next(s.Random,held.Count)];
            s.Cards[c].AttachedTo=null;
            e.Discard(s,c);
        }
        Tuck(e,s,id,false);
    }
}

[Card("52035","52036","52038")]
internal sealed class Atlas : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)=>WhenRevealed(e,s,id);
    static string? Find(GameState s)=>s.Zones[Zone.Minions].FirstOrDefault(c=>s.Cards[c].DefinitionId=="52035");
    static int Growth(GameState s)=>Find(s) is {} c?s.Cards[c].Counters.GetValueOrDefault("growth"):0;
    static void CheckLoss(GameEngine e,GameState s)
    {
        if(Growth(s)>=10 && s.Zones[Zone.SideSchemes].Any(c=>s.Cards[c].DefinitionId=="52036"))
            e.EndGame(s,"Defeat","Atlas reached ten growth counters.");
    }
    static void Grow(GameEngine e,GameState s)
    {
        if(Find(s) is not {} id)return;
        s.Cards[id].Counters["growth"]=Growth(s)+1;
        CheckLoss(e,s);
    }
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        stat==Stat.HitPoints && source==target && target==Find(s)?2*Growth(s):0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.RoundEnded && Find(s)==id)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>Grow(e,s));
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var n=Growth(s);
        if(s.Cards[id].DefinitionId=="52036")
        {
            CheckLoss(e,s);
            if(n>0 && s.Phase!=Phase.GameOver)e.Prepend(s,new Effect(EffectKind.AddThreat,id,id,n));
        }
        if(s.Cards[id].DefinitionId!="52038")return;
        if(n<3)e.Surge(s,id);
        if(n>0)e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:n,Detail:GameEngine.AmongPlayers));
    }
    public override bool BoostRevealsCard=>true;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if(s.Cards[id].DefinitionId=="52038")Grow(e,s);
    }
}

[Card("52037")]
internal sealed class GrowingStrong : Shuri.ExtremeRisk
{
    protected override string MinionCode=>"52035";
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>e.GiveTough(s,a.EnemyId);
}
