using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class PlayerProgressionDto
{
	public int Level { get; set; } = 1;

	public int CurrentXP { get; set; }

	public int XPForNextLevel { get; set; } = 100;

	public long TotalXPEarned { get; set; }

	public int PrestigeLevel { get; set; }

	public List<string> UnlockedHeroes { get; set; } = new List<string>();

	public List<string> UnlockedVillains { get; set; } = new List<string>();

	public List<string> UnlockedFeatures { get; set; } = new List<string>();

	public Dictionary<string, int> HeroMasteryLevels { get; set; } = new Dictionary<string, int>();

	public double ProgressPercent
	{
		get
		{
			if (XPForNextLevel <= 0)
			{
				return 100.0;
			}
			return Math.Min(100.0, (double)CurrentXP / (double)XPForNextLevel * 100.0);
		}
	}

	public bool IsHeroUnlocked(string heroName)
	{
		return UnlockedHeroes.Contains(heroName);
	}

	public bool IsVillainUnlocked(string villainName)
	{
		return UnlockedVillains.Contains(villainName);
	}

	public bool IsFeatureUnlocked(string featureId)
	{
		return UnlockedFeatures.Contains(featureId);
	}

	public int GetHeroMastery(string heroName)
	{
		if (!HeroMasteryLevels.TryGetValue(heroName, out var value))
		{
			return 0;
		}
		return value;
	}
}
