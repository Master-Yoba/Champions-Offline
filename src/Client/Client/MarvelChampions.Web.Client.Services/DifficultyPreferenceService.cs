using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class DifficultyPreferenceService : IDisposable
{
	private class DifficultyPreferenceDto
	{
		public string StandardDifficulty { get; set; } = "Standard I";

		public string? ExpertDifficulty { get; set; }
	}

	private const string StandardKey = "mc.lastDifficulty.standard";

	private const string ExpertKey = "mc.lastDifficulty.expert";

	private static readonly string[] ValidStandard = new string[3] { "Standard I", "Standard II", "Standard III" };

	private static readonly string[] ValidExpert = new string[2] { "Expert I", "Expert II" };

	private readonly IJSRuntime _js;

	private readonly HttpClient _http;

	private readonly AuthenticationStateProvider _authState;

	private (string Standard, string? Expert)? _cache;

	public DifficultyPreferenceService(IJSRuntime js, HttpClient http, AuthenticationStateProvider authState)
	{
		_js = js;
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
		_cache = null;
	}

	private async Task<bool> IsAuthenticatedAsync()
	{
		return (await _authState.GetAuthenticationStateAsync()).User?.Identity?.IsAuthenticated == true;
	}

	public async Task<(string Standard, string? Expert)> GetAsync()
	{
		if (_cache.HasValue)
		{
			return _cache.Value;
		}
		string standard = null;
		string expert = null;
		try
		{
			if (await IsAuthenticatedAsync())
			{
				DifficultyPreferenceDto difficultyPreferenceDto = await _http.GetFromJsonAsync<DifficultyPreferenceDto>("api/user-preferences/difficulty");
				standard = difficultyPreferenceDto?.StandardDifficulty;
				expert = difficultyPreferenceDto?.ExpertDifficulty;
			}
			else
			{
				standard = await JSRuntimeExtensions.InvokeAsync<string>(_js, "localStorage.getItem", new object[1] { "mc.lastDifficulty.standard" });
				expert = await JSRuntimeExtensions.InvokeAsync<string>(_js, "localStorage.getItem", new object[1] { "mc.lastDifficulty.expert" });
			}
		}
		catch
		{
		}
		(string, string) tuple = (Enumerable.Contains(ValidStandard, standard) ? standard : "Standard I", Enumerable.Contains(ValidExpert, expert) ? expert : null);
		_cache = tuple;
		return tuple;
	}

	public async Task SaveAsync(string standard, string? expert)
	{
		if (!Enumerable.Contains(ValidStandard, standard))
		{
			standard = "Standard I";
		}
		if (!Enumerable.Contains(ValidExpert, expert))
		{
			expert = null;
		}
		_cache = (standard, expert);
		try
		{
			if (await IsAuthenticatedAsync())
			{
				await _http.PostAsJsonAsync("api/user-preferences/difficulty", new DifficultyPreferenceDto
				{
					StandardDifficulty = standard,
					ExpertDifficulty = expert
				});
				return;
			}
			await _js.InvokeVoidAsync("localStorage.setItem", "mc.lastDifficulty.standard", standard);
			if (expert == null)
			{
				await _js.InvokeVoidAsync("localStorage.removeItem", "mc.lastDifficulty.expert");
			}
			else
			{
				await _js.InvokeVoidAsync("localStorage.setItem", "mc.lastDifficulty.expert", expert);
			}
		}
		catch
		{
		}
	}
}
