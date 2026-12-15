using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class CreateDeckRequest
{
	public string Name { get; set; } = string.Empty;

	public string HeroId { get; set; } = string.Empty;

	public string Aspect { get; set; } = string.Empty;

	public Dictionary<string, int> Cards { get; set; } = new Dictionary<string, int>();
}
