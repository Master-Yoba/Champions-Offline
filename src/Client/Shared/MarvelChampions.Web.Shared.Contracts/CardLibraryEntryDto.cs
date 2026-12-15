namespace MarvelChampions.Web.Shared.Contracts;

public class CardLibraryEntryDto
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public string Subtitle { get; set; } = "";

	public string? ImageUrl { get; set; }

	public bool IsCustom { get; set; }

	public int CardCount { get; set; }
}
