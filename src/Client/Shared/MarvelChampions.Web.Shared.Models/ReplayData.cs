using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class ReplayData
{
	public ReplayMetadata Metadata { get; set; } = new ReplayMetadata();

	public List<GameStateSnapshot> Frames { get; set; } = new List<GameStateSnapshot>();

	public List<ReplayEvent> Events { get; set; } = new List<ReplayEvent>();
}
