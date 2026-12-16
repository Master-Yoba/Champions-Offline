using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MojoMania;

// The show deck and Wheel reveal from set-aside zones. Only ordinary encounter reveals surge.
internal abstract class Show : TheHood.Setting
{
    public override bool SurgesFromEncounterDeck => true;
    public override void OnEnvironmentRevealed(GameEngine e, GameState s, string id)
    {
        base.OnEnvironmentRevealed(e, s, id);
        if (s.Cards[id].Counters.ContainsKey("internal:deck-reveal")) e.Surge(s, id);
    }
}

[Card("39035")]
internal sealed class DialM : Show
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Incite && source != target && s.Cards[target].OwnerId == "encounter" ? 1 : 0;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Thwart && HeroOrAlly(s, target) ? 1 : 0;
}

[Card("39036")]
internal sealed class BuildTheCase : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports);
        e.EntersPlay(s, id);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && s.Cards[id].Zone == Zone.Supports)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var counters = s.Cards[effect.SourceId].Counters;
        counters["clue"] = counters.GetValueOrDefault("clue") + 1;
        if (counters["clue"] >= 3) e.Discard(s, effect.SourceId);
    }
}

[Card("39037", "39038", "39039")]
internal sealed class Investigation : CardScript
{
    public override bool BlocksOtherSchemesThreatRemoval(GameEngine e, GameState s, string id, string other) =>
        s.Cards[id].DefinitionId == "39037" && other != id;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && s.Cards[source].DefinitionId == "39038" && s.Cards[target].Zone is Zone.Identity or Zone.Allies ? -2 : 0;
    public override bool BlocksDamageTo(GameEngine e, GameState s, string id, string target) =>
        s.Cards[id].DefinitionId == "39039" && GameEngine.IsVillain(s, target);

    public override bool AbilityExhausts => false;
    public override bool VariableAbilityCost => true;
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string AbilityRequiredSymbolFor(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId switch { "39037" => "Mental", "39038" => "Energy", _ => "Physical" };
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && e.SchemeTargets(s, id).Contains(id);
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        CanResolvePaidAbility(e, s, id) && e.CanPaySymbol(s, AbilityRequiredSymbolFor(e, s, id), id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id, List<string> symbols)
    {
        var required = AbilityRequiredSymbolFor(e, s, id);
        e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, id, symbols.Count(x => x == required || x == "Wild")));
    }
}

[Card("39040")]
internal sealed class Elementary : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var options = new List<(string, string, List<Effect>)>();
        foreach (var side in s.Zones[Zone.SideSchemes].Where(e.SchemeTargets(s, id).Contains))
        {
            var n = s.Cards[side].Counters["threat"];
            options.Add((side, $"Move {n} threat from {e.Definition(s, side).Name}",
                [new(EffectKind.RemoveThreat, id, side, n), new(EffectKind.AddThreat, id, s.MainScheme.CardId, n)]));
        }
        if (options.Count == 0) { FindScheme(e, s, id); return; }
        options.Add(("search", "Discard until a side scheme is found", [new(EffectKind.Chosen, id)]));
        e.Pause(s, id, "Elementary, My Dear Mojo", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => FindScheme(e, s, effect.SourceId);
    static void FindScheme(GameEngine e, GameState s, string id)
    {
        if (e.DiscardUntil(s, d => d.Type == "side_scheme") is { } scheme)
            e.Prepend(s, new Effect(EffectKind.RevealCard, scheme));
    }
}
