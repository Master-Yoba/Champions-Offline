namespace MarvelChampions.Web.Shared.Contracts;

public class SimulationSummary
{
	public int IterationsRun { get; set; }

	public int TurnBefore { get; set; }

	public int TurnAfter { get; set; }

	public int HeroHealthBefore { get; set; }

	public int HeroHealthAfter { get; set; }

	public string? HeroFormBefore { get; set; }

	public string? HeroFormAfter { get; set; }

	public int VillainHealthBefore { get; set; }

	public int VillainHealthAfter { get; set; }

	public int VillainStageBefore { get; set; }

	public int VillainStageAfter { get; set; }

	public int MainSchemeThreatBefore { get; set; }

	public int MainSchemeThreatAfter { get; set; }

	public int MainSchemeStageBefore { get; set; }

	public int MainSchemeStageAfter { get; set; }

	public bool GameOver { get; set; }

	public string? Result { get; set; }

	public string? ResultMessage { get; set; }
}
