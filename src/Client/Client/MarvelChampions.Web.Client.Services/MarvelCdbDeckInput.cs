using System;
using System.Text.RegularExpressions;
using MarvelChampions.Web.Shared.Contracts;

namespace MarvelChampions.Web.Client.Services;

public static class MarvelCdbDeckInput
{
	public const string InvalidInputHelp = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).";

	public static bool TryExtractDeckId(string? input, out long deckId)
	{
		deckId = 0L;
		if (string.IsNullOrWhiteSpace(input))
		{
			return false;
		}
		input = input.Trim();
		if (long.TryParse(input, out deckId))
		{
			return true;
		}
		bool flag = IsMc4dbUrl(input);
		Match match = Regex.Match(input, "/decklist/view/(\\d+)");
		if (match.Success && long.TryParse(match.Groups[1].Value, out var result))
		{
			deckId = (flag ? DeckReference.Encode(DeckSource.Mc4dbDecklist, result) : result);
			return true;
		}
		Match match2 = Regex.Match(input, "/deck/view/(\\d+)");
		if (match2.Success && long.TryParse(match2.Groups[1].Value, out var result2))
		{
			deckId = DeckReference.Encode(flag ? DeckSource.Mc4dbDeck : DeckSource.MarvelCdbDeck, result2);
			return true;
		}
		if (flag)
		{
			return false;
		}
		Match match3 = Regex.Match(input, "(\\d+)\\s*$");
		if (match3.Success)
		{
			return long.TryParse(match3.Groups[1].Value, out deckId);
		}
		return false;
	}

	public static bool IsMc4dbUrl(string? input)
	{
		if (!string.IsNullOrWhiteSpace(input))
		{
			return input.Contains("mc4db.merlindumesnil.net", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}
}
