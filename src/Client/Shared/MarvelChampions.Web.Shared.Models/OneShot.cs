using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class OneShot
{
	public string Id { get; init; } = "";

	public string Name { get; init; } = "";

	public DateOnly PostedOn { get; init; }

	public List<string> Text { get; init; } = new List<string>();

	public string Summary { get; init; } = "";

	public string ArtVillainId { get; init; } = "";

	public string Expansions { get; init; } = "";

	public List<string> ScenarioIds { get; init; } = new List<string>();

	public int MinAlliesPerDeck { get; init; }

	public bool LoseIfAllyOrPersonaRemoved { get; init; }

	public Dictionary<string, OneShotHero> RequiredHeroAgainst { get; init; } = new Dictionary<string, OneShotHero>();

	public bool RemoveDefeatedAlliesAndMinions { get; init; }

	public List<string> RequiredModuleIds { get; init; } = new List<string>();

	public bool ArcadeDiscardsFromTrapDeck { get; init; }

	public bool AttachAllArtToVillain { get; init; }

	public bool AnyScenario { get; init; }

	public List<string> RequiredIdentityTraits { get; init; } = new List<string>();

	public bool PreventVillainDamageWhileMainSchemeThreat { get; init; }

	public OneShotHero? RequiredHero { get; init; }

	public bool HerculesNeedsAllGifts { get; init; }
}
