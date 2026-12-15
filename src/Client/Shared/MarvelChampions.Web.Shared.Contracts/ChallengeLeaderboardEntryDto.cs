using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class ChallengeLeaderboardEntryDto
{
	public string PlayerName { get; set; } = "";

	public NameplateDto? Title { get; set; }

	public int Turns { get; set; }

	public int PlayerCount { get; set; } = 1;

	public DateTime CompletedAt { get; set; }
}
