using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public sealed class ResponsePrefs
{
	private const string StorageKey = "mc-response-prefs";

	private readonly IJSRuntime _js;

	private Dictionary<string, string> _map = new Dictionary<string, string>();

	private bool _loaded;

	public IReadOnlyDictionary<string, string> All => _map;

	public event Action? Changed;

	public ResponsePrefs(IJSRuntime js)
	{
		_js = js;
	}

	public async Task LoadAsync()
	{
		if (_loaded)
		{
			return;
		}
		_loaded = true;
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(_js, "localStorage.getItem", new object[1] { "mc-response-prefs" });
			if (!string.IsNullOrEmpty(text))
			{
				_map = JsonSerializer.Deserialize<Dictionary<string, string>>(text) ?? new Dictionary<string, string>();
			}
		}
		catch
		{
			_map = new Dictionary<string, string>();
		}
		Changed?.Invoke();
	}

	public static string Key(InterruptOptionDto o)
	{
		return o.SourceCardName + "|" + (o.AbilityText ?? o.Description);
	}

	public string Get(InterruptOptionDto o)
	{
		if (!_map.TryGetValue(Key(o), out string value))
		{
			return "ask";
		}
		return value;
	}

	public static bool Rememberable(InterruptOptionDto o)
	{
		if (!o.IsForced && (o.IsFree || o.Cost.GetValueOrDefault() == 0))
		{
			return !string.Equals(o.SourceLocation, "Hand", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public Task SetAsync(InterruptOptionDto o, string value)
	{
		return SetAsync(Key(o), value);
	}

	public async Task SetAsync(string key, string value)
	{
		if (value == "ask")
		{
			_map.Remove(key);
		}
		else
		{
			_map[key] = value;
		}
		try
		{
			await _js.InvokeVoidAsync("localStorage.setItem", "mc-response-prefs", JsonSerializer.Serialize(_map));
		}
		catch
		{
		}
		Changed?.Invoke();
	}
}
