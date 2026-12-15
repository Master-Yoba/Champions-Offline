using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class PostGameContextDto
{
	public string GameSessionId { get; set; } = "";

	public bool Won { get; set; }

	public int Turns { get; set; }

	public string HeroName { get; set; } = "";

	public string VillainName { get; set; } = "";

	public string Difficulty { get; set; } = "";

	public List<string> DifficultySets { get; set; } = new List<string>();

	public List<string> ModularSets { get; set; } = new List<string>();

	public List<string> HeroNames { get; set; } = new List<string>();

	public int WinsThisWeek { get; set; }

	public int TotalWins { get; set; }

	public bool IsNewPersonalBest { get; set; }

	public int? PriorBestTurns { get; set; }

	public bool IsFirstWinVsVillain { get; set; }

	public int HeroWinCount { get; set; }

	public int CurrentWinStreak { get; set; }

	public LeagueRunContext? LeagueRun { get; set; }

	public int? CampaignRunId { get; set; }

	public string? CampaignTitle { get; set; }
}
