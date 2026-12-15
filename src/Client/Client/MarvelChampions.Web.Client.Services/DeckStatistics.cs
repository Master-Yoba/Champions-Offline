using System;

namespace MarvelChampions.Web.Client.Services;

public class DeckStatistics
{
	public int Views { get; set; }

	public int Favorites { get; set; }

	public int Clones { get; set; }

	public double AverageRating { get; set; }

	public int RatingCount { get; set; }

	public int CommentCount { get; set; }

	public int WinCount { get; set; }

	public int PlayCount { get; set; }

	public double WinRate
	{
		get
		{
			if (PlayCount <= 0)
			{
				return 0.0;
			}
			return (double)WinCount / (double)PlayCount;
		}
	}

	public double GetTrendingScore()
	{
		double totalDays = (DateTime.UtcNow - DateTime.UtcNow.AddDays(-7.0)).TotalDays;
		return (double)(Views + Favorites * 5 + Clones * 10 + CommentCount * 3) / Math.Max(1.0, totalDays);
	}
}
