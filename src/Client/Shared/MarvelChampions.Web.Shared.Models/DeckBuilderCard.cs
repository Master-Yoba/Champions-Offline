using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class DeckBuilderCard
{
	public string CardId { get; set; } = "";

	public string Name { get; set; } = "";

	public string Type { get; set; } = "";

	public string? Aspect { get; set; }

	public int Cost { get; set; }

	public bool IsUnique { get; set; }

	public string? Subtitle { get; set; }

	public List<string> Traits { get; set; } = new List<string>();

	public List<ResourceSymbol> Resources { get; set; } = new List<ResourceSymbol>();

	public string ImageUrl { get; set; } = "";

	public string? Text { get; set; }

	public string? FlavorText { get; set; }

	public string Set { get; set; } = "";

	public int SetNumber { get; set; }

	public bool IsIdentitySpecific { get; set; }

	public string? RequiredIdentity { get; set; }

	public bool IsPermanent { get; set; }
}
