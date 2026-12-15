using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class OpenTableDto
{
	public string Id { get; set; } = string.Empty;

	public string HostDisplayName { get; set; } = string.Empty;

	public NameplateDto? HostTitle { get; set; }

	public string VillainName { get; set; } = string.Empty;

	public string Difficulty { get; set; } = string.Empty;

	public List<string> Modules { get; set; } = new List<string>();

	public int MaxPlayers { get; set; }

	public int Seated { get; set; }

	public List<string> Heroes { get; set; } = new List<string>();

	public string? Wants { get; set; }

	public DateTime PostedAt { get; set; }

	public bool IsMine { get; set; }
}
