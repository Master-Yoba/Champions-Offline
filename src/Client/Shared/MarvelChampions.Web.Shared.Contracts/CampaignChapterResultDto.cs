using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignChapterResultDto
{
	public int ChapterNumber { get; set; }

	public string ChapterTitle { get; set; } = string.Empty;

	public bool Won { get; set; }

	public string Outcome { get; set; } = "advanced";

	public List<CampaignLogChangeDto> Changes { get; set; } = new List<CampaignLogChangeDto>();

	public List<CampaignDeckChangeDto> DeckChanges { get; set; } = new List<CampaignDeckChangeDto>();

	public DateTime At { get; set; }
}
