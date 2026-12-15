namespace MarvelChampions.Web.Shared.Contracts;

public class PreconCardDto
{
	public string Id { get; set; } = string.Empty;

	public string HeroName { get; set; } = string.Empty;

	public string? ImageUrl { get; set; }

	public long? DeckId { get; set; }

	public bool Enabled { get; set; } = true;

	public bool Unreleased { get; set; }

	public string? Aspect { get; set; }
}
