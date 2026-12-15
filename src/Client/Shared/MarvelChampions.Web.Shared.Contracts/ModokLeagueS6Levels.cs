using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MarvelChampions.Web.Shared.Contracts;

public static class ModokLeagueS6Levels
{
	public const string InfinitePrelates = "modok-s6-601";

	public const string PrelateBreakout = "modok-s6-602";

	public const int Min = 1;

	public const int Max = 6;

	public const int Default = 2;

	public static bool IsScenario(string? villainId)
	{
		string text = Key(villainId);
		if (text == "modoks6601" || text == "modoks6602")
		{
			return true;
		}
		return false;
	}

	private static string Key(string? villainId)
	{
		return new string((villainId ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
	}

	public static int Clamp(int level)
	{
		return Math.Clamp(level, 1, 6);
	}

	public static string Stars(int level)
	{
		level = Clamp(level);
		if (level != 6)
		{
			return new string('☆', level);
		}
		return new string('★', 6);
	}

	public static int LevelOf(IEnumerable<string>? modules)
	{
		return GameModeTokens.LeagueLevel(modules) ?? 2;
	}

	public static string Difficulty(int level)
	{
		if (Clamp(level) < 2)
		{
			return "Standard";
		}
		return "Expert";
	}

	public static List<string> SetupModules(int level)
	{
		level = Clamp(level);
		List<string> list = new List<string> { "Standard III" };
		if (level >= 2)
		{
			list.Add("Expert");
		}
		if (level == 6)
		{
			list.Add(GameModeTokens.Heroic(1));
		}
		list.Add(GameModeTokens.LeagueLevelToken(level));
		return list;
	}

	public static List<string>? Normalize(string? villainId, List<string>? modules, ref string difficulty)
	{
		if (!IsScenario(villainId))
		{
			return modules;
		}
		int level = LevelOf(modules);
		List<string> second = (modules ?? new List<string>()).Where((string m) => !ReplacedByLevel(m)).ToList();
		difficulty = Difficulty(level);
		return SetupModules(level).Concat(second).ToList();
	}

	private static bool ReplacedByLevel(string? id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return true;
		}
		string text = id.Trim();
		if (Regex.IsMatch(text, "^(standard|expert)([\\s\\-_]*(i{1,3}|iv|[0-9]+))?$", RegexOptions.IgnoreCase))
		{
			return true;
		}
		if (!text.StartsWith("heroic-", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("escalation-", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("skirmish-", StringComparison.OrdinalIgnoreCase))
		{
			return text.StartsWith("league-level-", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static string Describe(string? villainId, int level)
	{
		level = Clamp(level);
		string text = ((level >= 2) ? "Standard III and Expert I." : "Standard III.");
		if (Key(villainId) == "modoks6601")
		{
			string text2 = text + ((level >= 2) ? " Thanos II and III." : " Thanos I and II.");
			if (level == 3)
			{
				text2 += " You start with a Prelate in play.";
			}
			if (level == 4)
			{
				text2 += " You start with a Prelate, Armored Assault and 1 acceleration token in play.";
			}
			if (level >= 5)
			{
				text2 += " You start with a Prelate, Armored Assault and 2 acceleration tokens in play. When the stone deck runs out, Armored Assault comes back before the next Prelate. Advancing to Thanos III advances the main scheme to stage 2.";
			}
			if (level == 6)
			{
				text2 += " Heroic 1.";
			}
			return text2;
		}
		string text3 = text + ((level >= 2) ? " M.O.D.O.K. (B)." : " M.O.D.O.K. (A).");
		if (level == 3)
		{
			text3 += " Adaptoids have 10 hit points.";
		}
		if (level >= 4)
		{
			text3 += " Adaptoids have 10 hit points and enter play with Annoying Attachments.";
		}
		if (level >= 5)
		{
			text3 += " Adaptoids and Prelates activate after they enter play.";
		}
		if (level == 6)
		{
			text3 += " Prelates gain the Adaptoid trait. Heroic 1.";
		}
		return text3;
	}
}
