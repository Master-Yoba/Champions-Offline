using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CreateLocalGameRequest
{
	public string GameId { get; set; } = string.Empty;

	public List<LocalPlayerSetup> Players { get; set; } = new List<LocalPlayerSetup>();

	public string VillainId { get; set; } = string.Empty;

	public List<string>? Modules { get; set; }

	public string Difficulty { get; set; } = "Standard";

	public string? MainSchemeStage1 { get; set; }

	public string? MainSchemeStage2 { get; set; }

	public int FirstPlayerSeat { get; set; } = 1;
}
