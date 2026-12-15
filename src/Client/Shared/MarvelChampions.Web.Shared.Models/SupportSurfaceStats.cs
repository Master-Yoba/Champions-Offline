using System;

namespace MarvelChampions.Web.Shared.Models;

public class SupportSurfaceStats
{
	public string Surface { get; set; } = string.Empty;

	public int Views { get; set; }

	public int Clicks { get; set; }

	public int Dismissals { get; set; }

	public double? ClickRatePercent
	{
		get
		{
			if (Views <= 0)
			{
				return null;
			}
			return Math.Round((double)Clicks * 100.0 / (double)Views, 2);
		}
	}
}
