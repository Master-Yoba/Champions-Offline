using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CompetitiveStateDto
{
	public int TeamSize { get; set; }

	public int ActiveSide { get; set; }

	public string ActivePhase { get; set; } = "Player";

	public List<CompetitiveSideDto> Sides { get; set; } = new List<CompetitiveSideDto>();

	public bool Resolved { get; set; }

	public int WinningSide { get; set; }

	public bool IsTie { get; set; }

	public bool BothLost { get; set; }

	public string? Summary { get; set; }

	public string? TieBreak { get; set; }

	public List<int> PendingWinners { get; set; } = new List<int>();
}
