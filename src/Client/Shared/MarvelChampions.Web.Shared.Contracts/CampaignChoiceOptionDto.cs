using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignChoiceOptionDto
{
	public string Value { get; set; } = string.Empty;

	public string Label { get; set; } = string.Empty;

	public List<CampaignOptionCardDto> Cards { get; set; } = new List<CampaignOptionCardDto>();
}
