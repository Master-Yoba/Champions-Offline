using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CardLibrarySectionDto
{
	public string Title { get; set; } = "";

	public List<CardLibraryCardDto> Cards { get; set; } = new List<CardLibraryCardDto>();

	public bool FixedOrder { get; set; }
}
