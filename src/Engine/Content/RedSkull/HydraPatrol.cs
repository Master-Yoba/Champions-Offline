using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.RedSkull;

// Incite 1 is handled on reveal by the engine, not when a search puts this minion into play.
[Card("04152", "04056")] internal sealed class HydraRegular : CardScript;
// Hydra Soldier (04153) shares the Core set's Guard and When Defeated script.
[Card("04154")]
internal sealed class HydraPatrol : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            // Each player searches (M1.4).
            yield return new(id,AbilityType.ForcedResponse,Effects:GameEngine.EachPlayerEffects(s,id,()=>[new Effect(EffectKind.Chosen,id)]));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.TargetId is {} chosen)
        { e.PutMinionIntoPlay(s,chosen); Shuffle(s,Zone.EncounterDeck,e.Rng); return; }
        var candidates=s.Zones[Zone.EncounterDeck].Where(c=>s.Cards[c].Pile==null).Concat(s.Zones[Zone.EncounterDiscard])
            .Where(c=>e.Definition(s,c).Type=="minion" && e.HasTrait(s,c,"Hydra")).ToList();
        if(candidates.Count==0) { Shuffle(s,Zone.EncounterDeck,e.Rng); return; }
        e.Pause(s,effect.SourceId,"Hydra Patrol: choose a Hydra minion to put into play.",candidates.Select(c=>(c,e.Definition(s,c).Name,
            new List<Effect>{new(EffectKind.Chosen,effect.SourceId,c)})).ToList());
    }
}
