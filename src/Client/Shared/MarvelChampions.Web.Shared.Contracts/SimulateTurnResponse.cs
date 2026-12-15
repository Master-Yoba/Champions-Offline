using System.Collections.Generic;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Shared.Contracts;

public class SimulateTurnResponse
{
	public string SimulationId { get; set; } = string.Empty;

	public bool IsBlocked { get; set; }

	public string? BlockedReason { get; set; }

	public List<string> LogLines { get; set; } = new List<string>();

	public List<GameStateSnapshot> Frames { get; set; } = new List<GameStateSnapshot>();

	public SimulationSummary? Summary { get; set; }

	public long ElapsedMs { get; set; }
}
