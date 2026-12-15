using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class SampleHand
{
	public List<DeckBuilderCard> Cards { get; set; } = new List<DeckBuilderCard>();

	public double ResourceValue { get; set; }

	public double AverageCost { get; set; }

	public bool HasAlly { get; set; }

	public bool HasResource { get; set; }

	public Dictionary<string, int> TypeCounts { get; set; } = new Dictionary<string, int>();
}
