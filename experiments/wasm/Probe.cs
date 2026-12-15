using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MarvelChampions.Local.Engine;

// The same source runs under native .NET and browser-wasm. No HTTP, SignalR or desktop DTOs.
sealed class Probe(string root)
{
    private readonly GameEngine engine = new(new Catalog(root));
    private GameState state = null!;
    private List<Command> commands = [];

    public string CatalogInfo() => JsonSerializer.Serialize(new
    {
        fingerprint = engine.Catalog.Fingerprint,
        supportedHash = Hash(string.Join(",", engine.Catalog.Supported.Order(StringComparer.Ordinal))),
        heroes = engine.Catalog.SupportedIdentityList.Count,
        scenarios = engine.Catalog.SupportedScenarioList.Count,
        cards = engine.Catalog.Supported.Count,
        setups = engine.Catalog.Setups.Count
    });

    private static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    public string Oracle()
    {
        // Exercise the existing engine test harness, including its invalid-command probes.
        var games = new List<object>();
        foreach (uint seed in new uint[] { 1, 2 })
        {
            var result = new Fuzzer(engine).Play(GameSetup.Default, seed, new Fuzzer.Coverage());
            if (!result.Passed) throw new InvalidDataException(result.Failure);
            games.Add(result);
        }
        // Independent, byte-for-byte checkpoint comparisons after every command of the opening.
        var kit = new Kit(engine);
        var s = engine.Create("test-game", 1);
        var hashes = new List<string>();
        void Record(GameState current)
        {
            var json = engine.Checkpoint(current);
            Kit.Check(engine.Checkpoint(engine.Restore(json)) == json, "Checkpoint round trip");
            hashes.Add(Hash(json));
        }
        Record(s);
        s = kit.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
        Record(s);
        Kit.Check(!engine.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)).Accepted,
            "Alter ego cannot attack");
        s = kit.Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
        Record(s);
        s = kit.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId));
        Record(s);
        s = kit.Settle(kit.EndTurn(s));
        Kit.Check(s.Turn == 2 && s.Phase == Phase.Player, "Expected a complete first round");
        Record(s);
        return JsonSerializer.Serialize(new { catalog = JsonSerializer.Deserialize<JsonElement>(CatalogInfo()), hashes, games });
    }

    public string Start(string save)
    {
        state = save.Length == 0 ? engine.Create("wasm-probe", 1) : engine.Restore(save);
        return View();
    }

    public string Act(int index)
    {
        if (index < 0 || index >= commands.Count) throw new ArgumentOutOfRangeException(nameof(index));
        var result = engine.Apply(state, commands[index]);
        if (!result.Accepted) throw new InvalidOperationException(result.Error);
        state = result.State;
        return View();
    }

    private string View()
    {
        var s = state;
        var checkpoint = engine.Checkpoint(s);
        string Name(string? id) => id != null && s.Cards.ContainsKey(id) ? engine.Definition(s, id).Name : "";
        commands = s.Phase == Phase.GameOver ? [] : s.Phase == Phase.Mulligan
            ? [new(CommandKind.Mulligan, s.Player.Id, CardIds: [])]
            : new Fuzzer(engine).Candidates(s, new Random((int)s.Revision), false).Select(c => c.Command).ToList();
        string Label(Command c)
        {
            var target = Name(c.TargetId);
            var source = Name(c.SourceId);
            return c.Kind switch
            {
                CommandKind.Mulligan => "Keep opening hand",
                CommandKind.ChangeForm => "Change form",
                CommandKind.InitiatePlay => "Play " + source,
                CommandKind.PlayCard => "Pay with " + string.Join(", ", (c.CardIds ?? []).Concat(c.ResourceAbilityIds ?? []).Select(Name).DefaultIfEmpty("no cards")),
                CommandKind.EndTurn => "End turn",
                CommandKind.Interrupt when c.SourceId == null => "Pass",
                CommandKind.Defend when c.TargetId == "none" => "Take attack",
                CommandKind.Choose => s.Decision?.Options.FirstOrDefault(o => o.Id == c.ChoiceId)?.Label ?? "Accept selection",
                _ => string.Join(" · ", new[] { c.Kind.ToString(), source, target }.Where(x => x.Length > 0))
            };
        }
        return JsonSerializer.Serialize(new
        {
            checkpoint, hash = Hash(checkpoint), heap = GC.GetTotalMemory(false),
            turn = s.Turn, phase = s.Phase.ToString(), revision = s.Revision, result = s.Result,
            player = Name(s.Player.IdentityId), hp = s.Player.Health, form = s.Player.Form.ToString(),
            enemy = Name(s.Villain.CardId), enemyHp = s.Villain.Health,
            threat = s.MainScheme.Threat, limit = s.MainScheme.Limit,
            hand = s.Zones[Zone.Hand].Select(Name), actions = commands.Select(Label),
            prompt = s.Acknowledgment?.Message ?? s.Decision?.Prompt ?? s.Events.LastOrDefault()?.Message
        });
    }
}
