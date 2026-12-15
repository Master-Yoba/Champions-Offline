using System;
using MarvelChampions.Web.Shared.Contracts;

namespace MarvelChampions.Web.Client.Services;

public class TableChatMessage
{
	public string SenderId { get; set; } = "";

	public string Sender { get; set; } = "";

	public NameplateDto? SenderTitle { get; set; }

	public string Text { get; set; } = "";

	public bool IsSpectator { get; set; }

	public bool IsSystem { get; set; }

	public bool MentionsMe { get; set; }

	public DateTime Timestamp { get; set; } = DateTime.Now;
}
