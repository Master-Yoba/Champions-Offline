using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class VillainDto
{
	public string VillainId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public int DifficultyRating { get; set; }

	public List<VillainStageDto> Stages { get; set; } = new List<VillainStageDto>();

	public List<SchemeDto> MainSchemes { get; set; } = new List<SchemeDto>();

	public List<string> RequiredModules { get; set; } = new List<string>();

	public List<string> RecommendedModules { get; set; } = new List<string>();

	public string Set { get; set; } = string.Empty;

	public string? ImageUrl { get; set; }

	public bool Released { get; set; } = true;
}
