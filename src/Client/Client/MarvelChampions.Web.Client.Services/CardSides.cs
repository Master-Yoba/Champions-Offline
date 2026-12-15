using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public static class CardSides
{
	private static readonly Dictionary<string, string> Unusual = new Dictionary<string, string>
	{
		["01043"] = "ABC",
		["01144"] = "ABC",
		["02017"] = "B",
		["02018"] = "B",
		["12001"] = "ABC",
		["13001"] = "ABC",
		["21139"] = "A",
		["40081"] = "A",
		["40141"] = "B",
		["40142"] = "B",
		["42001"] = "ABC",
		["45075"] = "A",
		["45179"] = "B",
		["45180"] = "B",
		["45181"] = "B",
		["45182"] = "B",
		["45183"] = "B",
		["45184"] = "A",
		["45185"] = "A",
		["45186"] = "A",
		["47007"] = "ABC",
		["47008"] = "ABC",
		["47010"] = "ABC",
		["55008"] = "B",
		["55009"] = "B",
		["55010"] = "B",
		["55011"] = "B",
		["55027"] = "A",
		["55028"] = "B",
		["55029"] = "A",
		["55030"] = "A",
		["55031"] = "A",
		["55032"] = "A",
		["56096"] = "B",
		["56097"] = "B",
		["56121"] = "B",
		["56122"] = "B",
		["56123"] = "B",
		["56124"] = "B",
		["56141"] = "B",
		["56142"] = "B",
		["56172"] = "B",
		["56173"] = "B",
		["56199"] = "B",
		["56200"] = "B",
		["56201"] = "B",
		["56202"] = "B",
		["57005"] = "B",
		["57006"] = "B",
		["57044"] = "B",
		["57045"] = "B",
		["60040"] = "ABC"
	};

	public static string For(string code)
	{
		if (!Unusual.TryGetValue(code, out var value))
		{
			return "AB";
		}
		return value;
	}
}
