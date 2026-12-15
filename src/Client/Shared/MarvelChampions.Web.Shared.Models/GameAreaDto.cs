using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class GameAreaDto
{
	public int Id { get; set; }

	public string Label { get; set; } = string.Empty;

	public bool IsTable { get; set; }

	public List<int> SeatNumbers { get; set; } = new List<int>();

	public VillainStateDto? Villain { get; set; }

	public List<SchemeStateDto> MainSchemes { get; set; } = new List<SchemeStateDto>();

	public List<SchemeStateDto> SideSchemes { get; set; } = new List<SchemeStateDto>();

	public int AccelerationTokens { get; set; }

	public int Side { get; set; }

	public int EncounterDeckCount { get; set; }

	public int EncounterDiscardCount { get; set; }
}
