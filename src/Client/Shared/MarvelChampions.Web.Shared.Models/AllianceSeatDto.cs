using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class AllianceSeatDto
{
	public int PlayerNumber { get; set; }

	public string HeroName { get; set; } = string.Empty;

	public bool Answered { get; set; }

	public int Amount { get; set; }

	public List<string> ResourceIds { get; set; } = new List<string>();
}
