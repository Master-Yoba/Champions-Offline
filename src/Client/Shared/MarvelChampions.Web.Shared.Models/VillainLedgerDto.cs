using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class VillainLedgerDto
{
	public int Turn { get; set; }

	public bool Live { get; set; }

	public List<VillainLedgerEntryDto> Entries { get; set; } = new List<VillainLedgerEntryDto>();
}
