using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignCooperationRowDto
{
	public string? Code { get; set; }

	public string Name { get; set; } = string.Empty;

	public string Type { get; set; } = string.Empty;

	public bool InArea { get; set; }

	public List<CampaignCooperationRequirementDto> Requirements { get; set; } = new List<CampaignCooperationRequirementDto>();
}
