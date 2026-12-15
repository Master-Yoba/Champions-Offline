using System;

namespace MarvelChampions.Web.Client.Services;

public class SpectatorInfo
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}
