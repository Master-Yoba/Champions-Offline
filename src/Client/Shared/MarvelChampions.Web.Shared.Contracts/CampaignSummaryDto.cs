using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignSummaryDto
{
	public string Id { get; set; } = string.Empty;

	public string Title { get; set; } = string.Empty;

	public string Blurb { get; set; } = string.Empty;

	public string Creator { get; set; } = string.Empty;

	public string Origin { get; set; } = string.Empty;

	public string OriginUrl { get; set; } = string.Empty;

	public bool IsOfficial { get; set; }

	public string? BoxName { get; set; }

	public int ChapterCount { get; set; }

	public List<string> VillainIds { get; set; } = new List<string>();

	public CampaignRunDto? Run { get; set; }
}
