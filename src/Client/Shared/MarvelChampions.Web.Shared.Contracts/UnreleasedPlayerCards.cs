using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MarvelChampions.Web.Shared.Contracts;

public static class UnreleasedPlayerCards
{
	private static readonly HashSet<string> Ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"IronFistProtection3", "IronFistProtection4", "IronFistProtection5", "NC2A01", "NC2A02", "NC2A03", "NC2A04", "NC2A05", "NC2J01", "NC2J02",
		"NC2J03", "NC2J04", "NC2J05", "NC2J06", "NC2L01", "NC2L02", "NC2P01", "NC2P02", "DaredevilV2-2", "DaredevilAspect5",
		"DaredevilAspect6", "DaredevilAspect7", "DaredevilAspect8", "LukeCageAspect6", "SRF15", "SRF16", "SRF17", "SRF18", "SRF19", "SRF20",
		"SRF21", "SRF22", "SRF23", "SRF24", "SRF25", "SRF26", "SRF27", "DSII21", "DSII22", "DSII23",
		"DSII24", "DSII25", "DSII26", "DSII27", "DSII28", "DSII29", "DSII30", "DSII31", "DSII32", "DSII33",
		"DSII34A", "DSII34B", "DSII35", "DSII36", "DSII37", "DSII38", "DSII39"
	};

	private static readonly Regex OfficialCode = new Regex("^\\d+[a-zA-Z]?$", RegexOptions.Compiled);

	public static IReadOnlyCollection<string> All => Ids;

	public static bool IsUnreleased(string? cardId)
	{
		if (string.IsNullOrWhiteSpace(cardId))
		{
			return false;
		}
		string[] array = cardId.Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length > 0 && Ids.Contains(text))
			{
				return true;
			}
		}
		return false;
	}

	public static bool HasNoOfficialCode(string? cardId)
	{
		if (string.IsNullOrWhiteSpace(cardId))
		{
			return false;
		}
		return (from s in cardId.Split(',')
			select s.Trim() into s
			where s.Length > 0
			select s).All((string s) => !OfficialCode.IsMatch(s));
	}
}
