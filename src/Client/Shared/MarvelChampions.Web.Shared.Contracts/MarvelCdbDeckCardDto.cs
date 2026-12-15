using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class MarvelCdbDeckCardDto
{
	public string Code { get; set; } = "";

	public string Name { get; set; } = "";

	public int Quantity { get; set; }

	public string Type { get; set; } = "";

	public string Aspect { get; set; } = "";

	public int Cost { get; set; }

	public bool IsUnique { get; set; }

	public List<string> Resources { get; set; } = new List<string>();

	public bool Resolved { get; set; }

	public string? ImageUrl { get; set; }
}
