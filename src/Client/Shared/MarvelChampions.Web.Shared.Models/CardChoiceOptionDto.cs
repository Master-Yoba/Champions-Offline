using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class CardChoiceOptionDto
{
	public string ChoiceId { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	public string EffectType { get; set; } = string.Empty;

	public int? Amount { get; set; }

	public CardDto? Card { get; set; }

	public string? SourcePile { get; set; }

	public bool RequiresTarget { get; set; }

	public string? TargetType { get; set; }

	public Dictionary<string, int>? ResourceValues { get; set; }
}
