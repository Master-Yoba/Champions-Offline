using System;

namespace MarvelChampions.Web.Client.Services;

public class GameInvite
{
	public string Id { get; set; } = Guid.NewGuid().ToString();

	public string FromUserId { get; set; } = "";

	public string ToUserId { get; set; } = "";

	public string GameId { get; set; } = "";

	public DateTime SentAt { get; set; }

	public DateTime? ExpiresAt { get; set; }

	public bool IsAccepted { get; set; }
}
