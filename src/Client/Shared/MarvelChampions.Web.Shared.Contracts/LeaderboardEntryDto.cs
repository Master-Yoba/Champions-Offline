namespace MarvelChampions.Web.Shared.Contracts;

public class LeaderboardEntryDto
{
	public string UserId { get; set; } = "";

	public string DisplayName { get; set; } = "";

	public NameplateDto? Title { get; set; }

	public string HeroId { get; set; } = "";

	public string Aspect { get; set; } = "";

	public string HeroName { get; set; } = "";

	public string AspectName { get; set; } = "";

	public bool Won { get; set; }

	public decimal BestScore { get; set; }

	public int Turns { get; set; }

	public int RunCount { get; set; }
}
