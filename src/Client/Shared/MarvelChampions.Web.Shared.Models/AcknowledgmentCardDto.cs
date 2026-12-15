namespace MarvelChampions.Web.Shared.Models;

public class AcknowledgmentCardDto
{
	public string CardId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Type { get; set; } = string.Empty;

	public string? ImageUrl { get; set; }

	public int? BoostIcons { get; set; }

	public string? ResultText { get; set; }

	public string? ResultType { get; set; }
}
