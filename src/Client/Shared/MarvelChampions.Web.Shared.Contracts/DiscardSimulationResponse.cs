namespace MarvelChampions.Web.Shared.Contracts;

public class DiscardSimulationResponse
{
	public string SimulationId { get; set; } = string.Empty;

	public bool Discarded { get; set; }

	public bool IsBlocked { get; set; }

	public string? BlockedReason { get; set; }
}
