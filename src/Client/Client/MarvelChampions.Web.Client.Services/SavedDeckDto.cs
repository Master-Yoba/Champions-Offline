using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class SavedDeckDto
{
	public long Id { get; set; }

	public string Name { get; set; } = string.Empty;

	public string HeroId { get; set; } = string.Empty;

	public string HeroName { get; set; } = string.Empty;

	public string Aspect { get; set; } = string.Empty;

	public int CardCount { get; set; }

	public DateTime CreatedAt { get; set; }

	public DateTime? ModifiedAt { get; set; }

	public long? MarvelCdbId { get; set; }

	public List<DeckCardDto> Cards { get; set; } = new List<DeckCardDto>();
}
