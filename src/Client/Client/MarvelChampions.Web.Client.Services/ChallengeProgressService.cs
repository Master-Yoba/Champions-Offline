using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class ChallengeProgressService : IDisposable
{
	private readonly IJSRuntime _jsRuntime;

	private readonly HttpClient _http;

	private readonly AuthenticationStateProvider _authState;

	private const string ProgressStorageKey = "mc_challenge_progress";

	private const string CurrentChallengeKey = "mc_current_challenge";

	private const string CurrentChallengesKey = "mc_current_challenges";

	private const int MaxChallengesInFlight = 10;

	private const string HeroProgressStorageKey = "mc_challenge_hero_progress";

	private Dictionary<string, ChallengeProgress>? _progressCache;

	public ChallengeProgressService(IJSRuntime jsRuntime, HttpClient http, AuthenticationStateProvider authState)
	{
		_jsRuntime = jsRuntime;
		_http = http;
		_authState = authState;
		_authState.AuthenticationStateChanged += OnAuthStateChanged;
	}

	public void Dispose()
	{
		_authState.AuthenticationStateChanged -= OnAuthStateChanged;
	}

	private void OnAuthStateChanged(Task<AuthenticationState> _)
	{
		_progressCache = null;
	}

	private async Task<bool> IsAuthenticatedAsync()
	{
		return (await _authState.GetAuthenticationStateAsync()).User?.Identity?.IsAuthenticated == true;
	}

	public async Task<ChallengeProgress> GetProgressAsync(string challengeId)
	{
		ChallengeProgress value;
		return (await LoadProgressAsync()).TryGetValue(challengeId, out value) ? value : new ChallengeProgress();
	}

	public async Task<Dictionary<string, List<ChallengeHeroProgress>>> GetHeroProgressAsync()
	{
		if (await IsAuthenticatedAsync())
		{
			try
			{
				Dictionary<string, List<ChallengeHeroProgress>> dictionary = await _http.GetFromJsonAsync<Dictionary<string, List<ChallengeHeroProgress>>>("api/challenge-progress/heroes");
				if (dictionary != null)
				{
					return dictionary;
				}
			}
			catch
			{
			}
		}
		return await LoadHeroProgressLocalAsync();
	}

	private async Task<Dictionary<string, List<ChallengeHeroProgress>>> LoadHeroProgressLocalAsync()
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { "mc_challenge_hero_progress" });
			if (string.IsNullOrWhiteSpace(text))
			{
				return new Dictionary<string, List<ChallengeHeroProgress>>();
			}
			return JsonSerializer.Deserialize<Dictionary<string, List<ChallengeHeroProgress>>>(text) ?? new Dictionary<string, List<ChallengeHeroProgress>>();
		}
		catch
		{
			return new Dictionary<string, List<ChallengeHeroProgress>>();
		}
	}

	private async Task RecordHeroWinLocalAsync(string challengeId, string heroName, int standardLevel, int expertLevel)
	{
		Dictionary<string, List<ChallengeHeroProgress>> dictionary = await LoadHeroProgressLocalAsync();
		if (!dictionary.TryGetValue(challengeId, out var value) || value == null)
		{
			value = (dictionary[challengeId] = new List<ChallengeHeroProgress>());
		}
		ChallengeHeroProgress challengeHeroProgress = value.FirstOrDefault((ChallengeHeroProgress h) => string.Equals(h.HeroName, heroName, StringComparison.OrdinalIgnoreCase));
		if (challengeHeroProgress == null)
		{
			challengeHeroProgress = new ChallengeHeroProgress
			{
				ChallengeId = challengeId,
				HeroName = heroName
			};
			value.Add(challengeHeroProgress);
		}
		if (expertLevel * 10 + standardLevel > challengeHeroProgress.BestExpert * 10 + challengeHeroProgress.BestStandard)
		{
			challengeHeroProgress.BestStandard = standardLevel;
			challengeHeroProgress.BestExpert = expertLevel;
		}
		try
		{
			await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "mc_challenge_hero_progress", JsonSerializer.Serialize(dictionary));
		}
		catch
		{
		}
	}

	public async Task<Dictionary<string, ChallengeProgress>> GetAllProgressAsync()
	{
		if (await IsAuthenticatedAsync())
		{
			_progressCache = null;
		}
		return await LoadProgressAsync();
	}

	public async Task StartChallengeAsync(string challengeId, string difficulty, string gameSessionId, int standardLevel = 1, int expertLevel = 0)
	{
		CurrentChallenge currentChallenge = new CurrentChallenge
		{
			ChallengeId = challengeId,
			Difficulty = difficulty,
			GameSessionId = gameSessionId,
			StartedAt = DateTime.UtcNow,
			StandardLevel = standardLevel,
			ExpertLevel = expertLevel
		};
		List<CurrentChallenge> list = await ReadInFlightAsync();
		list.RemoveAll((CurrentChallenge c) => string.Equals(c.GameSessionId, gameSessionId, StringComparison.Ordinal) || c.StartedAt < DateTime.UtcNow.AddDays(-3.0));
		list.Insert(0, currentChallenge);
		if (list.Count > 10)
		{
			list.RemoveRange(10, list.Count - 10);
		}
		await WriteInFlightAsync(list);
		if (await IsAuthenticatedAsync())
		{
			try
			{
				await _http.PostAsJsonAsync("api/challenge-progress/attach", new
				{
					ChallengeId = challengeId,
					GameSessionId = gameSessionId,
					StandardLevel = standardLevel,
					ExpertLevel = expertLevel
				});
			}
			catch
			{
			}
		}
		await MarkPlayedAsync(challengeId);
	}

	private async Task<List<CurrentChallenge>> ReadInFlightAsync()
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { "mc_current_challenges" });
			return string.IsNullOrEmpty(text) ? new List<CurrentChallenge>() : (JsonSerializer.Deserialize<List<CurrentChallenge>>(text) ?? new List<CurrentChallenge>());
		}
		catch
		{
			return new List<CurrentChallenge>();
		}
	}

	private async Task WriteInFlightAsync(List<CurrentChallenge> inFlight)
	{
		_ = 1;
		try
		{
			if (inFlight.Count == 0)
			{
				await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "mc_current_challenges");
			}
			else
			{
				await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "mc_current_challenges", JsonSerializer.Serialize(inFlight));
			}
		}
		catch
		{
		}
	}

	private async Task<CurrentChallenge?> ReadLegacyPointerAsync()
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { "mc_current_challenge" });
			return string.IsNullOrEmpty(text) ? null : JsonSerializer.Deserialize<CurrentChallenge>(text);
		}
		catch
		{
			return null;
		}
	}

	public async Task<CurrentChallenge?> GetCurrentChallengeAsync()
	{
		CurrentChallenge currentChallenge = (await ReadInFlightAsync()).FirstOrDefault();
		if (currentChallenge == null)
		{
			currentChallenge = await ReadLegacyPointerAsync();
		}
		return currentChallenge;
	}

	public async Task ClearCurrentChallengeAsync()
	{
		await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "mc_current_challenge");
		await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "mc_current_challenges");
	}

	public async Task MarkPlayedAsync(string challengeId)
	{
		if (await IsAuthenticatedAsync())
		{
			try
			{
				HttpResponseMessage httpResponseMessage = await _http.PostAsJsonAsync("api/challenge-progress/played", new
				{
					ChallengeId = challengeId
				});
				if (httpResponseMessage.IsSuccessStatusCode)
				{
					ChallengeProgress challengeProgress = await httpResponseMessage.Content.ReadFromJsonAsync<ChallengeProgress>();
					if (challengeProgress != null && _progressCache != null)
					{
						_progressCache[challengeId] = challengeProgress;
					}
					return;
				}
			}
			catch
			{
			}
		}
		Dictionary<string, ChallengeProgress> dictionary = await LoadProgressAsync();
		if (!dictionary.TryGetValue(challengeId, out var value) || value == null)
		{
			value = (dictionary[challengeId] = new ChallengeProgress());
		}
		if (_progressCache != null)
		{
			_progressCache[challengeId] = value;
		}
		value.Played = true;
		value.UpdatedAt = DateTime.UtcNow;
		await SaveProgressLocalAsync(dictionary);
	}

	public async Task MarkWonAsync(string challengeId, string difficulty, int standardLevel = 0, int expertLevel = 0, string? heroName = null, string? heroCardId = null, IReadOnlyList<(string HeroName, string? HeroCardId)>? otherHeroes = null)
	{
		bool isExpert = difficulty.Equals("Expert", StringComparison.OrdinalIgnoreCase);
		standardLevel = Math.Clamp((standardLevel <= 0) ? 1 : standardLevel, 1, 3);
		expertLevel = Math.Clamp((expertLevel > 0) ? expertLevel : (isExpert ? 1 : 0), 0, 2);
		if (await IsAuthenticatedAsync())
		{
			try
			{
				HttpResponseMessage httpResponseMessage = await _http.PostAsJsonAsync("api/challenge-progress/won", new
				{
					ChallengeId = challengeId,
					Difficulty = difficulty,
					StandardLevel = standardLevel,
					ExpertLevel = expertLevel,
					HeroName = heroName,
					HeroCardId = heroCardId,
					OtherHeroes = otherHeroes?.Select(((string HeroName, string HeroCardId) h) => new { h.HeroName, h.HeroCardId }).ToList()
				});
				if (httpResponseMessage.IsSuccessStatusCode)
				{
					ChallengeProgress challengeProgress = await httpResponseMessage.Content.ReadFromJsonAsync<ChallengeProgress>();
					if (challengeProgress != null && _progressCache != null)
					{
						_progressCache[challengeId] = challengeProgress;
					}
					return;
				}
			}
			catch
			{
			}
		}
		Dictionary<string, ChallengeProgress> dictionary = await LoadProgressAsync();
		if (!dictionary.TryGetValue(challengeId, out var value) || value == null)
		{
			value = (dictionary[challengeId] = new ChallengeProgress());
		}
		if (_progressCache != null)
		{
			_progressCache[challengeId] = value;
		}
		value.Played = true;
		value.UpdatedAt = DateTime.UtcNow;
		if (isExpert)
		{
			value.WonExpert = true;
			value.WonStandard = true;
		}
		else
		{
			value.WonStandard = true;
		}
		if (expertLevel * 10 + standardLevel > value.BestRank)
		{
			value.BestStandard = standardLevel;
			value.BestExpert = expertLevel;
		}
		await SaveProgressLocalAsync(dictionary);
		if (!string.IsNullOrWhiteSpace(heroName))
		{
			await RecordHeroWinLocalAsync(challengeId, heroName.Trim(), standardLevel, expertLevel);
		}
	}

	public async Task CompleteCurrentChallengeAsync(bool isVictory, string? gameSessionId = null, string? heroName = null, string? heroCardId = null, IReadOnlyList<(string HeroName, string? HeroCardId)>? otherHeroes = null)
	{
		List<CurrentChallenge> list = await ReadInFlightAsync();
		CurrentChallenge mine = (string.IsNullOrEmpty(gameSessionId) ? list.FirstOrDefault() : list.FirstOrDefault((CurrentChallenge c) => string.Equals(c.GameSessionId, gameSessionId, StringComparison.Ordinal)));
		if (mine != null)
		{
			list.Remove(mine);
			await WriteInFlightAsync(list);
			if (isVictory)
			{
				await MarkWonAsync(mine.ChallengeId, mine.Difficulty, mine.StandardLevel, mine.ExpertLevel, heroName, heroCardId, otherHeroes);
			}
			else
			{
				await MarkPlayedAsync(mine.ChallengeId);
			}
			return;
		}
		CurrentChallenge currentChallenge = await ReadLegacyPointerAsync();
		if (currentChallenge != null && (string.IsNullOrEmpty(gameSessionId) || string.IsNullOrEmpty(currentChallenge.GameSessionId) || string.Equals(currentChallenge.GameSessionId, gameSessionId, StringComparison.Ordinal) || !(currentChallenge.GameSessionId != currentChallenge.ChallengeId)))
		{
			if (!isVictory)
			{
				await MarkPlayedAsync(currentChallenge.ChallengeId);
			}
			else
			{
				await MarkWonAsync(currentChallenge.ChallengeId, currentChallenge.Difficulty, currentChallenge.StandardLevel, currentChallenge.ExpertLevel, heroName, heroCardId, otherHeroes);
			}
			await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "mc_current_challenge");
		}
	}

	public async Task ResetAllProgressAsync()
	{
		_progressCache = null;
		if (await IsAuthenticatedAsync())
		{
			try
			{
				await _http.DeleteAsync("api/challenge-progress");
			}
			catch
			{
			}
		}
		await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "mc_challenge_progress");
		await ClearCurrentChallengeAsync();
	}

	private async Task<Dictionary<string, ChallengeProgress>> ReadLocalAsync()
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { "mc_challenge_progress" });
			if (string.IsNullOrEmpty(text))
			{
				return new Dictionary<string, ChallengeProgress>();
			}
			Dictionary<string, ChallengeProgress> dictionary = JsonSerializer.Deserialize<Dictionary<string, ChallengeProgress>>(text) ?? new Dictionary<string, ChallengeProgress>();
			foreach (string item in dictionary.Keys.Where((string k) => k.EndsWith("-mutagen-formula-2")).ToList())
			{
				ChallengeProgress value = dictionary[item];
				dictionary.Remove(item);
				Dictionary<string, ChallengeProgress> dictionary2 = new Dictionary<string, ChallengeProgress>();
				string text2 = item;
				string key = text2.Substring(0, text2.Length - 2);
				dictionary2[key] = value;
				MergeLocal(dictionary, dictionary2);
			}
			return dictionary;
		}
		catch
		{
			return new Dictionary<string, ChallengeProgress>();
		}
	}

	private static Dictionary<string, ChallengeProgress> MergeLocal(Dictionary<string, ChallengeProgress> server, Dictionary<string, ChallengeProgress> local)
	{
		foreach (var (key, challengeProgress2) in local)
		{
			if (challengeProgress2 == null)
			{
				continue;
			}
			if (!server.TryGetValue(key, out ChallengeProgress value) || value == null)
			{
				server[key] = challengeProgress2;
				continue;
			}
			value.Played |= challengeProgress2.Played;
			value.WonStandard |= challengeProgress2.WonStandard;
			value.WonExpert |= challengeProgress2.WonExpert;
			if (challengeProgress2.BestRank > value.BestRank)
			{
				value.BestStandard = challengeProgress2.BestStandard;
				value.BestExpert = challengeProgress2.BestExpert;
			}
		}
		return server;
	}

	private async Task<Dictionary<string, ChallengeProgress>> LoadProgressAsync()
	{
		if (_progressCache != null)
		{
			return _progressCache;
		}
		if (await IsAuthenticatedAsync())
		{
			try
			{
				Dictionary<string, ChallengeProgress> server = (await _http.GetFromJsonAsync<Dictionary<string, ChallengeProgress>>("api/challenge-progress")) ?? new Dictionary<string, ChallengeProgress>();
				_progressCache = MergeLocal(server, await ReadLocalAsync());
				return _progressCache;
			}
			catch
			{
				return await ReadLocalAsync();
			}
		}
		try
		{
			_progressCache = await ReadLocalAsync();
			return _progressCache;
		}
		catch
		{
			_progressCache = new Dictionary<string, ChallengeProgress>();
			return _progressCache;
		}
	}

	private async Task SaveProgressLocalAsync(Dictionary<string, ChallengeProgress> progress)
	{
		_progressCache = progress;
		string text = JsonSerializer.Serialize(progress);
		await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "mc_challenge_progress", text);
	}
}
