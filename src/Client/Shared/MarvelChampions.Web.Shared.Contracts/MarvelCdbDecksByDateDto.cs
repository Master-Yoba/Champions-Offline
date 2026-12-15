using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class MarvelCdbDecksByDateDto
{
	public string Date { get; set; } = "";

	public List<MarvelCdbDeckSummaryDto> Decks { get; set; } = new List<MarvelCdbDeckSummaryDto>();

	public bool FromCache { get; set; }
}
