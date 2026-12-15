using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class PreconConfigDto
{
	public List<string> DisabledPreconIds { get; set; } = new List<string>();

	public Dictionary<string, long> DeckIds { get; set; } = new Dictionary<string, long>();

	public Dictionary<string, long> AutoDeckIds { get; set; } = new Dictionary<string, long>();
}
