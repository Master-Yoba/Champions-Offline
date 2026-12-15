namespace MarvelChampions.Web.Shared.Contracts;

public class BeatenScenarioDto
{
	public string Scenario { get; set; } = "";

	public string? Tier { get; set; }

	public int Wins { get; set; }

	public bool Expert { get; set; }
}
