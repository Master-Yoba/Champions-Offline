using System.Collections.Concurrent;
using System.Text.Json;
using MarvelChampions.Local.Bots;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Compatibility;

// Background bot turn driver (B1.5):
// Runs while the active seat is a bot and the game is not over:
// 1. Reads a snapshot + effective bot focuses inside the SessionCoordinator gate.
// 2. Computes IBot.Decide outside the gate on the snapshot copy.
// 3. Executes the move with ExpectedRevision and publishes the updated board.
// 4. Pauses botMoveDelayMs (default 800ms, 0 in tests) before the next bot move.
// If a bot move is rejected for a non-stale reason, stops the driver for that game,
// writes diagnostic evidence, and surfaces the error on the board.
public sealed class BotSessionDriver : IDisposable
{
    public const int DefaultDelayMs = 800;
    private readonly GameEngine engine;
    private readonly IBot bot;
    private readonly int delayMs;
    private readonly string evidenceDir;
    private readonly CancellationTokenSource lifetime = new();
    private readonly ConcurrentDictionary<string, int> running = new();
    private readonly ConcurrentDictionary<string, string> errors = new();

    public BotSessionDriver(GameEngine engine, IBot? bot = null, int delayMs = DefaultDelayMs, string? evidenceDir = null)
    {
        this.engine = engine;
        this.bot = bot ?? new PlannerBot();
        this.delayMs = Math.Max(0, delayMs);
        this.evidenceDir = evidenceDir ?? Path.Combine(Directory.GetCurrentDirectory(), ".local", "evidence", "b1");
    }

    public string? ErrorFor(string gameId) => errors.TryGetValue(gameId, out var err) ? err : null;
    public void ClearError(string gameId) => errors.TryRemove(gameId, out _);
    public bool IsRunning(string gameId) => running.ContainsKey(gameId);

    // Ensures a single driver loop is active for this game whenever the current seat is a bot.
    public void Kick(string gameId, SessionCoordinator coordinator, Func<GameState, Task> publish)
    {
        if (lifetime.IsCancellationRequested || errors.ContainsKey(gameId)) return;
        if (!running.TryAdd(gameId, 1)) return;
        _ = Task.Run(() => RunLoopAsync(gameId, coordinator, publish), lifetime.Token);
    }

    // Awaits until the bot finishes acting on this game (or errors / game ends). Used by tests.
    public async Task WaitIdleAsync(string gameId, SessionCoordinator coordinator, CancellationToken cancellation = default)
    {
        while (!cancellation.IsCancellationRequested)
        {
            if (errors.ContainsKey(gameId)) return;
            var botTurn = await coordinator.ReadAsync(s => !coordinator.Forgotten && s.Phase != Phase.GameOver && s.Setup.IsBotSeat(s.CurrentPlayer), cancellation);
            if (!botTurn && !running.ContainsKey(gameId)) return;
            await Task.Delay(5, cancellation);
        }
    }

    private async Task RunLoopAsync(string gameId, SessionCoordinator coordinator, Func<GameState, Task> publish)
    {
        try
        {
            while (!lifetime.IsCancellationRequested && !coordinator.Forgotten && !errors.ContainsKey(gameId))
            {
                var snapshot = await coordinator.ReadAsync(s => s, lifetime.Token);
                if (snapshot.Phase == Phase.GameOver || !snapshot.Setup.IsBotSeat(snapshot.CurrentPlayer))
                    break;

                var focusMap = await coordinator.ReadBotFocusesAsync(lifetime.Token);
                var settings = BuildSettings(snapshot, focusMap);

                // Compute the move strictly outside the SessionCoordinator gate on the snapshot copy.
                Command move;
                try
                {
                    move = bot.Decide(engine, snapshot, settings) with { ExpectedRevision = snapshot.Revision };
                }
                catch (Exception ex)
                {
                    RecordBotError(gameId, snapshot, null, $"Bot decision exception: {ex.Message}");
                    break;
                }

                var result = await coordinator.ExecuteAsync(move, publish, lifetime.Token);
                if (!result.Accepted)
                {
                    // If a human concurrently undid or conceded, revision moved — simply re-read and re-evaluate.
                    if (result.State.Revision != snapshot.Revision || coordinator.Forgotten || result.State.Phase == Phase.GameOver)
                        continue;

                    RecordBotError(gameId, snapshot, move, result.Error ?? "Rejected bot command");
                    break;
                }

                if (result.State.Phase == Phase.GameOver || !result.State.Setup.IsBotSeat(result.State.CurrentPlayer))
                    break;

                if (delayMs > 0)
                    await Task.Delay(delayMs, lifetime.Token);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            errors[gameId] = $"Bot driver stopped unexpectedly: {ex.Message}";
        }
        finally
        {
            running.TryRemove(gameId, out _);
            // Re-check once after releasing the running flag so a concurrent human move right as we exited isn't missed.
            if (!lifetime.IsCancellationRequested && !coordinator.Forgotten && !errors.ContainsKey(gameId))
            {
                try
                {
                    var check = await coordinator.ReadAsync(s => s.Phase != Phase.GameOver && s.Setup.IsBotSeat(s.CurrentPlayer), lifetime.Token);
                    if (check) Kick(gameId, coordinator, publish);
                }
                catch { }
            }
        }
    }

    private static BotSettings BuildSettings(GameState state, Dictionary<int, string> focusMap)
    {
        var seats = new Dictionary<int, BotFocus>();
        foreach (var (seatNum, focusText) in focusMap)
        {
            if (BotSettings.TryParseFocus(focusText, out var parsed))
                seats[seatNum - 1] = parsed;
        }
        return new BotSettings(seats);
    }

    private void RecordBotError(string gameId, GameState snapshot, Command? command, string reason)
    {
        var message = $"Computer player error on seat {snapshot.CurrentPlayer + 1} (rev {snapshot.Revision}): {reason}";
        try
        {
            Directory.CreateDirectory(evidenceDir);
            var file = Path.Combine(evidenceDir, $"bot-error-{gameId}-rev{snapshot.Revision}.json");
            var payload = new
            {
                recordedAtUtc = DateTime.UtcNow,
                gameId,
                revision = snapshot.Revision,
                seat = snapshot.CurrentPlayer + 1,
                error = reason,
                command,
                checkpoint = engine.Checkpoint(snapshot),
            };
            File.WriteAllText(file, JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }) + "\n");
        }
        catch { }
        errors[gameId] = message;
    }

    public void Dispose()
    {
        lifetime.Cancel();
        lifetime.Dispose();
    }
}
