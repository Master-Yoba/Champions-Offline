using System;

namespace MarvelChampions.Web.Shared.Contracts;

public sealed class OffAspectAllowance
{
	public string Description { get; init; } = "";

	public Func<CatalogCardDto, bool> Covers { get; init; } = (CatalogCardDto _) => false;

	public int? MaxCopies { get; init; }

	public int? MaxTitles { get; init; }

	public Func<CatalogCardDto, string?>? GroupOf { get; init; }

	public int? MaxTitlesPerGroup { get; init; }

	public bool AllOrNothing { get; init; }
}
