using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class MarvelCdbDeckSummaryDto
{
	public long SiteId { get; set; }

	public long DeckId { get; set; }

	public string Name { get; set; } = "";

	public string HeroName { get; set; } = "";

	public string HeroCode { get; set; } = "";

	public string? Aspect { get; set; }

	public string? Aspect2 { get; set; }

	public DateTimeOffset CreatedAt { get; set; }

	public int CardCount { get; set; }

	public string Url { get; set; } = "";

	public bool Playable { get; set; }

	public string? UnplayableReason { get; set; }

	public bool HeroUnreleased { get; set; }
}
