using System;

namespace MarvelChampions.Web.Client.Services;

public class PlayerStatus
{
	public string UserId { get; set; } = "";

	public bool IsOnline { get; set; }

	public string? CurrentActivity { get; set; }

	public string? CurrentGameId { get; set; }

	public DateTime LastSeen { get; set; }
}
