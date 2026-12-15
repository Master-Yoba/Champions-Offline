namespace MarvelChampions.Web.Shared.Models;

public class EncounterCardDto
{
	public string CardId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string CardType { get; set; } = string.Empty;

	public bool HasSurge { get; set; }

	public bool WasCancelled { get; set; }

	public string? Source { get; set; }

	public string? ImageUrl { get; set; }
}
