namespace MarvelChampions.Web.Shared.Models;

public class SaveDeckRequest
{
	public DeckDefinition Deck { get; set; } = new DeckDefinition();

	public bool ValidateFirst { get; set; } = true;
}
