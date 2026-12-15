using System;

namespace MarvelChampions.Web.Shared.Contracts;

public static class NameplateTiers
{
	public const int None = 0;

	public const int Bronze = 1;

	public const int Silver = 2;

	public const int Gold = 3;

	public const int Mythic = 4;

	public const int Team = 5;

	public static string Name(int tier)
	{
		return tier switch
		{
			1 => "Bronze",
			2 => "Silver",
			3 => "Gold",
			4 => "Mythic",
			5 => "Team",
			_ => "",
		};
	}

	public static string Against(string kind, string source)
	{
		return ((kind == "hero") ? "with " : "against ") + source;
	}

	public static string Css(int tier)
	{
		return Name(tier).ToLowerInvariant();
	}

	public static int BadgeTier(int villainsOnExpert)
	{
		if (villainsOnExpert >= 6)
		{
			if (villainsOnExpert < 30)
			{
				if (villainsOnExpert >= 15)
				{
					return 3;
				}
				return 2;
			}
			return 4;
		}
		if (villainsOnExpert >= 1)
		{
			return 1;
		}
		return 0;
	}

	public static int NextBadgeAt(int villainsOnExpert)
	{
		if (villainsOnExpert >= 6)
		{
			if (villainsOnExpert < 30)
			{
				if (villainsOnExpert >= 15)
				{
					return 30;
				}
				return 15;
			}
			return 0;
		}
		if (villainsOnExpert >= 1)
		{
			return 6;
		}
		return 1;
	}

	public static string Share(double fraction)
	{
		if (!(fraction <= 0.0))
		{
			if (!(fraction < 0.01))
			{
				return $"{Math.Round(fraction * 100.0):0}%";
			}
			return "under 1%";
		}
		return "";
	}
}
