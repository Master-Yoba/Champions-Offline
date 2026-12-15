namespace MarvelChampions.Web.Shared.Models;

public class DeckCardDto
{
	public CardDto Card { get; set; } = new CardDto();

	public int Quantity { get; set; }

	public bool IsSignatureCard { get; set; }
}
