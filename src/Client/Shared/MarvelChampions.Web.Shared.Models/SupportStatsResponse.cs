using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class SupportStatsResponse
{
	public int Days { get; set; }

	public List<SupportSurfaceStats> Surfaces { get; set; } = new List<SupportSurfaceStats>();
}
