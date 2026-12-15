using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class CardFilterOptions
{
	public string? SearchText { get; set; }

	public List<string> Aspects { get; set; } = new List<string>();

	public List<string> Types { get; set; } = new List<string>();

	public int? MinCost { get; set; }

	public int? MaxCost { get; set; }

	public List<string> Traits { get; set; } = new List<string>();

	public List<string> Sets { get; set; } = new List<string>();

	public bool? IsUnique { get; set; }

	public bool OnlyOwned { get; set; }

	public string? IdentityId { get; set; }
}
