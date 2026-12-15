using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class CityMapDto
{
	public List<CityRowDto> Rows { get; set; } = new List<CityRowDto>();

	public int LeadsDeckCount { get; set; }

	public int LeadsCompleted { get; set; }

	public int LeadsNeeded { get; set; }
}
