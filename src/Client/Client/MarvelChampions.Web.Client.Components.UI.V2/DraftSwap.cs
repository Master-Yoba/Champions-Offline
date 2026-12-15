using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class DraftSwap : ComponentBase
{
	private long? _deckRef;

	private bool _seen;

	private SavedDraftDto? _deck;

	private Dictionary<string, CatalogCardDto> _cards = new Dictionary<string, CatalogCardDto>(StringComparer.OrdinalIgnoreCase);

	private bool _open;

	private bool _checking;

	private DeckLegalityDto? _legality;

	private CancellationTokenSource? _validate;

	[Parameter]
	public string? Deck { get; set; }

	[Parameter]
	public Dictionary<string, int>? Slots { get; set; }

	[Parameter]
	public EventCallback<Dictionary<string, int>?> SlotsChanged { get; set; }

	[Parameter]
	public bool Disabled { get; set; }

	private Dictionary<string, int> Current => Slots ?? _deck?.Slots ?? new Dictionary<string, int>();

	private Dictionary<string, int> Owned
	{
		get
		{
			if (_deck != null)
			{
				return DraftCards.Available(_deck.Slots, _deck.DraftSlots);
			}
			return new Dictionary<string, int>();
		}
	}

	private List<(CatalogCardDto Card, int Copies)> InDeck => Rows(Current);

	private List<(CatalogCardDto Card, int Copies)> Bench => Rows(Owned.ToDictionary((KeyValuePair<string, int> kv) => kv.Key, (KeyValuePair<string, int> kv) => kv.Value - Current.GetValueOrDefault(kv.Key)));

	private string SwapSummary
	{
		get
		{
			if (_deck == null)
			{
				return "";
			}
			Dictionary<string, int> saved = _deck.Slots;
			Dictionary<string, int> cur = Current;
			List<(string, int)> list = (from kv in cur
				where kv.Value > saved.GetValueOrDefault(kv.Key)
				select (Key: kv.Key, kv.Value - saved.GetValueOrDefault(kv.Key))).ToList();
			List<(string, int)> list2 = (from kv in saved
				where kv.Value > cur.GetValueOrDefault(kv.Key)
				select (Key: kv.Key, kv.Value - cur.GetValueOrDefault(kv.Key))).ToList();
			List<string> list3 = new List<string>();
			if (list.Count > 0)
			{
				list3.Add(Names(list) + " in");
			}
			if (list2.Count > 0)
			{
				list3.Add(Names(list2) + " out");
			}
			if (list3.Count != 0)
			{
				return string.Join(", ", list3);
			}
			return "no swaps";
			string Names(IEnumerable<(string Id, int N)> diffs)
			{
				return string.Join(", ", diffs.Select(((string Id, int N) d) =>
				{
					string text;
					if (!_cards.TryGetValue(d.Id, out CatalogCardDto value))
					{
						(text, _) = d;
					}
					else
					{
						text = value.Name;
					}
					return text + ((d.N > 1) ? $" ×{d.N}" : "");
				}));
			}
		}
	}

	[Inject]
	private IDeckBuilderApiService Builder { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (_deck != null && _deck.DraftSlots.Values.Sum() > 0)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "dswap");
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "class", "dswap__head");
			__builder.OpenElement(4, "span");
			__builder.AddAttribute(5, "class", "t-small t-ink-2");
			if (Slots == null)
			{
				__builder.AddContent(6, $"{_deck.Name} has {_deck.DraftSlots.Values.Sum()} draft {((_deck.DraftSlots.Values.Sum() == 1) ? "card" : "cards")}.");
			}
			else
			{
				__builder.AddContent(7, "This game only: " + SwapSummary + ".");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(8, "\n            ");
			__builder.OpenComponent<Button>(9);
			__builder.AddComponentParameter(10, "Size", "sm");
			__builder.AddComponentParameter(11, "Weight", "quiet");
			__builder.AddComponentParameter(12, "Disabled", RuntimeHelpers.TypeCheck(Disabled));
			__builder.AddComponentParameter(13, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
			{
				_open = !_open;
			})));
			__builder.AddAttribute(14, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(15, _open ? "Hide draft cards" : "Swap draft cards");
			}));
			__builder.CloseComponent();
			if (Slots != null)
			{
				__builder.OpenComponent<Button>(16);
				__builder.AddComponentParameter(17, "Size", "sm");
				__builder.AddComponentParameter(18, "Weight", "quiet");
				__builder.AddComponentParameter(19, "Disabled", RuntimeHelpers.TypeCheck(Disabled));
				__builder.AddComponentParameter(20, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)UseSaved)));
				__builder.AddAttribute(21, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(22, "Use the saved list");
				}));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			if (_open)
			{
				__builder.AddMarkupContent(23, "<p class=\"t-tiny t-ink-3 dswap__note\">Take a card out and put a draft card in. The swaps are for this game; your saved deck stays as it is.</p>\n            ");
				__builder.OpenElement(24, "div");
				__builder.AddAttribute(25, "class", "dswap__cols");
				__builder.OpenElement(26, "div");
				__builder.AddAttribute(27, "class", "dswap__col");
				__builder.AddMarkupContent(28, "<div class=\"t-label\">Draft cards</div>");
				if (Bench.Count == 0)
				{
					__builder.AddMarkupContent(29, "<span class=\"t-tiny t-ink-3\">All of them are in the deck.</span>");
				}
				foreach (var item5 in Bench)
				{
					CatalogCardDto item = item5.Card;
					int item2 = item5.Copies;
					CatalogCardDto c = item;
					__builder.OpenElement(30, "div");
					__builder.AddAttribute(31, "class", "dswap__row");
					__builder.SetKey(c.Id);
					__builder.OpenElement(32, "span");
					__builder.AddAttribute(33, "class", "dswap__name");
					__builder.AddContent(34, c.Name);
					__builder.AddContent(35, (item2 > 1) ? $" ×{item2}" : "");
					__builder.CloseElement();
					__builder.AddMarkupContent(36, "\n                            ");
					__builder.OpenComponent<Button>(37);
					__builder.AddComponentParameter(38, "Size", "sm");
					__builder.AddComponentParameter(39, "Weight", "standard");
					__builder.AddComponentParameter(40, "Disabled", RuntimeHelpers.TypeCheck(Disabled));
					__builder.AddComponentParameter(41, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => PutIn(c))));
					__builder.AddAttribute(42, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(43, "Put in");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(44, "\n                ");
				__builder.OpenElement(45, "div");
				__builder.AddAttribute(46, "class", "dswap__col");
				__builder.AddMarkupContent(47, "<div class=\"t-label\">In the deck</div>");
				foreach (var item6 in InDeck)
				{
					CatalogCardDto item3 = item6.Card;
					int item4 = item6.Copies;
					CatalogCardDto c2 = item3;
					__builder.OpenElement(48, "div");
					__builder.AddAttribute(49, "class", "dswap__row " + (IsSwappedIn(c2) ? "is-in" : ""));
					__builder.SetKey(c2.Id);
					__builder.OpenElement(50, "span");
					__builder.AddAttribute(51, "class", "dswap__name");
					__builder.AddContent(52, c2.Name);
					__builder.AddContent(53, (item4 > 1) ? $" ×{item4}" : "");
					__builder.CloseElement();
					__builder.AddMarkupContent(54, "\n                            ");
					__builder.OpenComponent<Button>(55);
					__builder.AddComponentParameter(56, "Size", "sm");
					__builder.AddComponentParameter(57, "Weight", "quiet");
					__builder.AddComponentParameter(58, "Disabled", RuntimeHelpers.TypeCheck(Disabled));
					__builder.AddComponentParameter(59, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => TakeOut(c2))));
					__builder.AddAttribute(60, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(61, "Take out");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(62, "\n            ");
				__builder.OpenElement(63, "div");
				__builder.AddAttribute(64, "class", "dswap__verdict t-small");
				if (_checking)
				{
					__builder.AddMarkupContent(65, "<span class=\"t-ink-3\">Checking…</span>");
				}
				else
				{
					DeckLegalityDto legality = _legality;
					if (legality != null && legality.IsLegal)
					{
						__builder.OpenElement(66, "span");
						__builder.AddAttribute(67, "class", "t-ok");
						__builder.AddContent(68, _legality.CountedCards);
						__builder.AddContent(69, " cards, legal.");
						__builder.CloseElement();
					}
					else if (_legality != null)
					{
						__builder.OpenElement(70, "span");
						__builder.AddAttribute(71, "class", "t-danger");
						__builder.AddContent(72, _legality.CountedCards);
						__builder.AddContent(73, " cards. ");
						__builder.AddContent(74, string.Join(" ", from p in _legality.Problems
							where p.Severity == DeckProblemSeverity.Error
							select p.Message));
						__builder.CloseElement();
						__builder.AddMarkupContent(75, "\n                    ");
						__builder.AddMarkupContent(76, "<span class=\"t-tiny t-ink-3\">The game won't start with this list.</span>");
					}
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(77, "<style>\n    .dswap {\n        display: flex; flex-direction: column; gap: var(--s-2);\n        border-left: 2px solid var(--accent); background: var(--g-2);\n        padding: var(--s-2) var(--s-3); margin-top: var(--s-2); min-width: 0;\n    }\n    .dswap__head { display: flex; flex-wrap: wrap; align-items: center; gap: var(--s-2); }\n    .dswap__note { margin: 0; }\n    .dswap__cols { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: var(--s-3); }\n    .dswap__col { display: flex; flex-direction: column; gap: 2px; min-width: 0; }\n    .dswap__col .t-label { margin-bottom: var(--s-1); }\n    .dswap__row {\n        display: flex; align-items: center; justify-content: space-between; gap: var(--s-2);\n        padding: 2px 0; border-bottom: 1px solid var(--line-1); min-width: 0;\n    }\n    .dswap__row.is-in { box-shadow: inset 2px 0 0 var(--accent); padding-left: var(--s-2); }\n    .dswap__name { font-size: var(--fs-small); color: var(--ink-1); min-width: 0; overflow-wrap: anywhere; }\n    .dswap__verdict { display: flex; flex-direction: column; gap: 2px; }\n</style>");
	}

	private List<(CatalogCardDto Card, int Copies)> Rows(Dictionary<string, int> slots)
	{
		return (from kv in slots
			where kv.Value > 0 && _cards.ContainsKey(kv.Key)
			select (_cards[kv.Key], Value: kv.Value)).OrderBy(((CatalogCardDto, int Value) r) => r.Item1.Name, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private bool IsSwappedIn(CatalogCardDto card)
	{
		return Current.GetValueOrDefault(card.Id) > (_deck?.Slots.GetValueOrDefault(card.Id) ?? 0);
	}

	protected override async Task OnParametersSetAsync()
	{
		long? deckRef = ((MarvelCdbDeckInput.TryExtractDeckId(Deck ?? "", out var deckId) && DeckReference.IsLocal(deckId)) ? new long?(deckId) : ((long?)null));
		if (deckRef == _deckRef && _seen)
		{
			return;
		}
		_seen = true;
		_deckRef = deckRef;
		_deck = null;
		_open = false;
		_legality = null;
		if (Slots != null)
		{
			await SlotsChanged.InvokeAsync(null);
		}
		if (!deckRef.HasValue)
		{
			return;
		}
		long wanted = deckRef.GetValueOrDefault();
		try
		{
			SavedDraftDto deck = (await Builder.GetDecksAsync()).FirstOrDefault((SavedDraftDto d) => d.DeckRef == wanted);
			if (deck != null && deck.DraftSlots.Values.Sum() != 0 && _deckRef == wanted)
			{
				_cards = (await Builder.GetCatalogAsync(endeavor: false)).Cards.GroupBy((CatalogCardDto c) => c.Id, StringComparer.OrdinalIgnoreCase).ToDictionary((IGrouping<string, CatalogCardDto> g) => g.Key, (IGrouping<string, CatalogCardDto> g) => g.First(), StringComparer.OrdinalIgnoreCase);
				if (_deckRef == wanted)
				{
					_deck = deck;
				}
			}
		}
		catch
		{
			_deck = null;
		}
	}

	private async Task PutIn(CatalogCardDto card)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(Current);
		dictionary[card.Id] = dictionary.GetValueOrDefault(card.Id) + 1;
		await SetCurrent(dictionary);
	}

	private async Task TakeOut(CatalogCardDto card)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(Current);
		int valueOrDefault = dictionary.GetValueOrDefault(card.Id);
		if (valueOrDefault <= 1)
		{
			dictionary.Remove(card.Id);
		}
		else
		{
			dictionary[card.Id] = valueOrDefault - 1;
		}
		await SetCurrent(dictionary);
	}

	private async Task UseSaved()
	{
		_legality = null;
		await SlotsChanged.InvokeAsync(null);
	}

	private async Task SetCurrent(Dictionary<string, int> next)
	{
		if (_deck != null)
		{
			bool flag = DraftCards.SameList(next, _deck.Slots);
			await SlotsChanged.InvokeAsync(flag ? null : next);
			await CheckAsync(next);
		}
	}

	private async Task CheckAsync(Dictionary<string, int> slots)
	{
		if (_deck == null)
		{
			return;
		}
		_validate?.Cancel();
		CancellationTokenSource cts = (_validate = new CancellationTokenSource());
		_checking = true;
		try
		{
			await Task.Delay(250, cts.Token);
			DeckLegalityDto legality = await Builder.ValidateAsync(new DeckDraftDto
			{
				HeroName = _deck.HeroName,
				Aspect = _deck.Aspect,
				Aspects = new List<string>(_deck.Aspects),
				Name = _deck.Name,
				Slots = new Dictionary<string, int>(slots)
			}, endeavor: false);
			if (cts.IsCancellationRequested)
			{
				return;
			}
			_legality = legality;
		}
		catch (TaskCanceledException)
		{
			return;
		}
		_checking = false;
		StateHasChanged();
	}
}
