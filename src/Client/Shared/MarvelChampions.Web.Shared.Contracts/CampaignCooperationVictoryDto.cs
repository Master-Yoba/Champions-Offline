using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignCooperationVictoryDto
{
	public string ChapterTitle { get; set; } = string.Empty;

	public bool CanEdit { get; set; }

	public List<CampaignCooperationVictoryCardDto> Cards { get; set; } = new List<CampaignCooperationVictoryCardDto>();
}
