using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class GameStatsRowDto
{
	public List<string> Keys { get; set; } = new List<string>();

	public int Games { get; set; }

	public int Wins { get; set; }

	public double WinRate { get; set; }

	public double WinRateLow { get; set; }

	public double AverageTurns { get; set; }

	public int Players { get; set; }
}
