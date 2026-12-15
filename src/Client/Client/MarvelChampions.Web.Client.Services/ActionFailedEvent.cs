using System;

namespace MarvelChampions.Web.Client.Services;

public class ActionFailedEvent
{
	public string ActionType { get; set; } = string.Empty;

	public string ErrorMessage { get; set; } = string.Empty;

	public DateTime Timestamp { get; set; }
}
