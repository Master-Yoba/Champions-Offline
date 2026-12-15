using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class SharedDeckRecordDto
{
	public int Wins { get; set; }

	public int Losses { get; set; }

	public int StandardWins { get; set; }

	public int StandardLosses { get; set; }

	public int ExpertWins { get; set; }

	public int ExpertLosses { get; set; }

	public List<DeckVillainRecordDto> ByVillain { get; set; } = new List<DeckVillainRecordDto>();
}
