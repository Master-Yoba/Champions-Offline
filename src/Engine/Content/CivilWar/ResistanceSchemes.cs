using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56200b", "57005b")]
internal sealed class GoingUnderground : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Steady && target == s.Villain.CardId ? 1 : 0;
}

[Card("56201b")]
internal sealed class GuerillaWarfare : CardScript
{
    const string Count = "internal:statuses";
    static int Placed(GameState s) => s.Villain.Status.StunnedTimes + s.Villain.Status.ConfusedTimes + s.Villain.Status.ToughTimes;
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id) => s.Cards[id].Counters[Count] = Placed(s);
    public override void SweepStatuses(GameEngine e, GameState s, string id)
    {
        var count = Placed(s);
        var added = count - s.Cards[id].Counters.GetValueOrDefault(Count);
        s.Cards[id].Counters[Count] = count;
        if (added > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, id, added));
    }
}

[Card("56202b")]
internal sealed class SuperheroJailbreak : CardScript
{
    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new(EffectKind.Chosen, id)])]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (e.DiscardEncounterCards(s, 1).FirstOrDefault() is {} card && e.Definition(s, card).Type == "minion")
            e.PutMinionIntoPlay(s, card);
    }
}
