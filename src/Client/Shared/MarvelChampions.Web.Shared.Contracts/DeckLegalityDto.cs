using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class DeckLegalityDto
{
	public bool IsLegal { get; set; }

	public List<DeckProblemDto> Problems { get; set; } = new List<DeckProblemDto>();

	public int CountedCards { get; set; }

	public int SignatureCards { get; set; }

	public int SlotCards { get; set; }

	public int PermanentCards { get; set; }

	public int MinDeckSize { get; set; } = 40;

	public int MaxDeckSize { get; set; } = 50;

	public Dictionary<string, int> ResourceCounts { get; set; } = new Dictionary<string, int>();

	public Dictionary<string, int> CostCurve { get; set; } = new Dictionary<string, int>();

	public Dictionary<string, int> TypeCounts { get; set; } = new Dictionary<string, int>();

	public double AverageCost { get; set; }
}
