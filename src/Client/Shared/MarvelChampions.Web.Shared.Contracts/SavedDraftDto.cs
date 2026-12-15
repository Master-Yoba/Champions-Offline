using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class SavedDraftDto
{
	public Guid Id { get; set; }

	public long DeckRef { get; set; }

	public string Name { get; set; } = "";

	public string HeroName { get; set; } = "";

	public string Aspect { get; set; } = "";

	public List<string> Aspects { get; set; } = new List<string>();

	public int CountedCards { get; set; }

	public bool IsLegal { get; set; }

	public DateTime CreatedAt { get; set; }

	public DateTime ModifiedAt { get; set; }

	public Dictionary<string, int> Slots { get; set; } = new Dictionary<string, int>();

	public Dictionary<string, int> DraftSlots { get; set; } = new Dictionary<string, int>();

	public string HeroImageUrl { get; set; } = "";

	public bool IsPublic { get; set; }

	public string? ShareCode { get; set; }
}
