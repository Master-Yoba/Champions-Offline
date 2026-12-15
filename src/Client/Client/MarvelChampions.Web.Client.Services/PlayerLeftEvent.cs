using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class PlayerLeftEvent
{
	public string PlayerId { get; set; } = string.Empty;

	public DateTime Timestamp { get; set; }

	public List<LobbyPlayerInfo> Players { get; set; } = new List<LobbyPlayerInfo>();
}
