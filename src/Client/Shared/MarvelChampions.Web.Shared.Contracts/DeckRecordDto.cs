using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class DeckRecordDto
{
	public long? DeckRef { get; set; }

	public Guid? BuiltDeckId { get; set; }

	public string? DeckName { get; set; }

	public string HeroName { get; set; } = "";

	public List<string> Aspects { get; set; } = new List<string>();

	public int Games { get; set; }

	public int Wins { get; set; }

	public int WinRate { get; set; }

	public int ExpertWins { get; set; }

	public int? FastestWin { get; set; }

	public DateTime LastPlayed { get; set; }

	public List<BeatenScenarioDto> Beat { get; set; } = new List<BeatenScenarioDto>();

	public List<string> Why { get; set; } = new List<string>();

	public int Score { get; set; }
}
