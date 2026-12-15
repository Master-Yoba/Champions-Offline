using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class DeckAspectStorage
{
	public static string Join(IEnumerable<string> aspects)
	{
		return string.Join(",", from a in aspects
			where !string.IsNullOrWhiteSpace(a)
			select a.Trim());
	}

	public static List<string> Split(string? stored)
	{
		if (!string.IsNullOrWhiteSpace(stored))
		{
			return stored.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		}
		return new List<string>();
	}

	public static string Primary(string? stored)
	{
		return Split(stored).FirstOrDefault() ?? "";
	}
}
