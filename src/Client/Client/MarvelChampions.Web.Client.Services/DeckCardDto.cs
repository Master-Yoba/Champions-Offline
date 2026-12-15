namespace MarvelChampions.Web.Client.Services;

public class DeckCardDto
{
	public string CardName { get; set; } = string.Empty;

	public int Quantity { get; set; }

	public string CardType { get; set; } = string.Empty;

	public string Aspect { get; set; } = string.Empty;

	public int Cost { get; set; }
}
