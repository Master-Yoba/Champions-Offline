using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class AvailableActionDto
{
	public string ActionType { get; set; } = string.Empty;

	public string? SourceCardId { get; set; }

	public string? SourceCardName { get; set; }

	public string Description { get; set; } = string.Empty;

	public int? AbilityIndex { get; set; }

	public bool RequiresTarget { get; set; }

	public List<string>? ValidTargets { get; set; }

	public List<TargetOptionDto>? TargetOptions { get; set; }

	public int? ResourceCost { get; set; }

	public bool IsEnabled { get; set; } = true;

	public bool AnyPlayerMayTrigger { get; set; }
}
