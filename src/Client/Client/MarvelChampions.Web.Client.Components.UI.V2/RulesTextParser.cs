using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public static class RulesTextParser
{
	private const string TriggerPattern = "(?<trig>(?<![\\w-])(?:(?:Forced|Hero|Alter-Ego)\\s+)*(?:Action|Interrupt|Response|Resource|Setup|Special|When Revealed|When Defeated|When Completed|Boost)(?:\\s*\\((?:attack|thwart|defense|defence)\\))?)(?=\\s*:)";

	private const string KeywordPattern = "(?<kw>\\b(?:Guard|Patrol|Piercing|Ranged|Overkill|Stalwart|Steady|Toughness|Villainous|Quickstrike|Peril|Restricted|Hellbound|[Ss]urge|Retaliate \\d+|Incite \\d+|Hinder \\d+|Victory \\d+)\\b)";

	private const string Pattern = "(?<trig>(?<![\\w-])(?:(?:Forced|Hero|Alter-Ego)\\s+)*(?:Action|Interrupt|Response|Resource|Setup|Special|When Revealed|When Defeated|When Completed|Boost)(?:\\s*\\((?:attack|thwart|defense|defence)\\))?)(?=\\s*:)|\\[\\[(?<trait>[^\\[\\]]{1,40})\\]\\]|\\[(?<icon>physical|mental|energy|wild|boost|star|crisis|hazard|acceleration|amplify)\\]|(?<kw>\\b(?:Guard|Patrol|Piercing|Ranged|Overkill|Stalwart|Steady|Toughness|Villainous|Quickstrike|Peril|Restricted|Hellbound|[Ss]urge|Retaliate \\d+|Incite \\d+|Hinder \\d+|Victory \\d+)\\b)|(?<status>\\b(?:[Ss]tunned|[Cc]onfused|[Tt]ough|[Ss]tun|[Cc]onfuse)\\b)|(?<stat>\\b(?:THW|ATK|DEF|REC|SCH)\\b)|(?<num>\\b\\d+(?= (?:damage|threat)\\b))";

	private static readonly Regex Rx = new Regex("(?<trig>(?<![\\w-])(?:(?:Forced|Hero|Alter-Ego)\\s+)*(?:Action|Interrupt|Response|Resource|Setup|Special|When Revealed|When Defeated|When Completed|Boost)(?:\\s*\\((?:attack|thwart|defense|defence)\\))?)(?=\\s*:)|\\[\\[(?<trait>[^\\[\\]]{1,40})\\]\\]|\\[(?<icon>physical|mental|energy|wild|boost|star|crisis|hazard|acceleration|amplify)\\]|(?<kw>\\b(?:Guard|Patrol|Piercing|Ranged|Overkill|Stalwart|Steady|Toughness|Villainous|Quickstrike|Peril|Restricted|Hellbound|[Ss]urge|Retaliate \\d+|Incite \\d+|Hinder \\d+|Victory \\d+)\\b)|(?<status>\\b(?:[Ss]tunned|[Cc]onfused|[Tt]ough|[Ss]tun|[Cc]onfuse)\\b)|(?<stat>\\b(?:THW|ATK|DEF|REC|SCH)\\b)|(?<num>\\b\\d+(?= (?:damage|threat)\\b))", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Dictionary<string, IReadOnlyList<RulesSpan>> Cache = new Dictionary<string, IReadOnlyList<RulesSpan>>(StringComparer.Ordinal);

	private const int CacheLimit = 4000;

	public static IReadOnlyList<RulesSpan> Parse(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return Array.Empty<RulesSpan>();
		}
		lock (Cache)
		{
			if (Cache.TryGetValue(text, out IReadOnlyList<RulesSpan> value))
			{
				return value;
			}
		}
		List<RulesSpan> list = new List<RulesSpan>();
		int num = 0;
		foreach (Match item in Rx.Matches(text))
		{
			if (item.Index > num)
			{
				int num2 = num;
				list.Add(new RulesSpan(RulesKind.Plain, text.Substring(num2, item.Index - num2)));
			}
			list.Add(Classify(item));
			num = item.Index + item.Length;
		}
		if (num < text.Length)
		{
			int num2 = num;
			list.Add(new RulesSpan(RulesKind.Plain, text.Substring(num2, text.Length - num2)));
		}
		IReadOnlyList<RulesSpan> readOnlyList = list;
		lock (Cache)
		{
			if (Cache.Count >= 4000)
			{
				Cache.Clear();
			}
			Cache[text] = readOnlyList;
			return readOnlyList;
		}
	}

	private static RulesSpan Classify(Match m)
	{
		if (m.Groups["trig"].Success)
		{
			return new RulesSpan(RulesKind.Trigger, m.Value);
		}
		if (m.Groups["trait"].Success)
		{
			return new RulesSpan(RulesKind.Trait, m.Groups["trait"].Value);
		}
		if (m.Groups["icon"].Success)
		{
			string value = m.Groups["icon"].Value;
			bool flag;
			switch (value)
			{
			case "physical":
			case "mental":
			case "energy":
			case "wild":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (!flag)
			{
				return new RulesSpan(RulesKind.Icon, value, value);
			}
			return new RulesSpan(RulesKind.Resource, value, value);
		}
		if (m.Groups["kw"].Success)
		{
			return new RulesSpan(RulesKind.Keyword, m.Value, RulesGlossary.Rule(m.Value));
		}
		if (m.Groups["status"].Success)
		{
			string text = m.Value.ToLowerInvariant();
			string data;
			if (text.StartsWith("stun"))
			{
				data = "stunned";
			}
			else
			{
				data = (text.StartsWith("conf") ? "confused" : "tough");
			}
			return new RulesSpan(RulesKind.Status, m.Value, data);
		}
		if (m.Groups["stat"].Success)
		{
			return new RulesSpan(RulesKind.Stat, m.Value, m.Value.ToLowerInvariant());
		}
		return new RulesSpan(RulesKind.Number, m.Value);
	}
}
