namespace MarvelChampions.Web.Shared.Models;

public class VillainLedgerCardDto
{
	public string UniqueId { get; set; } = "";

	public string Name { get; set; } = "";

	public string ImageUrl { get; set; } = "";

	public string Type { get; set; } = "";

	public string Role { get; set; } = "";

	public int BoostIcons { get; set; }

	public string AbilityText { get; set; } = "";

	public bool Surge { get; set; }

	public string Source { get; set; } = "";

	public bool Cancelled { get; set; }

	public string Note { get; set; } = "";
}
