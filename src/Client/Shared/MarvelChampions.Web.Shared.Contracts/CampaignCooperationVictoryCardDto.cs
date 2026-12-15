using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignCooperationVictoryCardDto
{
	public int Index { get; set; }

	public string Description { get; set; } = string.Empty;

	public string? Assigned { get; set; }

	public List<CampaignCooperationOptionDto> Options { get; set; } = new List<CampaignCooperationOptionDto>();
}
