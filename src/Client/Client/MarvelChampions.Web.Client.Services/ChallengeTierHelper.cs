using System;

namespace MarvelChampions.Web.Client.Services;

public static class ChallengeTierHelper
{
	public static ChallengeTier FromPercent(double pct)
	{
		if (pct >= 80.0)
		{
			return ChallengeTier.Legendary;
		}
		if (pct >= 50.0)
		{
			return ChallengeTier.Gold;
		}
		if (pct >= 25.0)
		{
			return ChallengeTier.Silver;
		}
		if (pct >= 10.0)
		{
			return ChallengeTier.Bronze;
		}
		return ChallengeTier.Newcomer;
	}

	public static ChallengeTier From(int beaten, int total)
	{
		if (total <= 0)
		{
			return ChallengeTier.Newcomer;
		}
		return FromPercent((double)beaten / (double)total * 100.0);
	}

	public static string Name(ChallengeTier t)
	{
		return t switch
		{
			ChallengeTier.Legendary => "Legendary",
			ChallengeTier.Gold => "Gold",
			ChallengeTier.Silver => "Silver",
			ChallengeTier.Bronze => "Bronze",
			_ => "Newcomer",
		};
	}

	public static string CssClass(ChallengeTier t)
	{
		return t switch
		{
			ChallengeTier.Legendary => "legendary",
			ChallengeTier.Gold => "gold",
			ChallengeTier.Silver => "silver",
			ChallengeTier.Bronze => "bronze",
			_ => "none",
		};
	}

	public static int ToNextTier(int beaten, int total)
	{
		if (total <= 0)
		{
			return 0;
		}
		return From(beaten, total) switch
		{
			ChallengeTier.Legendary => 0,
			ChallengeTier.Gold => Math.Max(0, (int)Math.Ceiling((double)total * 0.8) - beaten),
			ChallengeTier.Silver => Math.Max(0, (int)Math.Ceiling((double)total * 0.5) - beaten),
			ChallengeTier.Bronze => Math.Max(0, (int)Math.Ceiling((double)total * 0.25) - beaten),
			_ => Math.Max(0, (int)Math.Ceiling((double)total * 0.1) - beaten),
		};
	}
}
