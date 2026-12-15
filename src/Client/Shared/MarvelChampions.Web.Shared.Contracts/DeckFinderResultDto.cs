using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class DeckFinderResultDto
{
	public string HeroName { get; set; } = "";

	public int PlayerCount { get; set; }

	public int GamesConsidered { get; set; }

	public int MinimumGames { get; set; }

	public List<DeckRecordDto> Decks { get; set; } = new List<DeckRecordDto>();
}
