using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class GalactusMapDto
{
	public int GalactusDamage { get; set; }

	public string GalactusName { get; set; } = string.Empty;

	public string GalactusImageUrl { get; set; } = string.Empty;

	public bool ForceField { get; set; }

	public int Stage { get; set; }

	public List<GalactusPartDto> Parts { get; set; } = new List<GalactusPartDto>();

	public string? BootsCardId { get; set; }
}
