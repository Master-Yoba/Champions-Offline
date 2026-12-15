using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class PreconPicker : ComponentBase
{
	private bool _open;

	private bool _loading;

	private string? _error;

	private string _query = "";

	private List<PreconCardDto> _all = new List<PreconCardDto>();

	private bool _favoritesOnly;

	private bool _editing;

	[Parameter]
	public EventCallback<string> OnPicked { get; set; }

	[Parameter]
	public bool Disabled { get; set; }

	[Parameter]
	public string Size { get; set; } = "md";

	[Parameter]
	public string Label { get; set; } = "Choose a precon";

	private bool HasCustom => _all.Any((PreconCardDto p) => Custom.IsCustomHero(p.HeroName));

	private int HiddenCount => Picks.CountHidden(_all.Select((PreconCardDto p) => p.HeroName));

	private List<PreconCardDto> Filtered
	{
		get
		{
			if (!_editing)
			{
				return (from p in _all
					where Matches(p) && !Picks.IsHidden(p.HeroName)
					orderby Picks.IsFavorite(p.HeroName) descending
					select p).ToList();
			}
			return _all.Where(Matches).ToList();
		}
	}

	private string EmptyText
	{
		get
		{
			if (_all.Count == 0)
			{
				return "No preconstructed decks have been set up yet.";
			}
			if (!_editing && _all.Any(Matches))
			{
				return "Only heroes you hid match that. Edit list shows them.";
			}
			if (_favoritesOnly && !_all.Any((PreconCardDto p) => Picks.IsFavorite(p.HeroName)))
			{
				return "No favorites yet. Press Edit list to pick some.";
			}
			return "No hero matches that.";
		}
	}

	[Inject]
	private HeroPicks Picks { get; set; }

	[Inject]
	private CustomContentFilter Custom { get; set; }

	[Inject]
	private MyNameplatesService Plates { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<Button>(0);
		__builder.AddComponentParameter(1, "Size", RuntimeHelpers.TypeCheck(Size));
		__builder.AddComponentParameter(2, "Weight", "standard");
		__builder.AddComponentParameter(3, "Icon", "deck");
		__builder.AddComponentParameter(4, "Class", "precon-pick__open");
		__builder.AddComponentParameter(5, "Disabled", RuntimeHelpers.TypeCheck(Disabled));
		__builder.AddComponentParameter(6, "Title", "Browse the deck each hero comes with");
		__builder.AddComponentParameter(7, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Open)));
		__builder.AddAttribute(8, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(9, Label);
		}));
		__builder.CloseComponent();
		if (!_open)
		{
			return;
		}
		__builder.OpenElement(10, "div");
		__builder.AddAttribute(11, "class", "precon-pick");
		__builder.AddAttribute(12, "role", "dialog");
		__builder.AddAttribute(13, "aria-modal", "true");
		__builder.AddAttribute(14, "aria-label", "Choose a preconstructed deck");
		__builder.AddAttribute(15, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)Close));
		__builder.OpenElement(16, "div");
		__builder.AddAttribute(17, "class", "precon-pick__panel");
		__builder.AddEventStopPropagationAttribute(18, "onclick", value: true);
		__builder.OpenElement(19, "div");
		__builder.AddAttribute(20, "class", "precon-pick__head");
		__builder.AddMarkupContent(21, "<div><div class=\"t-label\">Preconstructed decks</div>\n                    <div class=\"t-small t-ink-3\">The deck each hero comes with, ready to play.</div></div>\n                ");
		__builder.OpenElement(22, "div");
		__builder.AddAttribute(23, "class", "precon-pick__search");
		__builder.OpenElement(24, "input");
		__builder.AddAttribute(25, "class", "field__input");
		__builder.AddAttribute(26, "type", "search");
		__builder.AddAttribute(27, "placeholder", "Search heroes…");
		__builder.AddAttribute(28, "value", _query);
		__builder.AddAttribute(29, "oninput", EventCallback.Factory.Create((object)this, (Action<ChangeEventArgs>)Typed));
		__builder.AddAttribute(30, "aria-label", "Search heroes");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(31, "\n                ");
		__builder.OpenComponent<Button>(32);
		__builder.AddComponentParameter(33, "Size", "sm");
		__builder.AddComponentParameter(34, "Weight", "quiet");
		__builder.AddComponentParameter(35, "Icon", "close");
		__builder.AddComponentParameter(36, "Title", "Close");
		__builder.AddComponentParameter(37, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)Close)));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (!_loading && _all.Count > 0)
		{
			__builder.OpenElement(38, "div");
			__builder.AddAttribute(39, "class", "deck-pick__tools");
			__builder.OpenElement(40, "div");
			__builder.AddAttribute(41, "class", "deck-pick__chips");
			__builder.AddAttribute(42, "role", "group");
			__builder.AddAttribute(43, "aria-label", "Filter heroes");
			__builder.OpenComponent<HeroPickBar>(44);
			__builder.AddComponentParameter(45, "HiddenCount", RuntimeHelpers.TypeCheck(HiddenCount));
			__builder.AddComponentParameter(46, "OnChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)StateHasChanged)));
			__builder.AddComponentParameter(47, "FavoritesOnly", RuntimeHelpers.TypeCheck(_favoritesOnly));
			__builder.AddComponentParameter(48, "FavoritesOnlyChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, RuntimeHelpers.CreateInferredEventCallback(this, (bool __value) =>
			{
				_favoritesOnly = __value;
			}, _favoritesOnly))));
			__builder.AddComponentParameter(49, "Editing", RuntimeHelpers.TypeCheck(_editing));
			__builder.AddComponentParameter(50, "EditingChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, RuntimeHelpers.CreateInferredEventCallback(this, (bool __value) =>
			{
				_editing = __value;
			}, _editing))));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (_loading)
		{
			__builder.AddMarkupContent(51, "<div class=\"precon-pick__note\"><span class=\"spinner\"></span> Loading decks…</div>");
		}
		else if (_error != null)
		{
			__builder.OpenElement(52, "div");
			__builder.AddAttribute(53, "class", "precon-pick__note t-danger");
			__builder.AddContent(54, _error);
			__builder.CloseElement();
		}
		else if (Filtered.Count == 0)
		{
			__builder.OpenElement(55, "div");
			__builder.AddAttribute(56, "class", "precon-pick__note");
			__builder.AddContent(57, EmptyText);
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(58, "div");
			__builder.AddAttribute(59, "class", "precon-pick__body");
			__builder.OpenElement(60, "div");
			__builder.AddAttribute(61, "class", "precon-pick__grid");
			foreach (PreconCardDto item in Filtered.Where((PreconCardDto p) => !Custom.IsCustomHero(p.HeroName)))
			{
				__builder.AddContent(62, Tile(item));
			}
			__builder.CloseElement();
			if (Filtered.Any((PreconCardDto p) => Custom.IsCustomHero(p.HeroName)))
			{
				__builder.AddMarkupContent(63, "<div class=\"t-label precon-pick__group\">Custom heroes <span class=\"t-ink-3\">fan-made</span></div>\n                        ");
				__builder.OpenElement(64, "div");
				__builder.AddAttribute(65, "class", "precon-pick__grid");
				foreach (PreconCardDto item2 in Filtered.Where((PreconCardDto p) => Custom.IsCustomHero(p.HeroName)))
				{
					__builder.AddContent(66, Tile(item2));
				}
				__builder.CloseElement();
			}
			if (HasCustom)
			{
				__builder.OpenComponent<CustomContentToggle>(67);
				__builder.AddComponentParameter(68, "Class", "precon-pick__custom");
				__builder.AddComponentParameter(69, "OnChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)StateHasChanged)));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private bool Matches(PreconCardDto p)
	{
		if ((string.IsNullOrWhiteSpace(_query) || TileName(p).Contains(_query, StringComparison.OrdinalIgnoreCase)) && !Custom.HidesHero(p.HeroName))
		{
			if (_favoritesOnly)
			{
				return Picks.IsFavorite(p.HeroName);
			}
			return true;
		}
		return false;
	}

	private RenderFragment Tile(PreconCardDto precon)
	{
		if (!_editing)
		{
			return (RenderTreeBuilder __builder2) =>
			{
				__builder2.OpenElement(87, "button");
				__builder2.AddAttribute(88, "type", "button");
				__builder2.AddAttribute(89, "class", "precon-tile");
				__builder2.AddAttribute(90, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Choose(precon)));
				__builder2.SetKey(precon.Id);
				if (!string.IsNullOrEmpty(precon.ImageUrl))
				{
					__builder2.OpenElement(91, "img");
					__builder2.AddAttribute(92, "src", precon.ImageUrl);
					__builder2.AddAttribute(93, "alt");
					__builder2.AddAttribute(94, "loading", "lazy");
					__builder2.CloseElement();
				}
				else
				{
					__builder2.OpenElement(95, "span");
					__builder2.AddAttribute(96, "class", "precon-tile__none");
					__builder2.AddContent(97, TileName(precon));
					__builder2.CloseElement();
				}
				__builder2.OpenElement(98, "span");
				__builder2.AddAttribute(99, "class", "precon-tile__name");
				__builder2.OpenComponent<HeroRing>(100);
				__builder2.AddComponentParameter(101, "Tier", RuntimeHelpers.TypeCheck(Plates.Hero(precon.HeroName)?.Tier ?? 0));
				__builder2.AddComponentParameter(102, "Hero", RuntimeHelpers.TypeCheck(precon.HeroName));
				__builder2.CloseComponent();
				if (Picks.IsFavorite(precon.HeroName))
				{
					__builder2.OpenComponent<Glyph>(103);
					__builder2.AddComponentParameter(104, "Name", "star");
					__builder2.AddComponentParameter(105, "Size", RuntimeHelpers.TypeCheck(12));
					__builder2.AddComponentParameter(106, "Class", "hero-picks__star");
					__builder2.AddComponentParameter(107, "Title", "Favorite");
					__builder2.CloseComponent();
				}
				__builder2.AddContent(108, TileName(precon));
				__builder2.CloseElement();
				if (Custom.IsCustomHero(precon.HeroName))
				{
					string text = CreatorCatalog.HeroCreator(precon.HeroName);
					if (text != null)
					{
						__builder2.OpenElement(109, "span");
						__builder2.AddAttribute(110, "class", "precon-tile__by");
						__builder2.AddContent(111, "by ");
						__builder2.AddContent(112, text);
						__builder2.CloseElement();
					}
				}
				__builder2.CloseElement();
			};
		}
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(70, "div");
			__builder2.AddAttribute(71, "class", "precon-tile precon-tile--edit " + (Picks.IsHidden(precon.HeroName) ? "is-hidden" : ""));
			__builder2.SetKey(precon.Id);
			if (!string.IsNullOrEmpty(precon.ImageUrl))
			{
				__builder2.OpenElement(72, "img");
				__builder2.AddAttribute(73, "src", precon.ImageUrl);
				__builder2.AddAttribute(74, "alt");
				__builder2.AddAttribute(75, "loading", "lazy");
				__builder2.CloseElement();
			}
			else
			{
				__builder2.OpenElement(76, "span");
				__builder2.AddAttribute(77, "class", "precon-tile__none");
				__builder2.AddContent(78, TileName(precon));
				__builder2.CloseElement();
			}
			__builder2.OpenElement(79, "span");
			__builder2.AddAttribute(80, "class", "precon-tile__name");
			__builder2.AddContent(81, TileName(precon));
			__builder2.CloseElement();
			__builder2.AddMarkupContent(82, "\n              ");
			__builder2.OpenComponent<HeroPickMarks>(83);
			__builder2.AddComponentParameter(84, "Hero", RuntimeHelpers.TypeCheck(precon.HeroName));
			__builder2.AddComponentParameter(85, "OnChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)StateHasChanged)));
			__builder2.CloseComponent();
			__builder2.CloseElement();
			__builder2.AddMarkupContent(86, "\n");
		};
	}

	private static string TileName(PreconCardDto p)
	{
		if (!string.IsNullOrEmpty(p.Aspect))
		{
			return p.HeroName + " (" + p.Aspect + ")";
		}
		return p.HeroName;
	}

	private void Typed(ChangeEventArgs e)
	{
		_query = e.Value?.ToString() ?? "";
	}

	private async Task Open()
	{
		_open = true;
		_editing = false;
		if (_all.Count > 0 || _loading)
		{
			return;
		}
		_loading = true;
		_error = null;
		try
		{
			_all = (await Http.GetFromJsonAsync<List<PreconCardDto>>("api/precons/catalog")) ?? new List<PreconCardDto>();
			await Custom.LoadAsync();
			await Custom.LoadHeroesAsync();
			await Picks.LoadAsync();
		}
		catch (Exception ex)
		{
			_error = "Could not load the decks: " + ex.Message;
		}
		finally
		{
			_loading = false;
		}
	}

	private void Close()
	{
		_open = false;
	}

	private async Task Choose(PreconCardDto precon)
	{
		_open = false;
		long? deckId = precon.DeckId;
		if (deckId.HasValue)
		{
			long valueOrDefault = deckId.GetValueOrDefault();
			await OnPicked.InvokeAsync(valueOrDefault.ToString());
		}
	}
}
