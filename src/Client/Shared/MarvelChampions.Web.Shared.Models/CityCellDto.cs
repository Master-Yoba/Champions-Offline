using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class CityCellDto
{
	public int Number { get; set; }

	public string Label { get; set; } = string.Empty;

	public CardDto? Card { get; set; }

	public List<int> SeatNumbers { get; set; } = new List<int>();
}
