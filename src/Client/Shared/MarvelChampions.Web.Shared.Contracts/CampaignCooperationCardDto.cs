using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignCooperationCardDto
{
	public string Code { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Type { get; set; } = string.Empty;

	public string? ImageUrl { get; set; }

	public List<int> TakenBySeats { get; set; } = new List<int>();
}
