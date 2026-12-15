using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class EvidenceDossierDto
{
	public int AimSealed { get; set; }

	public int ShieldRemaining { get; set; }

	public List<EvidenceRowDto> Rows { get; set; } = new List<EvidenceRowDto>();

	public string? MoleName { get; set; }
}
