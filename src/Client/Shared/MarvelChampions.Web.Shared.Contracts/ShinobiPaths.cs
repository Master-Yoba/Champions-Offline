using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class ShinobiPaths
{
	public const string Aspect = "Shinobi";

	public const string Bushido = "Bushido";

	public const string KujiKiri = "Kuji-Kiri";

	public const string Ninjutsu = "Ninjutsu";

	public const string Taijutsu = "Taijutsu";

	public const string LastRoninId = "INWP11";

	private static readonly Dictionary<string, string[]> Types = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
	{
		["INWP01"] = new string[1] { "Ninjutsu" },
		["INWP02"] = new string[1] { "Kuji-Kiri" },
		["INWP03"] = new string[1] { "Bushido" },
		["INWP04"] = new string[1] { "Taijutsu" },
		["INWP05"] = new string[2] { "Bushido", "Taijutsu" },
		["INWP06"] = new string[2] { "Kuji-Kiri", "Ninjutsu" },
		["INWP07"] = new string[2] { "Ninjutsu", "Taijutsu" },
		["INWP08"] = new string[2] { "Kuji-Kiri", "Taijutsu" },
		["INWP09"] = new string[2] { "Bushido", "Ninjutsu" },
		["INWP10"] = new string[2] { "Bushido", "Kuji-Kiri" },
		["INWP11"] = new string[4] { "Bushido", "Ninjutsu", "Kuji-Kiri", "Taijutsu" },
		["INWD01"] = new string[2] { "Bushido", "Kuji-Kiri" },
		["INWD02"] = new string[2] { "Bushido", "Kuji-Kiri" },
		["INWD03"] = new string[2] { "Bushido", "Ninjutsu" },
		["INWD04"] = new string[2] { "Bushido", "Ninjutsu" },
		["INWD05"] = new string[2] { "Bushido", "Taijutsu" },
		["INWD06"] = new string[2] { "Bushido", "Taijutsu" },
		["INWD07"] = new string[2] { "Kuji-Kiri", "Ninjutsu" },
		["INWD08"] = new string[2] { "Kuji-Kiri", "Ninjutsu" },
		["INWD09"] = new string[2] { "Kuji-Kiri", "Taijutsu" },
		["INWD10"] = new string[2] { "Kuji-Kiri", "Taijutsu" },
		["INWD11"] = new string[2] { "Ninjutsu", "Taijutsu" },
		["INWD12"] = new string[2] { "Ninjutsu", "Taijutsu" }
	};

	public static IReadOnlyList<string> TypesOf(string? cardId)
	{
		if (string.IsNullOrWhiteSpace(cardId))
		{
			return Array.Empty<string>();
		}
		string text = cardId.Trim();
		if (Types.TryGetValue(text, out string[] value))
		{
			return value;
		}
		if (text.StartsWith("INWB", StringComparison.OrdinalIgnoreCase))
		{
			return new string[1] { "Bushido" };
		}
		if (text.StartsWith("INWK", StringComparison.OrdinalIgnoreCase))
		{
			return new string[1] { "Kuji-Kiri" };
		}
		if (text.StartsWith("INWN", StringComparison.OrdinalIgnoreCase))
		{
			return new string[1] { "Ninjutsu" };
		}
		if (text.StartsWith("INWT", StringComparison.OrdinalIgnoreCase))
		{
			return new string[1] { "Taijutsu" };
		}
		return Array.Empty<string>();
	}

	public static bool IsPath(string? cardId)
	{
		return cardId?.StartsWith("INWP", StringComparison.OrdinalIgnoreCase) ?? false;
	}

	public static string? PathOf(IEnumerable<string> cardIds)
	{
		List<string> list = cardIds.Where(IsPath).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		if (list.Count != 1)
		{
			return null;
		}
		return list[0];
	}

	public static bool HasLastRonin(IEnumerable<string> cardIds)
	{
		return string.Equals(PathOf(cardIds), "INWP11", StringComparison.OrdinalIgnoreCase);
	}

	public static bool Allows(string? pathId, string cardId)
	{
		if (pathId != null)
		{
			return TypesOf(cardId).Intersect(TypesOf(pathId), StringComparer.OrdinalIgnoreCase).Any();
		}
		return false;
	}

	public static bool Offered(CatalogCardDto card, IReadOnlyCollection<string> deckIds)
	{
		if (!card.Aspect.Equals("Shinobi", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (deckIds.Contains(card.Id))
		{
			return true;
		}
		string text = PathOf(deckIds);
		if (!IsPath(card.Id))
		{
			return Allows(text, card.Id);
		}
		return text == null;
	}
}
