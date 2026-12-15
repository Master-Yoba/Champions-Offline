using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class RecentGameDto
{
	public string HeroName { get; set; } = "";

	public string VillainName { get; set; } = "";

	public string Difficulty { get; set; } = "";

	public string Result { get; set; } = "";

	public int TotalTurns { get; set; }

	public DateTime CompletedAt { get; set; }
}
