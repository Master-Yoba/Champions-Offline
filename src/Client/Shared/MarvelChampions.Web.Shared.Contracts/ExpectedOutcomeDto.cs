namespace MarvelChampions.Web.Shared.Contracts;

public class ExpectedOutcomeDto
{
	public int DamageDealt { get; set; }

	public int ThreatRemoved { get; set; }

	public int CardsDrawn { get; set; }

	public int HealthRecovered { get; set; }

	public double BoardScoreDelta { get; set; }
}
