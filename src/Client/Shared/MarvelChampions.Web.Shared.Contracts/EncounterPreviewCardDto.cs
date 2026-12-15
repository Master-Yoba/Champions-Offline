using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class EncounterPreviewCardDto
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public string Type { get; set; } = "";

	public string Set { get; set; } = "";

	public string? ImageUrl { get; set; }

	public int Count { get; set; } = 1;

	public int BoostIcons { get; set; }

	public bool BoostStar { get; set; }

	public bool Surge { get; set; }

	public bool Wide { get; set; }

	public int? Health { get; set; }

	public int? Attack { get; set; }

	public int? Scheme { get; set; }

	public int Acceleration { get; set; }

	public int Crisis { get; set; }

	public int Hazard { get; set; }

	public int Amplify { get; set; }

	public List<string> Keywords { get; set; } = new List<string>();

	public string? Where { get; set; }
}
