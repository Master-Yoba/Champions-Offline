using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class ResourceAbilityDto
{
	public Guid SourceCardUniqueId { get; set; }

	public string SourceCardId { get; set; } = string.Empty;

	public string SourceCardName { get; set; } = string.Empty;

	public string SourceCardType { get; set; } = string.Empty;

	public string ResourceType { get; set; } = string.Empty;

	public int Amount { get; set; }

	public string? ExtraResourceType { get; set; }

	public List<CardResourceDto> ExtraResources { get; set; } = new List<CardResourceDto>();

	public string? Description { get; set; }

	public bool Available { get; set; }

	public string? ImageUrl { get; set; }

	public string? Restriction { get; set; }

	public string? RequiredKeyword { get; set; }

	public string? RequiredCardType { get; set; }

	public bool RequiresIdentitySpecific { get; set; }

	public string? UnavailableReason { get; set; }

	public bool IsExhausted { get; set; }

	public bool RequiresAspectCard { get; set; }

	public int? UsesRemaining { get; set; }

	public bool OverpayOnly { get; set; }

	public string? AbilityKey { get; set; }

	public string? ExclusiveGroup { get; set; }

	public string Key => AbilityKey ?? SourceCardUniqueId.ToString();
}
