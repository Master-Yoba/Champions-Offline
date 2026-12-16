using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MojoMania;

[Card("39071")]
internal sealed class Longshot : CardScript
{
    public override bool CannotBeCanceled => true;
    public override bool IgnoresAllyLimit => true;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && keyword == Keyword.Piercing ? 1 : 0;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        e.PutAlly(s, id);
        e.Surge(s, id);
    }
}

[Card("39002a","39002b","39003a","39003b","39004a","39004b")]
internal sealed class Arena : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        foreach (var env in s.Zones[Zone.SetAside].Where(c => s.Cards[c].DefinitionId is "39003a" or "39004a").ToList())
            e.PutEnvironmentIntoPlay(s, env);
    }
    internal static string Crowd(GameState s, bool players) =>
        s.Zones[Zone.Environments].Single(c => s.Cards[c].DefinitionId.StartsWith(players ? "39004" : "39003", StringComparison.Ordinal));
    internal static int Score(GameState s, bool players) => s.Cards[Crowd(s, players)].Counters.GetValueOrDefault("ratings");
    internal static void Rate(GameEngine e, GameState s, bool players, int amount)
    {
        if (amount <= 0 || s.Phase == Phase.GameOver) return;
        var id = Crowd(s, players);
        var card = s.Cards[id];
        var total = card.Counters["ratings"] = Score(s, players) + amount;
        var n = GameEngine.PlayerCount(s);
        Emit(s, "Ratings", $"{e.Definition(s, id).Name}: {total} ratings.", id, amount: amount);
        if (total < 5 * n || card.DefinitionId.EndsWith('b')) return;
        s.Cards[id] = card with { DefinitionId = card.DefinitionId[..^1] + "b" };
        if (!players)
        {
            e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new(EffectKind.Draw, id, Amount: 1)])]);
            return;
        }
        var contender = s.Cards.Values.First(c => c.DefinitionId == "39007");
        if (contender.Zone == Zone.Minions) contender.Status.Tough = 1;
        else if (contender.Zone is Zone.EncounterDeck or Zone.EncounterDiscard)
        {
            GameEngine.AsFirstPlayer(s, id, () => e.PutMinionIntoPlay(s, contender.Id));
            Shuffle(s, Zone.EncounterDeck, e.Rng);
        }
    }
    public override string? WinCondition(GameEngine e, GameState s, string id) =>
        Score(s, true) >= 10 * GameEngine.PlayerCount(s) ? "The Challengers wowed the crowd." : null;
    public override string? LossCondition(GameEngine e, GameState s, string id) =>
        Score(s, false) >= 10 * GameEngine.PlayerCount(s) ? "MaGog wins again." : null;
    public override bool TakesOverCompletion(GameEngine e, GameState s, string id) =>
        !s.Zones[Zone.SideSchemes].Any(c => GameEngine.Script(s, c).BlocksOtherSchemesThreatRemoval(e, s, c, id));
    public override void MainSchemeCompleted(GameEngine e, GameState s, string id)
    {
        s.MainScheme.Threat = 0;
        Rate(e, s, false, 2 * GameEngine.PlayerCount(s));
    }
}

[Card("39001a","39001b","39007")]
internal sealed class ArenaFighter : CardScript
{
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id)
    {
        var n = GameEngine.PlayerCount(s);
        s.Villain.Health = 10 * n;
        Arena.Rate(e, s, true, (s.Cards[id].DefinitionId == "39001a" ? 3 : 2) * n);
        if (s.Phase == Phase.GameOver) return true;
        GameEngine.EachPlayer(s, id, () => e.DealEncounter(s));
        foreach (var card in s.Zones[Zone.Attachments].Where(c => s.Cards[c].DefinitionId is "39005" or "39006").ToList())
        {
            e.Discard(s, card);
            Arena.Rate(e, s, true, n);
        }
        return true;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id && ev.Amount > 0)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Arena.Rate(e, s, false, s.Cards[id].DefinitionId == "39001b" ? 2 : 1));
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Arena.Rate(e, s, true, 2 * GameEngine.PlayerCount(s)));
    }
}

[Card("39005","39006")]
internal sealed class ArenaBoost : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        s.Cards[source].DefinitionId == "39005" && s.Cards[source].AttachedTo == target &&
        keyword is Keyword.Retaliate or Keyword.Stalwart ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        e.Prepend(s, new Effect(EffectKind.RevealCard, id));
}

[Card("39008","39009","39010","39011")]
internal sealed class ArenaEncounter : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        if (s.Cards[Arena.Crowd(s, false)].DefinitionId.EndsWith('b')) s.Cards[id].Counters["threat"] += GameEngine.PlayerCount(s);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Arena.Rate(e, s, true, GameEngine.PlayerCount(s)));
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var n = Arena.Score(s, true) > Arena.Score(s, false) ? 4 : 2;
        switch (s.Cards[id].DefinitionId)
        {
            case "39009":
                s.Player.Status.Stunned = 1;
                e.Pause(s, id, "How many ratings will you give The Champion?", Enumerable.Range(0, n + 1)
                    .Select(i => (i.ToString(), $"{i} ratings, {n-i} damage", new List<Effect> {
                        new(EffectKind.Chosen, id, Amount: i), new(EffectKind.DamageFriendly, id, s.Player.IdentityId, n-i) })).ToList());
                break;
            case "39010":
                if (s.Player.Form == Form.Hero) e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack"));
                else Arena.Rate(e, s, false, 2);
                break;
            default:
                s.Player.Status.Confused = 1;
                e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, n));
                break;
        }
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x) => Arena.Rate(e, s, false, x.Amount);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId == "39011") s.Player.Status.Confused = 1;
    }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (!asBoost && a.DefenderId is {} defender && s.Cards[defender].Zone == Zone.Identity && !a.Damaged.Contains(defender))
            Arena.Rate(e, s, true, 2);
    }
}
