using System;

namespace MarvelChampions.Web.Client.Services;

public class AchievementProgress
{
	public string AchievementId { get; set; } = "";

	public int CurrentProgress { get; set; }

	public bool IsUnlocked { get; set; }

	public DateTime? UnlockedAt { get; set; }
}
