using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Models;

public static class OneShotCatalog
{
	public static readonly List<OneShot> All = new List<OneShot>
	{
		new OneShot
		{
			Id = "oneshot-2026-labors-of-hercules",
			Name = "Labors of Hercules",
			PostedOn = new DateOnly(2026, 11, 30),
			Text = new List<string> { "Win any scenario. One player must use the Hercules hero.", "During this scenario, the Hercules hero cannot deal damage to the villain or remove threat from the main scheme until he has earned all 3 of his gifts." },
			Summary = "Any scenario with Hercules at the table. He can't damage the villain or remove threat from the main scheme until all 3 Gift cards are in play.",
			ArtVillainId = "hela",
			Expansions = "Hercules Hero Pack",
			AnyScenario = true,
			RequiredHero = new OneShotHero("Hercules", "59001"),
			HerculesNeedsAllGifts = true
		},
		new OneShot
		{
			Id = "oneshot-2026-behind-enemy-lines",
			Name = "Behind Enemy Lines",
			PostedOn = new DateOnly(2026, 11, 23),
			Text = new List<string> { "Win any scenario using only heroes with the S.H.I.E.L.D., Soldier, or Spy trait on either side of their identity.", "During this scenario, while there is threat on the main scheme, prevent all damage dealt to the villain." },
			Summary = "Any scenario with S.H.I.E.L.D., Soldier, or Spy heroes. The villain takes no damage while there is threat on the main scheme.",
			ArtVillainId = "red-skull",
			AnyScenario = true,
			RequiredIdentityTraits = new List<string> { "S.H.I.E.L.D.", "Soldier", "Spy" },
			PreventVillainDamageWhileMainSchemeThreat = true
		},
		new OneShot
		{
			Id = "oneshot-2026-the-art-of-manipulation",
			Name = "The Art of Manipulation",
			PostedOn = new DateOnly(2026, 11, 16),
			Text = new List<string> { "Defeat the Purple Man villain as any hero(es), using the Art Museum Heist scenario and the Trickster Magic encounter set.", "During setup, attach all 4 Art attachments to the villain instead of just 1." },
			Summary = "Purple Man in Art Museum Heist with Trickster Magic. All 4 Art attachments start on him.",
			ArtVillainId = "purple-man",
			Expansions = "Trickster Takeover Scenario Pack, Fear No Evil",
			ScenarioIds = new List<string> { "fne-purple-man-art-museum-heist" },
			RequiredModuleIds = new List<string> { "trickster-magic" },
			AttachAllArtToVillain = true
		},
		new OneShot
		{
			Id = "oneshot-2026-arcades-funhouse",
			Name = "Arcade's Funhouse",
			PostedOn = new DateOnly(2026, 11, 9),
			Text = new List<string> { "Win the Shadow Labyrinth scenario as any hero(es) while using the Arcade modular encounter set.", "During this scenario, whenever a card from the Arcade encounter set would discard cards from the encounter deck, discard from the trap deck instead." },
			Summary = "Shadow Labyrinth with Arcade. Arcade and Elaborate Trap dig through the trap deck for his side schemes instead of the encounter deck.",
			ArtVillainId = "shadow-labyrinth",
			Expansions = "Jubilee Hero Pack, Shadowland Scenario Pack",
			ScenarioIds = new List<string> { "welcome-to-murderworld-shadow-labyrinth" },
			RequiredModuleIds = new List<string> { "arcade" },
			ArcadeDiscardsFromTrapDeck = true
		},
		new OneShot
		{
			Id = "oneshot-2026-deliver-the-smackdown",
			Name = "Deliver the Smackdown",
			PostedOn = new DateOnly(2026, 11, 2),
			Text = new List<string> { "Defeat either the She-Hulk leader or the Vision leader.", "If you are facing She-Hulk, one player must use the Vision hero. If you are facing Vision, one player must use the She-Hulk hero.", "During this scenario, whenever an ally or a minion is defeated, remove it from the game." },
			Summary = "She-Hulk or Vision leader, with the other one as a hero on your team. Defeated allies and minions are removed from the game.",
			ArtVillainId = "she-hulk-villain",
			Expansions = "Synthezoid Smackdown Scenario Pack",
			ScenarioIds = new List<string>
			{
				"she-hulk-bounty", "muddled-mind-she-hulk-villain", "forced-into-s-h-i-e-l-d-she-hulk-villain", "superhuman-law-division-she-hulk-villain", "throw-the-book-at-them-she-hulk-villain", "what-if-venom-she-hulk-villain", "twerking-the-fourth-wall-she-hulk-villain", "vision-young-guard", "batteries-not-included-vision-villain", "dreaming-of-electric-sheep-vision-villain",
				"wandavision-vision-villain", "failsafe-program-vision-villain", "power-boost-vision-villain", "infinity-ultron-vision-villain"
			},
			RequiredHeroAgainst = new Dictionary<string, OneShotHero>
			{
				["she-hulk-villain"] = new OneShotHero("Vision", "26001"),
				["vision-villain"] = new OneShotHero("She-Hulk", "01019")
			},
			RemoveDefeatedAlliesAndMinions = true
		},
		new OneShot
		{
			Id = "oneshot-2026-targeted",
			Name = "Targeted",
			PostedOn = new DateOnly(2026, 10, 26),
			Text = new List<string> { "Defeat the Bullseye villain as any hero(es), using any scenario from Fear No Evil.", "Each player must have at least 4 allies in their deck, including identity-specific allies.", "During this scenario, if any allies or Persona supports are removed from the game, the players lose the game." },
			Summary = "Bullseye, 4 allies in every deck, and you lose if one is removed from the game.",
			ArtVillainId = "bullseye",
			Expansions = "Fear No Evil",
			ScenarioIds = new List<string> { "fne-bullseye-art-museum-heist", "fne-bullseye-raft-breakout", "fne-bullseye-the-getaway", "fne-bullseye-stop-the-presses", "fne-bullseye-protection-racket" },
			MinAlliesPerDeck = 4,
			LoseIfAllyOrPersonaRemoved = true
		}
	};

	public static OneShot? Find(string? id)
	{
		if (!string.IsNullOrEmpty(id))
		{
			return All.FirstOrDefault((OneShot o) => o.Id == id);
		}
		return null;
	}

	public static bool IsOneShot(string? challengeId)
	{
		return Find(challengeId) != null;
	}
}
