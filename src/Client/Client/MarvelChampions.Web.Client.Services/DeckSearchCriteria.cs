using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class DeckSearchCriteria
{
	public string? SearchTerm { get; set; }

	public string? HeroFilter { get; set; }

	public string? AspectFilter { get; set; }

	public DeckDifficulty? DifficultyFilter { get; set; }

	public double? MinRating { get; set; }

	public List<string>? Tags { get; set; }

	public DeckSortOption SortBy { get; set; }

	public int Limit { get; set; } = 20;

	public int Offset { get; set; }
}
