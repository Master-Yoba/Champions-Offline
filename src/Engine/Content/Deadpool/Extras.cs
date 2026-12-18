using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Deadpool;

[Card("44046")]
internal sealed class Break : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => s.Player.Form == Form.AlterEgo;
    public override int OwnCostModifier(GameEngine e,GameState s,string id) => (s.Players.Count-1)*e.Definition(s,id).Cost;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        int max = GameEngine.AreaPlayers(s).Max(p => p.MaxHealth-p.Health);
        if (max == 0) return;
        e.Pause(s,id,"How many minutes did the group take?",Enumerable.Range(0,max+1).Select(n =>
            (n.ToString(),n == max ? $"{max} or more" : n.ToString(),new List<Effect>{ new(EffectKind.Chosen,id,Amount:n) })).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (x.Amount>0) GameEngine.EachPlayer(s,x.SourceId,() => { if (e.HealTargets(s).Contains(s.Player.IdentityId)) e.Heal(s,s.Player.IdentityId,x.Amount); });
    }
}

[Card("44048")]
internal sealed class Mulligan : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => GameEngine.CardsPlayedThisRound(s) == 0;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        foreach (var c in s.Zones[Zone.Hand].ToList()) Move(s,c,Zone.PlayerDiscard);
        e.DrawCards(s,e.HandSize(s),upToHandSize:true);
    }
}

[Card("44049")]
internal sealed class Ship : CardScript
{
    static IEnumerable<string> Allies(GameEngine e,GameState s) => s.Zones[Zone.Hand].Where(c => e.Definition(s,c).Aspect == "pool" && e.CanPutAlly(s,c));
    public override bool CanUseAbility(GameEngine e,GameState s,string id) => s.Cards[id].Ready && Allies(e,s).Any();
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        e.DealEncounter(s);
        Pink.Choose(e,s,id,Allies(e,s),"Put a ’Pool ally into play");
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x) => e.PutAlly(s,x.TargetId!);
}

[Card("44051","44054")]
internal sealed class Traps : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) =>
        (s.Cards[id].DefinitionId == "44051" ? s.Zones[Zone.SideSchemes] : Corps.Ordinary(e,s))
        .Where(c => !GameEngine.AreaPlayers(s).SelectMany(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Upgrades])
            .Any(u => s.Cards[u].DefinitionId == s.Cards[id].DefinitionId && s.Cards[u].AttachedTo == c)).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols) => e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override bool BlocksActivation(GameState s,string id,string enemy) => s.Cards[id].DefinitionId == "44054" && s.Cards[id].AttachedTo == enemy;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && s.Cards[id].AttachedTo == ev.TargetId && Corps.Ordinary(e,s).Any())
            yield return new(id,AbilityType.Interrupt,Offer: ("Discard a non-Elite minion?","discard","Discard"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (x.TargetId is {} target) e.Discard(s,target);
        else Pink.Choose(e,s,x.SourceId,Corps.Ordinary(e,s),"Discard a non-Elite minion");
    }
}
