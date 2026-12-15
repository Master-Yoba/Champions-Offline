using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class VillainLedgerEntryDto
{
	public string StepType { get; set; } = "";

	public string Title { get; set; } = "";

	public List<string> Lines { get; set; } = new List<string>();

	public string ImageUrl { get; set; } = "";

	public List<VillainLedgerCardDto> Cards { get; set; } = new List<VillainLedgerCardDto>();

	public List<string> Outcome { get; set; } = new List<string>();

	public string SeatName { get; set; } = "";
}
