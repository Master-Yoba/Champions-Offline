using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class LeagueRunContext
{
	public Guid RoundId { get; set; }

	public int RoundNumber { get; set; }

	public string SeasonName { get; set; } = "";

	public int RunsSubmitted { get; set; }

	public int RunsRemaining { get; set; }

	public decimal? BestScore { get; set; }

	public int? CurrentRoundRank { get; set; }
}
