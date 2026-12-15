using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignInterludeDto
{
	public CampaignRunDto Run { get; set; } = new CampaignRunDto();

	public CampaignChapterDto? NextChapter { get; set; }

	public int FirstPlayerSeat { get; set; } = 1;

	public int? YourSeat { get; set; }

	public bool ChapterInProgress { get; set; }

	public string? OpenTableId { get; set; }

	public List<CampaignInterludeChoiceDto> Choices { get; set; } = new List<CampaignInterludeChoiceDto>();

	public List<CampaignRewardDto> Rewards { get; set; } = new List<CampaignRewardDto>();

	public bool SupportAsk { get; set; }

	public CampaignMarketDto? Market { get; set; }

	public CampaignCooperationDto? Cooperation { get; set; }
}
