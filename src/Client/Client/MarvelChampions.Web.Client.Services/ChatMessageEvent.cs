using System;
using MarvelChampions.Web.Shared.Contracts;

namespace MarvelChampions.Web.Client.Services;

public class ChatMessageEvent
{
	public string PlayerId { get; set; } = string.Empty;

	public string? SenderName { get; set; }

	public NameplateDto? SenderTitle { get; set; }

	public string Message { get; set; } = string.Empty;

	public bool IsSpectator { get; set; }

	public DateTime Timestamp { get; set; }
}
