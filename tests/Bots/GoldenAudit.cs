using System.Text.Json;
using MarvelChampions.Local.Bots;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.BotHarness;

public sealed record GoldenResult(string Name, string Category, bool Passed, string Detail);
public sealed record AuditSnapshot(string Id, string Description, string CheckpointJson, List<string> ForbiddenCommandJson, string? Focus = null);

public static class GoldenAudit
{
    public sealed record GoldenCase(
        string Name,
        string Category,
        Func<GameEngine, GameState> BuildState,
        Func<GameEngine, GameState, Command, GameState, bool> Verify,
        BotSettings? Settings = null);

    public static List<GoldenResult> RunGolden(GameEngine engine, IBot bot, bool strictTactics = false)
    {
        var cases = BuildCases();
        var results = new List<GoldenResult>();
        foreach (var c in cases)
        {
            var state = c.BuildState(engine);
            var settings = c.Settings ?? BotSettings.Default;
            var cmd = bot.Decide(engine, state, settings);
            var applied = engine.Apply(engine.Restore(engine.Checkpoint(state)), cmd);
            if (!applied.Accepted)
            {
                results.Add(new(c.Name, c.Category, false, $"Illegal command {cmd.Kind}: {applied.Error}"));
                continue;
            }
            var ok = !strictTactics || c.Verify(engine, state, cmd, applied.State);
            results.Add(new(c.Name, c.Category, ok, ok ? $"ok ({cmd.Kind})" : $"tactical check failed ({cmd.Kind}, src={cmd.SourceId}, tgt={cmd.TargetId})"));
        }
        return results;
    }

    public static List<GoldenResult> RunAudit(GameEngine engine, IBot bot, string root)
    {
        var dir = Path.Combine(root, "tests/Bots/audit");
        var results = new List<GoldenResult>();
        if (!Directory.Exists(dir)) return results;

        foreach (var file in Directory.GetFiles(dir, "*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            var snap = JsonSerializer.Deserialize<AuditSnapshot>(File.ReadAllText(file), GameEngine.CheckpointJson)
                ?? throw new InvalidDataException($"Invalid audit snapshot: {file}");
            var state = engine.Restore(snap.CheckpointJson);
            var settings = BotSettings.TryParseFocus(snap.Focus, out var focus)
                ? BotSettings.Uniform(focus)
                : BotSettings.Default;
            var cmd = bot.Decide(engine, state, settings);
            var applied = engine.Apply(engine.Restore(snap.CheckpointJson), cmd);
            if (!applied.Accepted)
            {
                results.Add(new(snap.Id, "audit", false, $"Illegal command {cmd.Kind}: {applied.Error}"));
                continue;
            }
            var cmdJson = JsonSerializer.Serialize(cmd, GameEngine.CheckpointJson);
            var forbidden = snap.ForbiddenCommandJson.Contains(cmdJson);
            results.Add(new(snap.Id, "audit", !forbidden, forbidden ? $"Repeated forbidden move: {cmdJson}" : $"ok ({cmd.Kind})"));
        }
        return results;
    }

    private static void EmptyHand(GameState s)
    {
        foreach (var id in s.Zones[Zone.Hand].ToList())
        {
            s.Zones[Zone.Hand].Remove(id);
            s.Cards[id] = s.Cards[id] with { Zone = Zone.PlayerDiscard };
            s.Zones[Zone.PlayerDiscard].Add(id);
        }
    }

    // Full B1.3 tactical golden suite: lethal, replies (villain survival), planning (sequencing & focus), mulligan.
    private static List<GoldenCase> BuildCases()
    {
        return
        [
            new(
                "lethal-basic-finish",
                "lethal",
                e =>
                {
                    var s = e.Create("golden-lethal-1", 1, setup: new("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"]));
                    s = e.Apply(s, MoveCommands.Mulligan(s.Player.Id, [])).State;
                    s = e.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)).State;
                    s.Villain.Stage = 2;
                    s.Villain.Health = 2;
                    return s;
                },
                (_, _, cmd, after) => (after.Phase == Phase.GameOver && after.Result == "Victory") || cmd.Kind == CommandKind.Attack),
            new(
                "lethal-clear-tough-for-win",
                "lethal",
                e =>
                {
                    var s = e.Create("golden-lethal-2", 1, setup: new("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"]));
                    s = e.Apply(s, MoveCommands.Mulligan(s.Player.Id, [])).State;
                    s = e.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)).State;
                    EmptyHand(s);
                    s.Villain.Stage = 2;
                    s.Villain.Health = 2;
                    s.Villain.Status.Tough = 1;
                    // Put Black Cat (ready ally) in play to ping Tough, then Spider-Man finishes Rhino.
                    var cat = s.Cards.Values.First(c => c.DefinitionId == "01002");
                    s.Zones[cat.Zone].Remove(cat.Id);
                    s.Cards[cat.Id] = cat with { Zone = Zone.Allies, Ready = true };
                    s.Zones[Zone.Allies].Add(cat.Id);
                    return s;
                },
                (_, _, cmd, _) => cmd.Kind is CommandKind.AllyAttack or CommandKind.Attack),
            new(
                "replies-urgent-scheme-thwart",
                "replies",
                e =>
                {
                    var s = e.Create("golden-reply-1", 2, setup: new("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"]));
                    s = e.Apply(s, MoveCommands.Mulligan(s.Player.Id, [])).State;
                    s = e.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)).State;
                    EmptyHand(s);
                    s.MainScheme.Threat = s.MainScheme.Limit - 1;
                    return s;
                },
                (_, before, _, after) => after.MainScheme.Threat < before.MainScheme.Threat),
            new(
                "replies-safety-beats-villain-focus",
                "replies",
                e =>
                {
                    var s = e.Create("golden-reply-safety", 2, setup: new("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"]));
                    s = e.Apply(s, MoveCommands.Mulligan(s.Player.Id, [])).State;
                    s = e.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)).State;
                    EmptyHand(s);
                    s.MainScheme.Threat = s.MainScheme.Limit - 1;
                    return s;
                },
                (_, before, _, after) => after.MainScheme.Threat < before.MainScheme.Threat,
                BotSettings.Uniform(BotFocus.Villain)),
            new(
                "replies-avoid-alter-ego-schemeout",
                "replies",
                e =>
                {
                    var s = e.Create("golden-reply-ae", 5, setup: new("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"]));
                    s = e.Apply(s, MoveCommands.Mulligan(s.Player.Id, [])).State;
                    s = e.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)).State;
                    EmptyHand(s);
                    s.Cards[s.Player.IdentityId].Ready = false;
                    s.MainScheme.Threat = s.MainScheme.Limit - 2;
                    return s;
                },
                (_, _, cmd, _) => cmd.Kind != CommandKind.ChangeForm),
            new(
                "planning-focus-threat-thwarts",
                "planning",
                e =>
                {
                    var s = e.Create("golden-focus-1", 6, setup: new("captain-marvel", "captain-marvel-leadership-core", "rhino", "standard", ["bomb_scare"]));
                    s = e.Apply(s, MoveCommands.Mulligan(s.Player.Id, [])).State;
                    s = e.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)).State;
                    EmptyHand(s);
                    s.MainScheme.Threat = 2;
                    return s;
                },
                (_, _, cmd, _) => cmd.Kind == CommandKind.Thwart,
                BotSettings.Uniform(BotFocus.Threat)),
            new(
                "planning-focus-villain-attacks",
                "planning",
                e =>
                {
                    var s = e.Create("golden-focus-2", 6, setup: new("captain-marvel", "captain-marvel-leadership-core", "rhino", "standard", ["bomb_scare"]));
                    s = e.Apply(s, MoveCommands.Mulligan(s.Player.Id, [])).State;
                    s = e.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)).State;
                    EmptyHand(s);
                    s.MainScheme.Threat = 2;
                    return s;
                },
                (_, _, cmd, _) => cmd.Kind == CommandKind.Attack,
                BotSettings.Uniform(BotFocus.Villain)),
            new(
                "planning-exact-change-payment",
                "planning",
                e =>
                {
                    var s = e.Create("golden-exact-pay", 7, setup: new("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"]));
                    s = e.Apply(s, MoveCommands.Mulligan(s.Player.Id, [])).State;
                    s = e.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)).State;
                    EmptyHand(s);
                    // Put Web-Shooter (cost 1), Genius (2 resources), and Haymaker (1 resource) in hand, then initiate Web-Shooter.
                    foreach (var code in new[] { "01008", "01089", "01087" })
                    {
                        var c = s.Cards.Values.First(x => x.DefinitionId == code && x.Zone != Zone.Hand);
                        s.Zones[c.Zone].Remove(c.Id);
                        s.Cards[c.Id] = c with { Zone = Zone.Hand };
                        s.Zones[Zone.Hand].Add(c.Id);
                    }
                    var webShooter = s.Zones[Zone.Hand].First(id => s.Cards[id].DefinitionId == "01008");
                    s = e.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, webShooter)).State;
                    return s;
                },
                (e, s, cmd, _) => cmd.Kind == CommandKind.PlayCard && cmd.CardIds is { Count: 1 } && e.Definition(s, cmd.CardIds[0]).Id == "01087"),
            new(
                "replies-aunt-may-heals-in-alter-ego",
                "replies",
                e =>
                {
                    var s = e.Create("golden-aunt-may", 8, setup: new("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"]));
                    s = e.Apply(s, MoveCommands.Mulligan(s.Player.Id, [])).State;
                    EmptyHand(s);
                    s.Player.Health = 4;
                    var auntMay = s.Cards.Values.First(x => x.DefinitionId == "01006");
                    s.Zones[auntMay.Zone].Remove(auntMay.Id);
                    s.Cards[auntMay.Id] = auntMay with { Zone = Zone.Supports, Ready = true };
                    s.Zones[Zone.Supports].Add(auntMay.Id);
                    return s;
                },
                (e, s, cmd, after) => cmd.Kind == CommandKind.UseAbility && cmd.SourceId is not null && e.Definition(s, cmd.SourceId).Id == "01006" && after.Player.Health == 8),
            new(
                "mulligan-valid-opening",
                "mulligan",
                e => e.Create("golden-mulligan-1", 3, setup: new("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"])),
                (_, _, cmd, after) => cmd.Kind == CommandKind.Mulligan && after.Phase == Phase.Player),
        ];
    }
}
