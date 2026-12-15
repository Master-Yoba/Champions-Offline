using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CardLibraryDetailDto
{
	public string Kind { get; set; } = "";

	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public string Subtitle { get; set; } = "";

	public bool IsCustom { get; set; }

	public List<CardLibrarySectionDto> Sections { get; set; } = new List<CardLibrarySectionDto>();

	public List<CardLibraryLinkDto> Related { get; set; } = new List<CardLibraryLinkDto>();

	public List<CardLibraryRuleDto> Rules { get; set; } = new List<CardLibraryRuleDto>();
}
