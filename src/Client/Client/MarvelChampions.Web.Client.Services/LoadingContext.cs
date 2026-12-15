using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class LoadingContext
{
	public string Key { get; set; } = "";

	public string Message { get; set; } = "";

	public string? Theme { get; set; }

	public int? Progress { get; set; }

	public bool IsActive { get; set; }

	public DateTime StartTime { get; set; }

	public List<string> StatusMessages { get; set; } = new List<string>();

	public TimeSpan Elapsed => DateTime.UtcNow - StartTime;
}
