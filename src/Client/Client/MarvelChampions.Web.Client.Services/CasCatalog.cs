using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Client.Services;

public static class CasCatalog
{
	public sealed record Set(string Name, string Category, string Kind, string Designer, string? Blurb = null, string? HeroId = null, string? VillainId = null);

	public sealed record Cycle(int Number, string Title, DateOnly? ReviewsClose, string? Note, Set[] Sets);

	public const string TableUrl = "https://steamcommunity.com/sharedfiles/filedetails/?id=3540485005";

	public static readonly string[] Categories = new string[5] { "Marvel", "DC", "Other", "Wildcards", "Encounters" };

	public static readonly IReadOnlyList<Cycle> All = new Cycle[2]
	{
		new Cycle(15, "Spotlight sets", new DateOnly(2026, 12, 21), null, new Set[10]
		{
			new Set("White Tiger", "Marvel", "Hero", "mozilla552", "Ava Ayala, a fast kung fu martial artist, from White Tiger: Reborn (2025).", "White Tiger (Ava Ayala)"),
			new Set("Sasquatch", "Marvel", "Hero", "Designhacker", "Walter Langkowski, the gamma-powered strongman of Alpha Flight.", "Sasquatch"),
			new Set("Katana", "DC", "Hero", "RyCoRan", "Tatsu Yamashiro and Soultaker, the sword that keeps the souls it takes.", "Katana"),
			new Set("Ice", "DC", "Hero", "Karmi", "Tora Olafsdotter of the Justice League.", "Ice"),
			new Set("Elemental HERO Neos", "Other", "Hero", "Cogahan", "Calls Neo-Spacians and fuses with them for a different ability each time.", "Elemental HERO Neos"),
			new Set("Dungeon Crawler Carl", "Other", "Hero", "Kaza", "Carl and his cat Donut fight their way down the dungeon.", "Dungeon Crawler Carl"),
			new Set("Moondragon", "Wildcards", "Hero", "BlueHG", "Heather Douglas, telepath of the Guardians.", "Moondragon"),
			new Set("Sentinel", "Wildcards", "Hero", "T-Wrecks", "A giant mech. Exhaust its parts for effects, break them to soak damage, recover to repair them.", "Sentinel"),
			new Set("Doctor Doom", "Encounters", "Scenario", "Designhacker", "Several main schemes it can reveal, and 3 modes for different skill levels.", null, "doctor-doom"),
			new Set("Super-Skrull", "Encounters", "Scenario", "Kajislav", "He holds one Fantastic Four power at a time, and the power shifts during the fight.", null, "super-skrull")
		}),
		new Cycle(14, "Passed review", null, "Only the Cycle 14 sets coded here are listed.", new Set[3]
		{
			new Set("Alligator Loki", "Marvel", "Hero", "Ripper3", null, "Alligator Loki"),
			new Set("Talisman", "Marvel", "Hero", "Kajislav", "Elizabeth Twoyoungmen.", "Talisman"),
			new Set("Leonardo", "Other", "Hero", "Inkwire", "Leo of the Teenage Mutant Ninja Turtles.", "Leonardo")
		})
	};

	public static Cycle? ForHero(string? heroId)
	{
		return Find((Set s) => s.HeroId, heroId);
	}

	public static Cycle? ForVillain(string? villainId)
	{
		return Find((Set s) => s.VillainId, villainId);
	}

	public static string Pill(Cycle c)
	{
		return $"CAS {c.Number}";
	}

	private static Cycle? Find(Func<Set, string?> id, string? value)
	{
		if (!string.IsNullOrEmpty(value))
		{
			return All.FirstOrDefault((Cycle c) => c.Sets.Any((Set s) => string.Equals(id(s), value, StringComparison.OrdinalIgnoreCase)));
		}
		return null;
	}
}
