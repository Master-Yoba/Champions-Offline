namespace MarvelChampions.Web.Shared.Contracts;

public class DeckVillainRecordDto
{
	public string VillainName { get; set; } = "";

	public int Wins { get; set; }

	public int Losses { get; set; }

	public int StandardWins { get; set; }

	public int StandardLosses { get; set; }

	public int ExpertWins { get; set; }

	public int ExpertLosses { get; set; }
}
