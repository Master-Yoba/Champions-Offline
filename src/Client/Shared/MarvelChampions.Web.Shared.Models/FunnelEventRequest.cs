namespace MarvelChampions.Web.Shared.Models;

public class FunnelEventRequest
{
	public string GameId { get; set; } = string.Empty;

	public string? Step { get; set; }

	public string? Device { get; set; }
}
