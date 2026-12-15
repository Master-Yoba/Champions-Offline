using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class ResumableGameDto
{
	public string GameId { get; set; } = string.Empty;

	public string HeroName { get; set; } = string.Empty;

	public string VillainName { get; set; } = string.Empty;

	public string Difficulty { get; set; } = string.Empty;

	public int Turn { get; set; }

	public int PlayerCount { get; set; }

	public bool IsLocalMultiplayer { get; set; }

	public DateTime SavedAt { get; set; }
}
