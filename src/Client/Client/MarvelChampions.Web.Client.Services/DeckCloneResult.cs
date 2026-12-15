namespace MarvelChampions.Web.Client.Services;

public class DeckCloneResult
{
	public string NewDeckId { get; set; } = "";

	public string NewDeckName { get; set; } = "";

	public bool Success { get; set; }

	public string? Message { get; set; }
}
