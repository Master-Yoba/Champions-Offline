using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignMarketDto
{
	public bool Open { get; set; }

	public string? ClosedReason { get; set; }

	public bool HealOffered { get; set; }

	public List<CampaignMarketSeatDto> Seats { get; set; } = new List<CampaignMarketSeatDto>();

	public List<CampaignMarketCardDto> Cards { get; set; } = new List<CampaignMarketCardDto>();
}
