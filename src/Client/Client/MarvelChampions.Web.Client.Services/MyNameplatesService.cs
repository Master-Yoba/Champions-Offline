using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components.Authorization;

namespace MarvelChampions.Web.Client.Services;

public class MyNameplatesService
{
	public sealed record WorkingGoal(NameplateSubjectDto Subject, NameplateGoalDto Goal);

	private readonly HttpClient _http;

	private readonly AuthenticationStateProvider _auth;

	private Task<MyNameplatesDto?>? _loading;

	private MyNameplatesDto? _data;

	private Dictionary<string, NameplateSubjectDto>? _heroBySquash;

	public event Action? Changed;

	public MyNameplatesService(HttpClient http, AuthenticationStateProvider auth)
	{
		_http = http;
		_auth = auth;
	}

	public Task<MyNameplatesDto?> LoadAsync()
	{
		return _loading ?? (_loading = FetchAsync());
	}

	private async Task<MyNameplatesDto?> FetchAsync()
	{
		_ = 1;
		try
		{
			ClaimsPrincipal user = (await _auth.GetAuthenticationStateAsync()).User;
			if (user == null || user.Identity?.IsAuthenticated != true)
			{
				return null;
			}
			_data = await _http.GetFromJsonAsync<MyNameplatesDto>("api/nameplates/me");
			_heroBySquash = null;
			Changed?.Invoke();
			return _data;
		}
		catch
		{
			return null;
		}
	}

	public void Invalidate()
	{
		_loading = null;
	}

	public NameplateSubjectDto? Villain(string? scenarioId)
	{
		if (!string.IsNullOrEmpty(scenarioId))
		{
			return _data?.Villains.FirstOrDefault((NameplateSubjectDto v) => string.Equals(v.Key, scenarioId, StringComparison.OrdinalIgnoreCase));
		}
		return null;
	}

	public NameplateSubjectDto? Hero(string? heroName)
	{
		if (string.IsNullOrEmpty(heroName) || _data == null)
		{
			return null;
		}
		if (_heroBySquash == null)
		{
			_heroBySquash = BuildHeroMap(_data.Heroes);
		}
		return _heroBySquash.GetValueOrDefault(Squash(heroName));
	}

	public static List<NameplateSubjectDto> NextUp(MyNameplatesDto data, int count)
	{
		Dictionary<string, DateTime> bronzeAt = (from t in data.Titles
			where t.Tier == 1
			group t by t.Kind + "|" + t.Source).ToDictionary((IGrouping<string, NameplateTitleDto> g) => g.Key, (IGrouping<string, NameplateTitleDto> g) => g.Max((NameplateTitleDto t) => t.EarnedAt));
		return (from s in data.Villains.Concat(data.Heroes)
			where s.Tier == 1 && s.Next != null
			orderby bronzeAt.GetValueOrDefault(s.Kind + "|" + s.Name) descending
			select s).Take(count).ToList();
	}

	public static List<WorkingGoal> WorkingTowards(MyNameplatesDto data, int count)
	{
		Dictionary<string, DateTime> lastEarned = (from t in data.Titles
			group t by ((t.Kind == "table") ? "villain" : t.Kind) + "|" + t.Source).ToDictionary((IGrouping<string, NameplateTitleDto> g) => g.Key, (IGrouping<string, NameplateTitleDto> g) => g.Max((NameplateTitleDto t) => t.EarnedAt));
		HashSet<string> expertVillains = (from v in data.Villains
			where v.Tier >= 2
			select v.Key).ToHashSet();
		IEnumerable<WorkingGoal> first = from s in data.Villains.Concat(data.Heroes)
			where s.Tier > 0 && s.Goals.Count > 0
			select new WorkingGoal(s, s.Goals[0]);
		IEnumerable<WorkingGoal> second = from t in data.Tables
			where t.Tier == 0 && t.Goals.Count > 0 && expertVillains.Contains(t.Key)
			select new WorkingGoal(t, t.Goals[0]);
		return (from g in first.Concat(second)
			orderby g.Goal.Open descending, Recent(g.Subject) descending
			select g).Take(count).ToList();
		DateTime Recent(NameplateSubjectDto s)
		{
			return lastEarned.GetValueOrDefault(((s.Kind == "table") ? "villain" : s.Kind) + "|" + s.Name);
		}
	}

	private static Dictionary<string, NameplateSubjectDto> BuildHeroMap(List<NameplateSubjectDto> heroes)
	{
		Dictionary<string, NameplateSubjectDto> dictionary = new Dictionary<string, NameplateSubjectDto>();
		foreach (NameplateSubjectDto hero in heroes)
		{
			dictionary.TryAdd(Squash(hero.Key), hero);
			dictionary.TryAdd(Squash(hero.Name), hero);
		}
		return dictionary;
	}

	private static string Squash(string s)
	{
		return new string(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
	}
}
