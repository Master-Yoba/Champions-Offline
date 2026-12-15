using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Client.Services;

public static class CardArtSides
{
	public static List<(char Side, string Url)> Of(string? art)
	{
		List<(char, string)> result = new List<(char, string)> { ('\0', art ?? "") };
		if (string.IsNullOrEmpty(art))
		{
			return result;
		}
		int num = art.IndexOf('?');
		string text = ((num >= 0) ? art.Substring(0, num) : art);
		string text2;
		string text3;
		int num2;
		if (num < 0)
		{
			text2 = "";
		}
		else
		{
			text3 = art;
			num2 = num;
			text2 = text3.Substring(num2, text3.Length - num2);
		}
		string suffix = text2;
		int num3 = text.LastIndexOf('.');
		if (num3 <= 0)
		{
			return result;
		}
		text3 = text;
		num2 = num3;
		string ext = text3.Substring(num2, text3.Length - num2);
		char c = char.ToLowerInvariant(text[num3 - 1]);
		bool flag;
		switch (c)
		{
		case 'a':
		case 'b':
		case 'c':
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			return result;
		}
		string stem = text.Substring(0, num3 - 1);
		int num4 = stem.LastIndexOfAny(new char[2] { '/', '\\' });
		string code;
		if (num4 < 0)
		{
			code = stem;
		}
		else
		{
			text3 = stem;
			num2 = num4 + 1;
			code = text3.Substring(num2, text3.Length - num2);
		}
		string text4 = CardSides.For(code).ToLowerInvariant();
		if (!text4.Contains(c))
		{
			text4 += c;
		}
		if (text4.Length < 2)
		{
			return result;
		}
		bool upper = char.IsUpper(text[num3 - 1]);
		return (from side in text4.Distinct()
			orderby side
			select (side: side, stem + (upper ? char.ToUpperInvariant(side) : side) + ext + suffix)).ToList();
	}

	public static string Label(char side)
	{
		return side switch
		{
			'a' => "Front",
			'b' => "Back",
			'c' => "Third side",
			_ => "Front",
		};
	}
}
