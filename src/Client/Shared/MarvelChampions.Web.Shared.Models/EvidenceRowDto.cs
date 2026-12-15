using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class EvidenceRowDto
{
	public string Category { get; set; } = "";

	public List<EvidenceItemDto> Items { get; set; } = new List<EvidenceItemDto>();
}
