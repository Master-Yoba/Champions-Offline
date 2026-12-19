using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

internal abstract class Vehicle : CardScript
{
    protected virtual bool HasTargets(GameEngine e, GameState s, string id) => true;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault(e.CounterType(s,id)) > 0 && HasTargets(e,s,id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.SpendCounter(s,id,e.CounterType(s,id));
        Launch(e,s,id);
    }
    protected abstract void Launch(GameEngine e, GameState s, string id);
}

[Card("50017")]
internal sealed class Circe : Vehicle
{
    static IEnumerable<string> Allies(GameEngine e, GameState s) =>
        s.Zones[Zone.Hand].Where(c => e.CanPutAlly(s,c));
    protected override bool HasTargets(GameEngine e, GameState s, string id) =>
        GameEngine.AreaPlayers(s).Any(p => AsPlayer(s,s.Players.IndexOf(p),() => Allies(e,s).Any()));
    protected override void Launch(GameEngine e, GameState s, string id) =>
        e.ChoosePlayer(s,id,"Choose a player to deploy an ally.",() => [new(EffectKind.Chosen,id)]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } ally) { e.PutAlly(s,ally); return; }
        var options = Allies(e,s).Select(c => (c,e.DisplayName(s,c),
            new List<Effect>{new(EffectKind.Chosen,effect.SourceId,c)})).ToList();
        if (options.Count > 0) e.Pause(s,effect.SourceId,"Put an ally into play.",options);
    }
}

[Card("50018")]
internal sealed class Bellerophon : Vehicle
{
    protected override void Launch(GameEngine e, GameState s, string id) =>
        e.ChoosePlayer(s,id,"Choose a player for missile support.",() => [new(EffectKind.Chosen,id)]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var enemies = s.Zones[Zone.Minions].Where(m => GameEngine.EngagedPlayer(s,m) == s.Player)
            .Prepend(s.Villain.CardId).ToList();
        foreach (var enemy in enemies) e.EnemyStatus(s,enemy).Tough = 0;
        e.Prepend(s,enemies.Select(c => new Effect(EffectKind.Damage,effect.SourceId,c,3,Detail:"damage")).ToArray());
    }
}

[Card("50019")]
internal sealed class Douglass : Vehicle
{
    public override bool IgnoresCrisis => true;
    protected override bool HasTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s,id).Count > 0;
    protected override void Launch(GameEngine e, GameState s, string id) =>
        e.Prepend(s,e.SchemeTargets(s,id).Select(c => new Effect(EffectKind.RemoveThreat,id,c,2)).ToArray());
}

[Card("50020")]
internal sealed class Pericles : Vehicle
{
    static List<(string,string,List<Effect>)> Options(GameEngine e, GameState s, string id, bool primary)
    {
        var options = new List<(string,string,List<Effect>)>();
        foreach (var target in GameEngine.FriendlyCharacters(s).Concat(e.EnemyTargets(s)))
        {
            var type = e.Definition(s,target).Type;
            if (primary ? type is not ("hero" or "villain") : type is not ("ally" or "minion")) continue;
            var friendly = GameEngine.CharacterPlayer(s,target) >= 0;
            var status = friendly ? GameEngine.CharacterStatus(s,target) : e.EnemyStatus(s,target);
            void Add(string kind) => options.Add((target+":"+kind,e.TargetName(s,target)+" — "+kind,
                [new(EffectKind.Chosen,id,target,Detail:kind)]));
            if (friendly ? e.CanGainTough(s,target) : status.Tough == 0) Add("tough");
            if (e.HasKeyword(s,target,Keyword.Stalwart)) continue;
            if (status.Stunned == 0) Add("stunned");
            if (status.Confused == 0) Add("confused");
        }
        return options;
    }
    protected override bool HasTargets(GameEngine e, GameState s, string id) =>
        Options(e,s,id,true).Count + Options(e,s,id,false).Count > 0;
    protected override void Launch(GameEngine e, GameState s, string id) =>
        e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"primary"),new Effect(EffectKind.Chosen,id,Detail:"secondary"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is not { } target)
        {
            var options = Options(e,s,effect.SourceId,effect.Detail == "primary");
            if (options.Count > 0) e.Pause(s,effect.SourceId,"Give a status card.",options);
            return;
        }
        var friendly = GameEngine.CharacterPlayer(s,target) >= 0;
        var status = friendly ? GameEngine.CharacterStatus(s,target) : e.EnemyStatus(s,target);
        switch (effect.Detail)
        {
            case "stunned": status.Stunned++; break;
            case "confused": status.Confused++; break;
            case "tough": if (friendly) e.GainTough(s,target); else e.GiveTough(s,target); break;
        }
        Emit(s,"Status",e.TargetName(s,target)+" gained "+effect.Detail+".",effect.SourceId,target);
    }
}
