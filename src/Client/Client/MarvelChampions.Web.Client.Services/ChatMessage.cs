using System;

namespace MarvelChampions.Web.Client.Services;

public class ChatMessage
{
	public string Id { get; set; } = Guid.NewGuid().ToString();

	public string FromUserId { get; set; } = "";

	public string FromUsername { get; set; } = "";

	public string? ToUserId { get; set; }

	public string Content { get; set; } = "";

	public DateTime Timestamp { get; set; }

	public bool IsPrivate { get; set; }

	public bool IsRead { get; set; }
}
