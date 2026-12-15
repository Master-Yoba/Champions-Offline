using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class DeckUpdateRequest
{
	public string? Name { get; set; }

	public string? Description { get; set; }

	public List<DeckCard>? DeckList { get; set; }

	public List<string>? Tags { get; set; }

	public DeckDifficulty? Difficulty { get; set; }

	public bool? IsPublic { get; set; }
}
