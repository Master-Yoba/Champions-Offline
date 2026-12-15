using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public sealed class CustomContentFilter
{
	private const string StorageKey = "mc-show-custom";

	private readonly IJSRuntime _js;

	private readonly HttpClient _http;

	private bool _loaded;

	private HashSet<string>? _customHeroes;

	public bool ShowCustom { get; private set; } = true;

	public event Action? Changed;

	public CustomContentFilter(IJSRuntime js, HttpClient http)
	{
		_js = js;
		_http = http;
	}

	public async Task LoadAsync()
	{
		if (!_loaded)
		{
			_loaded = true;
			try
			{
				ShowCustom = await JSRuntimeExtensions.InvokeAsync<string>(_js, "localStorage.getItem", new object[1] { "mc-show-custom" }) != "off";
			}
			catch
			{
				ShowCustom = true;
			}
		}
		if (!ShowCustom)
		{
			await LoadHeroesAsync();
		}
	}

	public async Task SetAsync(bool show)
	{
		ShowCustom = show;
		_loaded = true;
		try
		{
			await _js.InvokeVoidAsync("localStorage.setItem", "mc-show-custom", show ? "on" : "off");
		}
		catch
		{
		}
		await LoadHeroesAsync();
		Changed?.Invoke();
	}

	public async Task LoadHeroesAsync()
	{
		if (_customHeroes != null)
		{
			return;
		}
		try
		{
			List<string> source = (await _http.GetFromJsonAsync<List<string>>("api/cards/custom-heroes")) ?? new List<string>();
			_customHeroes = (from k in source.Select(Key)
				where k.Length > 0
				select k).ToHashSet();
		}
		catch
		{
			_customHeroes = new HashSet<string>();
		}
	}

	public bool IsCustomHero(string? heroName)
	{
		if (_customHeroes != null)
		{
			return _customHeroes.Contains(Key(heroName));
		}
		return false;
	}

	public bool HidesHero(string? heroName)
	{
		if (!ShowCustom && _customHeroes != null)
		{
			return _customHeroes.Contains(Key(heroName));
		}
		return false;
	}

	public bool HidesVillain(SimpleVillain v)
	{
		if (!ShowCustom)
		{
			return OfficialCatalog.IsCustomVillain(v);
		}
		return false;
	}

	public bool HidesModule(SimpleModule m)
	{
		if (!ShowCustom)
		{
			return OfficialCatalog.IsCustomModule(m);
		}
		return false;
	}

	public bool HidesChallenge(VTChallenge c)
	{
		if (!ShowCustom)
		{
			return c.IsCustomContent;
		}
		return false;
	}

	private static string Key(string? name)
	{
		return new string((name ?? "").Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
	}
}
