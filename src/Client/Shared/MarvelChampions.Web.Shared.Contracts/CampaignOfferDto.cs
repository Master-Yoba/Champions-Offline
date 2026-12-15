using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignOfferDto
{
	public string Key { get; set; } = string.Empty;

	public int Seat { get; set; }

	public string Label { get; set; } = string.Empty;

	public List<string> Options { get; set; } = new List<string>();

	public bool DistinctAcrossSeats { get; set; }
}
