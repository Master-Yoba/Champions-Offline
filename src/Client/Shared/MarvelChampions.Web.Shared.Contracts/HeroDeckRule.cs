using System;

namespace MarvelChampions.Web.Shared.Contracts;

public sealed class HeroDeckRule
{
	public string HeroName { get; init; } = "";

	public string AbilityName { get; init; } = "";

	public string Text { get; init; } = "";

	public int AspectCount { get; init; } = 1;

	public bool AllAspects { get; init; }

	public bool EqualAspectSplit { get; init; }

	public int MinPerAspect { get; init; }

	public int? MaxPrintedCost { get; init; }

	public Func<CatalogCardDto, bool>? Forbids { get; init; }

	public string ForbidsDescription { get; init; } = "";

	public int? MaxCopiesOfOffIdentityCards { get; init; }

	public Func<CatalogCardDto, bool>? CoveredCopyCapApplies { get; init; }

	public int CoveredCopyCap { get; init; } = 1;

	public string CoveredCopyCapDescription { get; init; } = "";

	public OffAspectAllowance? OffAspect { get; init; }
}
