using System;
using System.Text.RegularExpressions;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public sealed record ResponseText(string? Moment, string Kind, string Effect, string Button)
{
	public bool IsInterrupt => Kind.Contains("Interrupt", StringComparison.OrdinalIgnoreCase);

	private static readonly Regex Tags = new Regex("<[^>]+>", RegexOptions.Compiled);

	private static readonly Regex Shape = new Regex("(?<kind>Forced Interrupt|Forced Response|Interrupt|Response)\\b[^:]*:\\s*(?<cond>(?:When|After|Before)\\b[^,→]*)[,→]\\s*(?<eff>.+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	public static ResponseText Of(InterruptOptionDto o)
	{
		string text = Tags.Replace(o.AbilityText ?? o.Description ?? "", "").Trim();
		Match match = Shape.Match(text);
		if (!match.Success)
		{
			string effect = (string.IsNullOrEmpty(text) ? o.SourceCardName : text);
			return new ResponseText(null, "Response", effect, "Use " + o.SourceCardName);
		}
		string text2 = match.Groups["eff"].Value.Trim().TrimEnd('.');
		int num = text2.LastIndexOf('→');
		if (num >= 0)
		{
			string text3 = text2;
			int num2 = num + 1;
			text2 = text3.Substring(num2, text3.Length - num2).Trim();
		}
		text2 = Cap(text2);
		string value = match.Groups["kind"].Value;
		string button = ((text2.Length <= 24 && !text2.Contains('(')) ? text2 : ("Use " + o.SourceCardName));
		return new ResponseText(Cap(match.Groups["cond"].Value.Trim()), value, text2, button);
	}

	private static string Cap(string s)
	{
		if (!string.IsNullOrEmpty(s))
		{
			return char.ToUpperInvariant(s[0]) + s.Substring(1, s.Length - 1);
		}
		return s;
	}
}
