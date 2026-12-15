using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class LobbyInfoEvent
{
	public string GameId { get; set; } = string.Empty;

	public bool IsStarted { get; set; }

	public List<LobbyPlayerInfo> Players { get; set; } = new List<LobbyPlayerInfo>();

	public DateTime Timestamp { get; set; }
}
