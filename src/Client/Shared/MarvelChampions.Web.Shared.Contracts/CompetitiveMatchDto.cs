using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CompetitiveMatchDto
{
	public Guid Id { get; set; }

	public DateTime PlayedAt { get; set; }

	public int TeamSize { get; set; }

	public int WinningSide { get; set; }

	public bool IsTie { get; set; }

	public string Summary { get; set; } = "";

	public string RegistrationLeader { get; set; } = "";

	public string ResistanceLeader { get; set; } = "";

	public List<string> RegistrationPlayers { get; set; } = new List<string>();

	public List<string> ResistancePlayers { get; set; } = new List<string>();

	public List<string> RegistrationHeroes { get; set; } = new List<string>();

	public List<string> ResistanceHeroes { get; set; } = new List<string>();

	public int Turns { get; set; }
}
