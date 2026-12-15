using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Client.Services;

public class DemoScenarioService
{
	public List<DemoScenario> GetDemoScenarios()
	{
		List<DemoScenario> list = new List<DemoScenario>();
		list.Add(new DemoScenario
		{
			Id = "beginner-friendly",
			Name = "\ud83c\udfaf Beginner Friendly",
			Description = "Spider-Man vs Rhino - Perfect for learning the game mechanics",
			Heroes = new HeroSetup[1]
			{
				new HeroSetup
				{
					HeroId = "spider-man",
					Aspect = "aggression",
					DeckId = 5
				}
			},
			VillainId = "rhino",
			Difficulty = "standard",
			Modules = new string[0],
			EstimatedTime = "15-20 minutes",
			DifficultyRating = 1,
			RecommendedFor = "First-time players"
		});
		list.Add(new DemoScenario
		{
			Id = "classic-matchup",
			Name = "⚔\ufe0f Classic Matchup",
			Description = "Iron Man vs Ultron - Iconic hero vs villain battle",
			Heroes = new HeroSetup[1]
			{
				new HeroSetup
				{
					HeroId = "iron-man",
					Aspect = "leadership",
					DeckId = 1
				}
			},
			VillainId = "ultron",
			Difficulty = "standard",
			Modules = new string[1] { "under-attack" },
			EstimatedTime = "20-25 minutes",
			DifficultyRating = 2,
			RecommendedFor = "Players familiar with basics"
		});
		list.Add(new DemoScenario
		{
			Id = "team-up",
			Name = "\ud83d\udc65 Team-Up Battle",
			Description = "Captain Marvel & Black Panther vs Klaw - Cooperative gameplay showcase",
			Heroes = new HeroSetup[2]
			{
				new HeroSetup
				{
					HeroId = "captain-marvel",
					Aspect = "aggression",
					DeckId = 10
				},
				new HeroSetup
				{
					HeroId = "black-panther",
					Aspect = "protection",
					DeckId = 7
				}
			},
			VillainId = "klaw",
			Difficulty = "standard",
			Modules = new string[1] { "masters-of-evil" },
			EstimatedTime = "30-35 minutes",
			DifficultyRating = 2,
			RecommendedFor = "Multiplayer demonstration"
		});
		list.Add(new DemoScenario
		{
			Id = "advanced-challenge",
			Name = "\ud83d\udc80 Advanced Challenge",
			Description = "She-Hulk vs Green Goblin - High difficulty for experienced players",
			Heroes = new HeroSetup[1]
			{
				new HeroSetup
				{
					HeroId = "she-hulk",
					Aspect = "justice",
					DeckId = 3
				}
			},
			VillainId = "green-goblin-mutagen-formula",
			Difficulty = "expert",
			Modules = new string[2] { "legions-of-hydra", "the-doomsday-chair" },
			EstimatedTime = "25-30 minutes",
			DifficultyRating = 4,
			RecommendedFor = "Experienced players"
		});
		list.Add(new DemoScenario
		{
			Id = "quick-demo",
			Name = "⚡ Quick Demo",
			Description = "Captain America vs Rhino - Fast-paced action demo",
			Heroes = new HeroSetup[1]
			{
				new HeroSetup
				{
					HeroId = "captain-america",
					Aspect = "leadership",
					DeckId = 6
				}
			},
			VillainId = "rhino",
			Difficulty = "standard",
			Modules = new string[0],
			EstimatedTime = "10-15 minutes",
			DifficultyRating = 1,
			RecommendedFor = "Quick demonstrations"
		});
		list.Add(new DemoScenario
		{
			Id = "thematic-battle",
			Name = "\ud83d\udd78\ufe0f Thematic Battle",
			Description = "Spider-Man & Ghost-Spider vs Green Goblin - Spider-verse showdown",
			Heroes = new HeroSetup[2]
			{
				new HeroSetup
				{
					HeroId = "spider-man",
					Aspect = "justice",
					DeckId = 5
				},
				new HeroSetup
				{
					HeroId = "ghost-spider",
					Aspect = "protection",
					DeckId = 29
				}
			},
			VillainId = "green-goblin-risky-business",
			Difficulty = "standard",
			Modules = new string[1] { "running-interference" },
			EstimatedTime = "25-30 minutes",
			DifficultyRating = 3,
			RecommendedFor = "Thematic gameplay showcase"
		});
		list.Add(new DemoScenario
		{
			Id = "ffg-feature-showcase",
			Name = "\ud83c\udf1f FFG Feature Showcase",
			Description = "Demonstrates all digital platform features in one game",
			Heroes = new HeroSetup[1]
			{
				new HeroSetup
				{
					HeroId = "captain-america",
					Aspect = "leadership",
					DeckId = 2
				}
			},
			VillainId = "ultron",
			Difficulty = "standard",
			Modules = new string[1] { "under-attack" },
			EstimatedTime = "20 minutes",
			DifficultyRating = 2,
			RecommendedFor = "FFG Complete Feature Demo",
			Features = new string[5] { "AI Opponent", "Achievements", "Replay", "Spectator", "Social" }
		});
		list.Add(new DemoScenario
		{
			Id = "ffg-tournament-sim",
			Name = "\ud83c\udfc6 FFG Tournament Mode",
			Description = "Simulated tournament match with competitive features",
			Heroes = new HeroSetup[1]
			{
				new HeroSetup
				{
					HeroId = "doctor-strange",
					Aspect = "protection",
					DeckId = 13
				}
			},
			VillainId = "klaw",
			Difficulty = "expert",
			Modules = new string[1] { "masters-of-evil" },
			EstimatedTime = "25 minutes",
			DifficultyRating = 4,
			RecommendedFor = "FFG Tournament System Demo",
			Features = new string[4] { "Tournament Brackets", "Leaderboards", "Statistics", "Deck Sharing" }
		});
		list.Add(new DemoScenario
		{
			Id = "ffg-multiplayer-demo",
			Name = "\ud83d\udc65 FFG Multiplayer Experience",
			Description = "4-player cooperative showcase with full social features",
			Heroes = new HeroSetup[4]
			{
				new HeroSetup
				{
					HeroId = "iron-man",
					Aspect = "aggression",
					DeckId = 1
				},
				new HeroSetup
				{
					HeroId = "captain-marvel",
					Aspect = "justice",
					DeckId = 10
				},
				new HeroSetup
				{
					HeroId = "black-panther",
					Aspect = "protection",
					DeckId = 7
				},
				new HeroSetup
				{
					HeroId = "spider-man",
					Aspect = "leadership",
					DeckId = 5
				}
			},
			VillainId = "ultron",
			Difficulty = "standard",
			Modules = new string[2] { "legions-of-hydra", "under-attack" },
			EstimatedTime = "40 minutes",
			DifficultyRating = 3,
			RecommendedFor = "FFG Multiplayer Demo",
			Features = new string[4] { "4-Player Co-op", "Voice Chat", "Friend System", "Spectator Mode" }
		});
		list.Add(new DemoScenario
		{
			Id = "ffg-quick-start",
			Name = "⚡ FFG Quick Start",
			Description = "5-minute demo showcasing onboarding and ease of play",
			Heroes = new HeroSetup[1]
			{
				new HeroSetup
				{
					HeroId = "spider-man",
					Aspect = "aggression",
					DeckId = 5
				}
			},
			VillainId = "rhino",
			Difficulty = "standard",
			Modules = new string[0],
			EstimatedTime = "5 minutes",
			DifficultyRating = 1,
			RecommendedFor = "FFG Quick Presentation",
			Features = new string[4] { "Onboarding", "Tutorial", "Quick Play", "Mobile Ready" }
		});
		list.Add(new DemoScenario
		{
			Id = "ffg-ai-showcase",
			Name = "\ud83e\udd16 FFG AI Opponent Demo",
			Description = "Solo play with advanced AI personalities",
			Heroes = new HeroSetup[1]
			{
				new HeroSetup
				{
					HeroId = "iron-man",
					Aspect = "leadership",
					DeckId = 1
				}
			},
			VillainId = "klaw",
			Difficulty = "standard",
			Modules = new string[1] { "under-attack" },
			EstimatedTime = "20 minutes",
			DifficultyRating = 2,
			RecommendedFor = "FFG AI System Demo",
			Features = new string[4] { "5 AI Personalities", "Difficulty Settings", "AI Chat", "Smart Decisions" }
		});
		return list;
	}

	public DemoScenario? GetScenarioById(string id)
	{
		return GetDemoScenarios().FirstOrDefault((DemoScenario s) => s.Id == id);
	}

	public DemoScenario GetRandomScenario()
	{
		List<DemoScenario> demoScenarios = GetDemoScenarios();
		Random random = new Random();
		return demoScenarios[random.Next(demoScenarios.Count)];
	}

	public List<DemoScenario> GetScenariosForPlayerCount(int playerCount)
	{
		return (from s in GetDemoScenarios()
			where s.Heroes.Length == playerCount
			select s).ToList();
	}

	public List<DemoScenario> GetScenariosByDifficulty(int maxDifficulty)
	{
		return (from s in GetDemoScenarios()
			where s.DifficultyRating <= maxDifficulty
			orderby s.DifficultyRating
			select s).ToList();
	}
}
