using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignSeatRequest
{
	public string? HeroName { get; set; }

	public string Aspect { get; set; } = "aggression";

	public long? DeckId { get; set; }

	public string? PreconId { get; set; }

	public Dictionary<string, string> Picks { get; set; } = new Dictionary<string, string>();
}
