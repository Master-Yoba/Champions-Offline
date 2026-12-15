using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class MarvelCdbDeckCardsDto
{
	public long SiteId { get; set; }

	public List<MarvelCdbDeckCardDto> Cards { get; set; } = new List<MarvelCdbDeckCardDto>();

	public int TotalCards { get; set; }
}
