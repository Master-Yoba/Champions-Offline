using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class ChallengeLinkDto
{
	public string Id { get; set; } = string.Empty;

	public string LinkCode { get; set; } = string.Empty;

	public string ShareUrl { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string? Description { get; set; }

	public long? DeckId { get; set; }

	public string? DeckName { get; set; }

	public string? HeroName { get; set; }

	public string? Aspect { get; set; }

	public string VillainName { get; set; } = string.Empty;

	public string VillainId { get; set; } = string.Empty;

	public List<string> Modules { get; set; } = new List<string>();

	public string Difficulty { get; set; } = string.Empty;

	public List<int> AllowedPlayerCounts { get; set; } = new List<int> { 1 };

	public int TimesPlayed { get; set; }

	public int Wins { get; set; }

	public int Losses { get; set; }

	public double WinRate
	{
		get
		{
			if (TimesPlayed <= 0)
			{
				return 0.0;
			}
			return (double)Wins / (double)TimesPlayed * 100.0;
		}
	}

	public DateTime CreatedAt { get; set; }

	public string CreatedByDisplayName { get; set; } = string.Empty;

	public bool IsActive { get; set; }

	public DateTime? ExpiresAt { get; set; }
}
