using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class EncounterPreviewSetDto
{
	public string Name { get; set; } = "";

	public string Kind { get; set; } = "";

	public string? ModuleId { get; set; }

	public List<EncounterPreviewCardDto> Cards { get; set; } = new List<EncounterPreviewCardDto>();
}
