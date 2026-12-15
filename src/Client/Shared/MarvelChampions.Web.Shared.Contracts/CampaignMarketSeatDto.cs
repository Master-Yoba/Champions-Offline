using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignMarketSeatDto
{
	public int Seat { get; set; }

	public string? HeroName { get; set; }

	public int Units { get; set; }

	public bool CanAct { get; set; }

	public List<string> Owned { get; set; } = new List<string>();

	public List<string> Returnable { get; set; } = new List<string>();

	public int? RemainingHitPoints { get; set; }

	public int? PrintedHitPoints { get; set; }

	public bool CanHeal { get; set; }

	public bool HealPaid { get; set; }
}
