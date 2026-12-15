namespace MarvelChampions.Web.Client.Services;

public class Achievement
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public string Description { get; set; } = "";

	public string Icon { get; set; } = "";

	public int Points { get; set; }

	public AchievementCategory Category { get; set; }

	public AchievementTier Tier { get; set; }

	public int ProgressMax { get; set; }

	public bool IsSecret { get; set; }

	public string? RequiredHeroes { get; set; }

	public string? RequiredVillain { get; set; }
}
