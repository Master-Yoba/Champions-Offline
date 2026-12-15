namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignVoteDto
{
	public int Seat { get; set; }

	public string? Name { get; set; }

	public string Value { get; set; } = string.Empty;

	public bool IsYou { get; set; }
}
