using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class PlayerJoinedEvent
{
	public string PlayerId { get; set; } = string.Empty;

	public string HeroId { get; set; } = string.Empty;

	public string ConnectionId { get; set; } = string.Empty;

	public DateTime Timestamp { get; set; }

	public List<LobbyPlayerInfo> Players { get; set; } = new List<LobbyPlayerInfo>();
}
