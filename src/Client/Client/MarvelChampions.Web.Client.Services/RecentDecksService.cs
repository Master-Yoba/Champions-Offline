using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public sealed class RecentDecksService
{
	public sealed class RecentDeck
	{
		public long Id { get; set; }

		public string? Hero { get; set; }

		public string? Aspect { get; set; }

		public string? Name { get; set; }

		public string Label
		{
			get
			{
				if (string.IsNullOrWhiteSpace(Hero))
				{
					if (string.IsNullOrWhiteSpace(Name))
					{
						return Id.ToString();
					}
					return Name;
				}
				return Hero;
			}
		}
	}

	private const string StorageKey = "mc_recent_decks";

	private const int MaxRemembered = 6;

	private readonly IJSRuntime _js;

	private bool _loaded;

	public List<RecentDeck> Decks { get; private set; } = new List<RecentDeck>();

	public RecentDecksService(IJSRuntime js)
	{
		_js = js;
	}

	public async Task LoadAsync(bool force = false)
	{
		if (_loaded && !force)
		{
			return;
		}
		_loaded = true;
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(_js, "localStorage.getItem", new object[1] { "mc_recent_decks" });
			if (!string.IsNullOrEmpty(text))
			{
				Decks = JsonSerializer.Deserialize<List<RecentDeck>>(text) ?? new List<RecentDeck>();
			}
		}
		catch
		{
			Decks = new List<RecentDeck>();
		}
	}

	public async Task RememberAsync(long id, string? hero, string? aspect, string? aspect2, string? name)
	{
		try
		{
			Decks.RemoveAll((RecentDeck d) => d.Id == id);
			Decks.Insert(0, new RecentDeck
			{
				Id = id,
				Hero = hero,
				Aspect = (string.IsNullOrEmpty(aspect2) ? aspect : (aspect + "/" + aspect2)),
				Name = name
			});
			if (Decks.Count > 6)
			{
				Decks.RemoveRange(6, Decks.Count - 6);
			}
			await _js.InvokeVoidAsync("localStorage.setItem", "mc_recent_decks", JsonSerializer.Serialize(Decks));
		}
		catch
		{
		}
	}
}
