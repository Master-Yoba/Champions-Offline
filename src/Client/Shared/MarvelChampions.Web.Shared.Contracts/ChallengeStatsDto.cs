using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class ChallengeStatsDto
{
	public int TotalPlays { get; set; }

	public int Wins { get; set; }

	public int Losses { get; set; }

	public double WinRate { get; set; }

	public double AverageTurns { get; set; }

	public int? FastestWin { get; set; }

	public List<ChallengeAttemptDto> RecentAttempts { get; set; } = new List<ChallengeAttemptDto>();
}
