namespace MarvelChampions.Web.Shared.Contracts;

public class EndeavorLibraryCardDto
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Aspect { get; set; } = string.Empty;

	public int Cycle { get; set; }

	public string CycleName { get; set; } = string.Empty;

	public bool Unlocked { get; set; }

	public string Source { get; set; } = string.Empty;

	public string Pack { get; set; } = string.Empty;

	public string PackName { get; set; } = string.Empty;

	public bool Buyable { get; set; }

	public bool IsNew { get; set; }

	public string ImageUrl { get; set; } = string.Empty;
}
