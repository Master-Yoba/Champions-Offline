using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class ChallengeHeroProgress
{
	public string ChallengeId { get; set; } = "";

	public string HeroName { get; set; } = "";

	public int BestStandard { get; set; }

	public int BestExpert { get; set; }

	public string? ImageUrl { get; set; }

	public List<string> Aspects { get; set; } = new List<string>();

	public int BestRank => BestExpert * 10 + BestStandard;

	public string BestLabel()
	{
		if (BestStandard == 0 && BestExpert == 0)
		{
			return "";
		}
		if (BestExpert > 0)
		{
			if (BestStandard <= 1)
			{
				return "Exp " + ChallengeProgress.Roman(BestExpert);
			}
			return "Exp " + ChallengeProgress.Roman(BestExpert) + " · Std " + ChallengeProgress.Roman(BestStandard);
		}
		return "Std " + ChallengeProgress.Roman(BestStandard);
	}
}
