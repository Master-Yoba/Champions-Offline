using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class InterruptOptionDto
{
	public string InterruptId { get; set; } = string.Empty;

	public Guid SourceCardUniqueId { get; set; }

	public string SourceCardId { get; set; } = string.Empty;

	public string SourceCardName { get; set; } = string.Empty;

	public string SourceLocation { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	public string? AbilityText { get; set; }

	public int? Cost { get; set; }

	public int? PrintedCost { get; set; }

	public string? Counters { get; set; }

	public bool IsFree { get; set; }

	public bool IsForced { get; set; }

	public string? ImageUrl { get; set; }

	public string? Aspect { get; set; }

	public List<string>? Requirement { get; set; }

	public List<ResourceAbilityDto>? PaymentResourceAbilities { get; set; }
}
