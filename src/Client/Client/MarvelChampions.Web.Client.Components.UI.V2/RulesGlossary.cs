using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public static class RulesGlossary
{
	private static readonly Dictionary<string, string> Rules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["guard"] = "Guard: must be defeated before you can attack the villain",
		["overkill"] = "Overkill: damage beyond what defeats the defender carries over",
		["piercing"] = "Piercing: its attacks discard tough status cards",
		["ranged"] = "Ranged: attacks from range, so retaliate does not hit back",
		["stalwart"] = "Stalwart: cannot be stunned or confused",
		["steady"] = "Steady: needs two stunned or two confused cards to be affected",
		["vulnerable"] = "Vulnerable: discarded as soon as it is stunned or confused",
		["toughness"] = "Toughness: enters play with a tough status card",
		["villainous"] = "Villainous: is dealt a boost card when it activates",
		["patrol"] = "Patrol: you cannot thwart the main scheme while it is engaged with you",
		["quickstrike"] = "Quickstrike: attacks immediately when it engages you",
		["retaliate"] = "Retaliate: deals damage back to the character that attacks it",
		["hinder"] = "Hinder: comes into play with that much more threat on it, per player",
		["surge"] = "Surge: reveals another encounter card",
		["peril"] = "Peril: only you may play cards or use abilities while it resolves",
		["incite"] = "Incite: places threat on the main scheme when revealed",
		["restricted"] = "Restricted: you can control at most 2 restricted cards",
		["victory"] = "Victory: goes to the victory display when defeated",
		["fragile"] = "Fragile: attacks against this character gain overkill",
		["weakness"] = "Weakness: begins the game shuffled into your deck and is discarded to your discard pile",
		["hellbound"] = "Hellbound (Ghost Rider): with 3 or more different card types in the encounter discard pile, this effect also happens, right after the main effect"
	};

	public static string? Rule(string keyword)
	{
		string key = (keyword ?? "").Trim().Split(' ')[0].TrimEnd(new char[2] { '.', ',' });
		if (!Rules.TryGetValue(key, out string value))
		{
			return null;
		}
		return value;
	}

	public static string Describe(string keyword)
	{
		return Rule(keyword) ?? keyword;
	}
}
