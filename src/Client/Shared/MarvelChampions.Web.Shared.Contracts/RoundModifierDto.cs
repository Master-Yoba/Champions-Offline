using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class RoundModifierDto
{
	public string Kind { get; set; } = "";

	public Dictionary<string, string> Params { get; set; } = new Dictionary<string, string>();
}
