using System;

namespace MarvelChampions.Web.Client.Services;

public class DeckComment
{
	public string Id { get; set; } = "";

	public string DeckId { get; set; } = "";

	public string UserId { get; set; } = "";

	public string UserName { get; set; } = "";

	public string Content { get; set; } = "";

	public DateTime PostedAt { get; set; }

	public int Likes { get; set; }

	public string? ParentCommentId { get; set; }
}
