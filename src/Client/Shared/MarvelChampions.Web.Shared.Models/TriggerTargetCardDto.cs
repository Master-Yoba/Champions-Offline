namespace MarvelChampions.Web.Shared.Models;

public class TriggerTargetCardDto
{
	public string CardId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string? ImageUrl { get; set; }

	public int? BoostIcons { get; set; }

	public string? CardType { get; set; }
}
