using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class HeroDeckRules
{
	private static readonly string[] AyalaTraits = new string[4] { "Attack", "Defense", "Skill", "Tactic" };

	private static readonly List<HeroDeckRule> Rules = new List<HeroDeckRule>
	{
		new HeroDeckRule
		{
			HeroName = "Spider-Woman",
			AbilityName = "Double Agent",
			Text = "Choose two aspects instead of one during deck-building. You must include an equal number of cards from those aspects in your deck.",
			AspectCount = 2,
			EqualAspectSplit = true
		},
		new HeroDeckRule
		{
			HeroName = "Gamora",
			AbilityName = "Skilled Tactician",
			Text = "You may include up to 6 attack and/or thwart events in your deck from aspects other than your chosen aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "attack and thwart events",
				Covers = (CatalogCardDto c) => IsType(c, "Event") && c.EventTypes.Any((string t) => t.Equals("Attack", StringComparison.OrdinalIgnoreCase) || t.Equals("Thwart", StringComparison.OrdinalIgnoreCase)),
				MaxCopies = 6
			}
		},
		new HeroDeckRule
		{
			HeroName = "Carnage",
			AbilityName = "Eddie Brock",
			Text = "You may include up to 5 ATTACK events in your deck from aspects other than your chosen aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Attack events",
				Covers = (CatalogCardDto c) => IsType(c, "Event") && Trait(c, "Attack"),
				MaxCopies = 5
			}
		},
		new HeroDeckRule
		{
			HeroName = "Adam Warlock",
			AbilityName = "Avatar of Life",
			Text = "During deck-building, your deck must include an equal number of cards from all 4 aspects. You cannot include more than 1 copy of any non-Adam Warlock card.",
			AspectCount = 4,
			EqualAspectSplit = true,
			MaxCopiesOfOffIdentityCards = 1
		},
		new HeroDeckRule
		{
			HeroName = "Silver Surfer",
			AbilityName = "Cosmic Resources",
			Text = "You may include resource cards with a printed wild resource icon from any aspect in your deck.",
			OffAspect = new OffAspectAllowance
			{
				Description = "resource cards with a printed wild resource",
				Covers = (CatalogCardDto c) => IsType(c, "Resource") && c.Resources.Any((string r) => r.Equals("Wild", StringComparison.OrdinalIgnoreCase))
			}
		},
		new HeroDeckRule
		{
			HeroName = "Absolute Wonder Woman",
			AbilityName = "Witch of the Wild Isle",
			Text = "You may include cards with printed wild resources from any aspect in your deck.",
			OffAspect = new OffAspectAllowance
			{
				Description = "cards with a printed wild resource",
				Covers = (CatalogCardDto c) => c.Resources.Any((string r) => r.Equals("Wild", StringComparison.OrdinalIgnoreCase))
			}
		},
		new HeroDeckRule
		{
			HeroName = "Cyclops",
			AbilityName = "Field Leader",
			Text = "You may include X-Men allies from any aspect in your deck.",
			OffAspect = new OffAspectAllowance
			{
				Description = "X-Men allies",
				Covers = (CatalogCardDto c) => IsType(c, "Ally") && Trait(c, "X-Men")
			}
		},
		new HeroDeckRule
		{
			HeroName = "Mary Marvel",
			AbilityName = "We're a Family",
			Text = "You may include Shazam Family allies from any aspect in your deck.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Shazam Family allies",
				Covers = (CatalogCardDto c) => IsType(c, "Ally") && Trait(c, "Shazam Family")
			}
		},
		new HeroDeckRule
		{
			HeroName = "Amanda Waller",
			AbilityName = "Amanda Waller",
			Text = "You may include up to 6 ally cards in your deck from aspects other than your chosen aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "allies from other aspects (up to 6)",
				Covers = (CatalogCardDto c) => IsType(c, "Ally"),
				MaxCopies = 6
			}
		},
		new HeroDeckRule
		{
			HeroName = "RoboCop",
			AbilityName = "Alex Murphy",
			Text = "You may include up to 6 Justice cards in your deck during deck-building.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Justice cards (up to 6)",
				Covers = (CatalogCardDto c) => c.Aspect.Equals("Justice", StringComparison.OrdinalIgnoreCase),
				MaxCopies = 6
			}
		},
		new HeroDeckRule
		{
			HeroName = "Cyborg",
			AbilityName = "Man and Machine",
			Text = "During deck-building you may include up to 4 Tech cards from aspects other than your chosen aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Tech cards from other aspects (up to 4)",
				Covers = (CatalogCardDto c) => Trait(c, "Tech"),
				MaxCopies = 4
			}
		},
		new HeroDeckRule
		{
			HeroName = "Red Robin",
			AbilityName = "Tim Drake",
			Text = "You may include up to 5 Justice (yellow) cards in your deck regardless of your chosen aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Justice cards (up to 5)",
				Covers = (CatalogCardDto c) => c.Aspect.Equals("Justice", StringComparison.OrdinalIgnoreCase),
				MaxCopies = 5
			}
		},
		new HeroDeckRule
		{
			HeroName = "Hawkgirl",
			AbilityName = "Past Lives",
			Text = "You may include up to 4 AERIAL cards in your deck from aspects other than your chosen aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "AERIAL cards from other aspects (up to 4)",
				Covers = (CatalogCardDto c) => Trait(c, "Aerial"),
				MaxCopies = 4
			}
		},
		new HeroDeckRule
		{
			HeroName = "John Constantine (Hellblazer)",
			AbilityName = "Magpie of Magic",
			Text = "You may include 3 additional Spell cards from any aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Spell cards (up to 3)",
				Covers = (CatalogCardDto c) => Trait(c, "Spell"),
				MaxCopies = 3
			}
		},
		new HeroDeckRule
		{
			HeroName = "Crossbones (Brock Rumlow)",
			AbilityName = "Brock Rumlow",
			Text = "You may include Weapon and Item upgrades from any aspect in your deck.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Weapon and Item upgrades",
				Covers = (CatalogCardDto c) => IsType(c, "Upgrade") && (Trait(c, "Weapon") || Trait(c, "Item"))
			}
		},
		new HeroDeckRule
		{
			HeroName = "She-Spawn",
			AbilityName = "Jessica Priest",
			Text = "You may include Scorched allies from any aspect in your deck.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Scorched allies",
				Covers = (CatalogCardDto c) => IsType(c, "Ally") && Trait(c, "Scorched")
			}
		},
		new HeroDeckRule
		{
			HeroName = "Cable",
			AbilityName = "Askani'son",
			Text = "You may include player side schemes from any aspect in your deck.",
			OffAspect = new OffAspectAllowance
			{
				Description = "player side schemes",
				Covers = (CatalogCardDto c) => IsType(c, "Player Side Scheme") || IsType(c, "PlayerSideScheme")
			}
		},
		new HeroDeckRule
		{
			HeroName = "Maria Hill",
			AbilityName = "Agent of S.H.I.E.L.D.",
			Text = "You may include the maximum number of copies of 3 S.H.I.E.L.D. supports in your deck from aspects other than your chosen aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "S.H.I.E.L.D. supports",
				Covers = (CatalogCardDto c) => IsType(c, "Support") && Trait(c, "S.H.I.E.L.D."),
				MaxTitles = 3,
				AllOrNothing = true
			}
		},
		new HeroDeckRule
		{
			HeroName = "Ultimate Green Goblin",
			AbilityName = "OSBSTRK Integration",
			Text = "You may include the maximum number of copies of 3 Tech upgrades in your deck from aspects other than your chosen aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Tech upgrades",
				Covers = (CatalogCardDto c) => IsType(c, "Upgrade") && Trait(c, "Tech"),
				MaxTitles = 3,
				AllOrNothing = true
			}
		},
		new HeroDeckRule
		{
			HeroName = "White Tiger",
			AbilityName = "Tiger Bond",
			Text = "You may include events with a printed physical resource icon from any aspect in your deck.",
			OffAspect = new OffAspectAllowance
			{
				Description = "events with a printed physical icon",
				Covers = (CatalogCardDto c) => IsType(c, "Event") && c.Resources.Any((string r) => r.Equals("Physical", StringComparison.OrdinalIgnoreCase))
			}
		},
		new HeroDeckRule
		{
			HeroName = "Absolute Flash",
			AbilityName = "Wally West",
			Text = "During deck-building, your deck may include 1-cost cards from any aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "1-cost cards from any aspect",
				Covers = (CatalogCardDto c) => c.Cost == 1 && !IsType(c, "Resource")
			}
		},
		new HeroDeckRule
		{
			HeroName = "Wonder Man",
			AbilityName = "Ionic Energy Being",
			Text = "You may include events with a printed energy resource icon from any aspect in your deck.",
			OffAspect = new OffAspectAllowance
			{
				Description = "events with a printed energy icon",
				Covers = (CatalogCardDto c) => IsType(c, "Event") && c.Resources.Any((string r) => r.Equals("Energy", StringComparison.OrdinalIgnoreCase))
			}
		},
		new HeroDeckRule
		{
			HeroName = "V (Valerie)",
			AbilityName = "Edgerunner",
			Text = "You may include ARMOR, CONDITION, PREPARATION, TACTIC or TECH upgrades from any aspect in your deck. (Edgerunner build only: a deck that uses this plays Edgerunner.)",
			OffAspect = new OffAspectAllowance
			{
				Description = "Armor, Condition, Preparation, Tactic and Tech upgrades",
				Covers = (CatalogCardDto c) => IsType(c, "Upgrade") && (Trait(c, "Armor") || Trait(c, "Condition") || Trait(c, "Preparation") || Trait(c, "Tactic") || Trait(c, "Tech"))
			}
		},
		new HeroDeckRule
		{
			HeroName = "Rebecca",
			AbilityName = "Rebecca",
			Text = "You cannot include Call for Aid in your deck.",
			Forbids = (CatalogCardDto c) => c.Name.Equals("Call for Aid", StringComparison.OrdinalIgnoreCase),
			ForbidsDescription = "Call for Aid"
		},
		new HeroDeckRule
		{
			HeroName = "Ajani Goldmane",
			AbilityName = "Ajani",
			Text = "You may include one ally from each aspect other than your chosen aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "one ally from each other aspect",
				Covers = (CatalogCardDto c) => IsType(c, "Ally"),
				GroupOf = (CatalogCardDto c) => c.Aspect,
				MaxTitlesPerGroup = 1,
				MaxCopies = 5
			}
		},
		new HeroDeckRule
		{
			HeroName = "Wonder Man (Pacifist)",
			AbilityName = "Powerful Friends",
			Text = "You cannot include allies with a printed cost of 2 or less during deckbuilding.",
			Forbids = (CatalogCardDto c) => IsType(c, "Ally") && c.Cost <= 2,
			ForbidsDescription = "allies with a printed cost of 2 or less"
		},
		new HeroDeckRule
		{
			HeroName = "Infamous Iron Man",
			AbilityName = "Arrogance",
			Text = "Can only include one copy of aspect Tech cards in your deck.",
			CoveredCopyCapApplies = (CatalogCardDto c) => Trait(c, "Tech") && DeckRuleAspects.All.Any((string a) => a.Equals(c.Aspect, StringComparison.OrdinalIgnoreCase)),
			CoveredCopyCap = 1,
			CoveredCopyCapDescription = "aspect Tech cards"
		},
		new HeroDeckRule
		{
			HeroName = "Moon Knight",
			AbilityName = "Cheap Shots",
			Text = "Use all aspects instead of one during deck building. You cannot include cards with printed cost of 3 or more, and must include at least 4 cards of each aspect.",
			AllAspects = true,
			AspectCount = DeckRuleAspects.Standard.Length,
			MinPerAspect = 4,
			MaxPrintedCost = 2
		},
		new HeroDeckRule
		{
			HeroName = "Red Sonja",
			AbilityName = "Sonja of Hyrkania",
			Text = "During deck-building you may include up to 6 events from aspects other than your chosen aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "events",
				Covers = (CatalogCardDto c) => IsType(c, "Event"),
				MaxCopies = 6
			}
		},
		new HeroDeckRule
		{
			HeroName = "Katana",
			AbilityName = "Tatsu Yamashiro",
			Text = "You may include up to 6 Attack events from any aspect in your deck.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Attack events",
				Covers = (CatalogCardDto c) => IsType(c, "Event") && Trait(c, "Attack"),
				MaxCopies = 6
			}
		},
		new HeroDeckRule
		{
			HeroName = "Black Canary",
			AbilityName = "Pretty Bird",
			Text = "During deckbuilding you may include up to 8 ATTACK events from aspects other than your chosen aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Attack events",
				Covers = (CatalogCardDto c) => IsType(c, "Event") && Trait(c, "Attack"),
				MaxCopies = 8
			}
		},
		new HeroDeckRule
		{
			HeroName = "Zatanna",
			AbilityName = "Zatanna Zatara",
			Text = "When deckbuilding, you may include any number of SPELL cards from aspects other than your chosen aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Spell cards",
				Covers = (CatalogCardDto c) => Trait(c, "Spell")
			}
		},
		new HeroDeckRule
		{
			HeroName = "Green Arrow (Sealed)",
			AbilityName = "Man of Action",
			Text = "During deck-building, you may include up to 3 event cards from each aspect other than your chosen aspect.",
			OffAspect = new OffAspectAllowance
			{
				Description = "events (3 from each other aspect)",
				Covers = (CatalogCardDto c) => IsType(c, "Event"),
				GroupOf = (CatalogCardDto c) => c.Aspect,
				MaxTitlesPerGroup = 3
			}
		},
		new HeroDeckRule
		{
			HeroName = "White Tiger (Ava Ayala)",
			AbilityName = "Ayala Legacy",
			Text = "During deck-building, you may include up to 3 copies of 1 Attack, Defense, Skill and Tactic events in your deck from aspects other than your chosen aspect. You cannot include events with multiple traits in your deck.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Attack, Defense, Skill and Tactic events (1 of each)",
				Covers = (CatalogCardDto c) => IsType(c, "Event") && AyalaTraitsOf(c).Count == 1,
				GroupOf = (CatalogCardDto c) => AyalaTraitsOf(c).FirstOrDefault(),
				MaxTitlesPerGroup = 1,
				MaxTitles = 4
			},
			Forbids = (CatalogCardDto c) => IsType(c, "Event") && AyalaTraitsOf(c).Count > 1,
			ForbidsDescription = "events with more than one of the Attack, Defense, Skill and Tactic traits"
		},
		new HeroDeckRule
		{
			HeroName = "Atrocitus",
			AbilityName = "Atros",
			Text = "You may include any number of Aggression (Red) cards in your deck.",
			OffAspect = new OffAspectAllowance
			{
				Description = "Aggression cards",
				Covers = (CatalogCardDto c) => c.Aspect.Equals("Aggression", StringComparison.OrdinalIgnoreCase)
			}
		}
	};

	private static bool Trait(CatalogCardDto c, string trait)
	{
		return c.Traits.Any((string t) => t.Replace(".", "").Trim().Equals(trait.Replace(".", ""), StringComparison.OrdinalIgnoreCase));
	}

	private static bool IsType(CatalogCardDto c, string type)
	{
		return c.Type.Equals(type, StringComparison.OrdinalIgnoreCase);
	}

	private static List<string> AyalaTraitsOf(CatalogCardDto c)
	{
		return AyalaTraits.Where((string t) => Trait(c, t)).ToList();
	}

	public static HeroDeckRule? For(string? heroName)
	{
		if (!string.IsNullOrWhiteSpace(heroName))
		{
			return Rules.FirstOrDefault((HeroDeckRule r) => r.HeroName.Equals(heroName, StringComparison.OrdinalIgnoreCase));
		}
		return null;
	}

	public static int AspectCountFor(string? heroName)
	{
		return For(heroName)?.AspectCount ?? 1;
	}

	public static IReadOnlyList<string> EffectiveAspects(string? heroName, IEnumerable<string> chosen, IEnumerable<string>? deckIds = null)
	{
		HeroDeckRule? heroDeckRule = For(heroName);
		if (heroDeckRule != null && heroDeckRule.AllAspects)
		{
			return DeckRuleAspects.Standard;
		}
		if (deckIds != null && ShinobiPaths.HasLastRonin(deckIds))
		{
			return DeckRuleAspects.Standard;
		}
		return chosen.Where((string a) => !string.IsNullOrWhiteSpace(a)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
	}

	public static bool IsEligible(string? heroName, IReadOnlyList<string> aspects, CatalogCardDto card)
	{
		if (card.IsCampaignOnly)
		{
			return false;
		}
		if (card.Aspect.Equals("Basic", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (aspects.Any((string a) => card.Aspect.Equals(a, StringComparison.OrdinalIgnoreCase)))
		{
			return true;
		}
		if (card.Aspect.Equals("Shinobi", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (DualAspectCards.AllowedBySecondAspect(card.Id, aspects))
		{
			return true;
		}
		return (For(heroName)?.OffAspect)?.Covers(card) ?? false;
	}
}
