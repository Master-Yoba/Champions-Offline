namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignRewardDto
{
	public string SquareId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Tier { get; set; } = "heroic";

	public string Condition { get; set; } = string.Empty;

	public bool Earned { get; set; }
}
