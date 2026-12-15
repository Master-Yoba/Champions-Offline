using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class PlayerProfile
{
	public string Id { get; set; } = "";

	public string Username { get; set; } = "";

	public string? AvatarUrl { get; set; }

	public string? Bio { get; set; }

	public DateTime JoinedDate { get; set; }

	public int TotalGames { get; set; }

	public int Wins { get; set; }

	public double WinRate { get; set; }

	public string? FavoriteHero { get; set; }

	public string? FavoriteAspect { get; set; }

	public int Rating { get; set; }

	public int AchievementPoints { get; set; }

	public List<string> RecentAchievements { get; set; } = new List<string>();

	public bool IsOnline { get; set; }

	public DateTime LastSeen { get; set; }
}
