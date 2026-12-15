using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class AdminSimulationRequest
{
	public string? PreconId { get; set; }

	public long? MarvelCdbDeckId { get; set; }

	public string VillainId { get; set; } = "";

	public string Difficulty { get; set; } = "Standard";

	public List<string> Modules { get; set; } = new List<string>();

	public string? MainSchemeStage1 { get; set; }

	public string? MainSchemeStage2 { get; set; }

	public int? Seed { get; set; }

	public string Title { get; set; } = "";
}
