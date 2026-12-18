using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45071")]
internal sealed class GenePool : CardScript
{
    internal static string? Pool(GameState s) => s.Zones[Zone.SideSchemes].FirstOrDefault(c => s.Cards[c].DefinitionId == "45071");
    internal static int Level(GameState s) => Pool(s) is {} p ? s.Cards[p].Counters.GetValueOrDefault("threat") : 0;
    internal static void Add(GameEngine e, GameState s, string id, int n)
    {
        if (Pool(s) is {} p) e.Prepend(s,new Effect(EffectKind.AddThreat,id,p,n));
    }
    public override int? StartingThreat(GameState s,string id) => s.Setup.Scenario == "unus" ? null :
        s.Players.Count * (s.Setup.Difficulty switch { "skirmish" => 0, "expert" => 2, "heroic" => 3, _ => 1 });
    public override bool PersistsAtZeroThreat(GameEngine e,GameState s,string id) => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.AllyDefeated && ev.Amount == 0)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.AddThreat,id,id,3)]);
    }
}

[Card("45059","45060","45061")]
internal sealed class Unus : CardScript
{
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        source == target && keyword switch {
            Keyword.Retaliate => GenePool.Level(s) >= 3,
            Keyword.Stalwart => GenePool.Level(s) >= 6,
            _ => false } ? 1 : 0;
    public override int AdditionalAmplify(GameState s,string id) => GenePool.Level(s) >= 9 ? 1 : 0;
}

[Card("45062a","45062b")]
internal sealed class HuntingGeneTraitors : CardScript
{
    public override void SchemeSetup(GameEngine e,GameState s,string id)
    {
        if (s.Setup.Difficulty == "expert")
            for (int p=0;p<s.Players.Count;p++) AsPlayer(s,p,()=>e.DealEncounter(s));
    }
    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e,GameState s,string id) => GenePool.Add(e,s,id,1);
}

internal abstract class PrelateGear : CardScript
{
    public override int WindowAbilityCost => 2;
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && w.Detail == "basic" && w.TargetId == s.Cards[id].AttachedTo &&
        s.Player.Form == Form.Hero && e.CanPaySymbols(s,WindowAbilityRequiredSymbol!.Split(','));
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Discard(s,id);
        return false;
    }
}

[Card("45063")]
internal sealed class Sidearm : PrelateGear
{
    public override string WindowAbilityRequiredSymbol => "Energy,Physical";
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.AllyDefeated && s.Activation is { Attack:true } a &&
            a.EnemyId == s.Cards[id].AttachedTo && a.TargetId == ev.SourceId && GenePool.Pool(s) is {} p)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.AddThreat,id,p,1)]);
    }
}

[Card("45064")]
internal sealed class Armor : PrelateGear
{
    public override string WindowAbilityRequiredSymbol => "Mental,Physical";
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemySchemed && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>s.Villain.Status.Tough=1);
    }
}

[Card("45065")]
internal sealed class InfiniteHunter : CardScript
{
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        var allies=s.Zones[Zone.Allies];
        if (allies.Count == 1) e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,allies[0],3));
        if (allies.Count > 1) e.Pause(s,id,"Choose an ally to take 3 damage.",allies.Select(c =>
            (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.DamageFriendly,id,c,3)})).ToList());
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if (GenePool.Pool(s) is {} p) e.Pause(s,id,"Choose a boost effect.",[
            ("pool","Place 2 threat on Gene Pool",[new(EffectKind.AddThreat,id,p,2)]),
            ("enemy","+2 ATK and SCH",[new(EffectKind.Chosen,id)])]);
        else a.Amount+=2;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x) => s.Activation!.Amount+=2;
}

[Card("45066")]
internal sealed class Experiments : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e,GameState s,string id) =>
        s.Zones[Zone.Minions].Where(m=>e.HasTrait(s,m,"Infinite")).ToList();
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        stat==Stat.HitPoints && s.Cards[source].AttachedTo==target ? 2 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.EnemyDefeated && ev.TargetId==s.Cards[id].AttachedTo && GenePool.Pool(s) is {} p)
            yield return new(id,AbilityType.ForcedInterrupt,Effects:[new(EffectKind.AddThreat,id,p,2)]);
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        var targets=AttachmentTargets(e,s,id);
        if (targets.Count==1) e.AttachEncounterCard(s,id,targets[0]);
        if (targets.Count>1) e.Pause(s,id,"Choose an Infinite minion.",targets.Select(c =>
            (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.AttachEncounter,id,c)})).ToList());
    }
}

[Card("45067")]
internal sealed class InfinitePrelate : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var n=GenePool.Level(s);
        if (n>=3) s.Villain.Status.Tough=1;
        if (n>=6 && s.Villain.Health<s.Villain.MaxHealth) e.Heal(s,s.Villain.CardId,3);
        if (n>=9) e.GiveFacedownBoost(s);
        e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"normal"));
    }
}

[Card("45068","45074")]
internal sealed class DefeatedScheme : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>{
                if (s.Cards[id].DefinitionId=="45068") GenePool.Add(e,s,id,3);
                else s.Player.Status.Confused=1;
            });
    }
}

[Card("45069")]
internal sealed class InfiniteSoldier : CardScript
{
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        source==target && keyword switch {
            Keyword.Quickstrike => GenePool.Level(s)>=3,
            Keyword.Surge => GenePool.Level(s)>=6,
            _ => false } ? 1 : 0;
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        source==target && stat==Stat.HitPoints && GenePool.Level(s)>=9 ? 3 : 0;
}

[Card("45070")]
internal sealed class Culling : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id) => GenePool.Add(e,s,id,4);
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a) => GenePool.Add(e,s,id,2);
}

[Card("45072")]
internal sealed class Hunted : Kang.KangObligation
{
    protected override bool Pays(GameEngine e,GameState s,string card) => true;
    protected override string CostText => "a card";
}

[Card("45073")]
internal sealed class WarWeary : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if (s.Player.Status.Stunned>0) e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,2));
        else s.Player.Status.Stunned=1;
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a) => WhenRevealed(e,s,id);
}
