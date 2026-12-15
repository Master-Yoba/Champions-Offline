using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using MarvelChampions.Web.Shared.Contracts;

namespace MarvelChampions.Web.Client.Services;

public static class PastedDeckList
{
	public sealed class Result
	{
		public string? HeroName { get; set; }

		public string? Name { get; set; }

		public List<string> Aspects { get; } = new List<string>();

		public Dictionary<string, int> Slots { get; } = new Dictionary<string, int>();

		public List<ImportSkippedCardDto> Skipped { get; } = new List<ImportSkippedCardDto>();
	}

	private static readonly string[] AspectNames = new string[7] { "Aggression", "Justice", "Leadership", "Protection", "Pool", "Determination", "Venomized" };

	public static bool LooksLikeList(string? input)
	{
		if (string.IsNullOrWhiteSpace(input))
		{
			return false;
		}
		string text = input.Trim();
		if (long.TryParse(text, out var _) || Regex.IsMatch(text, "^https?://\\S+$"))
		{
			return false;
		}
		if (!text.Contains('{') && !text.Contains('\n'))
		{
			return Regex.IsMatch(text, "\\d+\\s*[x×]\\s*\\p{L}|\\p{L}\\s*[x×]\\s*\\d+");
		}
		return true;
	}

	public static Result Parse(string input, DeckCatalogDto catalog)
	{
		Result result = new Result();
		Dictionary<string, CatalogCardDto> byCode = new Dictionary<string, CatalogCardDto>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, List<CatalogCardDto>> dictionary = new Dictionary<string, List<CatalogCardDto>>();
		foreach (CatalogCardDto item in catalog.Cards.Where((CatalogCardDto c) => c.Aspect != "Hero" && !c.IsCampaignOnly))
		{
			foreach (string item2 in (item.AllIds.Count > 0) ? item.AllIds : new List<string> { item.Id })
			{
				byCode.TryAdd(item2, item);
			}
			foreach (string item3 in new string[2]
			{
				Norm(item.Name),
				Norm(item.Name.Split(" (")[0])
			}.Distinct())
			{
				if (!dictionary.TryGetValue(item3, out var value))
				{
					value = (dictionary[item3] = new List<CatalogCardDto>());
				}
				value.Add(item);
			}
		}
		List<(string, int)> list2 = new List<(string, int)>();
		string input2 = input.Trim();
		bool flag = false;
		foreach (Match item4 in Regex.Matches(input2, "\\{(?:[^{}]|\\{[^{}]*\\})*\\}"))
		{
			try
			{
				using JsonDocument jsonDocument = JsonDocument.Parse(item4.Value);
				JsonElement rootElement = jsonDocument.RootElement;
				if (rootElement.TryGetProperty("hero", out var value2) && value2.ValueKind == JsonValueKind.String)
				{
					Result result2 = result;
					if (result2.HeroName == null)
					{
						string text = (result2.HeroName = value2.GetString());
					}
				}
				if (rootElement.TryGetProperty("name", out var value3) && value3.ValueKind == JsonValueKind.String)
				{
					Result result2 = result;
					if (result2.Name == null)
					{
						string text = (result2.Name = value3.GetString());
					}
				}
				if (rootElement.TryGetProperty("aspects", out var value4) && value4.ValueKind == JsonValueKind.Array)
				{
					foreach (JsonElement item5 in value4.EnumerateArray())
					{
						AddAspect(result, item5.GetString());
					}
				}
				JsonElement value5;
				foreach (JsonProperty item6 in ((rootElement.TryGetProperty("cards", out value5) && value5.ValueKind == JsonValueKind.Object) ? value5 : rootElement).EnumerateObject())
				{
					if (item6.Value.ValueKind == JsonValueKind.Number && item6.Value.TryGetInt32(out var value6) && value6 > 0)
					{
						flag = true;
						if (byCode.TryGetValue(item6.Name, out CatalogCardDto value7))
						{
							Add(result, value7, value6);
						}
						else if (Regex.IsMatch(item6.Name, "^\\d{4,6}[a-z]?$"))
						{
							Skip(result, item6.Name, value6, "Not in this app's card pool");
						}
						else
						{
							list2.Add((item6.Name, value6));
						}
					}
				}
			}
			catch (JsonException)
			{
			}
		}
		input2 = Regex.Replace(input2, "\\{(?:[^{}]|\\{[^{}]*\\})*\\}", "\n");
		string[] array = input2.Split('\n');
		foreach (string input3 in array)
		{
			string text4 = Regex.Replace(input3, "[*`_]", "").Trim().TrimStart(new char[4] { '-', '•', '>', ' ' });
			if (text4.Length == 0)
			{
				continue;
			}
			Match heroLine = Regex.Match(text4, "^#*\\s*(.+?)\\s+[-–—]\\s+'?(Aggression|Justice|Leadership|Protection|Pool|Determination|Venomized)\\b", RegexOptions.IgnoreCase);
			if (heroLine.Success && !Regex.IsMatch(heroLine.Groups[1].Value, "\\d+\\s*[x×]"))
			{
				CatalogHeroDto catalogHeroDto = catalog.Heroes.FirstOrDefault((CatalogHeroDto h) => Norm(h.Name) == Norm(heroLine.Groups[1].Value) || Norm(h.Name.Split(" (")[0]) == Norm(heroLine.Groups[1].Value));
				if (catalogHeroDto != null)
				{
					Result result2 = result;
					if (result2.HeroName == null)
					{
						string text = (result2.HeroName = catalogHeroDto.Name);
					}
					AddAspect(result, heroLine.Groups[2].Value);
					result2 = result;
					if (result2.Name == null)
					{
						string text = (result2.Name = text4.TrimStart(new char[2] { '#', ' ' }));
					}
					continue;
				}
			}
			if (flag || Regex.IsMatch(text4, "^(kit|identity kit|plus the hero|builder slots)\\b", RegexOptions.IgnoreCase))
			{
				continue;
			}
			text4 = Regex.Replace(text4, "^[\\p{L} ]+\\(\\d+\\)\\s*:\\s*", "");
			string[] array2 = text4.Split(',', ';');
			for (int num2 = 0; num2 < array2.Length; num2++)
			{
				string input4 = array2[num2].Trim();
				Match match2 = Regex.Match(input4, "^([1-3])\\s*[x×]?\\s+([\"“‘']?\\p{L}.+)$");
				Match match3 = Regex.Match(input4, "^([\"“‘']?\\p{L}.+?)\\s*[x×]\\s*([1-3])$");
				if (match2.Success)
				{
					list2.Add((match2.Groups[2].Value.Trim(), int.Parse(match2.Groups[1].Value)));
				}
				else if (match3.Success)
				{
					list2.Add((match3.Groups[1].Value.Trim(), int.Parse(match3.Groups[2].Value)));
				}
			}
		}
		Dictionary<string, int> dictionary2 = new Dictionary<string, int>();
		foreach (var (s, num3) in list2)
		{
			if (dictionary.TryGetValue(Norm(s), out var value8) && value8.Select((CatalogCardDto o) => Asp(o)).Distinct().Count() == 1)
			{
				string text6 = Asp(value8[0]);
				if (text6 != "Basic")
				{
					dictionary2[text6] = dictionary2.GetValueOrDefault(text6) + num3;
				}
			}
		}
		foreach (CatalogCardDto item7 in result.Slots.Keys.Select((string k) => byCode[k]))
		{
			if (Asp(item7) != "Basic")
			{
				dictionary2[Asp(item7)] = dictionary2.GetValueOrDefault(Asp(item7)) + 1;
			}
		}
		if (result.Aspects.Count == 0)
		{
			foreach (string item8 in from kv in dictionary2
				orderby kv.Value descending
				select kv.Key)
			{
				AddAspect(result, item8);
			}
		}
		foreach (var (text7, copies) in list2)
		{
			if (!dictionary.TryGetValue(Norm(text7), out var value9))
			{
				Skip(result, text7, copies, "No card by that name in this app's card pool");
				continue;
			}
			CatalogCardDto card = value9.FirstOrDefault((CatalogCardDto o) => result.Aspects.Contains(Asp(o))) ?? value9.FirstOrDefault((CatalogCardDto o) => Asp(o) == "Basic") ?? value9[0];
			Add(result, card, copies);
		}
		return result;
	}

	private static string Asp(CatalogCardDto c)
	{
		return c.Aspect.Replace("'", "");
	}

	private static void AddAspect(Result r, string? aspect)
	{
		string text = AspectNames.FirstOrDefault((string x) => string.Equals(x, (aspect ?? "").Replace("'", ""), StringComparison.OrdinalIgnoreCase));
		if (text != null && !r.Aspects.Contains(text))
		{
			r.Aspects.Add(text);
		}
	}

	private static void Add(Result r, CatalogCardDto card, int copies)
	{
		r.Slots[card.Id] = Math.Min(card.CopyLimit, r.Slots.GetValueOrDefault(card.Id) + copies);
	}

	private static void Skip(Result r, string what, int copies, string reason)
	{
		ImportSkippedCardDto importSkippedCardDto = r.Skipped.FirstOrDefault((ImportSkippedCardDto s) => s.Code == what);
		if (importSkippedCardDto != null)
		{
			importSkippedCardDto.Copies += copies;
			return;
		}
		r.Skipped.Add(new ImportSkippedCardDto
		{
			Code = what,
			Name = what,
			Copies = copies,
			Reason = reason
		});
	}

	private static string Norm(string s)
	{
		return Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]", "");
	}
}
