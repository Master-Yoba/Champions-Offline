using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class HandSetupFormDto
{
	public string CampaignId { get; set; } = string.Empty;

	public string Title { get; set; } = string.Empty;

	public List<string> Chapters { get; set; } = new List<string>();

	public List<HandSetupFieldDto> Fields { get; set; } = new List<HandSetupFieldDto>();
}
