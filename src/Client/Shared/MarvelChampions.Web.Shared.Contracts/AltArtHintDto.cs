namespace MarvelChampions.Web.Shared.Contracts;

public class AltArtHintDto
{
	public string SquareId { get; set; } = "";

	public string Kind { get; set; } = "";

	public string Name { get; set; } = "";

	public string Condition { get; set; } = "";

	public string Text { get; set; } = "";

	public bool AlreadyUnlocked { get; set; }
}
