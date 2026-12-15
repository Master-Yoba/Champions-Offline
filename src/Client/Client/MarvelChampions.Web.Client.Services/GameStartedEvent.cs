using System;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Services;

public class GameStartedEvent
{
	public string GameId { get; set; } = string.Empty;

	public GameStateSnapshot? InitialState { get; set; }

	public DateTime Timestamp { get; set; }
}
