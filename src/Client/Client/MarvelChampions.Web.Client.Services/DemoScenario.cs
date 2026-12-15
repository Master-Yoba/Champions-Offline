using System;

namespace MarvelChampions.Web.Client.Services;

public class DemoScenario
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	public HeroSetup[] Heroes { get; set; } = Array.Empty<HeroSetup>();

	public string VillainId { get; set; } = string.Empty;

	public string Difficulty { get; set; } = "standard";

	public string[] Modules { get; set; } = Array.Empty<string>();

	public string EstimatedTime { get; set; } = string.Empty;

	public int DifficultyRating { get; set; } = 1;

	public string RecommendedFor { get; set; } = string.Empty;

	public string[]? Features { get; set; }
}
