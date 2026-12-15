namespace MarvelChampions.Web.Shared.Contracts;

public class SeasonLeaderboardEntryDto
{
	public string UserId { get; set; } = "";

	public string DisplayName { get; set; } = "";

	public NameplateDto? Title { get; set; }

	public decimal TotalScore { get; set; }

	public int RoundsPlayed { get; set; }

	public int Wins { get; set; }
}
