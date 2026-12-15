using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/creators/cas")]
public class CasCycles : ComponentBase
{
	private CardLibraryIndexDto? index;

	private List<PreconCardDto>? precons;

	private string? indexError;

	private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "CAS cycles - Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page clx cas");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner");
		__builder.OpenElement(8, "header");
		__builder.AddAttribute(9, "class", "clx-head");
		__builder.OpenElement(10, "a");
		__builder.AddAttribute(11, "class", "clx-back t-label");
		__builder.AddAttribute(12, "href", "/creators");
		__builder.OpenComponent<Glyph>(13);
		__builder.AddComponentParameter(14, "Name", "chevron-right");
		__builder.AddComponentParameter(15, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(16, "Class", "clx-back__icon");
		__builder.CloseComponent();
		__builder.AddContent(17, " All creators");
		__builder.CloseElement();
		__builder.AddMarkupContent(18, "\n            ");
		__builder.AddMarkupContent(19, "<div class=\"page__eyebrow\">Custom content</div>\n            ");
		__builder.AddMarkupContent(20, "<h1 class=\"clx-title\">CAS cycles</h1>\n            ");
		__builder.OpenElement(21, "p");
		__builder.AddAttribute(22, "class", "t-small t-ink-3 clx-submit");
		__builder.AddMarkupContent(23, "\n                Each cycle the CAS community picks fan-made heroes and scenarios to play and review.\n                The ones coded here link to their cards. Every set is on the\n                ");
		__builder.OpenElement(24, "a");
		__builder.AddAttribute(25, "href", "https://steamcommunity.com/sharedfiles/filedetails/?id=3540485005");
		__builder.AddAttribute(26, "target", "_blank");
		__builder.AddAttribute(27, "rel", "noopener");
		__builder.AddContent(28, "CAS table for Tabletop Simulator");
		__builder.CloseElement();
		__builder.AddMarkupContent(29, ".\n            ");
		__builder.CloseElement();
		__builder.CloseElement();
		if (indexError != null)
		{
			__builder.OpenElement(30, "p");
			__builder.AddAttribute(31, "class", "t-prose t-ink-3");
			__builder.AddContent(32, indexError);
			__builder.CloseElement();
		}
		else
		{
			foreach (CasCatalog.Cycle item in CasCatalog.All)
			{
				__builder.OpenElement(33, "section");
				__builder.AddAttribute(34, "class", "clx-related cas-cycle");
				__builder.SetKey(item.Number);
				__builder.OpenElement(35, "h2");
				__builder.AddAttribute(36, "class", "clx-h2");
				__builder.OpenElement(37, "span");
				__builder.AddAttribute(38, "class", "t-label");
				__builder.AddContent(39, "Cycle ");
				__builder.AddContent(40, item.Number);
				__builder.AddMarkupContent(41, " · ");
				__builder.AddContent(42, item.Title);
				__builder.CloseElement();
				__builder.CloseElement();
				DateOnly? reviewsClose = item.ReviewsClose;
				if (reviewsClose.HasValue)
				{
					DateOnly valueOrDefault = reviewsClose.GetValueOrDefault();
					__builder.OpenElement(43, "p");
					__builder.AddAttribute(44, "class", "t-small t-ink-3 cas-cycle__note");
					__builder.AddContent(45, (valueOrDefault >= Today) ? "Reviews close" : "Reviews closed");
					__builder.AddContent(46, " ");
					__builder.AddContent(47, valueOrDefault.ToString("MMMM d, yyyy"));
					__builder.AddMarkupContent(48, ".\n                        ");
					__builder.CloseElement();
				}
				if (item.Note != null)
				{
					__builder.OpenElement(49, "p");
					__builder.AddAttribute(50, "class", "t-small t-ink-3 cas-cycle__note");
					__builder.AddContent(51, item.Note);
					__builder.CloseElement();
				}
				__builder.OpenElement(52, "div");
				__builder.AddAttribute(53, "class", "clx-tiles cas-tiles");
				foreach (CasCatalog.Set item2 in item.Sets.OrderBy((CasCatalog.Set s) => Array.IndexOf(CasCatalog.Categories, s.Category)))
				{
					CardLibraryEntryDto entry = Resolve(item2);
					string text = Href(item2, entry);
					if (text != null)
					{
						__builder.OpenElement(54, "div");
						__builder.SetKey(item2.Name);
						__builder.OpenElement(55, "a");
						__builder.AddAttribute(56, "class", "clx-tile cas-tile");
						__builder.AddAttribute(57, "href", text);
						__builder.AddContent(58, SetBody(item2, entry));
						__builder.CloseElement();
						__builder.AddMarkupContent(59, "\n                                    ");
						__builder.OpenElement(60, "div");
						__builder.AddAttribute(61, "class", "cas-tile__acts");
						if (item2.HeroId != null)
						{
							long? num = PreconDeck(entry);
							if (num.HasValue)
							{
								long deckId = num.GetValueOrDefault();
								__builder.OpenComponent<Button>(62);
								__builder.AddComponentParameter(63, "Weight", "primary");
								__builder.AddComponentParameter(64, "Size", "sm");
								__builder.AddComponentParameter(65, "Block", RuntimeHelpers.TypeCheck(value: true));
								__builder.AddComponentParameter(66, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
								{
									PlayPrecon(deckId);
								})));
								__builder.AddAttribute(67, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
								{
									renderTreeBuilder.AddContent(68, "Play precon");
								}));
								__builder.CloseComponent();
							}
							__builder.OpenComponent<Button>(69);
							__builder.AddComponentParameter(70, "Weight", "standard");
							__builder.AddComponentParameter(71, "Size", "sm");
							__builder.AddComponentParameter(72, "Block", RuntimeHelpers.TypeCheck(value: true));
							__builder.AddComponentParameter(73, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
							{
								BuildDeck(entry);
							})));
							__builder.AddAttribute(74, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
							{
								renderTreeBuilder.AddContent(75, "Build a deck");
							}));
							__builder.CloseComponent();
						}
						else
						{
							__builder.OpenComponent<Button>(76);
							__builder.AddComponentParameter(77, "Weight", "primary");
							__builder.AddComponentParameter(78, "Size", "sm");
							__builder.AddComponentParameter(79, "Block", RuntimeHelpers.TypeCheck(value: true));
							__builder.AddComponentParameter(80, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
							{
								PlayScenario(entry);
							})));
							__builder.AddAttribute(81, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
							{
								renderTreeBuilder.AddContent(82, "Play scenario");
							}));
							__builder.CloseComponent();
						}
						__builder.CloseElement();
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(83, "div");
						__builder.AddAttribute(84, "class", "clx-tile cas-tile is-off");
						__builder.SetKey(item2.Name);
						__builder.AddContent(85, SetBody(item2, entry));
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			index = await Http.GetFromJsonAsync<CardLibraryIndexDto>("api/library");
		}
		catch
		{
			indexError = "Could not load the CAS cycles. Try again in a moment.";
		}
		try
		{
			precons = await Http.GetFromJsonAsync<List<PreconCardDto>>("api/precons/catalog");
		}
		catch
		{
		}
	}

	private long? PreconDeck(CardLibraryEntryDto hero)
	{
		return precons?.FirstOrDefault((PreconCardDto p) => string.Equals(p.HeroName, hero.Name, StringComparison.OrdinalIgnoreCase) && p.DeckId.HasValue)?.DeckId;
	}

	private void PlayPrecon(long deckId)
	{
		Navigation.NavigateTo($"/?deck={deckId}");
	}

	private void BuildDeck(CardLibraryEntryDto hero)
	{
		Navigation.NavigateTo("/decks/new?hero=" + Uri.EscapeDataString(hero.Name));
	}

	private void PlayScenario(CardLibraryEntryDto villain)
	{
		Navigation.NavigateTo("/?villain=" + Uri.EscapeDataString(villain.Id), forceLoad: true);
	}

	private CardLibraryEntryDto? Resolve(CasCatalog.Set s)
	{
		if (index == null)
		{
			return null;
		}
		string h = s.HeroId;
		if (h != null)
		{
			return index.Heroes.FirstOrDefault((CardLibraryEntryDto e) => string.Equals(e.Id, h, StringComparison.OrdinalIgnoreCase));
		}
		string v = s.VillainId;
		if (v != null)
		{
			return index.Villains.FirstOrDefault((CardLibraryEntryDto e) => string.Equals(e.Id, v, StringComparison.OrdinalIgnoreCase));
		}
		return null;
	}

	private static string? Href(CasCatalog.Set s, CardLibraryEntryDto? entry)
	{
		if (entry != null)
		{
			if (s.HeroId == null)
			{
				return "/cards?villain=" + Uri.EscapeDataString(entry.Id);
			}
			return "/cards?hero=" + Uri.EscapeDataString(entry.Id);
		}
		return null;
	}

	private RenderFragment SetBody(CasCatalog.Set s, CardLibraryEntryDto? entry)
	{
		return (RenderTreeBuilder __builder) =>
		{
			__builder.OpenElement(86, "span");
			__builder.AddAttribute(87, "class", "clx-tile__art cas-tile__art");
			if (!string.IsNullOrEmpty(entry?.ImageUrl))
			{
				__builder.OpenElement(88, "img");
				__builder.AddAttribute(89, "src", entry.ImageUrl);
				__builder.AddAttribute(90, "alt");
				__builder.AddAttribute(91, "loading", "lazy");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(92, "span");
				__builder.AddAttribute(93, "class", "cas-tile__kind t-label");
				__builder.AddContent(94, s.Kind);
				__builder.CloseElement();
			}
			if (entry != null)
			{
				__builder.AddMarkupContent(95, "<span class=\"clx-pill clx-tile__pill\">Play here</span>");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(96, "\n        ");
			__builder.OpenElement(97, "span");
			__builder.AddAttribute(98, "class", "clx-tile__meta");
			__builder.OpenElement(99, "span");
			__builder.AddAttribute(100, "class", "clx-tile__name");
			__builder.AddContent(101, s.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(102, "\n            ");
			__builder.OpenElement(103, "span");
			__builder.AddAttribute(104, "class", "clx-tile__sub");
			__builder.OpenElement(105, "span");
			__builder.AddAttribute(106, "class", "clx-tile__ego");
			__builder.AddContent(107, s.Category);
			__builder.AddMarkupContent(108, " · ");
			__builder.AddContent(109, s.Kind);
			__builder.AddContent(110, " by ");
			__builder.AddContent(111, s.Designer);
			__builder.CloseElement();
			__builder.CloseElement();
			if (s.Blurb != null)
			{
				__builder.OpenElement(112, "span");
				__builder.AddAttribute(113, "class", "t-small t-ink-3 cas-tile__blurb");
				__builder.AddContent(114, s.Blurb);
				__builder.CloseElement();
			}
			if (entry == null)
			{
				__builder.AddMarkupContent(115, "<span class=\"t-small t-ink-3 cas-tile__status\">Not on this site yet</span>");
			}
			__builder.CloseElement();
		};
	}
}
