using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class EndeavorBriefingDto
{
	public List<EndeavorScenarioDto> Options { get; set; } = new List<EndeavorScenarioDto>();
}
