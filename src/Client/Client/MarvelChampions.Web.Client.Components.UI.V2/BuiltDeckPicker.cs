using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class BuiltDeckPicker : ComponentBase
{
	private enum Sort
	{
		Edited,
		Created,
		Hero,
		Name
	}

	private bool _open;

	private string _query = "";

	private List<SavedDraftDto> _decks = new List<SavedDraftDto>();

	private static readonly (Sort Key, string Label)[] Sorts = new (Sort, string)[4]
	{
		(Sort.Edited, "Last edited"),
		(Sort.Created, "Newest"),
		(Sort.Hero, "Hero A–Z"),
		(Sort.Name, "Deck name A–Z")
	};

	private Sort _sort;

	private string? _aspect;

	[Parameter]
	public EventCallback<string> OnPicked { get; set; }

	[Parameter]
	public bool Disabled { get; set; }

	[Parameter]
	public string Size { get; set; } = "md";

	[Parameter]
	public string Label { get; set; } = "Your decks";

	[Parameter]
	public bool Endeavor { get; set; }

	private List<string> AspectOptions => (from a in _decks.SelectMany(AspectsOf)
		where !string.IsNullOrWhiteSpace(a)
		select a).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy((string a) => a, StringComparer.OrdinalIgnoreCase).ToList();

	private List<SavedDraftDto> Filtered
	{
		get
		{
			IEnumerable<SavedDraftDto> source = _decks;
			if (!string.IsNullOrWhiteSpace(_query))
			{
				source = source.Where((SavedDraftDto d) => d.Name.Contains(_query, StringComparison.OrdinalIgnoreCase) || d.HeroName.Contains(_query, StringComparison.OrdinalIgnoreCase));
			}
			if (_aspect != null)
			{
				source = source.Where((SavedDraftDto d) => AspectsOf(d).Contains(_aspect, StringComparer.OrdinalIgnoreCase));
			}
			return (_sort switch
			{
				Sort.Created => (IEnumerable<SavedDraftDto>)source.OrderByDescending((SavedDraftDto d) => d.CreatedAt),
				Sort.Hero => source.OrderBy((SavedDraftDto d) => d.HeroName, StringComparer.OrdinalIgnoreCase).ThenBy((SavedDraftDto d) => d.Name, StringComparer.OrdinalIgnoreCase),
				Sort.Name => source.OrderBy((SavedDraftDto d) => d.Name, StringComparer.OrdinalIgnoreCase),
				_ => source.OrderByDescending((SavedDraftDto d) => d.ModifiedAt),
			}).ToList();
		}
	}

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private IDeckBuilderApiService Builder { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (_decks.Count > 0)
		{
			__builder.OpenComponent<Button>(0);
			__builder.AddComponentParameter(1, "Size", RuntimeHelpers.TypeCheck(Size));
			__builder.AddComponentParameter(2, "Weight", "standard");
			__builder.AddComponentParameter(3, "Icon", "deck");
			__builder.AddComponentParameter(4, "Class", "precon-pick__open");
			__builder.AddComponentParameter(5, "Disabled", RuntimeHelpers.TypeCheck(Disabled));
			__builder.AddComponentParameter(6, "Title", "Play a deck you built here");
			__builder.AddComponentParameter(7, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)Open)));
			__builder.AddAttribute(8, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(9, Label);
			}));
			__builder.CloseComponent();
		}
		if (!_open)
		{
			return;
		}
		__builder.OpenElement(10, "div");
		__builder.AddAttribute(11, "class", "precon-pick");
		__builder.AddAttribute(12, "role", "dialog");
		__builder.AddAttribute(13, "aria-modal", "true");
		__builder.AddAttribute(14, "aria-label", "Choose one of your decks");
		__builder.AddAttribute(15, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)Close));
		__builder.OpenElement(16, "div");
		__builder.AddAttribute(17, "class", "precon-pick__panel");
		__builder.AddEventStopPropagationAttribute(18, "onclick", value: true);
		__builder.OpenElement(19, "div");
		__builder.AddAttribute(20, "class", "precon-pick__head");
		__builder.OpenElement(21, "div");
		__builder.AddMarkupContent(22, "<div class=\"t-label\">Your decks</div>\n                    ");
		__builder.OpenElement(23, "div");
		__builder.AddAttribute(24, "class", "t-small t-ink-3");
		__builder.AddContent(25, Endeavor ? "The ones your Endeavor campaign can field." : "Built in the deck builder.");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(26, "\n                ");
		__builder.OpenElement(27, "div");
		__builder.AddAttribute(28, "class", "precon-pick__search");
		__builder.OpenElement(29, "input");
		__builder.AddAttribute(30, "class", "field__input");
		__builder.AddAttribute(31, "type", "search");
		__builder.AddAttribute(32, "placeholder", "Search decks…");
		__builder.AddAttribute(33, "value", _query);
		__builder.AddAttribute(34, "oninput", EventCallback.Factory.Create((object)this, (Action<ChangeEventArgs>)Typed));
		__builder.AddAttribute(35, "aria-label", "Search your decks");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(36, "\n                ");
		__builder.OpenComponent<Button>(37);
		__builder.AddComponentParameter(38, "Size", "sm");
		__builder.AddComponentParameter(39, "Weight", "quiet");
		__builder.AddComponentParameter(40, "Icon", "close");
		__builder.AddComponentParameter(41, "Title", "Close");
		__builder.AddComponentParameter(42, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)Close)));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (_decks.Count > 3)
		{
			__builder.OpenElement(43, "div");
			__builder.AddAttribute(44, "class", "deck-pick__tools");
			__builder.OpenElement(45, "div");
			__builder.AddAttribute(46, "class", "deck-pick__chips");
			__builder.AddAttribute(47, "role", "group");
			__builder.AddAttribute(48, "aria-label", "Sort decks");
			(Sort, string)[] sorts = Sorts;
			for (int num = 0; num < sorts.Length; num++)
			{
				(Sort Key, string Label) sort = sorts[num];
				__builder.OpenElement(49, "button");
				__builder.AddAttribute(50, "type", "button");
				__builder.AddAttribute(51, "class", "deck-pick__chip " + ((_sort == sort.Key) ? "is-on" : ""));
				__builder.AddAttribute(52, "aria-pressed", _sort == sort.Key);
				__builder.AddAttribute(53, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PickSort(sort.Key)));
				__builder.SetKey(sort.Key);
				__builder.AddContent(54, sort.Label);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (AspectOptions.Count > 1)
			{
				__builder.OpenElement(55, "div");
				__builder.AddAttribute(56, "class", "deck-pick__chips");
				__builder.AddAttribute(57, "role", "group");
				__builder.AddAttribute(58, "aria-label", "Filter decks by aspect");
				__builder.OpenElement(59, "button");
				__builder.AddAttribute(60, "type", "button");
				__builder.AddAttribute(61, "class", "deck-pick__chip " + ((_aspect == null) ? "is-on" : ""));
				__builder.AddAttribute(62, "aria-pressed", _aspect == null);
				__builder.AddAttribute(63, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					_aspect = null;
				}));
				__builder.AddContent(64, "All aspects");
				__builder.CloseElement();
				foreach (string aspect in AspectOptions)
				{
					__builder.OpenElement(65, "button");
					__builder.AddAttribute(66, "type", "button");
					__builder.AddAttribute(67, "class", "deck-pick__chip " + ((_aspect == aspect) ? "is-on" : ""));
					__builder.AddAttribute(68, "aria-pressed", _aspect == aspect);
					__builder.AddAttribute(69, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_aspect = aspect;
					}));
					__builder.SetKey(aspect);
					__builder.OpenElement(70, "i");
					__builder.AddAttribute(71, "class", "deck-pick__dot asp-" + aspect.ToLowerInvariant());
					__builder.CloseElement();
					__builder.AddContent(72, aspect);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (Filtered.Count == 0)
		{
			__builder.AddMarkupContent(73, "<div class=\"precon-pick__note\">No deck matches that.</div>");
		}
		else
		{
			__builder.OpenElement(74, "div");
			__builder.AddAttribute(75, "class", "precon-pick__grid");
			foreach (SavedDraftDto item in Filtered)
			{
				SavedDraftDto deck = item;
				__builder.OpenElement(76, "button");
				__builder.AddAttribute(77, "type", "button");
				__builder.AddAttribute(78, "class", "precon-tile");
				__builder.AddAttribute(79, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Choose(deck)));
				__builder.AddAttribute(80, "title", deck.IsLegal ? deck.HeroName : $"{deck.HeroName}: {deck.CountedCards} cards, not legal yet");
				if (!string.IsNullOrEmpty(deck.HeroImageUrl))
				{
					__builder.OpenElement(81, "img");
					__builder.AddAttribute(82, "src", deck.HeroImageUrl);
					__builder.AddAttribute(83, "alt");
					__builder.AddAttribute(84, "loading", "lazy");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(85, "span");
					__builder.AddAttribute(86, "class", "precon-tile__none");
					__builder.AddContent(87, deck.HeroName);
					__builder.CloseElement();
				}
				__builder.OpenElement(88, "span");
				__builder.AddAttribute(89, "class", "precon-tile__name");
				__builder.AddContent(90, deck.Name);
				__builder.CloseElement();
				if (!deck.IsLegal)
				{
					__builder.OpenElement(91, "span");
					__builder.AddAttribute(92, "class", "precon-tile__flag");
					__builder.AddContent(93, deck.CountedCards);
					__builder.AddContent(94, " cards");
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static IEnumerable<string> AspectsOf(SavedDraftDto deck)
	{
		if (deck.Aspects.Count <= 0)
		{
			return new string[1] { deck.Aspect };
		}
		return deck.Aspects;
	}

	protected override async Task OnInitializedAsync()
	{
		_sort = (await DeckSortMemory.LoadAsync<Sort>(JS)).GetValueOrDefault();
		try
		{
			_decks = (await Builder.GetDecksAsync()).OrderByDescending((SavedDraftDto d) => d.ModifiedAt).ToList();
			if (!Endeavor || _decks.Count <= 0)
			{
				return;
			}
			DeckCatalogDto catalog = await Builder.GetCatalogAsync(endeavor: true);
			if (catalog.Cards.Count <= 0)
			{
				return;
			}
			HashSet<string> cardIds = new HashSet<string>(catalog.Cards.Select((CatalogCardDto c) => c.Id), StringComparer.OrdinalIgnoreCase);
			_decks = _decks.Where((SavedDraftDto d) => (string.IsNullOrEmpty(d.HeroName) || catalog.Heroes.Any((CatalogHeroDto h) => string.Equals(h.Name, d.HeroName, StringComparison.OrdinalIgnoreCase))) && d.Slots.Keys.All(cardIds.Contains)).ToList();
		}
		catch
		{
			_decks = new List<SavedDraftDto>();
		}
	}

	private async Task PickSort(Sort sort)
	{
		_sort = sort;
		await DeckSortMemory.SaveAsync(JS, sort);
	}

	private void Typed(ChangeEventArgs e)
	{
		_query = e.Value?.ToString() ?? "";
	}

	private void Open()
	{
		_open = true;
	}

	private void Close()
	{
		_open = false;
	}

	private async Task Choose(SavedDraftDto deck)
	{
		_open = false;
		await OnPicked.InvokeAsync(deck.DeckRef.ToString());
	}
}
