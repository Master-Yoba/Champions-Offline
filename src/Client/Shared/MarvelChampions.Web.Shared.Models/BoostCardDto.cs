namespace MarvelChampions.Web.Shared.Models;

public class BoostCardDto
{
	public string CardId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Type { get; set; } = string.Empty;

	public int BoostIcons { get; set; }

	public bool HasSurge { get; set; }

	public string? ImageUrl { get; set; }

	public string? BoostAbilityText { get; set; }

	public bool HasBoostAbility => !string.IsNullOrEmpty(BoostAbilityText);
}
