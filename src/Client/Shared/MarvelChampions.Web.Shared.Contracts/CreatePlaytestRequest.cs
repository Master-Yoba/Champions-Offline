using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CreatePlaytestRequest
{
	public string HeroId { get; set; } = string.Empty;

	public string VillainId { get; set; } = "rage-of-ultron";

	public string? Aspect { get; set; } = "aggression";

	public string? Difficulty { get; set; } = "Standard";

	public long? MarvelCdbDeckId { get; set; }

	public List<string>? Modules { get; set; }

	public string? PreconId { get; set; }

	public string? MainSchemeStage1 { get; set; }

	public string? MainSchemeStage2 { get; set; }

	public List<PlaytestSeat>? ExtraSeats { get; set; }
}
