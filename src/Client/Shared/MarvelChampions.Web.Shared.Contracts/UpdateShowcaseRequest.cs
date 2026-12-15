using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class UpdateShowcaseRequest
{
	public bool? IsListed { get; set; }

	public string? Notes { get; set; }

	public List<string>? KeyCardIds { get; set; }
}
