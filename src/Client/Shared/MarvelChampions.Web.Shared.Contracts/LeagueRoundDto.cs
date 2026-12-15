using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class LeagueRoundDto
{
	public Guid Id { get; set; }

	public Guid SeasonId { get; set; }

	public int Number { get; set; }

	public string Title { get; set; } = "";

	public DateTime StartDate { get; set; }

	public DateTime EndDate { get; set; }

	public string VillainId { get; set; } = "";

	public List<string> ModuleIds { get; set; } = new List<string>();

	public string Difficulty { get; set; } = "Standard";

	public List<string> EligibleHeroIds { get; set; } = new List<string>();

	public List<string> EligibleAspects { get; set; } = new List<string>();

	public string VillainName { get; set; } = "";

	public List<string> ModuleNames { get; set; } = new List<string>();

	public List<string> EligibleHeroNames { get; set; } = new List<string>();

	public List<string> EligibleAspectNames { get; set; } = new List<string>();

	public List<RoundModifierDto> Modifiers { get; set; } = new List<RoundModifierDto>();

	public string ModifierDisplay { get; set; } = "";

	public List<int> AllowedPlayerCounts { get; set; } = new List<int> { 1 };
}
