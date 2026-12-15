using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class VillainInfoDto
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Difficulty { get; set; } = string.Empty;

	public string Pack { get; set; } = string.Empty;

	public int Stages { get; set; }

	public List<string> DefaultModules { get; set; } = new List<string>();
}
