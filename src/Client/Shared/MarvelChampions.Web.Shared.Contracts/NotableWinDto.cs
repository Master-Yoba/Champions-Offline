using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class NotableWinDto
{
	public Guid CompletedGameId { get; set; }

	public DateTime CompletedAt { get; set; }

	public string HeroName { get; set; } = "";

	public string Aspect { get; set; } = "";

	public string VillainName { get; set; } = "";

	public string Difficulty { get; set; } = "";

	public List<string> Modules { get; set; } = new List<string>();

	public int Turns { get; set; }

	public int FinalHeroHealth { get; set; }

	public int MaxHeroHealth { get; set; }

	public string? DeckName { get; set; }

	public long? MarvelCdbDeckId { get; set; }

	public string? HeroTier { get; set; }

	public string? VillainTier { get; set; }

	public int Score { get; set; }

	public List<string> Why { get; set; } = new List<string>();
}
