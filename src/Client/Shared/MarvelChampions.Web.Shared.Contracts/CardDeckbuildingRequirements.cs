using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class CardDeckbuildingRequirements
{
	public static readonly IReadOnlyList<CardDeckbuildingRequirement> All = new List<CardDeckbuildingRequirement>
	{
		new CardDeckbuildingRequirement
		{
			CardIds = new string[2] { "DSII34A", "DSII34B" },
			CardName = "Sorcerer Supreme",
			AlterEgoTrait = "Mystic"
		}
	};

	public static CardDeckbuildingRequirement? For(string? cardId)
	{
		if (!string.IsNullOrWhiteSpace(cardId))
		{
			return All.FirstOrDefault((CardDeckbuildingRequirement r) => r.CardIds.Any((string id) => id.Equals(cardId, StringComparison.OrdinalIgnoreCase)));
		}
		return null;
	}
}
