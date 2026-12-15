using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class PostAnnouncementRequest
{
	public string Message { get; set; } = string.Empty;

	public string Level { get; set; } = "warning";

	public string Placement { get; set; } = "bar";

	public string Audience { get; set; } = "everyone";

	public string? LinkUrl { get; set; }

	public string? LinkText { get; set; }

	public string? Feature { get; set; }

	public List<string>? AlsoFeatures { get; set; }

	public int? Minutes { get; set; }

	public int? Days { get; set; }
}
