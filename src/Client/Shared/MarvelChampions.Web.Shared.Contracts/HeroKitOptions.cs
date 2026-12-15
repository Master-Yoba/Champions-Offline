using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class HeroKitOptions
{
	public static CatalogCardDto? Find(CatalogHeroDto? hero, string id)
	{
		return hero?.OptionalCards.FirstOrDefault((CatalogCardDto o) => string.Equals(o.Id, id, StringComparison.OrdinalIgnoreCase));
	}

	public static bool IsOptional(CatalogHeroDto? hero, string id)
	{
		return Find(hero, id) != null;
	}

	public static List<CatalogCardDto> Chosen(CatalogHeroDto? hero, IReadOnlyDictionary<string, int> slots)
	{
		if (hero != null)
		{
			return hero.OptionalCards.Where((CatalogCardDto o) => slots.TryGetValue(o.Id, out var value) && value > 0).ToList();
		}
		return new List<CatalogCardDto>();
	}

	public static Dictionary<string, int> CustomSlots(CatalogHeroDto? hero, IReadOnlyDictionary<string, int> slots)
	{
		return slots.Where((KeyValuePair<string, int> kv) => !IsOptional(hero, kv.Key)).ToDictionary((KeyValuePair<string, int> kv) => kv.Key, (KeyValuePair<string, int> kv) => kv.Value, StringComparer.OrdinalIgnoreCase);
	}

	public static List<CatalogCardDto> Kit(CatalogHeroDto? hero, IReadOnlyDictionary<string, int> slots)
	{
		if (hero == null)
		{
			return new List<CatalogCardDto>();
		}
		List<CatalogCardDto> list = Chosen(hero, slots);
		HashSet<string> replaced = new HashSet<string>(from o in list
			where o.ReplacesId != null
			select o.ReplacesId, StringComparer.OrdinalIgnoreCase);
		return hero.SignatureCards.Where((CatalogCardDto c) => !replaced.Contains(c.Id)).Concat(list).ToList();
	}

	public static CatalogCardDto? ChosenFor(CatalogHeroDto? hero, IReadOnlyDictionary<string, int> slots, string kitId)
	{
		return Chosen(hero, slots).FirstOrDefault((CatalogCardDto o) => string.Equals(o.ReplacesId, kitId, StringComparison.OrdinalIgnoreCase));
	}

	public static void ChooseFor(CatalogHeroDto hero, Dictionary<string, int> slots, string kitId, string? optionalId)
	{
		foreach (CatalogCardDto item in hero.OptionalCards.Where((CatalogCardDto o) => string.Equals(o.ReplacesId, kitId, StringComparison.OrdinalIgnoreCase)))
		{
			slots.Remove(item.Id);
		}
		CatalogCardDto catalogCardDto = ((optionalId == null) ? null : Find(hero, optionalId));
		if (catalogCardDto != null)
		{
			slots[catalogCardDto.Id] = Math.Max(1, catalogCardDto.SignatureQuantity);
		}
	}

	public static void SetAddOn(CatalogHeroDto hero, Dictionary<string, int> slots, string optionalId, bool on)
	{
		CatalogCardDto catalogCardDto = Find(hero, optionalId);
		if (catalogCardDto != null)
		{
			if (on)
			{
				slots[catalogCardDto.Id] = Math.Max(1, catalogCardDto.SignatureQuantity);
			}
			else
			{
				slots.Remove(catalogCardDto.Id);
			}
		}
	}
}
