using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public sealed class HeroPicks
{
	private sealed class Saved
	{
		public List<string> Favorites { get; set; } = new List<string>();

		public List<string> Hidden { get; set; } = new List<string>();
	}

	private const string StorageKey = "mc-hero-picks";

	private readonly IJSRuntime _js;

	private bool _loaded;

	private HashSet<string> _favorites = new HashSet<string>();

	private HashSet<string> _hidden = new HashSet<string>();

	public HeroPicks(IJSRuntime js)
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
			string text = await JSRuntimeExtensions.InvokeAsync<string>(_js, "localStorage.getItem", new object[1] { "mc-hero-picks" });
			if (!string.IsNullOrEmpty(text))
			{
				Saved saved = JsonSerializer.Deserialize<Saved>(text);
				_favorites = (saved?.Favorites ?? new List<string>()).ToHashSet();
				_hidden = (saved?.Hidden ?? new List<string>()).ToHashSet();
			}
		}
		catch
		{
		}
	}

	public bool IsFavorite(string? hero)
	{
		return _favorites.Contains(Key(hero));
	}

	public bool IsHidden(string? hero)
	{
		return _hidden.Contains(Key(hero));
	}

	public int CountHidden(IEnumerable<string> heroes)
	{
		return heroes.Select(Key).Distinct().Count(_hidden.Contains);
	}

	public Task ToggleFavoriteAsync(string hero)
	{
		string item = Key(hero);
		if (!_favorites.Remove(item))
		{
			_favorites.Add(item);
			_hidden.Remove(item);
		}
		return SaveAsync();
	}

	public Task ToggleHiddenAsync(string hero)
	{
		string item = Key(hero);
		if (!_hidden.Remove(item))
		{
			_hidden.Add(item);
			_favorites.Remove(item);
		}
		return SaveAsync();
	}

	public Task ShowAllAsync()
	{
		_hidden.Clear();
		return SaveAsync();
	}

	private async Task SaveAsync()
	{
		_loaded = true;
		string text = JsonSerializer.Serialize(new Saved
		{
			Favorites = _favorites.ToList(),
			Hidden = _hidden.ToList()
		});
		try
		{
			await _js.InvokeVoidAsync("localStorage.setItem", "mc-hero-picks", text);
		}
		catch
		{
		}
	}

	private static string Key(string? name)
	{
		string text = name ?? "";
		string[] array = new string[4] { "Aggression", "Justice", "Leadership", "Protection" };
		foreach (string text2 in array)
		{
			string text3 = " (" + text2 + ")";
			if (text.EndsWith(text3, StringComparison.OrdinalIgnoreCase))
			{
				string text4 = text;
				int length = text3.Length;
				text = text4.Substring(0, text4.Length - length);
				break;
			}
		}
		return new string(text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
	}
}
