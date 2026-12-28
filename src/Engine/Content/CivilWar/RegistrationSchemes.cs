using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56063a", "56096a", "56121a", "56122a", "56141a", "56172a", "56199a", "56200a", "57005a", "57044a")]
internal sealed class CivilWarSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        var set = e.Definition(s, s.Villain.CardId).SetCode;
        var side = s.Zones[Zone.EncounterDeck].Single(c => e.Definition(s, c) is { Type: "side_scheme" } d && d.SetCode == set);
        e.PutSideSchemeIntoPlay(s, side);
        var players = GameEngine.PlayerCount(s);
        if (players > 1) s.MainScheme.Threat += players * 2;
    }
}

[Card("56063b", "56172b")]
internal sealed class CutOffSupport : CardScript
{
    public override void OnEncounterRevealed(GameEngine e, GameState s, string id, string revealed)
    {
        if (e.Definition(s, revealed).Type != "treachery" ||
            s.LastingEffects.Any(x => x.SourceId == id && x.TargetId == s.Player.IdentityId)) return;
        GameEngine.AddLastingEffect(s, new(LastingKind.Ability, id, 1, Expiry.EndOfPhase, s.Player.IdentityId));
        e.Prepend(s, new Effect(EffectKind.AddThreat, id, id, 1));
    }
}

[Card("56096b", "56123b", "56141b", "56173b")]
internal sealed class CivilWarSearch : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Phase == Phase.Mulligan) s.Cards[id].Counters[GameEngine.RevealAfterMulligan] = 1;
        else Search(e, s, id);
    }
    static void Search(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new(EffectKind.Chosen, id, Detail: "search")])]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == GameEngine.RevealAfterMulligan) { Search(e, s, id); return; }
        if (effect.TargetId is {} target)
        {
            e.DealEncounter(s, target);
            e.ShufflePile(s, s.Villain.Pile);
            return;
        }
        var recruit = s.Cards[id].DefinitionId is "56096b" or "56141b";
        var options = s.Zones[Zone.EncounterDeck].Concat(recruit ? [] : s.Zones[Zone.EncounterDiscard])
            .Where(c => e.Definition(s, c).Type == (recruit ? "minion" : "side_scheme"))
            .DistinctBy(c => s.Cards[c].DefinitionId)
            .Select(c => (c, e.TargetName(s, c), new List<Effect> { effect with { TargetId = c } })).ToList();
        if (options.Count != 0) e.Pause(s, id, "Choose an encounter card to deal facedown to this player.", options);
        else e.ShufflePile(s, s.Villain.Pile);
    }
}

[Card("56121b", "56111", "56199b", "56188")]
internal sealed class HomelandSecurity : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Guard && s.Zones[Zone.Minions].Contains(target) ? 1 : 0;
}

[Card("56122b", "57044b")]
internal sealed class PublicOutrage : CardScript
{
    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id) =>
        GameEngine.EachPlayer(s, id, () => e.DiscardTopOfDeck(s, 3));
}

[Card("56124b", "57045b")]
internal sealed class NoGoingBack : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId is {} ally && s.Zones[Zone.Allies].Contains(ally))
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => s.Cards[ally].Ready = false);
    }
}

[Card("56064b")]
internal sealed class NegativeZonePrison : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.Amount <= 0 || !s.Zones[Zone.PlayerDiscard].Contains(ev.TargetId!)
            || e.Definition(s, ev.TargetId!).Type != "ally") yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            Move(s, ev.TargetId!, Zone.Captured);
            s.Cards[ev.TargetId!].AttachedTo = id;
            s.MainScheme.Limit--;
        });
    }
}
