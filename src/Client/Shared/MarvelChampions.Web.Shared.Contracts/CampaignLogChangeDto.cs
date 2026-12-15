namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignLogChangeDto
{
	public string Key { get; set; } = string.Empty;

	public int? Seat { get; set; }

	public string? Label { get; set; }

	public string? Before { get; set; }

	public string? After { get; set; }
}
