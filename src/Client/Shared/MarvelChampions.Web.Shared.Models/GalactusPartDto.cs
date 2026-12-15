using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class GalactusPartDto
{
	public int PartId { get; set; }

	public string Name { get; set; } = string.Empty;

	public string ShortName { get; set; } = string.Empty;

	public string ImageUrl { get; set; } = string.Empty;

	public string UniqueId { get; set; } = string.Empty;

	public bool Incapacitated { get; set; }

	public int Damage { get; set; }

	public int HitPoints { get; set; }

	public int Attack { get; set; }

	public int Scheme { get; set; }

	public bool Stunned { get; set; }

	public bool Confused { get; set; }

	public bool Tough { get; set; }

	public bool Empowered { get; set; }

	public bool Weakened { get; set; }

	public List<int> SeatNumbers { get; set; } = new List<int>();

	public int? ActionIndex { get; set; }

	public string? ActionLabel { get; set; }
}
