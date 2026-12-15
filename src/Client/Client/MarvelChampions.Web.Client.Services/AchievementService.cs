using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class AchievementService : IDisposable
{
	private readonly IJSRuntime _jsRuntime;

	private readonly IToastService _toastService;

	private readonly HttpClient _httpClient;

	private readonly AuthenticationStateProvider _authState;

	private List<Achievement> _achievements = new List<Achievement>();

	private Dictionary<string, AchievementProgress> _progress = new Dictionary<string, AchievementProgress>();

	private List<Achievement> _recentUnlocks = new List<Achievement>();

	private bool _isInitialized;

	public int TotalPoints => GetUnlockedAchievements().Sum((Achievement a) => a.Points);

	public int TotalAchievements => _achievements.Count;

	public int UnlockedCount => GetUnlockedAchievements().Count;

	public float CompletionPercentage
	{
		get
		{
			if (TotalAchievements <= 0)
			{
				return 0f;
			}
			return (float)UnlockedCount / (float)TotalAchievements * 100f;
		}
	}

	public event Action? OnAchievementUnlocked;

	public event Action? OnProgressUpdated;

	public event Action? OnAchievementsLoaded;

	public AchievementService(IJSRuntime jsRuntime, IToastService toastService, HttpClient httpClient, AuthenticationStateProvider authState)
	{
		_jsRuntime = jsRuntime;
		_toastService = toastService;
		_httpClient = httpClient;
		_authState = authState;
		_authState.AuthenticationStateChanged += OnAuthStateChanged;
		InitializeAchievements();
	}

	public void Dispose()
	{
		_authState.AuthenticationStateChanged -= OnAuthStateChanged;
	}

	private void OnAuthStateChanged(Task<AuthenticationState> _)
	{
		_progress = new Dictionary<string, AchievementProgress>();
		_isInitialized = false;
	}

	private async Task<bool> IsAuthenticatedAsync()
	{
		return (await _authState.GetAuthenticationStateAsync()).User?.Identity?.IsAuthenticated == true;
	}

	public List<Achievement> GetAllAchievements()
	{
		return _achievements.ToList();
	}

	public List<Achievement> GetUnlockedAchievements()
	{
		return _achievements.Where((Achievement a) => IsUnlocked(a.Id)).ToList();
	}

	public List<Achievement> GetLockedAchievements()
	{
		return _achievements.Where((Achievement a) => !IsUnlocked(a.Id)).ToList();
	}

	public List<Achievement> GetRecentUnlocks()
	{
		return _recentUnlocks.ToList();
	}

	private void InitializeAchievements()
	{
		_achievements = new List<Achievement>
		{
			new Achievement
			{
				Id = "first_victory",
				Name = "First Victory",
				Description = "Win your first game",
				Icon = "\ud83c\udfc6",
				Points = 10,
				Category = AchievementCategory.Victory,
				Tier = AchievementTier.Bronze
			},
			new Achievement
			{
				Id = "flawless_victory",
				Name = "Flawless Victory",
				Description = "Win a game without any hero being defeated",
				Icon = "\ud83d\udc8e",
				Points = 50,
				Category = AchievementCategory.Victory,
				Tier = AchievementTier.Gold
			},
			new Achievement
			{
				Id = "speed_demon",
				Name = "Speed Demon",
				Description = "Win a game in 5 turns or less",
				Icon = "⚡",
				Points = 30,
				Category = AchievementCategory.Victory,
				Tier = AchievementTier.Silver
			},
			new Achievement
			{
				Id = "underdog",
				Name = "Underdog",
				Description = "Win a game with all heroes at 5 or less health",
				Icon = "\ud83c\udfaf",
				Points = 40,
				Category = AchievementCategory.Victory,
				Tier = AchievementTier.Silver
			},
			new Achievement
			{
				Id = "hero_collector",
				Name = "Hero Collector",
				Description = "Play as 10 different heroes",
				Icon = "\ud83e\uddb8",
				Points = 20,
				Category = AchievementCategory.Hero,
				Tier = AchievementTier.Bronze,
				ProgressMax = 10
			},
			new Achievement
			{
				Id = "aspect_master",
				Name = "Aspect Master",
				Description = "Win at least once with each aspect",
				Icon = "\ud83c\udf1f",
				Points = 30,
				Category = AchievementCategory.Hero,
				Tier = AchievementTier.Silver,
				ProgressMax = 4
			},
			new Achievement
			{
				Id = "avengers_assemble",
				Name = "Avengers Assemble",
				Description = "Win a 4-player game with Iron Man, Captain America, Thor, and Hulk",
				Icon = "\ud83d\udee1\ufe0f",
				Points = 25,
				Category = AchievementCategory.Hero,
				Tier = AchievementTier.Silver
			},
			new Achievement
			{
				Id = "villain_slayer",
				Name = "Villain Slayer",
				Description = "Defeat 5 different villains",
				Icon = "⚔\ufe0f",
				Points = 25,
				Category = AchievementCategory.Villain,
				Tier = AchievementTier.Bronze,
				ProgressMax = 5
			},
			new Achievement
			{
				Id = "expert_challenger",
				Name = "Expert Challenger",
				Description = "Win a game on Expert difficulty",
				Icon = "\ud83d\udc80",
				Points = 40,
				Category = AchievementCategory.Villain,
				Tier = AchievementTier.Gold
			},
			new Achievement
			{
				Id = "module_master",
				Name = "Module Master",
				Description = "Win a game with 3 or more modular sets",
				Icon = "\ud83d\udce6",
				Points = 20,
				Category = AchievementCategory.Villain,
				Tier = AchievementTier.Bronze
			},
			new Achievement
			{
				Id = "damage_dealer",
				Name = "Damage Dealer",
				Description = "Deal 20 or more damage in a single turn",
				Icon = "\ud83d\udca5",
				Points = 15,
				Category = AchievementCategory.Combat,
				Tier = AchievementTier.Bronze
			},
			new Achievement
			{
				Id = "tank",
				Name = "Tank",
				Description = "Block 15 or more damage in a single game",
				Icon = "\ud83d\udee1\ufe0f",
				Points = 15,
				Category = AchievementCategory.Combat,
				Tier = AchievementTier.Bronze,
				ProgressMax = 15
			},
			new Achievement
			{
				Id = "thwart_master",
				Name = "Thwart Master",
				Description = "Remove 30 threat in a single game",
				Icon = "\ud83c\udfad",
				Points = 20,
				Category = AchievementCategory.Combat,
				Tier = AchievementTier.Bronze,
				ProgressMax = 30
			},
			new Achievement
			{
				Id = "team_player",
				Name = "Team Player",
				Description = "Complete 10 multiplayer games",
				Icon = "\ud83d\udc65",
				Points = 15,
				Category = AchievementCategory.Social,
				Tier = AchievementTier.Bronze,
				ProgressMax = 10
			},
			new Achievement
			{
				Id = "helpful_hero",
				Name = "Helpful Hero",
				Description = "Use 20 cards to help other players",
				Icon = "\ud83e\udd1d",
				Points = 20,
				Category = AchievementCategory.Social,
				Tier = AchievementTier.Bronze,
				ProgressMax = 20
			},
			new Achievement
			{
				Id = "perfectionist",
				Name = "Perfectionist",
				Description = "Win a game without taking any damage",
				Icon = "✨",
				Points = 100,
				Category = AchievementCategory.Special,
				Tier = AchievementTier.Legendary,
				IsSecret = true
			},
			new Achievement
			{
				Id = "comeback_kid",
				Name = "Comeback Kid",
				Description = "Win a game after being reduced to 1 health",
				Icon = "\ud83d\udd25",
				Points = 30,
				Category = AchievementCategory.Special,
				Tier = AchievementTier.Silver
			},
			new Achievement
			{
				Id = "marathon_runner",
				Name = "Marathon Runner",
				Description = "Play a game lasting more than 20 turns and win",
				Icon = "\ud83c\udfc3",
				Points = 25,
				Category = AchievementCategory.Special,
				Tier = AchievementTier.Bronze
			}
		};
	}

	public async Task InitializeAsync()
	{
		if (!_isInitialized)
		{
			if (!(await IsAuthenticatedAsync()))
			{
				await LoadProgressFromStorage();
			}
			else
			{
				await SyncWithServer();
			}
			_isInitialized = true;
			OnAchievementsLoaded?.Invoke();
		}
	}

	private async Task LoadProgressFromStorage()
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { "achievementProgress" });
			if (!string.IsNullOrEmpty(text))
			{
				_progress = JsonSerializer.Deserialize<Dictionary<string, AchievementProgress>>(text) ?? new Dictionary<string, AchievementProgress>();
			}
		}
		catch
		{
			_progress = new Dictionary<string, AchievementProgress>();
		}
	}

	private async Task SaveProgressToStorage()
	{
		try
		{
			string text = JsonSerializer.Serialize(_progress);
			await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "achievementProgress", text);
		}
		catch
		{
		}
	}

	private async Task SyncWithServer()
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.GetAsync("api/achievements/progress");
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				_progress = (await httpResponseMessage.Content.ReadFromJsonAsync<Dictionary<string, AchievementProgress>>()) ?? new Dictionary<string, AchievementProgress>();
			}
		}
		catch
		{
		}
	}

	public bool IsUnlocked(string achievementId)
	{
		if (_progress.ContainsKey(achievementId))
		{
			return _progress[achievementId].IsUnlocked;
		}
		return false;
	}

	public AchievementProgress GetProgress(string achievementId)
	{
		if (!_progress.ContainsKey(achievementId))
		{
			return new AchievementProgress
			{
				AchievementId = achievementId
			};
		}
		return _progress[achievementId];
	}

	public async Task UpdateProgress(string achievementId, int progress = 1, bool increment = true)
	{
		Achievement achievement = _achievements.FirstOrDefault((Achievement a) => a.Id == achievementId);
		if (achievement == null)
		{
			return;
		}
		if (!_progress.ContainsKey(achievementId))
		{
			_progress[achievementId] = new AchievementProgress
			{
				AchievementId = achievementId,
				CurrentProgress = 0,
				IsUnlocked = false
			};
		}
		AchievementProgress achievementProgress = _progress[achievementId];
		if (achievementProgress.IsUnlocked)
		{
			return;
		}
		if (increment)
		{
			achievementProgress.CurrentProgress += progress;
		}
		else
		{
			achievementProgress.CurrentProgress = progress;
		}
		if (achievement.ProgressMax <= 0)
		{
			return;
		}
		if (achievementProgress.CurrentProgress >= achievement.ProgressMax)
		{
			await UnlockAchievement(achievementId);
			return;
		}
		OnProgressUpdated?.Invoke();
		if (await IsAuthenticatedAsync())
		{
			try
			{
				await _httpClient.PostAsJsonAsync("api/achievements/progress", new
				{
					AchievementId = achievementId,
					Amount = progress,
					Increment = increment
				});
				return;
			}
			catch
			{
				return;
			}
		}
		await SaveProgressToStorage();
	}

	public async Task UnlockAchievement(string achievementId)
	{
		Achievement achievement = _achievements.FirstOrDefault((Achievement a) => a.Id == achievementId);
		if (achievement == null)
		{
			return;
		}
		if (!_progress.ContainsKey(achievementId))
		{
			_progress[achievementId] = new AchievementProgress
			{
				AchievementId = achievementId
			};
		}
		AchievementProgress achievementProgress = _progress[achievementId];
		if (!achievementProgress.IsUnlocked)
		{
			achievementProgress.IsUnlocked = true;
			achievementProgress.UnlockedAt = DateTime.UtcNow;
			achievementProgress.CurrentProgress = ((achievement.ProgressMax <= 0) ? 1 : achievement.ProgressMax);
			_recentUnlocks.Add(achievement);
			if (_recentUnlocks.Count > 10)
			{
				_recentUnlocks.RemoveAt(0);
			}
			ShowUnlockNotification(achievement);
			if (!(await IsAuthenticatedAsync()))
			{
				await SaveProgressToStorage();
			}
			else
			{
				await ReportUnlockToServer(achievementId);
			}
			OnAchievementUnlocked?.Invoke();
		}
	}

	private void ShowUnlockNotification(Achievement achievement)
	{
		string message = $"{achievement.Icon} {achievement.Name} - {achievement.Points} points";
		_toastService.ShowSuccess(message, "Achievement Unlocked!");
		_jsRuntime.InvokeVoidAsync("playAchievementSound");
	}

	private async Task ReportUnlockToServer(string achievementId)
	{
		try
		{
			await _httpClient.PostAsJsonAsync("api/achievements/unlock", new
			{
				AchievementId = achievementId
			});
		}
		catch
		{
		}
	}

	public void ProcessGameEnd(GameStateSnapshot gameState)
	{
		if (gameState != null)
		{
			ProcessVictoryAchievements(gameState);
			ProcessCombatAchievements(gameState);
			ProcessSpecialAchievements(gameState);
		}
	}

	private async Task ProcessVictoryAchievements(GameStateSnapshot gameState)
	{
		if (!gameState.GameOver || !GameStateSnapshot.IsVictoryResult(gameState.Result))
		{
			return;
		}
		if (!IsUnlocked("first_victory"))
		{
			await UnlockAchievement("first_victory");
		}
		if (gameState.TurnNumber <= 5)
		{
			await UnlockAchievement("speed_demon");
		}
		if (gameState.TurnNumber >= 20)
		{
			await UnlockAchievement("marathon_runner");
		}
		bool flag = true;
		foreach (PlayerStateDto value in gameState.Players.Values)
		{
			if (value.Health == 0)
			{
				flag = false;
				break;
			}
		}
		if (flag)
		{
			await UnlockAchievement("flawless_victory");
		}
	}

	private async Task ProcessCombatAchievements(GameStateSnapshot gameState)
	{
		_ = gameState.GameStats;
	}

	private async Task ProcessSpecialAchievements(GameStateSnapshot gameState)
	{
	}

	public List<Achievement> GetAchievementsByCategory(AchievementCategory category)
	{
		return _achievements.Where((Achievement a) => a.Category == category).ToList();
	}

	public List<Achievement> GetAchievementsByTier(AchievementTier tier)
	{
		return _achievements.Where((Achievement a) => a.Tier == tier).ToList();
	}

	public Achievement? GetNextUnlockableAchievement()
	{
		return (from a in _achievements
			where !IsUnlocked(a.Id)
			orderby (a.ProgressMax <= 0) ? 0f : ((float)GetProgress(a.Id).CurrentProgress / (float)a.ProgressMax), a.Points
			select a).FirstOrDefault();
	}
}
