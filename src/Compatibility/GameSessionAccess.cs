using System.Text.Json;
namespace MarvelChampions.Local.Compatibility;

public interface IGameSessionAccess
{
    bool IsPlayer(string gameId, string playerId, string? owner);
    Task SendStateAsync(string gameId, string? owner, Func<JsonElement, Task> send);
}
