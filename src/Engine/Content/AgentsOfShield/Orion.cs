using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50059")]
internal sealed class Discovered : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        e.Prepend(s,new Effect(EffectKind.Chosen,id));
        if (MassForms.Change(e,s,id,"50035a") is { } change) e.Prepend(s,change);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "remove") { s.Cards[Intel.Suit(s)!].Counters.Remove("threat"); return; }
        var threat = Intel.Count(s);
        if (threat == 0) { e.Surge(s,id); return; }
        e.Pause(s,id,"Choose a consequence.",
            [("damage",$"Take {threat} damage",[new(EffectKind.DamageFriendly,id,s.Player.IdentityId,threat)]),
             ("remove","Remove all threat from the suit",[new(EffectKind.Chosen,id,Detail:"remove")])]);
    }
}

[Card("50060")]
internal sealed class Orion : CardScript
{
    public override bool StacksTough => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDamaged && ev.TargetId == id && ev.Amount > 0)
            yield return new(id,AbilityType.ForcedResponse,Resolve:() => e.GiveTough(s,id));
    }
}

[Card("50061")]
internal sealed class InfinityFormula : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.IdentityDamaged && ev.SourceId is { } hero && s.Cards[hero].DefinitionId is "50034a" or "50034b")
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,hero)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var orion = s.Zones[Zone.Minions].Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.EncounterDeck])
            .Concat(s.Zones[Zone.SetAside]).FirstOrDefault(c => s.Cards[c].DefinitionId == "50060");
        if (orion == null) return;
        if (s.Cards[orion].Zone == Zone.Minions) { e.GiveTough(s,orion); return; }
        var shuffle = s.Cards[orion].Zone == Zone.EncounterDeck;
        GameEngine.AsPlayerFor(s,GameEngine.CharacterPlayer(s,effect.TargetId!),effect.SourceId,() => e.PutMinionIntoPlay(s,orion));
        if (shuffle) Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}

[Card("50062")]
internal sealed class LeviathanSoldier : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemySchemed && ev.SourceId == id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.DamageFriendly,id,GameEngine.EngagedPlayer(s,id).IdentityId,1)]);
    }
}

[Card("50063")]
internal sealed class ColdStorage : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,1));
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var options = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard])
            .Where(c => e.Definition(s,c).Type == "minion" && e.HasTrait(s,c,"Leviathan"))
            .DistinctBy(c => s.Cards[c].DefinitionId)
            .Select(c => (c,e.DisplayName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList();
        if (options.Count > 0) e.Pause(s,id,"Choose a Leviathan minion.",options);
        else
        {
            Shuffle(s,Zone.EncounterDeck,e.Rng);
            e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,2));
        }
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        e.PutMinionIntoPlay(s,effect.TargetId!);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}
