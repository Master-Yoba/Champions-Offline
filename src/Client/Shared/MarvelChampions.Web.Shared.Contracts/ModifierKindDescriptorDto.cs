using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class ModifierKindDescriptorDto
{
	public string Kind { get; set; } = "";

	public string DisplayName { get; set; } = "";

	public string ParamHint { get; set; } = "";

	public List<ModifierParamDescriptorDto> Params { get; set; } = new List<ModifierParamDescriptorDto>();
}
