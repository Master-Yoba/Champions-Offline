using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class GameModeTokens
{
	public const string HeroicPrefix = "heroic-";

	public const string EscalationPrefix = "escalation-";

	public const string SkirmishPrefix = "skirmish-";

	public const string UnseenPrefix = "unseen-random-";

	public const string TeamUpSwap = "team-up-swap";

	public const string SideSetsOnly = "side-sets-only";

	public const string StartEnvironmentPrefix = "start-environment-";

	public const string LeagueLevelPrefix = "league-level-";

	public const string DoomMode = "doom-mode";

	public const int MaxHeroicLevel = 4;

	public static string Heroic(int level)
	{
		return $"{"heroic-"}{Math.Clamp(level, 1, 4)}";
	}

	public static string Escalation(int rounds)
	{
		return $"{"escalation-"}{Math.Max(1, rounds)}";
	}

	public static string Skirmish(int stage)
	{
		return $"{"skirmish-"}{Math.Clamp(stage, 1, 3)}";
	}

	public static string Unseen(int count)
	{
		return $"{"unseen-random-"}{Math.Max(1, count)}";
	}

	public static string StartEnvironment(string id)
	{
		return "start-environment-" + id;
	}

	public static string LeagueLevelToken(int level)
	{
		return $"{"league-level-"}{ModokLeagueS6Levels.Clamp(level)}";
	}

	private static int? Number(string id, string prefix)
	{
		if (id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
		{
			int length = prefix.Length;
			if (int.TryParse(id.Substring(length, id.Length - length), out var result))
			{
				return result;
			}
		}
		return null;
	}

	public static bool IsToken(string? id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return false;
		}
		string text = id.Trim();
		if (!text.Equals("team-up-swap", StringComparison.OrdinalIgnoreCase) && !text.Equals("side-sets-only", StringComparison.OrdinalIgnoreCase) && !text.Equals("doom-mode", StringComparison.OrdinalIgnoreCase) && !Number(text, "heroic-").HasValue && !Number(text, "escalation-").HasValue && !Number(text, "skirmish-").HasValue && !Number(text, "unseen-random-").HasValue && !Number(text, "league-level-").HasValue)
		{
			return StartEnvironmentId(text) != null;
		}
		return true;
	}

	private static string? StartEnvironmentId(string id)
	{
		if (!id.StartsWith("start-environment-", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		int length = "start-environment-".Length;
		return StartingEnvironments.Find(id.Substring(length, id.Length - length))?.Id;
	}

	public static List<string> StartEnvironmentIds(IEnumerable<string>? modules)
	{
		return (from m in modules ?? Enumerable.Empty<string>()
			select StartEnvironmentId(m.Trim()) into id
			where id != null
			select (id)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
	}

	public static int HeroicLevel(IEnumerable<string>? modules)
	{
		return Math.Clamp((from m in modules ?? Enumerable.Empty<string>()
			select Number(m.Trim(), "heroic-") into n
			where n.HasValue
			select n.Value).DefaultIfEmpty(0).Max(), 0, 4);
	}

	public static int? LeagueLevel(IEnumerable<string>? modules)
	{
		return (modules ?? Enumerable.Empty<string>()).Select((string m) => Number(m.Trim(), "league-level-")).FirstOrDefault((int? n) =>
		{
			if (n.HasValue)
			{
				int valueOrDefault = n.GetValueOrDefault();
				if (valueOrDefault >= 1)
				{
					return valueOrDefault <= 6;
				}
			}
			return false;
		});
	}

	public static int EscalationEvery(IEnumerable<string>? modules)
	{
		return (from m in modules ?? Enumerable.Empty<string>()
			select Number(m.Trim(), "escalation-") into n
			where n.HasValue && n.GetValueOrDefault() >= 1
			select n.Value).DefaultIfEmpty(0).Min();
	}

	public static int? SkirmishStage(IEnumerable<string>? modules)
	{
		return (modules ?? Enumerable.Empty<string>()).Select((string m) => Number(m.Trim(), "skirmish-")).FirstOrDefault((int? n) =>
		{
			if (n.HasValue)
			{
				int valueOrDefault = n.GetValueOrDefault();
				if (valueOrDefault >= 1)
				{
					return valueOrDefault <= 3;
				}
			}
			return false;
		});
	}

	public static int UnseenCount(IEnumerable<string>? modules)
	{
		return Math.Clamp((from m in modules ?? Enumerable.Empty<string>()
			select Number(m.Trim(), "unseen-random-") into n
			where n.HasValue
			select n).Sum((int? n) => n.Value), 0, 7);
	}

	public static bool SideSetsOnlyOn(IEnumerable<string>? modules)
	{
		return (modules ?? Enumerable.Empty<string>()).Any((string m) => m.Trim().Equals("side-sets-only", StringComparison.OrdinalIgnoreCase));
	}

	public static bool DoomModeOn(IEnumerable<string>? modules)
	{
		return (modules ?? Enumerable.Empty<string>()).Any((string m) => m.Trim().Equals("doom-mode", StringComparison.OrdinalIgnoreCase));
	}

	public static bool TeamUpSwapOn(IEnumerable<string>? modules)
	{
		return (modules ?? Enumerable.Empty<string>()).Any((string m) => m.Trim().Equals("team-up-swap", StringComparison.OrdinalIgnoreCase));
	}

	public static List<string> Strip(IEnumerable<string>? modules)
	{
		return (modules ?? Enumerable.Empty<string>()).Where((string m) => !IsToken(m)).ToList();
	}

	public static string? Describe(string? id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return null;
		}
		string text = id.Trim();
		if (text.Equals("team-up-swap", StringComparison.OrdinalIgnoreCase))
		{
			return "Team-Up swaps";
		}
		if (text.Equals("side-sets-only", StringComparison.OrdinalIgnoreCase))
		{
			return "Leader's side sets only";
		}
		if (text.Equals("doom-mode", StringComparison.OrdinalIgnoreCase))
		{
			return "Doom Mode";
		}
		int? num = Number(text, "heroic-");
		if (num.HasValue)
		{
			int valueOrDefault = num.GetValueOrDefault();
			return $"Heroic {valueOrDefault}";
		}
		num = Number(text, "escalation-");
		if (num.HasValue)
		{
			int valueOrDefault2 = num.GetValueOrDefault();
			if (valueOrDefault2 != 1)
			{
				return $"Escalation (every {valueOrDefault2} rounds)";
			}
			return "Escalation (every round)";
		}
		num = Number(text, "skirmish-");
		if (num.HasValue)
		{
			int valueOrDefault3 = num.GetValueOrDefault();
			return "Skirmish (stage " + Roman(valueOrDefault3) + ")";
		}
		num = Number(text, "league-level-");
		if (num.HasValue)
		{
			int valueOrDefault4 = num.GetValueOrDefault();
			return "League level " + ModokLeagueS6Levels.Stars(valueOrDefault4);
		}
		num = Number(text, "unseen-random-");
		if (num.HasValue)
		{
			int valueOrDefault5 = num.GetValueOrDefault();
			if (valueOrDefault5 != 1)
			{
				return $"{valueOrDefault5} unseen random sets";
			}
			return "1 unseen random set";
		}
		string text2 = StartEnvironmentId(text);
		if (text2 != null)
		{
			return "Starts in play: " + StartingEnvironments.Find(text2).Name;
		}
		return null;
	}

	public static string Roman(int n)
	{
		return n switch
		{
			1 => "I",
			2 => "II",
			3 => "III",
			4 => "IV",
			_ => n.ToString(),
		};
	}
}
