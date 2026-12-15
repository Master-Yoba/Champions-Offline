namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignMarketCardDto
{
	public string Code { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Type { get; set; } = string.Empty;

	public string? Traits { get; set; }

	public int UnitCost { get; set; }

	public int ResourceCost { get; set; }

	public string? ImageUrl { get; set; }

	public int? OwnedBySeat { get; set; }
}
