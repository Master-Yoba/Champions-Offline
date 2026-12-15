using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class InterruptDecision
{
	public string? InterruptId { get; set; }

	public string? SourceCardId { get; set; }

	public List<string>? ResourceCardIds { get; set; }

	public List<string>? ResourceAbilityIds { get; set; }
}
