using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Cyclops;

internal static class Team
{
    internal static IEnumerable<string> Upgrades(GameState s) =>
        GameEngine.AreaPlayers(s).SelectMany(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Upgrades]);
    internal static List<string> Upgraded(GameEngine e, GameState s) =>
        e.EnemyTargets(s, true).Where(t => Upgrades(s).Any(u => s.Cards[u].AttachedTo == t)).ToList();
    internal static void Choose(GameEngine e, GameState s, string id, IEnumerable<string> cards, string action, string prompt, string? host = null)
    {
        var choices = cards.Select(c => (c, e.DisplayName(s,c), new List<Effect> {
            new(EffectKind.Chosen,id,c,Detail:action,Cards:host is null ? null : [host]) })).ToList();
        if (choices.Count > 0) e.Pause(s,id,e.DisplayName(s,id)+": "+prompt,choices);
    }
    internal static void Take(GameEngine e, GameState s, string id, string card, bool shuffle = false)
    {
        Move(s,card,Zone.Hand);
        if (shuffle) Shuffle(s,Zone.PlayerDeck,e.Rng);
        Emit(s,"Search",$"{e.DisplayName(s,id)} adds {e.DisplayName(s,card)} to hand.",id,card);
    }
    internal static IEnumerable<string> Discard(GameEngine e, GameState s) =>
        s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s,c).SetCode == "cyclops");
}

[Card("33001b")]
internal sealed class ScottSummers : CardScript
{
    static IEnumerable<string> Tactics(GameEngine e, GameState s) =>
        s.Zones[Zone.PlayerDeck].Where(c => e.Definition(s,c).Type=="upgrade" && e.HasTrait(s,c,"Tactic"));
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        id==s.Player.IdentityId && !s.RoundUses.ContainsKey("training:"+id) && Tactics(e,s).Any();
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index) => "Constant Training";
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        UseLimit(s.RoundUses,"training:"+id);
        Team.Choose(e,s,id,Tactics(e,s).DistinctBy(c=>s.Cards[c].DefinitionId),"take","choose a Tactic upgrade.");
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x) => Team.Take(e,s,x.SourceId,x.TargetId!,true);
}

[Card("33001a")]
internal sealed class OpticBlast : CardScript
{
    internal const string Visor = "internal:visor";
    public override bool AbilityExhausts => false;
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id) => 1;
    public override string PaidAbilityName(GameEngine e,GameState s,string id) => "Optic Blast";
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index) => "Optic Blast";
    public override bool CanUseAbility(GameEngine e,GameState s,string id) => CanResolvePaidAbility(e,s,id) && e.CanAfford(s,id,1);
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id) =>
        id==s.Player.IdentityId && !GameEngine.IdentityCannotAttack(s) && !s.RoundUses.ContainsKey("blast:"+id) && Team.Upgraded(e,s).Count>0;
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id,List<string> symbols)
    {
        UseLimit(s.RoundUses,"blast:"+id);
        s.Queue.Add(new(EffectKind.Chosen,id,Detail:"finish"));
        if (s.Player.Status.Stunned>0) { s.Player.Status.Stunned--; return; }
        Team.Choose(e,s,id,Team.Upgraded(e,s),"blast","choose an enemy with an upgrade.");
    }
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        source==target && keyword is Keyword.Piercing or Keyword.Ranged && s.Cards[source].Counters.ContainsKey(Visor) ? 1 : 0;
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="finish"){s.Cards[x.SourceId].Counters.Remove(Visor);return;}
        e.OpenAfterWindow(s,WindowKind.AbilityAttack,x.SourceId,x.TargetId!,amount:3);
        if(s.Window is null)e.Prepend(s,new Effect(EffectKind.Damage,x.SourceId,x.TargetId,3,Detail:"attack"));
    }
}

[Card("33003")]
internal sealed class RubyQuartzVisor : CardScript
{
    public override bool ResourceFor(GameEngine e,GameState s,string id,string? payingFor) =>
        payingFor==s.Player.IdentityId && s.Player.Form==Form.Hero;
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id) =>
        s.Cards[id].Ready && s.Cards[id].Zone==Zone.Upgrades ? ["Energy"] : [];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)
    {
        Exhaust(s,id);
        s.Cards[s.Player.IdentityId].Counters[OpticBlast.Visor]=1;
    }
    public override CardPresentation Presentation => new(ResourceAbility:new("Energy","Pay for Optic Blast.","Exhaust to grant piercing and ranged."));
}

[Card("33008")]
internal sealed class FullBlast : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind==WindowKind.AbilityAttack && w.SourceId==s.Player.IdentityId && s.Cards[w.SourceId].Ready;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        Exhaust(s,w.SourceId);w.Amount+=8;w.Overkill=true;return false;
    }
}

[Card("33004")]
internal sealed class FieldCommander : CardScript
{
    public override bool TakesFirstTurn => true;
    public override bool RemovesKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        keyword==Keyword.Temporary && s.Cards[target].AttachedTo is {} t && s.Zones[Zone.Minions].Contains(t)
        && e.Definition(s,target).SetCode=="cyclops";
}

internal abstract class EnemyUpgrade : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) =>
        e.EnemyTargets(s).Where(t => (e.Definition(s,id).SetCode=="cyclops" || s.Zones[Zone.Minions].Contains(t))
            && !Team.Upgrades(s).Any(u=>s.Cards[u].AttachedTo==t && e.Definition(s,u).Name==e.Definition(s,id).Name)).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols) =>
        e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.RoundEnded && e.HasKeyword(s,id,Keyword.Temporary))
            yield return new(id,AbilityType.ForcedInterrupt,Effects:[new(EffectKind.Discard,id,id)]);
    }
}
[Card("33005")]
internal sealed class ExploitWeakness : EnemyUpgrade
{
    public override int AttackDamageBonusAgainst(GameState s,string source,string target,string attacker) => s.Cards[source].AttachedTo==target ? 1 : 0;
}
[Card("33006","33034")]
internal sealed class ReduceAttack : EnemyUpgrade
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        stat==Stat.Attack && s.Cards[source].AttachedTo==target ? (s.Cards[source].DefinitionId=="33006"?-1:-2) : 0;
}
[Card("33007")]
internal sealed class PriorityTarget : EnemyUpgrade
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        foreach(var trigger in base.Triggers(e,s,id,ev))yield return trigger;
        if(ev.Kind is EventKind.EnemyDefeated or EventKind.VillainStageDefeated && ev.TargetId==s.Cards[id].AttachedTo && ev.SourceId is {} from
            && s.Cards.TryGetValue(from,out var card) && PlayerIndex(s,card.ControllerId??card.OwnerId) is int p)
            yield return new(id,AbilityType.Interrupt,Effects:[..GameEngine.AsCharacterPlayerOf(s,p,new Effect(EffectKind.Draw,id,Amount:2))]);
    }
}
[Card("33009")]
internal sealed class RicochetBeam : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;Emit(s,"Status","Stunned: Ricochet Beam does not attack.",id);return;}
        e.QueueTarget(s,id,EffectKind.Damage,3,"attack",target);
        s.Queue.Add(new(EffectKind.Chosen,id,Detail:"next"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="next")Team.Choose(e,s,x.SourceId,Team.Upgraded(e,s),"hit","choose an upgraded enemy.");
        else e.Prepend(s,new Effect(EffectKind.Damage,x.SourceId,x.TargetId,3,Detail:"attack"));
    }
}
[Card("33010")]
internal sealed class TacticalBrilliance : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.SchemeTargets(s,id);
    public override string? TargetDetail(string? category)=>GameEngine.Thwarting;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        e.QueueTarget(s,id,EffectKind.RemoveThreat,3,target is null?"scheme":GameEngine.Thwarting,target);
        s.Queue.Add(new(EffectKind.Chosen,id,Detail:"choose"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="choose")Team.Choose(e,s,x.SourceId,s.Zones[Zone.PlayerDiscard].Where(c=>e.HasTrait(s,c,"Tactic")),"take","return a Tactic.");
        else Team.Take(e,s,x.SourceId,x.TargetId!);
    }
}
