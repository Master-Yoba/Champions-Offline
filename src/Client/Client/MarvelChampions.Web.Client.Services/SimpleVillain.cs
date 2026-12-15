using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class SimpleVillain
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public List<string> SearchAliases { get; set; } = new List<string>();

	public List<string> DefaultModules { get; set; } = new List<string>();

	public List<string> PreselectedModules { get; set; } = new List<string>();

	public List<string> SetAsideModules { get; set; } = new List<string>();

	public List<string> ModuleChoicePool { get; set; } = new List<string>();

	public int ModuleChoiceCount { get; set; }

	public int ModuleChoiceCountPerPlayer { get; set; }

	public int ExactModularCount { get; set; }

	public bool HasModuleChoice
	{
		get
		{
			if (ModuleChoicePool.Count > 0)
			{
				if (ModuleChoiceCount <= 0)
				{
					return ModuleChoiceCountPerPlayer > 0;
				}
				return true;
			}
			return false;
		}
	}

	public List<string> MainSchemeStage1Options { get; set; } = new List<string>();

	public List<string> MainSchemeStage2Options { get; set; } = new List<string>();

	public int RecommendedRandomCount { get; set; } = -1;

	public int RequiredModuleChoices(int playerCount)
	{
		return ModuleChoiceCount + ModuleChoiceCountPerPlayer * ((playerCount < 1) ? 1 : playerCount);
	}
}
