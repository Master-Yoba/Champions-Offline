using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class SelectableOption
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string? Description { get; set; }

	public string Type { get; set; } = string.Empty;

	public bool IsDefault { get; set; }

	public Dictionary<string, object>? Metadata { get; set; }
}
