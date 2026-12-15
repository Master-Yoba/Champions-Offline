using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public static class DeckReference
{
	public const long MarvelCdbDeckOffset = 500000000L;

	public const long Mc4dbDeckOffset = 1000000000L;

	public const long Mc4dbDecklistOffset = 1500000000L;

	public const long LocalDeckOffset = 2000000000L;

	public const string MarvelCdbHost = "marvelcdb.com";

	public const string Mc4dbHost = "mc4db.merlindumesnil.net";

	private static long OffsetOf(DeckSource source)
	{
		return source switch
		{
			DeckSource.MarvelCdbDeck => 500000000L,
			DeckSource.Mc4dbDeck => 1000000000L,
			DeckSource.Mc4dbDecklist => 1500000000L,
			DeckSource.Local => 2000000000L,
			_ => 0L,
		};
	}

	public static long Encode(DeckSource source, long siteId)
	{
		return OffsetOf(source) + siteId;
	}

	public static DeckSource GetSource(long deckId)
	{
		if (deckId >= 1000000000)
		{
			if (deckId < 2000000000)
			{
				if (deckId >= 1500000000)
				{
					return DeckSource.Mc4dbDecklist;
				}
				return DeckSource.Mc4dbDeck;
			}
			return DeckSource.Local;
		}
		if (deckId >= 500000000)
		{
			return DeckSource.MarvelCdbDeck;
		}
		return DeckSource.MarvelCdb;
	}

	public static long GetSiteId(long deckId)
	{
		return deckId - OffsetOf(GetSource(deckId));
	}

	public static bool IsMc4db(long deckId)
	{
		DeckSource source = GetSource(deckId);
		if ((uint)(source - 1) <= 1u)
		{
			return true;
		}
		return false;
	}

	public static bool IsLocal(long deckId)
	{
		return GetSource(deckId) == DeckSource.Local;
	}

	public static bool IsUnpublishedDeck(long deckId)
	{
		DeckSource source = GetSource(deckId);
		if (source == DeckSource.Mc4dbDeck || source == DeckSource.MarvelCdbDeck)
		{
			return true;
		}
		return false;
	}

	public static string SourceName(long deckId)
	{
		if (!IsLocal(deckId))
		{
			if (!IsMc4db(deckId))
			{
				return "MarvelCDB";
			}
			return "MC4DB";
		}
		return "your decks";
	}

	public static string ApiBaseUrl(long deckId)
	{
		return "https://" + (IsMc4db(deckId) ? "mc4db.merlindumesnil.net" : "marvelcdb.com") + "/api/public";
	}

	public static IReadOnlyList<string> ApiDeckPaths(long deckId)
	{
		long siteId = GetSiteId(deckId);
		return GetSource(deckId) switch
		{
			DeckSource.Local => (IReadOnlyList<string>)Array.Empty<string>(),
			DeckSource.MarvelCdbDeck => new string[1] { $"deck/{siteId}.json" },
			DeckSource.Mc4dbDeck => new string[1] { $"deck/{siteId}" },
			DeckSource.Mc4dbDecklist => new string[1] { $"decklist/{siteId}" },
			_ => new string[2]
			{
				$"decklist/{siteId}.json",
				$"deck/{siteId}.json"
			},
		};
	}

	public static string WebUrl(long deckId)
	{
		long siteId = GetSiteId(deckId);
		return GetSource(deckId) switch
		{
			DeckSource.Local => "/decks",
			DeckSource.MarvelCdbDeck => $"https://{"marvelcdb.com"}/deck/view/{siteId}",
			DeckSource.Mc4dbDeck => $"https://{"mc4db.merlindumesnil.net"}/deck/view/{siteId}",
			DeckSource.Mc4dbDecklist => $"https://{"mc4db.merlindumesnil.net"}/decklist/view/{siteId}",
			_ => $"https://{"marvelcdb.com"}/decklist/view/{siteId}",
		};
	}

	public static bool LooksLikeDeckJson(string? content)
	{
		return content?.TrimStart().StartsWith("{") ?? false;
	}

	public static string FallbackName(long deckId)
	{
		if (IsLocal(deckId))
		{
			return $"Built deck #{GetSiteId(deckId)}";
		}
		return $"{SourceName(deckId)} #{GetSiteId(deckId)}";
	}

	public static string NotFoundHelp(long deckId)
	{
		string text = SourceName(deckId);
		if (IsLocal(deckId))
		{
			return "That deck isn't in your saved decks. A deck built here can only be played by the account that built it - if someone shared this link with you, build your own deck in the deck builder, or paste a MarvelCDB deck instead.";
		}
		if (IsUnpublishedDeck(deckId))
		{
			return $"{text} wouldn't share that deck. It's an unpublished deck, so {text} only hands it out if deck sharing is on: open your {text} profile settings, turn " + "on sharing your decks, and try again. Publishing it works too — but a published deck is a separate decklist with its own id, so paste the /decklist/view/… link from the published copy rather than this one.";
		}
		if (GetSource(deckId) == DeckSource.MarvelCdb)
		{
			return $"Deck not found on {text}. Check the ID — and if it's an unpublished deck, publish it or turn on sharing your decks in your {text} profile settings.";
		}
		return "Deck not found on " + text + ". Make sure the deck is published.";
	}
}
