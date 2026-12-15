using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MarvelChampions.Web.Client.Services;

public static class VillainThemes
{
	public static readonly VillainTheme Default = new VillainTheme("#9B78DB", "#B79AE8", "#171614", "#201E1B", "cloth", "slab", "neutral playmat");

	private static readonly Dictionary<string, VillainTheme> Table = new Dictionary<string, VillainTheme>(StringComparer.OrdinalIgnoreCase)
	{
		["rhino"] = new VillainTheme("#F2B705", "#F7CB4E", "#16150F", "#22200F", "concrete", "stencil", "poured concrete, hazard yellow"),
		["klaw"] = new VillainTheme("#E5007D", "#FF63B4", "#171016", "#241326", "sonic", "cut", "magenta sonic distortion"),
		["ultron"] = new VillainTheme("#7FD4E8", "#A9E4F1", "#0E1316", "#152227", "steel", "engraved", "cold machined steel"),
		["hela"] = new VillainTheme("#1E8C5A", "#4FBE8B", "#0F1410", "#16211A", "stone", "gilt", "Asgardian green and gold"),
		["thanos"] = new VillainTheme("#7B4FC4", "#A585DF", "#12101A", "#1B1728", "stone", "gilt", "violet, monumental"),
		["red-skull"] = new VillainTheme("#B4131A", "#E45B5F", "#141010", "#1F1413", "steel", "stencil", "Hydra red, military"),
		["mysterio"] = new VillainTheme("#5CE1B0", "#8FEDCB", "#101418", "#152023", "sonic", "cut", "fishbowl green, unreal"),
		["magneto"] = new VillainTheme("#B0142E", "#E1596E", "#120F12", "#1C1418", "steel", "engraved", "crimson and iron"),
		["venom"] = new VillainTheme("#6E6E7E", "#A3A3B4", "#0B0B0E", "#131318", "ash", "cut", "black symbiote, almost no accent"),
		["master-mold"] = new VillainTheme("#C96A1E", "#E3934F", "#141210", "#211A13", "circuit", "engraved", "Sentinel orange"),
		["mojo"] = new VillainTheme("#E8D33A", "#F0E27B", "#180F18", "#231627", "circuit", "cut", "broadcast yellow, garish"),
		["kang"] = new VillainTheme("#3FA9A0", "#71C8C1", "#0F1516", "#172223", "circuit", "engraved", "temporal teal")
	};

	public static int Count => Table.Count;

	public static IEnumerable<(string Id, VillainTheme Theme)> Named => from kv in Table
		orderby kv.Key
		select (Key: kv.Key, Value: kv.Value);

	public static VillainTheme For(string? villainId)
	{
		if (villainId == null || !Table.TryGetValue(villainId, out VillainTheme value))
		{
			return Default;
		}
		return value;
	}

	public static bool IsThemed(string? villainId)
	{
		if (villainId != null)
		{
			return Table.ContainsKey(villainId);
		}
		return false;
	}

	public static string? KeyFor(string? villainId, string? villainName)
	{
		string text = Norm(villainId);
		string text2 = Norm(Regex.Replace(villainName ?? "", "\\s*\\(.*\\)\\s*$", ""));
		string[] array = new string[4]
		{
			text,
			StripStage(text),
			text2,
			StripStage(text2)
		};
		foreach (string text3 in array)
		{
			if (text3 != null && Table.ContainsKey(text3))
			{
				return text3;
			}
		}
		return text;
		static string? Norm(string? s)
		{
			if (!string.IsNullOrWhiteSpace(s))
			{
				return Regex.Replace(s.Trim().ToLowerInvariant(), "[\\s_]+", "-");
			}
			return null;
		}
		static string? StripStage(string? s)
		{
			if (s != null)
			{
				return Regex.Replace(s, "-?(one|two|three|four|i{1,3}|iv|[0-9]+|[ab][0-9]?)$", "");
			}
			return null;
		}
	}

	public static string Style(string? villainId)
	{
		VillainTheme villainTheme = For(villainId);
		return $"--accent:{villainTheme.Accent};--accent-ink:{villainTheme.AccentInk};--accent-soft:color-mix(in srgb, {villainTheme.Accent} 16%, transparent);--g-1:{villainTheme.MatBase};--g-2:{villainTheme.MatTint};";
	}
}
