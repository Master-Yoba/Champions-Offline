using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class ContentSubmissionDto
{
	public Guid Id { get; set; }

	public string DriveUrl { get; set; } = "";

	public string CreatorName { get; set; } = "";

	public string DiscordHandle { get; set; } = "";

	public List<ContentSubmissionItemDto> Items { get; set; } = new List<ContentSubmissionItemDto>();

	public string Status { get; set; } = "Pending";

	public string? StatusNote { get; set; }

	public DateTime CreatedAt { get; set; }

	public DateTime UpdatedAt { get; set; }

	public string? UserId { get; set; }

	public string? AccountName { get; set; }

	public string? AdminNote { get; set; }
}
