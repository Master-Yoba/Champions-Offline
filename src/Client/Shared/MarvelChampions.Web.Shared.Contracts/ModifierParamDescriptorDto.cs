using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class ModifierParamDescriptorDto
{
	public string Key { get; set; } = "";

	public string Label { get; set; } = "";

	public string Type { get; set; } = "string";

	public bool Required { get; set; }

	public string Default { get; set; } = "";

	public List<string> EnumValues { get; set; } = new List<string>();

	public string Help { get; set; } = "";
}
