using System;

namespace MarvelChampions.Web.Shared.Models;

public class DeckSummaryDto
{
	public Guid Id { get; set; }

	public string Name { get; set; } = string.Empty;

	public string? HeroName { get; set; }

	public string? Aspects { get; set; }

	public int CardCount { get; set; }

	public DateTime CreatedDate { get; set; }

	public DateTime ModifiedDate { get; set; }

	public bool IsPublic { get; set; }
}
