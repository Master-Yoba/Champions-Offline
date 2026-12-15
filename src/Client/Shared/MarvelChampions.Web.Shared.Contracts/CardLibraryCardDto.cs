namespace MarvelChampions.Web.Shared.Contracts;

public class CardLibraryCardDto
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public string Type { get; set; } = "";

	public string? ImageUrl { get; set; }

	public int Quantity { get; set; } = 1;
}
