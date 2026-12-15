using System;

namespace MarvelChampions.Web.Client.Services;

public class ChallengeProgress
{
	public bool Played { get; set; }

	public DateTime? UpdatedAt { get; set; }

	public bool WonStandard { get; set; }

	public bool WonExpert { get; set; }

	public int BestStandard { get; set; }

	public int BestExpert { get; set; }

	public int BestRank => BestExpert * 10 + BestStandard;

	public string BestLabel()
	{
		int num = ((BestStandard > 0) ? BestStandard : ((WonStandard || WonExpert) ? 1 : 0));
		int num2 = ((BestExpert > 0) ? BestExpert : (WonExpert ? 1 : 0));
		if (num == 0 && num2 == 0)
		{
			return "";
		}
		if (num2 > 0)
		{
			if (num <= 1)
			{
				return "Exp " + Roman(num2);
			}
			return "Exp " + Roman(num2) + " · Std " + Roman(num);
		}
		return "Std " + Roman(num);
	}

	public static string Roman(int n)
	{
		return n switch
		{
			1 => "I",
			2 => "II",
			3 => "III",
			_ => n.ToString(),
		};
	}

	public CompletionTier GetTier()
	{
		if (WonExpert)
		{
			return CompletionTier.Expert;
		}
		if (WonStandard)
		{
			return CompletionTier.Standard;
		}
		if (Played)
		{
			return CompletionTier.Attempted;
		}
		return CompletionTier.None;
	}
}
