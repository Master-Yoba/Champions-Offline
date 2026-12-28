using System.Text.Json;
using System.Text.Json.Nodes;
using MarvelChampions.Local.Bots;
using MarvelChampions.Local.Compatibility;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Continuity;

internal static class BotSessionChecks
{
    private sealed class NullPublisher : IGameStatePublisher
    {
        public int Count;
        public Task PublishAsync(string gameId, JsonElement snapshot) { Interlocked.Increment(ref Count); return Task.CompletedTask; }
    }

    private sealed class FaultyBot : IBot
    {
        public string Name => "faulty";
        public Command Decide(GameEngine engine, GameState state, BotSettings settings) =>
            new(CommandKind.Attack, state.Player.Id, TargetId: "non-existent-target-id");
    }

    private sealed class BlockingBot(ManualResetEventSlim release) : IBot
    {
        public string Name => "blocking";
        public Command Decide(GameEngine engine, GameState state, BotSettings settings)
        {
            release.Wait(TimeSpan.FromSeconds(30));
            return new PlannerBot().Decide(engine, state, settings);
        }
    }

    private static string Logical(GameEngine engine, GameState s)
    {
        var node = JsonNode.Parse(engine.Checkpoint(s))!.AsObject();
        foreach (var key in new[] { "Revision", "Commands", "NextId", "Log" })
            node.Remove(key);
        foreach (var transient in new[] { "Decision", "Payment", "Window", "Activation", "Acknowledgment" })
        {
            if (node[transient] is JsonObject obj)
            {
                obj.Remove("Id");
                if (obj["Options"] is JsonArray arr)
                    foreach (var item in arr)
                        if (item is JsonObject opt) opt.Remove("Id");
            }
        }
        return node.ToJsonString();
    }

    private static JsonElement JsonBody(object obj) =>
        JsonSerializer.SerializeToElement(obj, new JsonSerializerOptions(JsonSerializerDefaults.Web));

    private static async Task<string> CreateBotGameAsync(GameEngine engine, EngineAdapter adapter, string owner, int firstPlayerSeat = 1, string focus = "Balanced")
    {
        var gameId = Guid.NewGuid().ToString();
        var smDeckId = engine.Catalog.Decks["spider-man-justice-core"].MarvelCdbDeckId;
        var cmDeckId = engine.Catalog.Decks["captain-marvel-leadership-core"].MarvelCdbDeckId;
        var req = new CompatibilityRequest("POST", "/api/game/local", JsonBody(new
        {
            gameId,
            players = new object[]
            {
                new { playerId = "local_1", heroId = "Spider-Man", aspect = "justice", marvelCdbDeckId = smDeckId, isBot = false },
                new { playerId = "local_2", heroId = "Captain Marvel", aspect = "leadership", marvelCdbDeckId = cmDeckId, isBot = true, botFocus = focus },
            },
            villainId = "rhino",
            modules = new[] { "Standard", "bomb-scare" },
            difficulty = "Standard",
            firstPlayerSeat,
        }), owner);
        var reply = await adapter.HandleAsync(req, CancellationToken.None);
        if (reply.StatusCode != 200)
            throw new Exception($"CreateBotGame failed ({reply.StatusCode}): {reply.Payload}");
        return gameId;
    }

    public static void Register(GameEngine engine, Action<string, Func<Task>> test, Action<bool, string> check)
    {
        var root = Directory.GetCurrentDirectory();

        test("B1.5 GameSetup.Bots omitted when empty and round-trips at SchemaVersion 9", async () =>
        {
            var plain = engine.Create(Guid.NewGuid().ToString(), 1);
            var plainJson = engine.Checkpoint(plain);
            check(!plainJson.Contains("\"Bots\"", StringComparison.Ordinal), "Empty Bots should be omitted from checkpoint JSON");
            check(plain.SchemaVersion == GameEngine.SchemaVersion, "SchemaVersion mismatch");

            var setup = new GameSetup("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"],
                Seats: [new("captain-marvel", "captain-marvel-leadership-core")],
                Bots: [new(2, "Threat")]);
            var withBots = engine.Create(Guid.NewGuid().ToString(), 1, setup: setup);
            var cp = engine.Checkpoint(withBots);
            check(cp.Contains("\"Bots\"", StringComparison.Ordinal), "Bots missing from checkpoint");
            var restored = engine.Restore(cp);
            check(restored.Setup.HasBots && restored.Setup.IsBotSeat(1) && !restored.Setup.IsBotSeat(0), "IsBotSeat mismatch after restore");
            check(restored.Setup.BotFocusFor(1) == "Threat", "BotFocusFor mismatch after restore");
            await Task.CompletedTask;
        });

        test("B1.5 save and resume mid-bot-turn resumes bot driver automatically", async () =>
        {
            var saveDir = Path.Combine(Path.GetTempPath(), "mc-b15-resume-" + Guid.NewGuid());
            Directory.CreateDirectory(saveDir);
            try
            {
                var owner = "owner-resume";
                string gameId;
                // Create a game where seat 2 (bot) acts first; use a long delay so we can save mid-bot-turn and dispose.
                using (var store = new LocalSaveStore(saveDir))
                using (var adapter = new EngineAdapter(root, new NullPublisher(), fixedSeed: 42, store: store, botMoveDelayMs: 5000))
                {
                    gameId = await CreateBotGameAsync(engine, adapter, owner, firstPlayerSeat: 2);
                    // Wait briefly for the bot to execute at least its mulligan or first move (or sit on its turn).
                    await Task.Delay(150);
                }

                // Reload a fresh EngineAdapter with delay=0: driver should resume and advance until it is the human's turn.
                using (var store2 = new LocalSaveStore(saveDir))
                using (var adapter2 = new EngineAdapter(root, new NullPublisher(), fixedSeed: 42, store: store2, botMoveDelayMs: 0))
                {
                    await adapter2.WaitForBotsAsync(gameId, owner);
                    var progress = JsonSerializer.SerializeToElement(await adapter2.Progress(gameId, owner));
                    check(progress.GetProperty("botError").ValueKind == JsonValueKind.Null, "Unexpected bot error on resume");
                    check(!progress.GetProperty("botActing").GetBoolean() || progress.GetProperty("complete").GetBoolean(),
                        "Bot driver did not finish its turn after reload");
                }
            }
            finally { Directory.Delete(saveDir, true); }
        });

        test("B1.5 undo across a bot chain rewinds to human move and replays identical bot moves", async () =>
        {
            var saveDir = Path.Combine(Path.GetTempPath(), "mc-b15-undo-" + Guid.NewGuid());
            Directory.CreateDirectory(saveDir);
            try
            {
                var owner = "owner-undo";
                using var store = new LocalSaveStore(saveDir);
                using var adapter = new EngineAdapter(root, new NullPublisher(), fixedSeed: 7, store: store, botMoveDelayMs: 0);
                var gameId = await CreateBotGameAsync(engine, adapter, owner, firstPlayerSeat: 1);

                // Human keeps opening hand -> bot mulligans -> returns to human Player phase.
                var mReply = await adapter.HandleAsync(new("POST", $"/api/game/{gameId}/mulligan", JsonBody(new { cardIdsToMulligan = Array.Empty<string>() }), owner), CancellationToken.None);
                check(mReply.StatusCode == 200, "Human mulligan failed: " + mReply.Payload);
                await adapter.WaitForBotsAsync(gameId, owner);

                var beforeEndTurn = await adapter.Checkpoint(gameId, owner);
                var beforeState = engine.Restore(beforeEndTurn!);
                check(beforeState.Phase == Phase.Player && beforeState.CurrentPlayer == 0, "Expected human seat 1 in Player phase");

                // Human ends turn -> bot (seat 2) plays its entire turn!
                var passReply = await adapter.HandleAsync(new("POST", $"/api/game/{gameId}/action", JsonBody(new { actionType = "Pass", playerId = "local_1" }), owner), CancellationToken.None);
                check(passReply.StatusCode == 200, "Human EndTurn failed: " + passReply.Payload);
                await adapter.WaitForBotsAsync(gameId, owner);

                var afterFirstRun = engine.Restore((await adapter.Checkpoint(gameId, owner))!);
                check(afterFirstRun.Revision > beforeState.Revision + 1, "Bot should have executed multiple moves after human EndTurn");

                // Human undoes 1 step -> must rewind across the ENTIRE bot chain back to before human's EndTurn!
                var undoReply = await adapter.HandleAsync(new("POST", $"/api/game/{gameId}/undo", null, owner), CancellationToken.None);
                check(undoReply.StatusCode == 200, "Human undo failed: " + undoReply.Payload);
                var afterUndo = engine.Restore((await adapter.Checkpoint(gameId, owner))!);
                check(Logical(engine, afterUndo) == Logical(engine, beforeState), "Undo did not rewind to before human's EndTurn");

                // Human replays EndTurn -> bot must produce the exact same logical state!
                var passAgain = await adapter.HandleAsync(new("POST", $"/api/game/{gameId}/action", JsonBody(new { actionType = "Pass", playerId = "local_1" }), owner), CancellationToken.None);
                check(passAgain.StatusCode == 200, "Replay EndTurn failed");
                await adapter.WaitForBotsAsync(gameId, owner);

                var afterSecondRun = engine.Restore((await adapter.Checkpoint(gameId, owner))!);
                check(Logical(engine, afterSecondRun) == Logical(engine, afterFirstRun), "Bot replay after undo diverged from original bot chain");
            }
            finally { Directory.Delete(saveDir, true); }
        });

        test("B1.5 focus change survives save/reload and is restored on undo", async () =>
        {
            var saveDir = Path.Combine(Path.GetTempPath(), "mc-b15-focus-" + Guid.NewGuid());
            Directory.CreateDirectory(saveDir);
            try
            {
                var owner = "owner-focus";
                string gameId;
                using (var store = new LocalSaveStore(saveDir))
                using (var adapter = new EngineAdapter(root, new NullPublisher(), fixedSeed: 11, store: store, botMoveDelayMs: 0))
                {
                    gameId = await CreateBotGameAsync(engine, adapter, owner, firstPlayerSeat: 1, focus: "Balanced");
                    var (st, _) = await adapter.SetBotFocusAsync(gameId, owner, 2, "Threat");
                    check(st == 200, "SetBotFocus Threat failed");

                    // Human mulligans while focus is Threat (records frame with focus=Threat).
                    var mReply = await adapter.HandleAsync(new("POST", $"/api/game/{gameId}/mulligan", JsonBody(new { cardIdsToMulligan = Array.Empty<string>() }), owner), CancellationToken.None);
                    check(mReply.StatusCode == 200, "Mulligan failed");
                    await adapter.WaitForBotsAsync(gameId, owner);

                    // Change focus to Villain, then human changes form (records frame with focus=Villain).
                    var (st2, _) = await adapter.SetBotFocusAsync(gameId, owner, 2, "Villain");
                    check(st2 == 200, "SetBotFocus Villain failed");
                    var flip = await adapter.HandleAsync(new("POST", $"/api/game/{gameId}/action", JsonBody(new { actionType = "ChangeForm", playerId = "local_1" }), owner), CancellationToken.None);
                    check(flip.StatusCode == 200, "ChangeForm failed");
                }

                // Reload from disk: focus should still be Villain.
                using (var store2 = new LocalSaveStore(saveDir))
                using (var adapter2 = new EngineAdapter(root, new NullPublisher(), fixedSeed: 11, store: store2, botMoveDelayMs: 0))
                {
                    var botsBefore = JsonSerializer.SerializeToElement(await adapter2.GetBotsAsync(gameId, owner));
                    check(botsBefore.GetProperty("bots")[0].GetProperty("focus").GetString() == "Villain", "Focus did not survive save/reload");

                    // Undo 2 human steps (back to before Mulligan when focus was Threat).
                    var undoReply = await adapter2.HandleAsync(new("POST", $"/api/game/{gameId}/undo", null, owner) { Query = new Dictionary<string, string> { ["steps"] = "2" } }, CancellationToken.None);
                    check(undoReply.StatusCode == 200, "Undo 2 steps failed: " + undoReply.Payload);

                    var botsAfter = JsonSerializer.SerializeToElement(await adapter2.GetBotsAsync(gameId, owner));
                    check(botsAfter.GetProperty("bots")[0].GetProperty("focus").GetString() == "Threat",
                        "Focus was not restored on undo: " + botsAfter.ToString());
                }
            }
            finally { Directory.Delete(saveDir, true); }
        });

        test("B1.5 host refuses human gameplay commands while bot acts, but allows concede", async () =>
        {
            var owner = "owner-refuse";
            using var release = new ManualResetEventSlim(false);
            try
            {
                using var adapter = new EngineAdapter(root, new NullPublisher(), fixedSeed: 3, botMoveDelayMs: 0, bot: new BlockingBot(release));
                var gameId = await CreateBotGameAsync(engine, adapter, owner, firstPlayerSeat: 2);

                // Seat 2 (bot) is currently acting; a human action must be rejected with 409.
                var blocked = await adapter.HandleAsync(new("POST", $"/api/game/{gameId}/action", JsonBody(new { actionType = "Pass", playerId = "local_2" }), owner), CancellationToken.None);
                check(blocked.StatusCode == 409, $"Expected 409 while bot acts, got {blocked.StatusCode}: {blocked.Payload}");

                // Concede stays with the human and succeeds even while the bot is acting.
                var concede = await adapter.HandleAsync(new("POST", $"/api/game/{gameId}/concede", null, owner), CancellationToken.None);
                check(concede.StatusCode == 200, $"Expected 200 on human concede while bot acts, got {concede.StatusCode}: {concede.Payload}");
            }
            finally { release.Set(); }
        });

        test("B1.5 D035 human can choose bot character to defend, and bot answers window during human turn", async () =>
        {
            // Verify D035: during a real villain attack on human seat 1, ready bot seat 2 hero is offered as a legal defender.
            var setup = new GameSetup("captain-marvel", "captain-marvel-leadership-core", "rhino", "standard", ["bomb_scare"],
                Seats: [new("spider-man", "spider-man-justice-core")],
                Bots: [new(2, "Balanced")]);
            var s = engine.Create(Guid.NewGuid().ToString(), 5, setup: setup);
            s = engine.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [])).State;
            s = engine.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [])).State;
            s = engine.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)).State;
            s = engine.Apply(s, new(CommandKind.EndTurn, s.Player.Id)).State;
            s = engine.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)).State;
            s = engine.Apply(s, new(CommandKind.EndTurn, s.Player.Id)).State;
            while (s.Phase == Phase.Discard)
            {
                var p = engine.DescribePending(s);
                s = p.CanConfirmDiscard
                    ? engine.Apply(s, MoveCommands.ConfirmDiscard(p.PlayerId)).State
                    : engine.Apply(s, MoveCommands.DiscardCard(p.PlayerId, p.DiscardableHandCards[0])).State;
            }
            while (s.Acknowledgment is not null || s.Window is not null)
                s = s.Acknowledgment is not null
                    ? engine.Apply(s, MoveCommands.Acknowledge(s.Player.Id, s.Acknowledgment.Id)).State
                    : engine.Apply(s, MoveCommands.PassWindow(s.Player.Id, s.Window!.Id)).State;
            var pending = engine.DescribePending(s);
            check(pending.Kind == PendingMoveKind.Defend && pending.PlayerIndex == 0, $"Expected human defense prompt, got {pending.Kind}");
            check(pending.Defenders!.Contains(s.Players[1].IdentityId), "D035: human should be able to choose bot hero to defend");

            // Verify bot answers a window/decision on its seat automatically via BotSessionDriver.
            var s2 = engine.Create(Guid.NewGuid().ToString(), 9, setup: setup);
            s2 = engine.Apply(s2, new(CommandKind.Mulligan, s2.Player.Id, CardIds: [])).State;
            s2 = engine.Apply(s2, new(CommandKind.Mulligan, s2.Player.Id, CardIds: [])).State;
            // Create a ThreatPlacement window owned by bot seat 2 during human seat 1's turn.
            s2.CurrentPlayer = 1;
            s2.Window = new() { Id = Operations.NextId(s2), Kind = WindowKind.ThreatPlacement, SourceId = s2.Villain.CardId, TargetId = s2.MainScheme.CardId, Amount = 1 };
            var coord = new SessionCoordinator(engine, s2);
            using var driver = new BotSessionDriver(engine, delayMs: 0);
            driver.Kick(s2.GameId, coord, _ => Task.CompletedTask);
            await driver.WaitIdleAsync(s2.GameId, coord);
            var resolved = await coord.ReadAsync(x => x);
            check(resolved.Window is null && driver.ErrorFor(s2.GameId) is null, "Bot did not answer window cleanly");
        });

        test("B1.5 rejected bot command stops driver, writes evidence, and reports error", async () =>
        {
            var evDir = Path.Combine(Path.GetTempPath(), "mc-b15-err-" + Guid.NewGuid());
            Directory.CreateDirectory(evDir);
            try
            {
                var owner = "owner-err";
                using var adapter = new EngineAdapter(root, new NullPublisher(), fixedSeed: 1, botMoveDelayMs: 0, bot: new FaultyBot(), botEvidenceDir: evDir);
                var gameId = await CreateBotGameAsync(engine, adapter, owner, firstPlayerSeat: 2);
                await adapter.WaitForBotsAsync(gameId, owner);

                var err = adapter.BotErrorFor(gameId);
                check(!string.IsNullOrEmpty(err), "Expected bot error to be recorded");
                var files = Directory.GetFiles(evDir, $"bot-error-{gameId}-*.json");
                check(files.Length == 1, $"Expected 1 error evidence file, found {files.Length}");
                var progress = JsonSerializer.SerializeToElement(await adapter.Progress(gameId, owner));
                check(progress.GetProperty("botError").GetString() == err, "Progress did not surface botError");
            }
            finally { Directory.Delete(evDir, true); }
        });
    }
}
