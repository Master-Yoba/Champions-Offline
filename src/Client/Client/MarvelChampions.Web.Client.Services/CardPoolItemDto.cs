namespace MarvelChampions.Web.Client.Services;

public class CardPoolItemDto
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Type { get; set; } = string.Empty;

	public string Aspect { get; set; } = string.Empty;

	public int Cost { get; set; }

	public bool IsUnique { get; set; }

	public string Pack { get; set; } = string.Empty;

	public string? ResourceType { get; set; }

	public int? Attack { get; set; }

	public int? Thwart { get; set; }

	public int? Health { get; set; }

	public string? AbilityText { get; set; }
}
