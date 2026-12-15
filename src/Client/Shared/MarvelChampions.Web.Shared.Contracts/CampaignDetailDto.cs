using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignDetailDto : CampaignSummaryDto
{
	public string Introduction { get; set; } = string.Empty;

	public List<string> CampaignRules { get; set; } = new List<string>();

	public List<CampaignChapterDto> Chapters { get; set; } = new List<CampaignChapterDto>();

	public List<CampaignRunDto> Runs { get; set; } = new List<CampaignRunDto>();

	public string ExpertDeckLock { get; set; } = "none";

	public bool SkrullDifficultySets { get; set; }

	public bool CanHandSetup { get; set; }
}
