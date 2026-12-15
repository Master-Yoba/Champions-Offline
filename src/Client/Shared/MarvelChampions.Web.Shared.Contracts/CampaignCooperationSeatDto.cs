using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignCooperationSeatDto
{
	public int Seat { get; set; }

	public string? HeroName { get; set; }

	public bool CanAct { get; set; }

	public List<string> Taken { get; set; } = new List<string>();
}
