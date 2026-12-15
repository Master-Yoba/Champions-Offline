namespace MarvelChampions.Web.Shared.Models;

public class DeckTestOptions
{
	public int NumberOfHands { get; set; } = 5;

	public bool IncludeMulligan { get; set; } = true;

	public string? Villain { get; set; }

	public int? TurnCount { get; set; }
}
