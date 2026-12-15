using System;

namespace MarvelChampions.Web.Shared.Models;

public class ResourceRequirementsDto
{
	public int Mental { get; set; }

	public int Physical { get; set; }

	public int Energy { get; set; }

	public int Wild { get; set; }

	public int Any { get; set; }

	public int MinDifferentTypes { get; set; }

	public bool MentalPhysicalPooled { get; set; }

	public int Total => Mental + Physical + Energy + Wild + Any;

	public int TypedShortfall(int mental, int physical, int energy)
	{
		return (MentalPhysicalPooled ? Math.Max(0, Mental + Physical - mental - physical) : (Math.Max(0, Mental - mental) + Math.Max(0, Physical - physical))) + Math.Max(0, Energy - energy);
	}
}
