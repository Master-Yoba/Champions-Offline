using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class AnnouncementDto
{
	public string Id { get; set; } = string.Empty;

	public string Message { get; set; } = string.Empty;

	public string Level { get; set; } = "warning";

	public string Placement { get; set; } = "bar";

	public string Audience { get; set; } = "everyone";

	public string? Feature { get; set; }

	public List<string> AlsoFeatures { get; set; } = new List<string>();

	public string? LinkUrl { get; set; }

	public string? LinkText { get; set; }

	public DateTime CreatedAt { get; set; }

	public DateTime? ExpiresAt { get; set; }

	public bool IsExpired
	{
		get
		{
			if (ExpiresAt.HasValue)
			{
				return DateTime.UtcNow >= ExpiresAt.Value;
			}
			return false;
		}
	}
}
