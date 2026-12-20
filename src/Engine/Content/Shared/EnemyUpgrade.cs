using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content;

internal abstract class EnemyUpgrade : CardScript
{
    internal static IEnumerable<string> AreaUpgrades(GameState s) =>
        GameEngine.AreaPlayers(s).SelectMany(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Upgrades]);
    protected virtual bool AllowsVillain(GameEngine e, GameState s, string id) => false;
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) =>
        e.EnemyTargets(s).Where(t => (AllowsVillain(e,s,id) || s.Zones[Zone.Minions].Contains(t))
            && !AreaUpgrades(s).Any(u=>s.Cards[u].AttachedTo==t && e.Definition(s,u).Name==e.Definition(s,id).Name)).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols) =>
        e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.RoundEnded && e.HasKeyword(s,id,Keyword.Temporary))
            yield return new(id,AbilityType.ForcedInterrupt,Effects:[new(EffectKind.Discard,id,id)]);
    }
}
