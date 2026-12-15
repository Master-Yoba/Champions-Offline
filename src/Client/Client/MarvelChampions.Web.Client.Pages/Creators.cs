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
[Route("/creators")]
[Route("/creators/{Slug}")]
public class Creators : ComponentBase
{
	private sealed record Shown(List<CardLibraryEntryDto> Heroes, List<CardLibraryEntryDto> Villains, List<CardLibraryEntryDto> Sets, List<CreatorCatalog.Campaign> Campaigns, string? FirstArt)
	{
		public int Total => Heroes.Count + Villains.Count + Sets.Count + Campaigns.Count;
	}

	private sealed record TileModel(string Name, string? ImageUrl, string Href, string Sub, CasCatalog.Cycle? Cas = null);

	private CardLibraryIndexDto? index;

	private string? indexError;

	[Parameter]
	public string? Slug { get; set; }

	private CreatorCatalog.Creator? Selected => CreatorCatalog.Find(Slug);

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, Selected?.Name ?? "Creators");
			renderTreeBuilder.AddContent(3, " - Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(4, "\n\n\n");
		__builder.OpenElement(5, "div");
		__builder.AddAttribute(6, "class", "page clx");
		__builder.OpenElement(7, "div");
		__builder.AddAttribute(8, "class", "page__inner");
		if (Slug != null && (object)Selected == null)
		{
			__builder.OpenElement(9, "a");
			__builder.AddAttribute(10, "class", "clx-back t-label");
			__builder.AddAttribute(11, "href", "/creators");
			__builder.OpenComponent<Glyph>(12);
			__builder.AddComponentParameter(13, "Name", "chevron-right");
			__builder.AddComponentParameter(14, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.AddComponentParameter(15, "Class", "clx-back__icon");
			__builder.CloseComponent();
			__builder.AddContent(16, " All creators");
			__builder.CloseElement();
			__builder.AddMarkupContent(17, "\n            ");
			__builder.AddMarkupContent(18, "<p class=\"t-prose t-ink-3\">There is no creator by that name.</p>");
		}
		else
		{
			CreatorCatalog.Creator creator = Selected;
			if ((object)creator != null)
			{
				Shown shown = Resolve(creator);
				__builder.OpenElement(19, "header");
				__builder.AddAttribute(20, "class", "clx-head");
				__builder.OpenElement(21, "a");
				__builder.AddAttribute(22, "class", "clx-back t-label");
				__builder.AddAttribute(23, "href", "/creators");
				__builder.OpenComponent<Glyph>(24);
				__builder.AddComponentParameter(25, "Name", "chevron-right");
				__builder.AddComponentParameter(26, "Size", RuntimeHelpers.TypeCheck(14));
				__builder.AddComponentParameter(27, "Class", "clx-back__icon");
				__builder.CloseComponent();
				__builder.AddContent(28, " All creators");
				__builder.CloseElement();
				__builder.AddMarkupContent(29, "\n                ");
				__builder.AddMarkupContent(30, "<div class=\"page__eyebrow\">Creator</div>\n                ");
				__builder.OpenElement(31, "h1");
				__builder.AddAttribute(32, "class", "clx-title");
				__builder.AddContent(33, creator.Name);
				__builder.CloseElement();
				if (index != null)
				{
					__builder.OpenElement(34, "div");
					__builder.AddAttribute(35, "class", "clx-facts");
					foreach (var (num, textContent) in Counts(shown))
					{
						__builder.OpenElement(36, "span");
						__builder.OpenElement(37, "b");
						__builder.AddAttribute(38, "class", "t-num");
						__builder.AddContent(39, num);
						__builder.CloseElement();
						__builder.AddContent(40, " ");
						__builder.AddContent(41, textContent);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if (creator.HubUrl != null)
				{
					__builder.OpenElement(42, "div");
					__builder.AddAttribute(43, "style", "margin-top: 16px");
					__builder.OpenComponent<Button>(44);
					__builder.AddComponentParameter(45, "Weight", "standard");
					__builder.AddComponentParameter(46, "Href", RuntimeHelpers.TypeCheck(creator.HubUrl));
					__builder.AddAttribute(47, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(48, creator.HubLabel);
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (index == null)
				{
					__builder.AddContent(49, Skeleton(indexError));
				}
				else
				{
					__builder.AddContent(50, Section("Heroes", shown.Heroes.Select((CardLibraryEntryDto h) => Tile(h.Name, h.ImageUrl, "/cards?hero=" + Uri.EscapeDataString(h.Id), Cards(h.CardCount), CasCatalog.ForHero(h.Id)))));
					__builder.AddContent(51, Section("Scenarios", shown.Villains.Select((CardLibraryEntryDto v) => Tile(v.Name, v.ImageUrl, "/cards?villain=" + Uri.EscapeDataString(v.Id), Cards(v.CardCount), CasCatalog.ForVillain(v.Id)))));
					__builder.AddContent(52, Section("Modular sets", shown.Sets.Select((CardLibraryEntryDto s) => Tile(Plain(s.Name), s.ImageUrl, "/cards?set=" + Uri.EscapeDataString(s.Id), Cards(s.CardCount)))));
					__builder.AddContent(53, Section("Campaigns", shown.Campaigns.Select((CreatorCatalog.Campaign c) => Tile(c.Title, CampaignArt(c), "/campaigns/" + Uri.EscapeDataString(c.Id), "Campaign"))));
				}
			}
			else
			{
				__builder.AddMarkupContent(54, "<header class=\"clx-head\"><div class=\"page__eyebrow\">Custom content</div>\n                <h1 class=\"clx-title\">Creators</h1>\n                <p class=\"t-small t-ink-3 clx-submit\">\n                    If you've designed a hero, scenario or modular set, <a href=\"/creators/submit\">send in the card images</a>\n                    to have it coded and playable here. Already sent something in? <a href=\"/creators/mine\">My submissions</a>\n                    shows where it stands. It's in the account menu too.\n                </p>\n                <p class=\"t-small t-ink-3 clx-submit\">\n                    Decks built with these heroes share like any other deck, each with its own page.\n                    List yours on <a href=\"/decks/shared\">shared decks</a> so others can find it.\n                </p>\n                <p class=\"t-small t-ink-3 clx-submit\"><a href=\"/creators/cas\">CAS cycles</a> lists each cycle's spotlight sets and which ones you can play here.\n                </p></header>");
				if (index == null)
				{
					__builder.AddContent(55, Skeleton(indexError));
				}
				else
				{
					__builder.OpenElement(56, "div");
					__builder.AddAttribute(57, "class", "clx-tiles");
					foreach (CreatorCatalog.Creator item in CreatorCatalog.All.OrderBy((CreatorCatalog.Creator c) => c.Name, StringComparer.OrdinalIgnoreCase))
					{
						Shown shown2 = Resolve(item);
						if (shown2.Total != 0)
						{
							__builder.OpenElement(58, "a");
							__builder.AddAttribute(59, "class", "clx-tile");
							__builder.AddAttribute(60, "href", "/creators/" + item.Slug);
							__builder.SetKey(item.Slug);
							__builder.OpenElement(61, "span");
							__builder.AddAttribute(62, "class", "clx-tile__art");
							string firstArt = shown2.FirstArt;
							if (firstArt != null)
							{
								__builder.OpenElement(63, "img");
								__builder.AddAttribute(64, "src", firstArt);
								__builder.AddAttribute(65, "alt");
								__builder.AddAttribute(66, "loading", "lazy");
								__builder.CloseElement();
							}
							__builder.CloseElement();
							__builder.AddMarkupContent(67, "\n                            ");
							__builder.OpenElement(68, "span");
							__builder.AddAttribute(69, "class", "clx-tile__meta");
							__builder.OpenElement(70, "span");
							__builder.AddAttribute(71, "class", "clx-tile__name");
							__builder.AddContent(72, item.Name);
							__builder.CloseElement();
							__builder.AddMarkupContent(73, "\n                                ");
							__builder.OpenElement(74, "span");
							__builder.AddAttribute(75, "class", "clx-tile__sub");
							__builder.OpenElement(76, "span");
							__builder.AddAttribute(77, "class", "clx-tile__count");
							__builder.AddContent(78, string.Join(" · ", from x in Counts(shown2)
								select $"{x.N} {x.Label}"));
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.CloseElement();
						}
					}
					__builder.CloseElement();
				}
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
			indexError = "Could not load the creators. Try again in a moment.";
		}
	}

	private Shown Resolve(CreatorCatalog.Creator c)
	{
		List<CardLibraryEntryDto> list = Pick(index?.Heroes, c.Heroes);
		List<CardLibraryEntryDto> list2 = Pick(index?.Villains, c.Villains);
		List<CardLibraryEntryDto> list3 = Pick(index?.Sets, c.Sets);
		List<CreatorCatalog.Campaign> list4 = c.Campaigns.ToList();
		string firstArt = (from e in list.Concat(list2).Concat(list3)
			select e.ImageUrl).FirstOrDefault((string u) => !string.IsNullOrEmpty(u)) ?? list4.Select(CampaignArt).FirstOrDefault((string u) => u != null);
		return new Shown(list, list2, list3, list4, firstArt);
		static List<CardLibraryEntryDto> Pick(List<CardLibraryEntryDto>? from, string[] ids)
		{
			return ids.Select((string id) => from?.FirstOrDefault((CardLibraryEntryDto e) => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase))).OfType<CardLibraryEntryDto>().ToList();
		}
	}

	private string? CampaignArt(CreatorCatalog.Campaign c)
	{
		return index?.Villains.FirstOrDefault((CardLibraryEntryDto v) => string.Equals(v.Id, c.ArtVillainId, StringComparison.OrdinalIgnoreCase))?.ImageUrl ?? VillainArt.For(c.ArtVillainId);
	}

	private static IEnumerable<(int N, string Label)> Counts(Shown s)
	{
		if (s.Heroes.Count > 0)
		{
			yield return (N: s.Heroes.Count, Label: (s.Heroes.Count == 1) ? "hero" : "heroes");
		}
		if (s.Villains.Count > 0)
		{
			yield return (N: s.Villains.Count, Label: (s.Villains.Count == 1) ? "scenario" : "scenarios");
		}
		if (s.Sets.Count > 0)
		{
			yield return (N: s.Sets.Count, Label: (s.Sets.Count == 1) ? "modular set" : "modular sets");
		}
		if (s.Campaigns.Count > 0)
		{
			yield return (N: s.Campaigns.Count, Label: (s.Campaigns.Count == 1) ? "campaign" : "campaigns");
		}
	}

	private static string Cards(int n)
	{
		if (n != 1)
		{
			return $"{n} cards";
		}
		return "1 card";
	}

	private static string Plain(string name)
	{
		if (!name.EndsWith(" (Custom)", StringComparison.OrdinalIgnoreCase))
		{
			return name;
		}
		int length = " (Custom)".Length;
		return name.Substring(0, name.Length - length);
	}

	private static TileModel Tile(string name, string? image, string href, string sub, CasCatalog.Cycle? cas = null)
	{
		return new TileModel(name, image, href, sub, cas);
	}

	private static RenderFragment Section(string title, IEnumerable<TileModel> tiles)
	{
		return (RenderTreeBuilder __builder) =>
		{
			List<TileModel> list = tiles.ToList();
			if (list.Count != 0)
			{
				__builder.OpenElement(79, "section");
				__builder.AddAttribute(80, "class", "clx-related");
				__builder.OpenElement(81, "h2");
				__builder.AddAttribute(82, "class", "clx-h2");
				__builder.OpenElement(83, "span");
				__builder.AddAttribute(84, "class", "t-label");
				__builder.AddContent(85, title);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(86, "\n            ");
				__builder.OpenElement(87, "div");
				__builder.AddAttribute(88, "class", "clx-tiles");
				foreach (TileModel item in list)
				{
					__builder.OpenElement(89, "a");
					__builder.AddAttribute(90, "class", "clx-tile");
					__builder.AddAttribute(91, "href", item.Href);
					__builder.SetKey(item.Href);
					__builder.OpenElement(92, "span");
					__builder.AddAttribute(93, "class", "clx-tile__art");
					if (!string.IsNullOrEmpty(item.ImageUrl))
					{
						__builder.OpenElement(94, "img");
						__builder.AddAttribute(95, "src", item.ImageUrl);
						__builder.AddAttribute(96, "alt");
						__builder.AddAttribute(97, "loading", "lazy");
						__builder.CloseElement();
					}
					CasCatalog.Cycle cas = item.Cas;
					if ((object)cas != null)
					{
						__builder.OpenElement(98, "span");
						__builder.AddAttribute(99, "class", "clx-pill clx-tile__pill");
						__builder.AddContent(100, CasCatalog.Pill(cas));
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(101, "\n                        ");
					__builder.OpenElement(102, "span");
					__builder.AddAttribute(103, "class", "clx-tile__meta");
					__builder.OpenElement(104, "span");
					__builder.AddAttribute(105, "class", "clx-tile__name");
					__builder.AddContent(106, item.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(107, "\n                            ");
					__builder.OpenElement(108, "span");
					__builder.AddAttribute(109, "class", "clx-tile__sub");
					__builder.OpenElement(110, "span");
					__builder.AddAttribute(111, "class", "clx-tile__count");
					__builder.AddContent(112, item.Sub);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
		};
	}

	private static RenderFragment Skeleton(string? error)
	{
		return (RenderTreeBuilder __builder) =>
		{
			if (error != null)
			{
				__builder.OpenElement(113, "p");
				__builder.AddAttribute(114, "class", "t-prose t-ink-3");
				__builder.AddContent(115, error);
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(116, "div");
				__builder.AddAttribute(117, "class", "clx-tiles");
				for (int i = 0; i < 8; i++)
				{
					__builder.AddMarkupContent(118, "<div class=\"clx-skel clx-skel--tile\"></div>");
				}
				__builder.CloseElement();
			}
		};
	}
}
