namespace MarvelChampions.Web.Shared.Models;

public class ValidateDeckRequest
{
	public DeckDefinition Deck { get; set; } = new DeckDefinition();

	public bool IncludeStatistics { get; set; } = true;

	public bool IncludeWarnings { get; set; } = true;
}
