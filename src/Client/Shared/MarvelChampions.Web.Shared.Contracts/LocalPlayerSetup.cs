namespace MarvelChampions.Web.Shared.Contracts;

public class LocalPlayerSetup
{
	public string PlayerId { get; set; } = string.Empty;

	public string HeroId { get; set; } = string.Empty;

	public string Aspect { get; set; } = "aggression";

	public long? MarvelCdbDeckId { get; set; }

	public string? PreconId { get; set; }
}
