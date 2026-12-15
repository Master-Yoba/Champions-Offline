using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CompetitiveSideDto
{
	public int Side { get; set; }

	public string Name { get; set; } = "";

	public string LeaderName { get; set; } = "";

	public int AreaId { get; set; }

	public List<int> Seats { get; set; } = new List<int>();

	public int FirstPlayerSeat { get; set; }

	public List<string> SetAsideLeaderCards { get; set; } = new List<string>();
}
