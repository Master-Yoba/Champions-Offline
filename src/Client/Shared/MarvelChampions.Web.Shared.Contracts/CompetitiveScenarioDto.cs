using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public class CompetitiveScenarioDto
{
	public int Side { get; set; }

	public string? LeaderId { get; set; }

	[MaxLength(4)]
	public List<string> ModuleIds { get; set; } = new List<string>();

	public bool Expert { get; set; }

	public string? MainSchemeStage1 { get; set; }

	public string? MainSchemeStage2 { get; set; }

	public string? Validate()
	{
		CivilWarCatalog.Leader leader = CivilWarCatalog.LeaderById(LeaderId);
		if (leader == null)
		{
			return CivilWarCatalog.SideName(Side) + ": choose a leader.";
		}
		if (leader.Side != Side)
		{
			return leader.Title + " is not a " + CivilWarCatalog.SideName(Side) + " leader.";
		}
		IReadOnlyList<string> pool = CivilWarCatalog.ModulesFor(Side);
		List<string> list = ModuleIds.Select((string m) => m.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		if (list.Count < 3 || list.Count > 4)
		{
			return CivilWarCatalog.SideName(Side) + ": pick three or four modular sets.";
		}
		string text = list.FirstOrDefault((string m) => !pool.Contains(m, StringComparer.OrdinalIgnoreCase));
		if (text != null)
		{
			return text + " is not a " + CivilWarCatalog.SideName(Side) + " modular set.";
		}
		if (string.IsNullOrWhiteSpace(MainSchemeStage1) || !Enumerable.Contains(leader.Stage1Options, MainSchemeStage1))
		{
			return CivilWarCatalog.SideName(Side) + ": choose a stage 1 main scheme.";
		}
		if (string.IsNullOrWhiteSpace(MainSchemeStage2) || !Enumerable.Contains(leader.Stage2Options, MainSchemeStage2))
		{
			return CivilWarCatalog.SideName(Side) + ": choose a stage 2 main scheme.";
		}
		return null;
	}
}
