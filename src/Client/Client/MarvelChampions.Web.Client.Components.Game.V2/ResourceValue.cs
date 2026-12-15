using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public static class ResourceValue
{
	public static int Of(CardDto card, CardDto? target, bool ignoreDoubling = false)
	{
		if (target != null && !string.IsNullOrEmpty(card.ForOther) && card.OtherAmount > 0 && Matches(target, card.ForOther))
		{
			return card.OtherAmount;
		}
		List<string> doubled = (ignoreDoubling ? null : target?.DoubleResourcesWhenPaying) ?? new List<string>();
		return card.Resources?.Sum((CardResourceDto r) => (!doubled.Any((string d) => string.Equals(d, r.Symbol, StringComparison.OrdinalIgnoreCase))) ? r.Amount : (r.Amount * 2)) ?? 0;
	}

	public static int Of(ResourceAbilityDto ability, CardDto? target, bool ignoreDoubling = false)
	{
		List<string> doubled = (ignoreDoubling ? null : target?.DoubleResourcesWhenPaying) ?? new List<string>();
		return Worth(ability.ResourceType, ability.Amount) + ((!string.IsNullOrEmpty(ability.ExtraResourceType)) ? Worth(ability.ExtraResourceType, 1) : 0) + (ability.ExtraResources ?? new List<CardResourceDto>()).Sum((CardResourceDto e) => Worth(e.Symbol, e.Amount));
		int Worth(string? symbol, int amount)
		{
			if (symbol == null || !doubled.Any((string d) => string.Equals(d, symbol, StringComparison.OrdinalIgnoreCase)))
			{
				return amount;
			}
			return amount * 2;
		}
	}

	public static bool Matches(CardDto target, string forOther)
	{
		if (!(forOther == "IdentitySpecific"))
		{
			if (!(forOther == "AllySharingIdentityTrait"))
			{
				if (!forOther.Contains('|'))
				{
					if (!string.Equals(target.Aspect, forOther, StringComparison.OrdinalIgnoreCase) && !string.Equals(target.Type, forOther, StringComparison.OrdinalIgnoreCase))
					{
						List<string> keywords = target.Keywords;
						if (keywords == null || !keywords.Any((string k) => string.Equals(k, forOther, StringComparison.OrdinalIgnoreCase)))
						{
							return target.Traits?.Any((string k) => string.Equals(k, forOther, StringComparison.OrdinalIgnoreCase)) ?? false;
						}
					}
					return true;
				}
				return forOther.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Any((string p) => Matches(target, p));
			}
			return target.SharesIdentityTrait;
		}
		return string.IsNullOrEmpty(target.Aspect);
	}

	public static bool IsBoosted(CardDto card, CardDto? target)
	{
		return Of(card, target) > (card.Resources?.Sum((CardResourceDto r) => r.Amount) ?? 0);
	}
}
