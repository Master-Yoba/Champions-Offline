namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignMarketRequest
{
	public int Seat { get; set; }

	public string Action { get; set; } = string.Empty;

	public string? Code { get; set; }
}
