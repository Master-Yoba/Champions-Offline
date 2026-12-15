using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class VillainStageDto
{
	public int Stage { get; set; }

	public string Name { get; set; } = string.Empty;

	public int Health { get; set; }

	public int Attack { get; set; }

	public int Scheme { get; set; }

	public List<string> Keywords { get; set; } = new List<string>();
}
