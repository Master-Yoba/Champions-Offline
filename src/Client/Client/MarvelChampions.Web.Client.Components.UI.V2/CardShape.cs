using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public static class CardShape
{
	private static readonly HashSet<string> WideArt = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "42001c" };

	public static bool IsWide(string? cardType)
	{
		if (string.IsNullOrEmpty(cardType))
		{
			return false;
		}
		if ((!(cardType == "Main") && !(cardType == "Side")) || 1 == 0)
		{
			return cardType.Contains("Scheme", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static bool IsWideArt(string? cardId, string? art = null)
	{
		if (cardId != null && WideArt.Contains(cardId))
		{
			return !(art?.Contains("/alt/") ?? false);
		}
		return false;
	}
}
