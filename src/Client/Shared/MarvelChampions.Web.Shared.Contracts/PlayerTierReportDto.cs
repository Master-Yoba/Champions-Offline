using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class PlayerTierReportDto
{
	public int GamesConsidered { get; set; }

	public int Victories { get; set; }

	public int WindowDays { get; set; }

	public int MinimumGames { get; set; }

	public int UnreleasedGamesExcluded { get; set; }

	public List<TierRowDto> Heroes { get; set; } = new List<TierRowDto>();

	public List<TierRowDto> Villains { get; set; } = new List<TierRowDto>();

	public List<TierRowDto> Modules { get; set; } = new List<TierRowDto>();

	public List<NotableWinDto> NotableWins { get; set; } = new List<NotableWinDto>();

	public List<HeroOptionDto> HeroOptions { get; set; } = new List<HeroOptionDto>();

	public List<int> PlayerCounts { get; set; } = new List<int>();
}
