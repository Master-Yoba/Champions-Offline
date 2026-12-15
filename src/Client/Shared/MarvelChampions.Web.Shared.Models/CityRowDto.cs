using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class CityRowDto
{
	public int Row { get; set; }

	public int GameAreaId { get; set; }

	public VillainStateDto? Capo { get; set; }

	public int QuellCounters { get; set; }

	public List<CityCellDto> Cells { get; set; } = new List<CityCellDto>();
}
