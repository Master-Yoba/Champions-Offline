using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

internal static class ModularSearch
{
    public static void PutMinion(GameEngine e,GameState s,string code)
    {
        if(s.Zones[Zone.Minions].Any(id=>s.Cards[id].DefinitionId==code))return;
        var found=s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(id=>s.Cards[id].DefinitionId==code);
        if(found is not null)e.PutMinionIntoPlay(s,found);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}
[Card("01180")]
internal sealed class LegionsOfHydra : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        // Count after the put-into-play response window has resolved.
        e.Prepend(s,new Effect(EffectKind.Chosen,id));ModularSearch.PutMinion(e,s,"01181");
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>
        e.Prepend(s,new Effect(EffectKind.AddThreat,effect.SourceId,effect.SourceId,2*e.EnemyTargets(s).Count(t=>e.HasTrait(s,t,"Hydra"))));
}
[Card("01181")]
internal sealed class MadameHydra : CardScript
{
    public override bool PreventsDamage(GameEngine e,GameState s,string id,string source)=>s.Zones[Zone.SideSchemes].Any(t=>s.Cards[t].DefinitionId=="01180");
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        // RR Referential Ability: both in-play copies of the named encounter side scheme.
        if(ev.SourceId==id&&ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed)
            yield return new(id,AbilityType.ForcedResponse,Effects:s.Zones[Zone.SideSchemes].Where(t=>s.Cards[t].DefinitionId=="01180").Select(t=>new Effect(EffectKind.AddThreat,id,t,2)).ToList());
    }
}
[Card("01182","03029","04153")]
internal sealed class HydraSoldier : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        // RR When Defeated: it resolves while the minion is still in play, so "the engaged player" is the one it was
        // engaged with, not the defeating player (Q3.3 E8).
        if(ev.Kind!=EventKind.EnemyDefeated||ev.TargetId!=id)yield break;
        var engaged=s.Players.IndexOf(GameEngine.EngagedPlayer(s,id));
        yield return new(id,AbilityType.ForcedResponse,Resolve:()=>GameEngine.AsPlayerFor(s,engaged,id,()=>e.DealEncounter(s)));
    }
}
[Card("01183")]
internal sealed class DoomsdayChair : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)=>ModularSearch.PutMinion(e,s,"01184");
}
[Card("01184")] internal sealed class Modok : CardScript;
[Card("01185")]
internal sealed class BiomechanicalUpgrades : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e,GameState s,string id)
    {
        var eligible=s.Zones[Zone.Minions].Where(m=>!s.Zones[Zone.Attachments].Any(a=>s.Cards[a].AttachedTo==m&&s.Cards[a].DefinitionId=="01185")).ToList();
        if(eligible.Count==0)return [];
        var highest=eligible.Max(m=>e.Definition(s,m).Health);
        return eligible.Where(m=>e.Definition(s,m).Health==highest).ToList();
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyWouldBeDefeated&&ev.TargetId==s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.ForcedInterrupt,Replaces:true,Resolve:()=>{s.Cards[ev.TargetId!].Damage=0;e.Discard(s,id);});
    }
}
