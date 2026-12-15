using System;

namespace MarvelChampions.Web.Shared.Contracts;

public sealed class CardDeckbuildingRequirement
{
	public string[] CardIds { get; init; } = Array.Empty<string>();

	public string CardName { get; init; } = "";

	public string AlterEgoTrait { get; init; } = "";
}
