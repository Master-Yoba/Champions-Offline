using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class DualAspectCards
{
	private static readonly Dictionary<string, string> SecondAspect = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["IWTD01"] = "Justice",
		["IWTD02"] = "Leadership",
		["IWTD03"] = "Protection",
		["IWTD04"] = "Leadership",
		["IWTD05"] = "Protection",
		["IWTD06"] = "Protection"
	};

	public static bool AllowedBySecondAspect(string? cardId, IEnumerable<string> aspects)
	{
		if (cardId != null && SecondAspect.TryGetValue(cardId, out string second))
		{
			return aspects.Any((string a) => a.Equals(second, StringComparison.OrdinalIgnoreCase));
		}
		return false;
	}
}
