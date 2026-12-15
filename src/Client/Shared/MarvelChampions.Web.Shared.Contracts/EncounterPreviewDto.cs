using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class EncounterPreviewDto
{
	public string VillainId { get; set; } = "";

	public string VillainName { get; set; } = "";

	public bool Expert { get; set; }

	public List<EncounterPreviewCardDto> Villains { get; set; } = new List<EncounterPreviewCardDto>();

	public List<EncounterPreviewCardDto> MainSchemes { get; set; } = new List<EncounterPreviewCardDto>();

	public List<EncounterPreviewCardDto> InPlay { get; set; } = new List<EncounterPreviewCardDto>();

	public List<EncounterPreviewSetDto> Sets { get; set; } = new List<EncounterPreviewSetDto>();

	public List<EncounterPreviewCardDto> SetAside { get; set; } = new List<EncounterPreviewCardDto>();

	public int DeckCount { get; set; }

	public string? Note { get; set; }
}
