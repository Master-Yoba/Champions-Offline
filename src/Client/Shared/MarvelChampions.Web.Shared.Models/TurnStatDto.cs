namespace MarvelChampions.Web.Shared.Models;

public class TurnStatDto
{
	public int TurnNumber { get; set; }

	public int HeroHealth { get; set; }

	public int VillainHealth { get; set; }

	public int ThreatLevel { get; set; }

	public int CardsPlayed { get; set; }

	public int DamageDealt { get; set; }

	public int ThreatRemoved { get; set; }

	public string Phase { get; set; } = string.Empty;
}
