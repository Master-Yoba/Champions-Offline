using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Services;

public static class OneShotScenarios
{
	public const int MaxModularSets = 7;

	public static List<VTChallenge> For(OneShot oneShot, VTChallengePool pool)
	{
		if (!oneShot.AnyScenario)
		{
			return oneShot.ScenarioIds.Select((string id) => pool.Challenges.FirstOrDefault((VTChallenge c) => c.Id == id)).OfType<VTChallenge>().ToList();
		}
		return OfficialCatalog.Villains.Where((SimpleVillain v) => !OfficialCatalog.IsCustomVillain(v)).OrderBy((SimpleVillain v) => v.Name, StringComparer.OrdinalIgnoreCase).SelectMany((SimpleVillain v) => from schemes in MainSchemes(v)
			select Scenario(v, schemes, pool))
			.ToList();
	}

	private static IEnumerable<List<string>> MainSchemes(SimpleVillain v)
	{
		if (v.MainSchemeStage1Options.Count == 0)
		{
			return new List<string>[1]
			{
				new List<string>()
			};
		}
		if (v.MainSchemeStage2Options.Count == 0)
		{
			return v.MainSchemeStage1Options.Select((string s) => new List<string> { s });
		}
		return v.MainSchemeStage1Options.SelectMany((string s1) => v.MainSchemeStage2Options.Select((string item) => new List<string> { s1, item }));
	}

	private static VTChallenge Scenario(SimpleVillain v, List<string> schemes, VTChallengePool pool)
	{
		List<string> list = v.DefaultModules.Concat(v.SetAsideModules).Concat(v.PreselectedModules).Distinct()
			.ToList();
		if (v.PreselectedModules.Count == 0)
		{
			VTChallenge vTChallenge = (from c in pool.Challenges
				where c.VillainId == v.Id
				orderby c.MainSchemes.SequenceEqual(schemes) descending, c.MainSchemeStage1 == schemes.FirstOrDefault() descending
				select c).FirstOrDefault();
			if (vTChallenge != null)
			{
				list = list.Concat(vTChallenge.ModuleIds).Distinct().ToList();
			}
		}
		list = list.Take(7).ToList();
		return new VTChallenge
		{
			Id = string.Join("|", schemes.Prepend(v.Id)),
			Name = v.Name,
			VillainId = v.Id,
			Villain = v.Name,
			MainSchemes = schemes,
			ModuleIds = list,
			Modules = list.Select((string id) => OfficialCatalog.Modules.FirstOrDefault((SimpleModule m) => m.Id == id)?.Name ?? id).ToList()
		};
	}

	public static List<string> RequiredModules(OneShot oneShot, VTChallenge? scenario)
	{
		SimpleVillain simpleVillain = (oneShot.AnyScenario ? OfficialCatalog.Villains.FirstOrDefault((SimpleVillain v) => v.Id == scenario?.VillainId) : null);
		return oneShot.RequiredModuleIds.Concat(simpleVillain?.DefaultModules ?? new List<string>()).Concat(simpleVillain?.SetAsideModules ?? new List<string>()).Distinct(StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	public static List<string> Complete(OneShot oneShot, VTChallenge scenario, IEnumerable<string> picked, int players)
	{
		List<string> ids = picked.Distinct(StringComparer.OrdinalIgnoreCase).Take(7).ToList();
		if (ids.Count == 0)
		{
			ids = scenario.ModuleIds.ToList();
		}
		List<string> required = RequiredModules(oneShot, scenario);
		foreach (string item in required.Where((string r) => !Has(r)).ToList())
		{
			if (ids.Count >= 7)
			{
				ids.RemoveAt(ids.FindLastIndex((string x) => !required.Contains(x, StringComparer.OrdinalIgnoreCase)));
			}
			ids.Add(item);
		}
		SimpleVillain simpleVillain = (oneShot.AnyScenario ? OfficialCatalog.Villains.FirstOrDefault((SimpleVillain v) => v.Id == scenario.VillainId) : null);
		if (simpleVillain != null && simpleVillain.HasModuleChoice)
		{
			int num = simpleVillain.RequiredModuleChoices(players);
			foreach (string item2 in simpleVillain.ModuleChoicePool)
			{
				if (ids.Count(simpleVillain.ModuleChoicePool.Contains) >= num || ids.Count >= 7)
				{
					break;
				}
				if (!Has(item2))
				{
					ids.Add(item2);
				}
			}
		}
		if (simpleVillain != null && simpleVillain.ExactModularCount > 0)
		{
			foreach (string item3 in scenario.ModuleIds.Where((string m) => !Has(m)))
			{
				if (ids.Count >= simpleVillain.ExactModularCount)
				{
					break;
				}
				ids.Add(item3);
			}
		}
		return ids;
		bool Has(string id)
		{
			return ids.Contains(id, StringComparer.OrdinalIgnoreCase);
		}
	}
}
