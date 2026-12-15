using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class LfgWants
{
	public static readonly IReadOnlyList<(string Key, string Label)> All = new (string, string)[4]
	{
		("any", "Anyone welcome"),
		("unique-aspects", "Aspects different from the ones seated"),
		("experienced", "Players who know the rules"),
		("newcomers", "New players welcome")
	};

	public static bool IsKnown(string? key)
	{
		return All.Any(((string Key, string Label) w) => w.Key == key);
	}

	public static string Label(string? key)
	{
		foreach (var item in All)
		{
			if (item.Key == key)
			{
				return item.Label;
			}
		}
		return All[0].Label;
	}
}
