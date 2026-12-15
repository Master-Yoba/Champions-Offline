namespace MarvelChampions.Web.Shared.Contracts;

public class PublicTierEntryDto
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public string Tier { get; set; } = "";

	public bool IsCustom { get; set; }

	public int Games { get; set; }

	public string? ImageUrl { get; set; }

	public string? Aspect { get; set; }
}
