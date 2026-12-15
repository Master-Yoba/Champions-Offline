using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class DeckCatalogDto
{
	public List<CatalogCardDto> Cards { get; set; } = new List<CatalogCardDto>();

	public List<CatalogHeroDto> Heroes { get; set; } = new List<CatalogHeroDto>();
}
