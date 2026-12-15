using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class DailyChallengeService : IDisposable
{
	private readonly IJSRuntime _jsRuntime;

	private readonly HttpClient _http;

	private readonly AuthenticationStateProvider _authState;

	private const string DailyHistoryKey = "mc_daily_history";

	private const string WeeklyHistoryKey = "mc_weekly_history";

	private const string DataPath = "data/vt-challenges.json";

	private static readonly string VersionedDataPath = $"{"data/vt-challenges.json"}?v={typeof(DailyChallengeService).Assembly.ManifestModule.ModuleVersionId:N}";

	private const int WeeklyMinDifficulty = 2;

	private VTChallengePool? _pool;

	private Dictionary<string, string>? _dailyHistoryCache;

	private Dictionary<string, string>? _weeklyHistoryCache;

	public DailyChallengeService(IJSRuntime jsRuntime, HttpClient http, AuthenticationStateProvider authState)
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
		_dailyHistoryCache = null;
		_weeklyHistoryCache = null;
	}

	private async Task<bool> IsAuthenticatedAsync()
	{
		return (await _authState.GetAuthenticationStateAsync()).User?.Identity?.IsAuthenticated == true;
	}

	public async Task<VTChallengePool> GetPoolAsync()
	{
		if (_pool != null)
		{
			return _pool;
		}
		try
		{
			_pool = (await _http.GetFromJsonAsync<VTChallengePool>(VersionedDataPath)) ?? new VTChallengePool();
			NormalizeRequiredModules(_pool);
		}
		catch
		{
			_pool = new VTChallengePool();
		}
		return _pool;
	}

	private static void NormalizeRequiredModules(VTChallengePool pool)
	{
		foreach (VTChallenge challenge in pool.Challenges)
		{
			SimpleVillain villain = OfficialCatalog.Villains.FirstOrDefault((SimpleVillain v) => v.Id == challenge.VillainId);
			if (villain == null)
			{
				continue;
			}
			List<string> list = villain.DefaultModules.Concat(villain.SetAsideModules).ToList();
			for (int num = list.Count - 1; num >= 0; num--)
			{
				string moduleId = list[num];
				if (!challenge.ModuleIds.Contains(moduleId))
				{
					challenge.ModuleIds.Insert(0, moduleId);
					string item = OfficialCatalog.Modules.FirstOrDefault((SimpleModule m) => m.Id == moduleId)?.Name ?? moduleId;
					if (!challenge.Modules.Contains(item))
					{
						challenge.Modules.Insert(0, item);
					}
				}
			}
			int num2 = villain.RequiredModuleChoices(1);
			if (num2 <= 0 || villain.ModuleChoicePool.Count <= 0)
			{
				continue;
			}
			int num3 = challenge.ModuleIds.Count((string m) => villain.ModuleChoicePool.Contains(m));
			if (num3 >= num2)
			{
				continue;
			}
			int num4 = 17;
			string text = challenge.Id ?? "";
			foreach (char c in text)
			{
				num4 = num4 * 31 + c;
			}
			List<string> list2 = villain.ModuleChoicePool.Where((string m) => !challenge.ModuleIds.Contains(m)).ToList();
			for (; num3 < num2; num3++)
			{
				if (list2.Count <= 0)
				{
					break;
				}
				num4 = num4 * 1103515245 + 12345;
				string pick = list2[Math.Abs(num4 % list2.Count)];
				list2.Remove(pick);
				challenge.ModuleIds.Add(pick);
				string item2 = OfficialCatalog.Modules.FirstOrDefault((SimpleModule m) => m.Id == pick)?.Name ?? pick;
				if (!challenge.Modules.Contains(item2))
				{
					challenge.Modules.Add(item2);
				}
			}
		}
	}

	public async Task<VTChallenge?> GetTodaysChallengeAsync(DateOnly? date = null)
	{
		VTChallengePool vTChallengePool = await GetPoolAsync();
		if (vTChallengePool.Challenges.Count == 0)
		{
			return null;
		}
		DateOnly d = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
		List<VTChallenge> list = vTChallengePool.Challenges.Where((VTChallenge c) => c.IsAvailableOn(d) && !c.IsCustomContent).ToList();
		if (list.Count == 0)
		{
			list = vTChallengePool.Challenges;
		}
		int index = new Random(d.Year * 10000 + d.Month * 100 + d.Day).Next(list.Count);
		return list[index];
	}

	public string GetDailyChallengeId(DateOnly date)
	{
		return $"daily-{date:yyyy-MM-dd}";
	}

	public async Task RecordDailyAssignmentAsync(DateOnly date, string vtChallengeId)
	{
		string dateKey = date.ToString("yyyy-MM-dd");
		if (await IsAuthenticatedAsync())
		{
			try
			{
				await _http.PostAsJsonAsync("api/challenge-assignments/daily", new
				{
					DateKey = dateKey,
					VtChallengeId = vtChallengeId
				});
				if (_dailyHistoryCache != null)
				{
					_dailyHistoryCache[dateKey] = vtChallengeId;
				}
				return;
			}
			catch
			{
			}
		}
		try
		{
			Dictionary<string, string> history = await ReadLocalHistoryAsync("mc_daily_history");
			history[dateKey] = vtChallengeId;
			await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "mc_daily_history", JsonSerializer.Serialize(history));
			_dailyHistoryCache = history;
		}
		catch
		{
		}
	}

	public async Task<Dictionary<string, string>> GetDailyHistoryAsync()
	{
		if (_dailyHistoryCache != null)
		{
			return _dailyHistoryCache;
		}
		if (await IsAuthenticatedAsync())
		{
			try
			{
				_dailyHistoryCache = (await _http.GetFromJsonAsync<Dictionary<string, string>>("api/challenge-assignments/daily")) ?? new Dictionary<string, string>();
				return _dailyHistoryCache;
			}
			catch
			{
				_dailyHistoryCache = new Dictionary<string, string>();
				return _dailyHistoryCache;
			}
		}
		_dailyHistoryCache = await ReadLocalHistoryAsync("mc_daily_history");
		return _dailyHistoryCache;
	}

	private async Task<Dictionary<string, string>> ReadLocalHistoryAsync(string key)
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { key });
			if (string.IsNullOrEmpty(text))
			{
				return new Dictionary<string, string>();
			}
			return JsonSerializer.Deserialize<Dictionary<string, string>>(text) ?? new Dictionary<string, string>();
		}
		catch
		{
			return new Dictionary<string, string>();
		}
	}

	public async Task<HashSet<string>> GetBeatenVtChallengesAsync(Dictionary<string, ChallengeProgress> progress)
	{
		HashSet<string> beaten = new HashSet<string>();
		string value;
		string key;
		foreach (KeyValuePair<string, string> item3 in await GetDailyHistoryAsync())
		{
			item3.Deconstruct(out value, out key);
			string text = value;
			string item = key;
			string key2 = "daily-" + text;
			if (progress.TryGetValue(key2, out ChallengeProgress value2) && value2.WonStandard)
			{
				beaten.Add(item);
			}
		}
		foreach (KeyValuePair<string, string> item4 in await GetWeeklyHistoryAsync())
		{
			item4.Deconstruct(out key, out value);
			string text2 = key;
			string item2 = value;
			string key3 = "weekly-" + text2;
			if (progress.TryGetValue(key3, out ChallengeProgress value3) && value3.WonStandard)
			{
				beaten.Add(item2);
			}
		}
		foreach (KeyValuePair<string, ChallengeProgress> item5 in progress)
		{
			item5.Deconstruct(out value, out var value4);
			string text3 = value;
			ChallengeProgress challengeProgress = value4;
			if (text3.StartsWith("vt-") && challengeProgress.WonStandard)
			{
				beaten.Add(text3.Substring(3));
			}
		}
		return beaten;
	}

	public async Task<Dictionary<string, ChallengeProgress>> GetBestVtProgressAsync(Dictionary<string, ChallengeProgress> progress)
	{
		Dictionary<string, ChallengeProgress> best = new Dictionary<string, ChallengeProgress>();
		string value;
		string key;
		foreach (KeyValuePair<string, string> item in await GetDailyHistoryAsync())
		{
			item.Deconstruct(out value, out key);
			string text = value;
			string vtId = key;
			if (progress.TryGetValue("daily-" + text, out ChallengeProgress value2))
			{
				Consider(vtId, value2);
			}
		}
		foreach (KeyValuePair<string, string> item2 in await GetWeeklyHistoryAsync())
		{
			item2.Deconstruct(out key, out value);
			string text2 = key;
			string vtId2 = value;
			if (progress.TryGetValue("weekly-" + text2, out ChallengeProgress value3))
			{
				Consider(vtId2, value3);
			}
		}
		foreach (KeyValuePair<string, ChallengeProgress> item3 in progress)
		{
			item3.Deconstruct(out value, out var value4);
			string text3 = value;
			ChallengeProgress p = value4;
			if (text3.StartsWith("vt-"))
			{
				Consider(text3.Substring(3), p);
			}
		}
		return best;
		void Consider(string key2, ChallengeProgress challengeProgress)
		{
			if ((challengeProgress.WonStandard || challengeProgress.WonExpert) && (!best.TryGetValue(key2, out ChallengeProgress value5) || challengeProgress.BestRank > value5.BestRank))
			{
				best[key2] = challengeProgress;
			}
		}
	}

	public static DateOnly WeekStartFor(DateOnly d)
	{
		int dayOfWeek = (int)d.DayOfWeek;
		int value = ((dayOfWeek == 0) ? (-6) : (1 - dayOfWeek));
		return d.AddDays(value);
	}

	public async Task<VTChallenge?> GetWeeklyChallengeAsync(DateOnly? weekStart = null)
	{
		VTChallengePool vTChallengePool = await GetPoolAsync();
		if (vTChallengePool.Challenges.Count == 0)
		{
			return null;
		}
		DateOnly ws = (weekStart.HasValue ? WeekStartFor(weekStart.Value) : WeekStartFor(DateOnly.FromDateTime(DateTime.UtcNow)));
		List<VTChallenge> list = vTChallengePool.Challenges.Where((VTChallenge c) => c.Difficulty >= 2 && c.IsAvailableOn(ws) && !c.IsCustomContent).ToList();
		if (list.Count == 0)
		{
			list = vTChallengePool.Challenges;
		}
		int index = new Random(ws.Year * 100 + ISOWeek.GetWeekOfYear(ws.ToDateTime(TimeOnly.MinValue))).Next(list.Count);
		return list[index];
	}

	public string GetWeeklyChallengeId(DateOnly weekStart)
	{
		return $"weekly-{WeekStartFor(weekStart):yyyy-MM-dd}";
	}

	public async Task RecordWeeklyAssignmentAsync(DateOnly weekStart, string vtChallengeId)
	{
		string dateKey = WeekStartFor(weekStart).ToString("yyyy-MM-dd");
		if (await IsAuthenticatedAsync())
		{
			try
			{
				await _http.PostAsJsonAsync("api/challenge-assignments/weekly", new
				{
					DateKey = dateKey,
					VtChallengeId = vtChallengeId
				});
				if (_weeklyHistoryCache != null)
				{
					_weeklyHistoryCache[dateKey] = vtChallengeId;
				}
				return;
			}
			catch
			{
			}
		}
		try
		{
			Dictionary<string, string> history = await ReadLocalHistoryAsync("mc_weekly_history");
			history[dateKey] = vtChallengeId;
			await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "mc_weekly_history", JsonSerializer.Serialize(history));
			_weeklyHistoryCache = history;
		}
		catch
		{
		}
	}

	public async Task<Dictionary<string, string>> GetWeeklyHistoryAsync()
	{
		if (_weeklyHistoryCache != null)
		{
			return _weeklyHistoryCache;
		}
		if (await IsAuthenticatedAsync())
		{
			try
			{
				_weeklyHistoryCache = (await _http.GetFromJsonAsync<Dictionary<string, string>>("api/challenge-assignments/weekly")) ?? new Dictionary<string, string>();
				return _weeklyHistoryCache;
			}
			catch
			{
				_weeklyHistoryCache = new Dictionary<string, string>();
				return _weeklyHistoryCache;
			}
		}
		_weeklyHistoryCache = await ReadLocalHistoryAsync("mc_weekly_history");
		return _weeklyHistoryCache;
	}
}
