using System;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Services;

public class GameResetEvent
{
	public string GameId { get; set; } = string.Empty;

	public GameStateSnapshot? NewState { get; set; }

	public DateTime Timestamp { get; set; }
}
