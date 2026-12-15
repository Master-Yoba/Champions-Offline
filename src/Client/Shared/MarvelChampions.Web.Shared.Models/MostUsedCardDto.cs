namespace MarvelChampions.Web.Shared.Models;

public class MostUsedCardDto
{
	public string CardName { get; set; } = string.Empty;

	public int Count { get; set; }

	public string CardType { get; set; } = string.Empty;
}
