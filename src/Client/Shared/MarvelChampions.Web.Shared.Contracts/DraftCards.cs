using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class DraftCards
{
	public const int MaxCards = 15;

	public static Dictionary<string, int> Available(IReadOnlyDictionary<string, int> deck, IReadOnlyDictionary<string, int>? draft)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		string key;
		int value;
		foreach (KeyValuePair<string, int> item in deck)
		{
			item.Deconstruct(out key, out value);
			string key2 = key;
			int num = value;
			if (num > 0)
			{
				dictionary[key2] = dictionary.GetValueOrDefault(key2) + num;
			}
		}
		if (draft != null)
		{
			foreach (KeyValuePair<string, int> item2 in draft)
			{
				item2.Deconstruct(out key, out value);
				string key3 = key;
				int num2 = value;
				if (num2 > 0)
				{
					dictionary[key3] = dictionary.GetValueOrDefault(key3) + num2;
				}
			}
		}
		return dictionary;
	}

	public static bool SameList(IReadOnlyDictionary<string, int> a, IReadOnlyDictionary<string, int> b)
	{
		Dictionary<string, int> left = a.Where((KeyValuePair<string, int> kv) => kv.Value > 0).ToDictionary((KeyValuePair<string, int> kv) => kv.Key, (KeyValuePair<string, int> kv) => kv.Value, StringComparer.OrdinalIgnoreCase);
		List<KeyValuePair<string, int>> list = b.Where((KeyValuePair<string, int> kv) => kv.Value > 0).ToList();
		if (left.Count == list.Count)
		{
			return list.All((KeyValuePair<string, int> kv) => left.TryGetValue(kv.Key, out var value) && value == kv.Value);
		}
		return false;
	}
}
