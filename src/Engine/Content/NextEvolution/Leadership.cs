using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40014")]
internal sealed class Caliban : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id)
            yield return new(id, AbilityType.Response, Offer: ("Use Caliban?", "search", "Discard until you find an eligible ally"),
                Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        e.DigPlayerDeck(s, c => e.Definition(s, c).Type == "ally" &&
            (e.HasTrait(s, c, "X-Factor") || e.HasTrait(s, c, "X-Force") || e.HasTrait(s, c, "X-Men")));
}

[Card("40015")]
internal sealed class Fantomex : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id)
            yield return new(id, AbilityType.Response, Offer: ("Use Fantomex?", "eva", "Search for E.V.A."),
                Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var eva = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == "40021");
        if (eva is not null && e.CanPutPermanent(s, eva)) e.PutPlayerCard(s, eva);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}

[Card("40021")]
internal sealed class Eva : CardScript
{
    static string? Host(GameEngine e, GameState s) =>
        GameEngine.FriendlyCharacters(s).FirstOrDefault(c => e.Definition(s, c).Name == "Fantomex");

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if ((ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id || ev.Kind == EventKind.AllyLeftPlay) && Host(e, s) is null)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Discard, id, id)]);
    }

    static List<(string, string, List<Effect>)> Options(GameEngine e, GameState s, string id)
    {
        var options = new List<(string, string, List<Effect>)>();
        if (e.SchemeTargets(s, id).Count > 0) options.Add(("threat", "Remove 1 threat", [new(EffectKind.Target, id, Amount: 1, Detail: "scheme")]));
        if (e.EnemyTargets(s).Count > 0) options.Add(("damage", "Deal 1 damage", [new(EffectKind.Target, id, Amount: 1, Detail: "damage")]));
        if (Host(e, s) is {} ally && s.Cards[ally].Damage > 0) options.Add(("heal", "Heal Fantomex", [new(EffectKind.Heal, id, ally, 1)]));
        return options;
    }
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id) && Options(e, s, id).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "E.V.A.: choose an effect.", Options(e, s, id));
}

[Card("40016")]
internal sealed class Sunspot : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        int energy = symbols.Count(x => x is "Energy" or "Wild");
        if (energy > 0) s.Cards[id].Counters["internal:sunspot"] = energy;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && ev.Amount == 1 &&
            s.Cards[id].Counters.Remove("internal:sunspot", out var amount))
            yield return new(id, AbilityType.Response, Offer: ("Use Sunspot?", "sunspot", $"Deal {amount} damage to the villain and engaged minions"),
                Effects: [new(EffectKind.Chosen, id, Amount: amount)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        e.Pause(s, id, "Sunspot: choose a player.", GameEngine.AreaPlayers(s).Select(p => (p.Id, e.DisplayName(s, p.IdentityId),
            s.Zones[Zone.Minions].Where(m => GameEngine.EngagedPlayer(s, m) == p).Prepend(s.Villain.CardId)
                .Select(c => new Effect(EffectKind.Damage, id, c, effect.Amount, Detail: "damage")).ToList())).ToList());
    }
}

[Card("40023")]
internal sealed class MissionLeader : CardScript
{
    public override int OwnCostModifier(GameEngine e, GameState s, string id) => e.HasTrait(s, s.Player.IdentityId, "Soldier") ? -1 : 0;
    public override bool CanStillRespond(GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[id].Ready;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId is {} scheme &&
            e.Definition(s, scheme).Type is "side_scheme" or "player_side_scheme" && CanStillRespond(s, id))
            yield return new(id, AbilityType.Response, Offer: ("Exhaust Mission Leader?", "leader", "Each player draws a card"),
                Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        Exhaust(s, id);
        e.Prepend(s, [.. GameEngine.AreaPlayers(s).SelectMany(p =>
            GameEngine.AsCharacterPlayerOf(s, s.Players.IndexOf(p), new Effect(EffectKind.Draw, id, Amount: 1)))]);
    }
}

[Card("40017")]
internal sealed class MissionPlanning : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.VictorySchemes(s) > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        GameEngine.AddLastingEffect(s, new(LastingKind.IgnoreAllyConsequence, id, 1, Expiry.EndOfPhase, s.Player.IdentityId));
}

[Card("40022")]
internal sealed class UncannyXForce : CardScript
{
    public override bool CanControl(GameEngine e, GameState s, string id) => !s.Zones[Zone.Supports].Any(c => c != id && e.HasTrait(s, c, "Team"));
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        GameEngine.PlayerOrder(s).Any(p => AsPlayer(s, s.Players.IndexOf(p), () => CanControl(e, s, id)));
    public override int AllySideSchemeBonus(GameEngine e, GameState s, string source, string ally) =>
        s.Zones[Zone.Allies].Contains(ally) && s.Zones[Zone.Allies].Append(s.Player.IdentityId).All(c => e.HasTrait(s, c, "X-Force")) ? 1 : 0;
}
