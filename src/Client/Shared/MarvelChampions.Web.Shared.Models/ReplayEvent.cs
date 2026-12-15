using System;

namespace MarvelChampions.Web.Shared.Models;

public class ReplayEvent
{
	public int FrameIndex { get; set; }

	public string EventType { get; set; } = "";

	public string Description { get; set; } = "";

	public string? Detail { get; set; }

	public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
