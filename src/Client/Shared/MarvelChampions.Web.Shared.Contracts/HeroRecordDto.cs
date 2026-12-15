using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class HeroRecordDto
{
	public string HeroName { get; set; } = "";

	public int Wins { get; set; }

	public int Losses { get; set; }

	public double WinRate { get; set; }

	public int? FastestWinTurns { get; set; }

	public int LongestWinStreak { get; set; }

	public DateTime LastPlayedAt { get; set; }
}
