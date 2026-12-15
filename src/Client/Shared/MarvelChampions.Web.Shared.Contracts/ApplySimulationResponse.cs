using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Shared.Contracts;

public class ApplySimulationResponse
{
	public string SimulationId { get; set; } = string.Empty;

	public bool IsBlocked { get; set; }

	public string? BlockedReason { get; set; }

	public GameStateSnapshot? NewState { get; set; }
}
