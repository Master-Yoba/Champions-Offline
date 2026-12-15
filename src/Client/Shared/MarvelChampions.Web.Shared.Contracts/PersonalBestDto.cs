using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class PersonalBestDto
{
	public string HeroName { get; set; } = "";

	public string VillainName { get; set; } = "";

	public string Difficulty { get; set; } = "";

	public int PlayerCount { get; set; } = 1;

	public int BestTurns { get; set; }

	public DateTime AchievedAt { get; set; }

	public int TotalWinsForPair { get; set; }
}
