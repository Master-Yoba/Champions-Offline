using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class CivilWarCatalog
{
	public sealed class Leader
	{
		public int Side { get; init; }

		public string VillainId { get; init; } = "";

		public string Title { get; init; } = "";

		public string HeroId { get; init; } = "";

		public string[] Stage1Options { get; init; } = Array.Empty<string>();

		public string[] Stage2Options { get; init; } = Array.Empty<string>();
	}

	public const int Registration = 1;

	public const int Resistance = 2;

	private static readonly string[] RegistrationStage1 = new string[5] { "S.H.I.E.L.D. Recruits", "Homeland Security", "Public Outrage", "Cut Off Support", "Enforce The Law" };

	private static readonly string[] RegistrationStage2 = new string[5] { "The Initiative", "Hunting Rebel Heroes", "No Going Back", "Negative Zone Prison", "Mighty Avengers" };

	private static readonly string[] ResistanceStage1 = new string[5] { "Gathering Support", "Rallying Call", "Open Rebellion", "Going Underground", "Protect Secret Identities" };

	private static readonly string[] ResistanceStage2 = new string[5] { "Neighborhood Protectors", "Guerilla Warfare", "Secret Avengers", "Superhero Jailbreak", "Expose Overreach" };

	public static readonly Leader[] Leaders = new Leader[8]
	{
		new Leader
		{
			Side = 1,
			VillainId = "iron-man-villain",
			Title = "Iron Man",
			HeroId = "iron-man",
			Stage1Options = RegistrationStage1,
			Stage2Options = RegistrationStage2
		},
		new Leader
		{
			Side = 1,
			VillainId = "captain-marvel-villain",
			Title = "Captain Marvel",
			HeroId = "captain-marvel",
			Stage1Options = RegistrationStage1,
			Stage2Options = RegistrationStage2
		},
		new Leader
		{
			Side = 1,
			VillainId = "she-hulk-villain",
			Title = "She-Hulk",
			HeroId = "she-hulk",
			Stage1Options = RegistrationStage1,
			Stage2Options = RegistrationStage2
		},
		new Leader
		{
			Side = 1,
			VillainId = "valkyrie-villain",
			Title = "Valkyrie",
			HeroId = "valkyrie",
			Stage1Options = RegistrationStage1,
			Stage2Options = RegistrationStage2
		},
		new Leader
		{
			Side = 2,
			VillainId = "captain-america-villain",
			Title = "Captain America",
			HeroId = "captain-america",
			Stage1Options = ResistanceStage1,
			Stage2Options = ResistanceStage2
		},
		new Leader
		{
			Side = 2,
			VillainId = "spider-woman-villain",
			Title = "Spider-Woman",
			HeroId = "spider-woman",
			Stage1Options = ResistanceStage1,
			Stage2Options = ResistanceStage2
		},
		new Leader
		{
			Side = 2,
			VillainId = "vision-villain",
			Title = "Vision",
			HeroId = "vision",
			Stage1Options = ResistanceStage1,
			Stage2Options = ResistanceStage2
		},
		new Leader
		{
			Side = 2,
			VillainId = "quicksilver-villain",
			Title = "Quicksilver",
			HeroId = "quicksilver",
			Stage1Options = ResistanceStage1,
			Stage2Options = ResistanceStage2
		}
	};

	public static readonly string[] RegistrationModules = new string[12]
	{
		"mighty-avengers", "the-initiative", "maria-hill-cw", "dangerous-recruits", "cape-killer", "martial-law", "heroes-for-hire", "paladin", "shield-ops", "thunderbolts-cw",
		"taskmaster-cw", "deadly-duo"
	};

	public static readonly string[] ResistanceModules = new string[12]
	{
		"new-avengers", "secret-avengers", "namor", "atlanteans", "spiderman-cw", "defenders", "hellskitchen", "cloak-and-dagger", "young-avengers", "scarlet-twins",
		"moon-knight", "royal-guard"
	};

	public static string SideName(int side)
	{
		return side switch
		{
			2 => "Resistance",
			1 => "Registration",
			_ => "Unassigned",
		};
	}

	public static int OtherSide(int side)
	{
		if (side != 1)
		{
			return 1;
		}
		return 2;
	}

	public static IReadOnlyList<string> ModulesFor(int side)
	{
		if (side != 1)
		{
			return ResistanceModules;
		}
		return RegistrationModules;
	}

	public static IEnumerable<Leader> LeadersFor(int side)
	{
		return Leaders.Where((Leader l) => l.Side == side);
	}

	public static Leader? LeaderById(string? villainId)
	{
		if (!string.IsNullOrWhiteSpace(villainId))
		{
			return Leaders.FirstOrDefault((Leader l) => l.VillainId.Equals(villainId.Trim(), StringComparison.OrdinalIgnoreCase));
		}
		return null;
	}

	private static string Key(string? s)
	{
		return new string((s ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
	}

	public static bool HeroSharesTitle(string? heroId, Leader? leader)
	{
		if (leader == null || string.IsNullOrWhiteSpace(heroId))
		{
			return false;
		}
		string text = Key(heroId);
		if (!(text == Key(leader.HeroId)))
		{
			return text == Key(leader.Title);
		}
		return true;
	}

	public static IEnumerable<int> SeatsOf(int side, int teamSize)
	{
		return Enumerable.Range((side == 1) ? 1 : (teamSize + 1), teamSize);
	}
}
