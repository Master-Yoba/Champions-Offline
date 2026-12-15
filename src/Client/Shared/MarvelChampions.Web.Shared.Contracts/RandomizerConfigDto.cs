using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class RandomizerConfigDto
{
	public List<string> DisabledVillainIds { get; set; } = new List<string>();

	public List<string> DisabledModuleIds { get; set; } = new List<string>();

	public List<string> DisabledDifficulties { get; set; } = new List<string>();
}
