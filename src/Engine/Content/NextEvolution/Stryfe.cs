using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40163","40164","40165")]
internal sealed class Stryfe : CardScript
{
    internal static readonly string[] Types = ["ally","event","player_side_scheme","resource","support","upgrade"];
    internal static int Common(GameEngine e, GameState s) =>
        s.Zones[Zone.Hand].GroupBy(c=>e.Definition(s,c).Type).Where(g=>Types.Contains(g.Key)).Select(g=>g.Count()).DefaultIfEmpty().Max();
    public override int ActivationAttackBonus(GameEngine e, GameState s, string id) => Common(e,s);
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].DefinitionId!="40164") return;
        if (s.Phase==Phase.Mulligan) { s.Cards[id].Counters[GameEngine.RevealAfterMulligan]=1; return; }
        e.Prepend(s,[..GameEngine.EachPlayerEffects(s,id,()=>[new Effect(EffectKind.Chosen,id)])]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (e.DiscardUntil(s,d=>d.Type=="attachment" && d.Traits.Contains("Psionic")) is {} card)
            e.Prepend(s,new Effect(EffectKind.RevealCard,card));
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (s.Cards[id].DefinitionId=="40165" && ev.Kind==EventKind.AttackResolved && ev.TargetId==id && ev.ByIdentity)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.DamageFriendly,id,s.Player.IdentityId,Common(e,s))]);
    }
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.SideSchemes].Any(c=>s.Cards[c].DefinitionId=="40168b");
}

[Card("40166a","40166b")]
internal sealed class UncontrollablePower : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        var c=s.Zones[Zone.SetAside].Single(c=>s.Cards[c].DefinitionId=="40168a");
        Move(s,s.Zones[Zone.SetAside].Single(c=>s.Cards[c].DefinitionId=="40168b"),Zone.Removed);
        e.PutSideSchemeIntoPlay(s,c);
    }
    public override bool TakesOverCompletion(GameEngine e, GameState s, string id) => true;
    public override bool? CompletionLoses(GameEngine e, GameState s, string id) => true;
    public override void MainSchemeCompleted(GameEngine e, GameState s, string id) => e.EndGame(s,"Defeat","Stryfe's power overwhelmed Hope.");
    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id) =>
        e.Prepend(s,[..GameEngine.EachPlayerEffects(s,id,()=>[new Effect(EffectKind.Chosen,id)])]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id=effect.SourceId;
        if (effect.Detail=="count")
        {
            if (s.MainScheme.CardId==id && Stryfe.Common(e,s) is >0 and var amount)
                e.Prepend(s,new Effect(EffectKind.AddThreat,id,id,amount));
            return;
        }
        var count=effect with {Detail="count"};
        var choices=s.Zones[Zone.Hand].Where(c=>e.Discardable(s,c)).Select(c=>(c,"Discard "+e.Definition(s,c).Name,
            new List<Effect>{ new(EffectKind.DiscardFromHand,id,c),count })).ToList();
        if (choices.Count==0) {e.Prepend(s,count);return;}
        choices.Add(("pass","Keep hand",[count]));
        e.Pause(s,id,"Discard a card before counting the most common type?",choices);
    }
}

[Card("40167a","40167b")]
internal sealed class LeftToYourFate : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat==Stat.HandSize && target==s.Player.IdentityId ? 2 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        target==s.Villain.CardId && keyword==Keyword.Stalwart ? 1 : 0;
    public override int PlayCostModifier(GameEngine e, GameState s, string source, string card) =>
        e.Definition(s,card).Type is "ally" or "event" or "upgrade" or "support" or "player_side_scheme" ? 1 : 0;
}

[Card("40168a","40168b")]
internal sealed class Grasp : CardScript
{
    internal static string? Find(GameState s) => s.Zones[Zone.SideSchemes].FirstOrDefault(c=>s.Cards[c].DefinitionId=="40168a");
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,Detail:"clear")]);
        if (ev.Kind==EventKind.VillainStageDefeated && Find(s)==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,Detail:"flip")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id=effect.SourceId;
        if (s.Cards[id].DefinitionId=="40168b")
        {
            if (s.Villain.Health==0) e.AdvanceVillain(s,s.Villain);
            return;
        }
        int threat=effect.Detail=="clear" ? 0 : s.Cards[id].Counters.GetValueOrDefault("threat");
        s.Cards[id]=s.Cards[id] with {DefinitionId="40168b"};
        if (s.Cards[id].Zone!=Zone.SideSchemes) Move(s,id,Zone.SideSchemes);
        s.Cards[id].Counters["threat"]=e.SideSchemeStartingThreat(s,id)+threat;
        e.AdvanceMainSchemeStage(s);
    }
}
