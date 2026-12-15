using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class PublicGameDto
{
	public string GameId { get; set; } = "";

	public List<string> Players { get; set; } = new List<string>();

	public List<string> Heroes { get; set; } = new List<string>();

	public string VillainName { get; set; } = "";

	public string Difficulty { get; set; } = "";

	public int Turn { get; set; }

	public string Mode { get; set; } = "";

	public int Watchers { get; set; }

	public DateTime LastActivityAt { get; set; }
}
