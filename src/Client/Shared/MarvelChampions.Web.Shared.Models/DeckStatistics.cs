using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class DeckStatistics
{
	public int TotalCards { get; set; }

	public int IdentityCards { get; set; }

	public Dictionary<string, int> CardTypeBreakdown { get; set; } = new Dictionary<string, int>();

	public Dictionary<int, int> CostCurve { get; set; } = new Dictionary<int, int>();

	public Dictionary<string, int> ResourceDistribution { get; set; } = new Dictionary<string, int>();

	public Dictionary<string, int> TraitDistribution { get; set; } = new Dictionary<string, int>();

	public double AverageCost { get; set; }

	public int UniqueCards { get; set; }

	public int MaxCopiesUsed { get; set; }
}
