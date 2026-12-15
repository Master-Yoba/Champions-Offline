namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignLogEntryDto
{
	public string Key { get; set; } = string.Empty;

	public string Value { get; set; } = string.Empty;

	public string? Label { get; set; }

	public int? Seat { get; set; }
}
