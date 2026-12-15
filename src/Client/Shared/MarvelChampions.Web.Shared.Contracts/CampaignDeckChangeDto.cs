namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignDeckChangeDto
{
	public int Seat { get; set; }

	public string Kind { get; set; } = "added";

	public string Card { get; set; } = string.Empty;
}
