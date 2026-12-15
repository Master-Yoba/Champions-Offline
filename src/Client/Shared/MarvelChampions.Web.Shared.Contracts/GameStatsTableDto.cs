using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class GameStatsTableDto
{
	public int GamesConsidered { get; set; }

	public int GatedExcluded { get; set; }

	public List<string> GroupBy { get; set; } = new List<string>();

	public Dictionary<string, List<string>> Options { get; set; } = new Dictionary<string, List<string>>();

	public List<GameStatsRowDto> Rows { get; set; } = new List<GameStatsRowDto>();
}
