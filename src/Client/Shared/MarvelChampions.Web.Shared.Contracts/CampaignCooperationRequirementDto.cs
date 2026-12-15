namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignCooperationRequirementDto
{
	public string Id { get; set; } = string.Empty;

	public string Text { get; set; } = string.Empty;

	public string? CheckedBy { get; set; }
}
