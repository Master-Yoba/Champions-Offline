using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class DeckCardMatching
{
	public static string Title(string? name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "";
		}
		int num = name.LastIndexOf(" (", StringComparison.Ordinal);
		if (num <= 0 || !name.EndsWith(")", StringComparison.Ordinal))
		{
			return name;
		}
		return name.Substring(0, num);
	}

	public static string? Subtitle(string? name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return null;
		}
		int num = name.LastIndexOf(" (", StringComparison.Ordinal);
		if (num <= 0 || !name.EndsWith(")", StringComparison.Ordinal))
		{
			return null;
		}
		int num2 = num + 2;
		return name.Substring(num2, name.Length - 1 - num2);
	}

	private static bool Same(string? a, string? b)
	{
		if (!string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b))
		{
			return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static (string Hero, string AlterEgo) IdentityTitles(CatalogHeroDto hero)
	{
		return (Hero: Title(hero.Name), AlterEgo: Title(hero.AlterEgo));
	}

	public static IEnumerable<string> IdentityNames(CatalogHeroDto hero)
	{
		var (text, a) = IdentityTitles(hero);
		if (text.Length > 0)
		{
			yield return text;
		}
		if (a.Length > 0)
		{
			yield return a;
		}
		string text2 = Subtitle(hero.Name);
		if (text2 != null)
		{
			yield return text2;
		}
		foreach (IdentityFaceDto face in hero.Faces)
		{
			string text3 = Title(face.Name);
			if (text3 != null && text3.Length > 0)
			{
				yield return text3;
			}
		}
	}

	public static bool TeamUpAllows(CatalogCardDto card, CatalogHeroDto? hero)
	{
		if (card.TeamUpCharacters.Count == 0 || hero == null)
		{
			return true;
		}
		List<string> names = IdentityNames(hero).ToList();
		return card.TeamUpCharacters.Any((string n) => names.Any((string m) => Same(m, n)));
	}

	public static bool CardsMatch(CatalogCardDto a, CatalogCardDto b)
	{
		string text = Title(a.Name);
		string text2 = Subtitle(a.Name);
		string text3 = text;
		string text4 = Title(b.Name);
		string text5 = Subtitle(b.Name);
		string b2 = text4;
		if (Same(text2, b2) || Same(text2, text5) || Same(text5, text3))
		{
			return true;
		}
		if (Same(text3, b2))
		{
			if (text2 != null)
			{
				return text5 == null;
			}
			return true;
		}
		return false;
	}

	public static bool MatchesIdentity(CatalogCardDto card, CatalogHeroDto hero)
	{
		string text = Title(card.Name);
		string text2 = Subtitle(card.Name);
		string a = text;
		var (b, b2) = IdentityTitles(hero);
		if (Same(a, b) && text2 == null)
		{
			return true;
		}
		if (!Same(text2, b) && !Same(a, b2))
		{
			return Same(text2, b2);
		}
		return true;
	}
}
