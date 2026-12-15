using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class GameLogEntryDto
{
	public DateTime Timestamp { get; set; }

	public int TurnNumber { get; set; }

	public string Phase { get; set; } = string.Empty;

	public string ActionType { get; set; } = string.Empty;

	public string? ActorPlayerId { get; set; }

	public string Message { get; set; } = string.Empty;

	public Dictionary<string, object>? Details { get; set; }

	public List<GameLogCardDto>? Cards { get; set; }
}
