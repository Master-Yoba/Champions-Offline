using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class PlayerAction
{
	[Required(ErrorMessage = "Action type is required")]
	[StringLength(50, ErrorMessage = "Action type cannot exceed 50 characters")]
	public string ActionType { get; set; } = string.Empty;

	public string PlayerId { get; set; } = string.Empty;

	[StringLength(200)]
	public string? ActAsPlayerId { get; set; }

	[StringLength(200, ErrorMessage = "Source card ID cannot exceed 200 characters")]
	public string? SourceCardId { get; set; }

	[StringLength(200, ErrorMessage = "Target card ID cannot exceed 200 characters")]
	public string? TargetCardId { get; set; }

	[MaxLength(40, ErrorMessage = "Cannot select more than 40 resource cards")]
	public List<string>? ResourceCardIds { get; set; }

	public int? AbilityIndex { get; set; }

	public Dictionary<string, object>? Parameters { get; set; }
}
