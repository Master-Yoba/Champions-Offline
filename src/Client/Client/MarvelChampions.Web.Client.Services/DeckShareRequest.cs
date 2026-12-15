using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class DeckShareRequest
{
	public string? DeckId { get; set; }

	public string Name { get; set; } = "";

	public string Description { get; set; } = "";

	public string HeroName { get; set; } = "";

	public string AspectName { get; set; } = "";

	public string AuthorId { get; set; } = "";

	public string AuthorName { get; set; } = "";

	public List<DeckCard>? DeckList { get; set; }

	public List<string> Tags { get; set; } = new List<string>();

	public DeckDifficulty Difficulty { get; set; }

	public bool IsPublic { get; set; } = true;
}
