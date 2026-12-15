using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class DeckImportResult
{
	public bool Success { get; set; }

	public DeckDefinition? Deck { get; set; }

	public List<string> Errors { get; set; } = new List<string>();

	public List<string> Warnings { get; set; } = new List<string>();
}
