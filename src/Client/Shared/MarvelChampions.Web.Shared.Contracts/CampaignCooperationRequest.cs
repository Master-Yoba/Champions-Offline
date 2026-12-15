namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignCooperationRequest
{
	public int Seat { get; set; }

	public string Action { get; set; } = string.Empty;

	public string? Code { get; set; }

	public int Index { get; set; }

	public string? RequirementId { get; set; }
}
