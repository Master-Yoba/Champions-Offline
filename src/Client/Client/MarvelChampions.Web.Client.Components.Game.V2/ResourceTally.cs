using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public static class ResourceTally
{
	private static readonly string[] Order = new string[4] { "mental", "physical", "energy", "wild" };

	public static List<ResourceCount> Of(IEnumerable<CardDto> cards, IEnumerable<ResourceAbilityDto> abilities)
	{
		Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (CardDto card in cards)
		{
			foreach (CardResourceDto item in card.Resources ?? new List<CardResourceDto>())
			{
				Add(item.Symbol, item.Amount);
			}
		}
		foreach (ResourceAbilityDto ability in abilities)
		{
			Add(ability.ResourceType, ability.Amount);
			if (!string.IsNullOrEmpty(ability.ExtraResourceType))
			{
				Add(ability.ExtraResourceType, 1);
			}
			foreach (CardResourceDto item2 in ability.ExtraResources ?? new List<CardResourceDto>())
			{
				Add(item2.Symbol, item2.Amount);
			}
		}
		return (from s in Order.Where(counts.ContainsKey)
			select new ResourceCount(s, counts[s])).ToList();
		void Add(string? symbol, int amount)
		{
			if (!string.IsNullOrEmpty(symbol) && amount > 0)
			{
				counts[symbol] = counts.GetValueOrDefault(symbol) + amount;
			}
		}
	}

	public static string Words(IEnumerable<string> symbols)
	{
		return string.Join(" and ", from g in symbols.GroupBy((string s) => s, StringComparer.OrdinalIgnoreCase)
			select $"{g.Count()} {g.Key.ToLowerInvariant()}");
	}
}
