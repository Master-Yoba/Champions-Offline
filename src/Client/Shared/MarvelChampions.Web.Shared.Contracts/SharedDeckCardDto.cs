using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class SharedDeckCardDto
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public string Type { get; set; } = "";

	public string Aspect { get; set; } = "";

	public int Cost { get; set; }

	public int Quantity { get; set; }

	public bool IsUnique { get; set; }

	public string ImageUrl { get; set; } = "";

	public List<string> Resources { get; set; } = new List<string>();
}
