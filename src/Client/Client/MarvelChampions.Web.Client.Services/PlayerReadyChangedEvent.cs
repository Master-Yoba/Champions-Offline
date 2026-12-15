using System;

namespace MarvelChampions.Web.Client.Services;

public class PlayerReadyChangedEvent
{
	public string PlayerId { get; set; } = string.Empty;

	public string? HeroId { get; set; }

	public bool IsReady { get; set; }

	public DateTime Timestamp { get; set; }

	public bool AllPlayersReady { get; set; }
}
