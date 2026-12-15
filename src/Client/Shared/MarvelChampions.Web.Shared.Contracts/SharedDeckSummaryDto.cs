using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class SharedDeckSummaryDto
{
	public string ShareCode { get; set; } = "";

	public string Name { get; set; } = "";

	public string HeroName { get; set; } = "";

	public string Aspect { get; set; } = "";

	public string HeroImageUrl { get; set; } = "";

	public string OwnerName { get; set; } = "";

	public int LikeCount { get; set; }

	public int Wins { get; set; }

	public int Losses { get; set; }

	public int StandardWins { get; set; }

	public int StandardLosses { get; set; }

	public int ExpertWins { get; set; }

	public int ExpertLosses { get; set; }

	public List<string> FanImageUrls { get; set; } = new List<string>();

	public DateTime ModifiedAt { get; set; }
}
