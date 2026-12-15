using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class SharedDeckPageDto
{
	public List<SharedDeckSummaryDto> Decks { get; set; } = new List<SharedDeckSummaryDto>();

	public bool HasMore { get; set; }

	public List<SharedDeckHeroDto> Heroes { get; set; } = new List<SharedDeckHeroDto>();
}
