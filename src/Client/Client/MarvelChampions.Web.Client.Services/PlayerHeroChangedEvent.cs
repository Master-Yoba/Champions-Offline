using System;

namespace MarvelChampions.Web.Client.Services;

public class PlayerHeroChangedEvent
{
	public string PlayerId { get; set; } = string.Empty;

	public string HeroId { get; set; } = string.Empty;

	public DateTime Timestamp { get; set; }
}
