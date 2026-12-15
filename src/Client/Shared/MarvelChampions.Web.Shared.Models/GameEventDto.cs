namespace MarvelChampions.Web.Shared.Models;

public class GameEventDto
{
	public string Type { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	public string? CardName { get; set; }

	public string? CardId { get; set; }

	public int Turn { get; set; }

	public bool IsMajor { get; set; }
}
