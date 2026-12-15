using System.Text.Json;
using MarvelChampions.Local.Compatibility;
using Microsoft.AspNetCore.SignalR;

namespace MarvelChampions.Local.Host;

public sealed class GameHub(IEnumerable<IGameSessionAccess> adapters, LocalOwners owners) : Hub
{
    private IGameSessionAccess Driver => adapters.SingleOrDefault() ?? throw new HubException("Local game backend is disabled");
    private string? Owner => owners.Resolve(Context.GetHttpContext());
    public async Task JoinGame(string gameId, string playerId, string heroId)
    {
        if (!Driver.IsPlayer(gameId, playerId, Owner) || heroId is not ("" or "spider-man"))
            throw new HubException("Local demonstration not found");
        await Groups.AddToGroupAsync(Context.ConnectionId, gameId);
        await GetGameState(gameId);
    }
    public Task LeaveGame(string gameId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, gameId);
    public async Task GetGameState(string gameId)
    {
        try { await Driver.SendStateAsync(gameId, Owner, state => Clients.Caller.SendAsync("StateUpdated", state)); }
        catch (InvalidOperationException error) { throw new HubException(error.Message); }
    }
}

public sealed class GameStatePublisher(IHubContext<GameHub> hub) : IGameStatePublisher
{
    public Task PublishAsync(string gameId, JsonElement snapshot) => hub.Clients.Group(gameId).SendAsync("StateUpdated", snapshot);
}

public sealed class FixtureHub(IFixtureScenarioDriver driver, IClientEventSink sink) : Hub
{
    public FixtureCursor OpenFixture(string fixtureId)
    {
        try { return driver.Open(fixtureId, Context.ConnectionId); }
        catch (FixtureRejectedException error) { throw new HubException(error.Message); }
    }

    public async Task<FixtureCursor> Advance(string sessionId, string stepId, JsonElement input)
    {
        FixtureTransition transition;
        try { transition = driver.Advance(sessionId, Context.ConnectionId, stepId, input); }
        catch (FixtureRejectedException error) { throw new HubException(error.Message); }
        // Await each event in fixture order. SignalR serializes invocations per connection.
        // This is not transactional replay: a transport failure invalidates this exercise.
        await sink.SendAsync(Context.ConnectionId, transition.Events, Context.ConnectionAborted);
        return transition.Cursor;
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        driver.RemoveOwner(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }
}

public sealed class FixtureEventSink(IHubContext<FixtureHub> hub) : IClientEventSink
{
    public async Task SendAsync(string connectionId, IReadOnlyList<ClientEvent> events, CancellationToken cancellationToken)
    {
        foreach (var message in events)
            await hub.Clients.Client(connectionId).SendCoreAsync(message.Name, [message.Payload], cancellationToken);
    }
}
