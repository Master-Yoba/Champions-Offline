using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class ImportedDeckDto
{
	public long Id { get; set; }

	public string Name { get; set; } = string.Empty;

	public string HeroId { get; set; } = string.Empty;

	public string HeroName { get; set; } = string.Empty;

	public string Aspect { get; set; } = string.Empty;

	public long MarvelCdbId { get; set; }

	public string Author { get; set; } = string.Empty;

	public string? Description { get; set; }

	public List<DeckCardDto> Cards { get; set; } = new List<DeckCardDto>();
}
