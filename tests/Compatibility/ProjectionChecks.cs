using System.Text.Json;
using MarvelChampions.Local.Engine;
using MarvelChampions.Local.Compatibility;
using PinnedSnapshot = MarvelChampions.Web.Shared.Models.GameStateSnapshot;

internal static class ProjectionChecks
{
    public static void Run(GameEngine engine, EngineProjection projection)
    {
        static void Require(bool ok, string description)
        {
            if (!ok) throw new Exception("I13: " + description);
        }

        PinnedSnapshot Read(GameState state) => projection.Snapshot(state).Deserialize<PinnedSnapshot>(WireJson.Web)!;
        var s = engine.CreateSandbox("projection", new("projection", "Projection", "",
            new("spider-man", "rhino", ["bomb_scare"]), Allies: ["01002"], Upgrades: ["01008"],
            SideSchemes: [new("01108", 2), new("01107", 3)]));
        var player = s.Player.IdentityId;
        var ally = s.Zones[Zone.Allies].Single();
        var upgrade = s.Zones[Zone.Upgrades].Single();
        var crisis = s.Zones[Zone.SideSchemes].Single(id => engine.Definition(s,id).Crisis > 0);
        var hazard = s.Zones[Zone.SideSchemes].Single(id => engine.Definition(s,id).Hazard > 0);
        var snapshot = Read(s);
        Require(snapshot.StateSequence == s.Revision + 1, "The opening sequence must be positive");
        Require(snapshot.IconSources["crisis"].Single() == Guid.Parse(crisis) &&
                snapshot.IconSources["hazard"].Single() == Guid.Parse(hazard), "Icons identify their actual source");
        s.RoundUses["blanked:" + upgrade] = 1;
        s.RoundUses["blanked:" + s.Zones[Zone.PlayerDeck].First()] = 1;
        Require(Read(s).TextBlankedCardIds.SequenceEqual([Guid.Parse(upgrade)]), "Only blanked cards in play are highlighted");
        s.RoundUses.Clear();
        Require(Read(s).TextBlankedCardIds.Count == 0, "Expired blanking must disappear");

        s.Cards[ally].Status.Tough = 1;
        s.Activation = new() { Id = Guid.NewGuid().ToString(), Attack = true, EnemyId = s.Villain.CardId,
            TargetId = player, AwaitingDefender = true, Amount = 2 };
        var defend = Read(s).PendingDecision!;
        Require(!defend.AttackPiercing && defend.Options.Single(o=>o.HasTough).Id == ally,
            "Tough belongs to the individual defender");
        s.Activation.Piercing = true;
        s.Activation.TargetId = ally;
        s.Activation.AtAlly = true;
        defend = Read(s).PendingDecision!;
        Require(defend.AttackPiercing && defend.Options.Single(o=>o.Id=="no_defend").HasTough,
            "A piercing attack on an ally keeps that ally as the undefended target");

        s.Activation = null;
        var main = s.MainScheme.CardId;
        s.Window = new() { Id = Guid.NewGuid().ToString(), Kind = WindowKind.ThreatPlacement,
            SourceId = main, TargetId = main, Amount = 2 };
        Require(Read(s).PendingDecision!.IncomingThreat == "2 threat on " + engine.DisplayName(s,main),
            "Threat windows identify the amount and scheme");
        s.Window = null;
        s.Decision = new(Guid.NewGuid().ToString(), s.Player.Id, player, "Remove threat", TimingWindow.Resolution,
            EffectKind.Divide, new[]{main, hazard}.Select(id => new DecisionOption(id, id, id,
                [new(EffectKind.RemoveThreat, player, id, 1)])).ToList(), IndirectAmount: 2);
        Require(Read(s).PendingDecision!.AllocationUnit == "threat", "Divided thwarting uses threat units");

        var ironMan = engine.CreateSandbox("resources", new("resources", "Resources", "",
            new("iron-man", "rhino"), Hand: [], Supports: ["01033"], DiscardPile: ["21183"]));
        var pepper = Read(ironMan).Players.Single().Value.AvailableResourceAbilities.Single(a=>a.SourceCardId=="01033");
        var symbols = pepper.ExtraResources.SelectMany(r=>Enumerable.Repeat(r.Symbol,r.Amount))
            .Concat(Enumerable.Repeat(pepper.ResourceType,pepper.Amount)).Order().ToArray();
        Require(pepper.Available && pepper.ExtraResourceType is null && symbols.SequenceEqual(["Energy","Mental","Physical"]),
            "Pepper Potts generates all three symbols from Shawarma exactly once");
        Console.WriteLine("I13 frozen DTO checks passed for sequence, icons, blanking, defense, threat and resources.");
    }

    public static async Task Playback(GameEngine engine, EngineProjection projection, GameState initial)
    {
        SessionCheckpoint? saved = null;
        var session = new SessionCoordinator(engine, initial, snapshot => { saved=snapshot; return Task.CompletedTask; });
        PinnedSnapshot Read(GameState state) => projection.Snapshot(state).Deserialize<PinnedSnapshot>(WireJson.Web)!;
        async Task<GameState> Advance(GameState from)
        {
            var result = await session.ExecuteAsync(new(CommandKind.Acknowledge, from.Player.Id,
                DecisionId: from.Acknowledgment!.Id, ExpectedRevision: from.Revision));
            return result.Accepted ? result.State : throw new Exception(result.Error);
        }

        var after = await Advance(initial);
        var first = Read(after).Beats;
        var threat = first.SelectMany(beat=>beat.Changes).Single(change=>change.Kind=="threat");
        if (threat.CardId!=Guid.Parse(initial.MainScheme.CardId) || threat.Delta!=after.MainScheme.Threat-initial.MainScheme.Threat)
            throw new Exception("Playback threat differs from the committed change");
        using var stored = JsonDocument.Parse(saved!.Current);
        if (stored.RootElement.TryGetProperty("PreviousCheckpoint", out _) || stored.RootElement.TryGetProperty("Beats", out _))
            throw new Exception("Playback data must stay out of checkpoints");
        var restored = new SessionCoordinator(engine, initial, saved:saved);
        var replay = await restored.ReadAsync(s=>Read(s).Beats);
        if (JsonSerializer.Serialize(replay)!=JsonSerializer.Serialize(first))
            throw new Exception("Restart changed the visible playback batch");
        var undo = await session.UndoAsync(after.Player.Id, after.Revision);
        if (!undo.Accepted || Read(undo.State).Beats.Count!=0)
            throw new Exception("Undo played a stale animation");
        var again = Read(await Advance(undo.State)).Beats;
        if (again.Count==0 || again.First().Seq<=first.Last().Seq)
            throw new Exception("Playback reused an event sequence after undo");
        Console.WriteLine("I14 frozen DTO checks passed for threat changes, restart, undo and replay.");
    }
}
