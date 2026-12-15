using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class EndeavorScenarioDto
{
	public string VtChallengeId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string VillainId { get; set; } = string.Empty;

	public string VillainName { get; set; } = string.Empty;

	public List<string> ModuleNames { get; set; } = new List<string>();

	public List<string> ModuleIds { get; set; } = new List<string>();

	public List<string> RequiredModuleNames { get; set; } = new List<string>();

	public int Rating { get; set; }

	public int Cycle { get; set; }

	public string? Notes { get; set; }

	public bool IsExpert { get; set; }

	public bool IsFrontier { get; set; }

	public int RpReward { get; set; }

	public int DropCount { get; set; }
}
