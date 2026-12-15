using System;

namespace MarvelChampions.Web.Client.Services;

public class GameOverEvent
{
	public string Result { get; set; } = string.Empty;

	public string Message { get; set; } = string.Empty;

	public DateTime Timestamp { get; set; }
}
