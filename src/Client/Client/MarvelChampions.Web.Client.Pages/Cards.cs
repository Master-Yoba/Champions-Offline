using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.Library;
using MarvelChampions.Web.Client.Components.UI;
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
[Route("/cards")]
public class Cards : ComponentBase
{
	private CardLibraryIndexDto? index;

	private string? indexError;

	private CardLibraryDetailDto? detail;

	private bool detailLoading;

	private string? _loadedKey;

	private string search = "";

	private bool sortAz;

	private List<CardViewer.ViewerCard> viewerCards = new List<CardViewer.ViewerCard>();

	private int viewIndex = -1;

	private ElementReference[] sectionRefs = Array.Empty<ElementReference>();

	[SupplyParameterFromQuery(Name = "tab")]
	public string? TabQuery { get; set; }

	[SupplyParameterFromQuery(Name = "hero")]
	public string? HeroQuery { get; set; }

	[SupplyParameterFromQuery(Name = "villain")]
	public string? VillainQuery { get; set; }

	[SupplyParameterFromQuery(Name = "set")]
	public string? SetQuery { get; set; }

	private string Tab
	{
		get
		{
			string tabQuery = TabQuery;
			if ((!(tabQuery == "villains") && !(tabQuery == "sets")) || 1 == 0)
			{
				return "heroes";
			}
			return TabQuery;
		}
	}

	private string? Selected => HeroQuery ?? VillainQuery ?? SetQuery;

	private string SelectedKind
	{
		get
		{
			if (HeroQuery == null)
			{
				if (VillainQuery == null)
				{
					return "sets";
				}
				return "villains";
			}
			return "heroes";
		}
	}

	private IEnumerable<CardLibraryEntryDto> Filtered => from e in Entries(Tab)
		where string.IsNullOrWhiteSpace(search) || e.Name.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) || e.Subtitle.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)
		select e;

	[Inject]
	private CustomContentFilter Custom { get; set; }

	[Inject]
	private NavigationManager Nav { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, detail?.Name ?? "Cards");
			renderTreeBuilder.AddContent(3, " - Marvel Champions");
		}));
		__builder.CloseComponent();
		if (Selected != null)
		{
			if (detailLoading)
			{
				__builder.AddMarkupContent(4, "<div class=\"page\"><div class=\"page__inner\"><div class=\"clx-skel clx-skel--hero\"></div></div></div>");
				return;
			}
			if (detail == null)
			{
				__builder.OpenElement(5, "div");
				__builder.AddAttribute(6, "class", "page");
				__builder.OpenElement(7, "div");
				__builder.AddAttribute(8, "class", "page__inner");
				__builder.OpenElement(9, "a");
				__builder.AddAttribute(10, "class", "clx-back t-label");
				__builder.AddAttribute(11, "href", "/cards?tab=" + SelectedKind);
				__builder.OpenComponent<Glyph>(12);
				__builder.AddComponentParameter(13, "Name", "chevron-right");
				__builder.AddComponentParameter(14, "Size", RuntimeHelpers.TypeCheck(14));
				__builder.AddComponentParameter(15, "Class", "clx-back__icon");
				__builder.CloseComponent();
				__builder.AddContent(16, " All ");
				__builder.AddContent(17, TabLabel(SelectedKind).ToLowerInvariant());
				__builder.CloseElement();
				__builder.AddMarkupContent(18, "\n                ");
				__builder.AddMarkupContent(19, "<p class=\"t-prose t-ink-3\">There is nothing here by that name.</p>");
				__builder.CloseElement();
				__builder.CloseElement();
				return;
			}
			List<CardLibraryCardDto> list = Covers(detail);
			__builder.OpenElement(20, "section");
			__builder.AddAttribute(21, "class", "clx-hero");
			string text = list.FirstOrDefault()?.ImageUrl;
			if (text != null)
			{
				__builder.OpenElement(22, "div");
				__builder.AddAttribute(23, "class", "clx-hero__bg");
				__builder.AddAttribute(24, "style", "background-image: url('" + text + "')");
				__builder.AddAttribute(25, "aria-hidden", "true");
				__builder.CloseElement();
			}
			__builder.OpenElement(26, "div");
			__builder.AddAttribute(27, "class", "page__inner clx-hero__inner");
			__builder.OpenElement(28, "a");
			__builder.AddAttribute(29, "class", "clx-back t-label");
			__builder.AddAttribute(30, "href", "/cards?tab=" + SelectedKind);
			__builder.OpenComponent<Glyph>(31);
			__builder.AddComponentParameter(32, "Name", "chevron-right");
			__builder.AddComponentParameter(33, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.AddComponentParameter(34, "Class", "clx-back__icon");
			__builder.CloseComponent();
			__builder.AddContent(35, " All ");
			__builder.AddContent(36, TabLabel(SelectedKind).ToLowerInvariant());
			__builder.CloseElement();
			__builder.AddMarkupContent(37, "\n                ");
			__builder.OpenElement(38, "div");
			__builder.AddAttribute(39, "class", "clx-hero__grid");
			__builder.OpenElement(40, "div");
			__builder.AddAttribute(41, "class", "clx-hero__covers clx-hero__covers--" + list.Count);
			foreach (CardLibraryCardDto cover in list)
			{
				__builder.OpenElement(42, "button");
				__builder.AddAttribute(43, "type", "button");
				__builder.AddAttribute(44, "class", "clx-cover " + (CardShape.IsWide(cover.Type) ? "is-wide" : ""));
				__builder.AddAttribute(45, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Open(cover);
				}));
				__builder.AddAttribute(46, "aria-label", "View " + cover.Name);
				__builder.OpenElement(47, "img");
				__builder.AddAttribute(48, "src", cover.ImageUrl);
				__builder.AddAttribute(49, "alt");
				__builder.AddAttribute(50, "onload", CardShape.IsWide(cover.Type) ? "mcUpright(this)" : null);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(51, "\n                    ");
			__builder.OpenElement(52, "div");
			__builder.AddAttribute(53, "class", "clx-hero__text");
			__builder.OpenElement(54, "div");
			__builder.AddAttribute(55, "class", "page__eyebrow");
			__builder.AddContent(56, KindLabel(detail.Kind));
			if (detail.IsCustom)
			{
				__builder.AddMarkupContent(57, "<span class=\"clx-pill\">Custom</span>");
			}
			CasCatalog.Cycle cycle = CasFor(SelectedKind, Selected);
			if ((object)cycle != null)
			{
				__builder.OpenElement(58, "a");
				__builder.AddAttribute(59, "class", "clx-pill");
				__builder.AddAttribute(60, "href", "/creators/cas");
				__builder.AddContent(61, "CAS cycle ");
				__builder.AddContent(62, cycle.Number);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(63, "\n                        ");
			__builder.OpenElement(64, "h1");
			__builder.AddAttribute(65, "class", "clx-title");
			__builder.AddContent(66, detail.Name);
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(detail.Subtitle))
			{
				__builder.OpenElement(67, "p");
				__builder.AddAttribute(68, "class", "clx-subtitle");
				__builder.AddContent(69, detail.Subtitle);
				__builder.CloseElement();
			}
			if (detail.Rules.Count > 0)
			{
				__builder.OpenElement(70, "dl");
				__builder.AddAttribute(71, "class", "clx-rules");
				foreach (CardLibraryRuleDto rule in detail.Rules)
				{
					__builder.OpenElement(72, "div");
					__builder.AddAttribute(73, "class", "clx-rule");
					__builder.OpenElement(74, "dt");
					__builder.AddContent(75, rule.Term);
					__builder.CloseElement();
					__builder.OpenElement(76, "dd");
					__builder.AddContent(77, rule.Text);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.OpenElement(78, "div");
			__builder.AddAttribute(79, "class", "clx-facts");
			__builder.OpenElement(80, "span");
			__builder.OpenElement(81, "b");
			__builder.AddAttribute(82, "class", "t-num");
			__builder.AddContent(83, viewerCards.Sum((CardViewer.ViewerCard c) => c.Quantity));
			__builder.CloseElement();
			__builder.AddContent(84, " cards");
			__builder.CloseElement();
			__builder.AddMarkupContent(85, "\n                            ");
			__builder.OpenElement(86, "span");
			__builder.OpenElement(87, "b");
			__builder.AddAttribute(88, "class", "t-num");
			__builder.AddContent(89, viewerCards.Count);
			__builder.CloseElement();
			__builder.AddContent(90, " different");
			__builder.CloseElement();
			__builder.AddMarkupContent(91, "\n                            ");
			__builder.OpenElement(92, "span");
			__builder.OpenElement(93, "b");
			__builder.AddAttribute(94, "class", "t-num");
			__builder.AddContent(95, detail.Sections.Count);
			__builder.CloseElement();
			__builder.AddContent(96, " ");
			__builder.AddContent(97, (detail.Sections.Count == 1) ? "section" : "sections");
			__builder.CloseElement();
			__builder.CloseElement();
			if (detail.Sections.Any((CardLibrarySectionDto s) => !s.FixedOrder && s.Cards.Count > 1))
			{
				__builder.OpenElement(98, "div");
				__builder.AddAttribute(99, "class", "clx-filter clx-order");
				__builder.AddAttribute(100, "role", "group");
				__builder.AddAttribute(101, "aria-label", "Card order");
				(bool, string)[] array = new (bool, string)[2]
				{
					(false, "Set order"),
					(true, "A-Z")
				};
				for (int num = 0; num < array.Length; num++)
				{
					var (az, textContent) = array[num];
					__builder.OpenElement(102, "button");
					__builder.AddAttribute(103, "type", "button");
					__builder.AddAttribute(104, "class", "clx-filter__opt " + ((sortAz == az) ? "is-on" : ""));
					__builder.AddAttribute(105, "aria-pressed", (sortAz == az) ? "true" : "false");
					__builder.AddAttribute(106, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						SetOrder(az);
					}));
					__builder.AddContent(107, textContent);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (detail.Sections.Count > 1)
			{
				__builder.OpenElement(108, "nav");
				__builder.AddAttribute(109, "class", "clx-jump");
				__builder.AddAttribute(110, "aria-label", "Sections");
				foreach (var item7 in detail.Sections.Select((CardLibrarySectionDto s, int i) => (s: s, i: i)))
				{
					CardLibrarySectionDto item = item7.s;
					int item2 = item7.i;
					int n = item2;
					__builder.OpenElement(111, "button");
					__builder.AddAttribute(112, "type", "button");
					__builder.AddAttribute(113, "class", "clx-chip");
					__builder.AddAttribute(114, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => JumpTo(n)));
					__builder.AddContent(115, item.Title);
					__builder.AddContent(116, " ");
					__builder.OpenElement(117, "span");
					__builder.AddAttribute(118, "class", "clx-chip__n");
					__builder.AddContent(119, item.Cards.Sum((CardLibraryCardDto c) => c.Quantity));
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(120, "div");
			__builder.AddAttribute(121, "class", "page clx-body");
			__builder.OpenElement(122, "div");
			__builder.AddAttribute(123, "class", "page__inner");
			if (detail.Related.Count > 0)
			{
				__builder.OpenElement(124, "section");
				__builder.AddAttribute(125, "class", "clx-related");
				__builder.OpenElement(126, "h2");
				__builder.AddAttribute(127, "class", "clx-h2");
				__builder.OpenElement(128, "span");
				__builder.AddAttribute(129, "class", "t-label");
				__builder.AddContent(130, (detail.Kind == "villain") ? "Encounter sets" : "Scenarios");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(131, "\n                        ");
				__builder.OpenElement(132, "div");
				__builder.AddAttribute(133, "class", "clx-links");
				foreach (CardLibraryLinkDto item8 in detail.Related)
				{
					__builder.OpenElement(134, "a");
					__builder.AddAttribute(135, "class", "clx-link");
					__builder.AddAttribute(136, "href", Href((item8.Kind == "villain") ? "villains" : "sets", item8.Id));
					__builder.OpenElement(137, "span");
					__builder.AddAttribute(138, "class", "clx-link__art");
					if (!string.IsNullOrEmpty(item8.ImageUrl))
					{
						__builder.OpenElement(139, "img");
						__builder.AddAttribute(140, "src", item8.ImageUrl);
						__builder.AddAttribute(141, "alt");
						__builder.AddAttribute(142, "loading", "lazy");
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(143, "\n                                    ");
					__builder.OpenElement(144, "span");
					__builder.AddAttribute(145, "class", "clx-link__text");
					__builder.OpenElement(146, "span");
					__builder.AddAttribute(147, "class", "clx-link__name");
					__builder.AddContent(148, item8.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(149, "\n                                        ");
					__builder.OpenElement(150, "span");
					__builder.AddAttribute(151, "class", "clx-link__role");
					__builder.AddContent(152, item8.Role);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			int num2 = 0;
			foreach (var item9 in detail.Sections.Select((CardLibrarySectionDto s, int i) => (s: s, i: i)))
			{
				CardLibrarySectionDto item3 = item9.s;
				int item4 = item9.i;
				int num3 = num2;
				int sectionIndex = item4;
				num2 += item3.Cards.Count;
				__builder.OpenElement(153, "section");
				__builder.AddAttribute(154, "class", "clx-section");
				__builder.OpenElement(155, "h2");
				__builder.AddAttribute(156, "class", "clx-h2");
				__builder.AddAttribute(157, "tabindex", "-1");
				__builder.AddElementReferenceCapture(158, (ElementReference __value) =>
				{
					sectionRefs[sectionIndex] = __value;
				});
				__builder.OpenElement(159, "span");
				__builder.AddAttribute(160, "class", "t-label");
				__builder.AddContent(161, item3.Title);
				__builder.CloseElement();
				__builder.AddMarkupContent(162, "\n                            ");
				__builder.OpenElement(163, "span");
				__builder.AddAttribute(164, "class", "clx-h2__n t-num");
				__builder.AddContent(165, item3.Cards.Sum((CardLibraryCardDto c) => c.Quantity));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(166, "\n                        ");
				__builder.OpenElement(167, "div");
				__builder.AddAttribute(168, "class", "clx-grid");
				foreach (var item10 in Ordered(item3).Select((CardLibraryCardDto c, int j) => (c: c, j: j)))
				{
					CardLibraryCardDto item5 = item10.c;
					int item6 = item10.j;
					int at = num3 + item6;
					__builder.OpenElement(169, "button");
					__builder.AddAttribute(170, "type", "button");
					__builder.AddAttribute(171, "class", "clx-card " + (CardShape.IsWide(item5.Type) ? "is-wide" : ""));
					__builder.AddAttribute(172, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						viewIndex = at;
					}));
					__builder.AddAttribute(173, "aria-label", "View " + item5.Name);
					__builder.SetKey(item3.Title + item5.Id + "#" + item6);
					__builder.OpenElement(174, "span");
					__builder.AddAttribute(175, "class", "clx-card__art");
					if (!string.IsNullOrEmpty(item5.ImageUrl))
					{
						__builder.OpenElement(176, "img");
						__builder.AddAttribute(177, "src", item5.ImageUrl);
						__builder.AddAttribute(178, "alt");
						__builder.AddAttribute(179, "loading", "lazy");
						__builder.AddAttribute(180, "onload", CardShape.IsWide(item5.Type) ? "mcUpright(this)" : null);
						__builder.CloseElement();
					}
					if (item5.Quantity > 1)
					{
						__builder.OpenElement(181, "span");
						__builder.AddAttribute(182, "class", "clx-card__qty");
						__builder.AddContent(183, "×");
						__builder.AddContent(184, item5.Quantity);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(185, "\n                                    ");
					__builder.OpenElement(186, "span");
					__builder.AddAttribute(187, "class", "clx-card__name");
					__builder.AddContent(188, item5.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenComponent<CardViewer>(189);
			__builder.AddComponentParameter(190, "Cards", RuntimeHelpers.TypeCheck(viewerCards));
			__builder.AddComponentParameter(191, "Index", RuntimeHelpers.TypeCheck(viewIndex));
			__builder.AddComponentParameter(192, "IndexChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (int i) =>
			{
				viewIndex = i;
			})));
			__builder.CloseComponent();
			return;
		}
		__builder.OpenElement(193, "div");
		__builder.AddAttribute(194, "class", "page clx");
		__builder.OpenElement(195, "div");
		__builder.AddAttribute(196, "class", "page__inner");
		__builder.OpenElement(197, "header");
		__builder.AddAttribute(198, "class", "clx-head");
		__builder.AddMarkupContent(199, "<div class=\"page__eyebrow\">Library</div>\n                ");
		__builder.AddMarkupContent(200, "<h1 class=\"clx-title\">Cards</h1>\n                ");
		__builder.AddMarkupContent(201, "<p class=\"clx-lede\">Every hero, villain and modular set you can play here, with every one of its cards.</p>");
		if (index != null)
		{
			__builder.OpenElement(202, "div");
			__builder.AddAttribute(203, "class", "clx-facts");
			__builder.OpenElement(204, "span");
			__builder.OpenElement(205, "b");
			__builder.AddAttribute(206, "class", "t-num");
			__builder.AddContent(207, index.Heroes.Count);
			__builder.CloseElement();
			__builder.AddContent(208, " heroes");
			__builder.CloseElement();
			__builder.AddMarkupContent(209, "\n                        ");
			__builder.OpenElement(210, "span");
			__builder.OpenElement(211, "b");
			__builder.AddAttribute(212, "class", "t-num");
			__builder.AddContent(213, index.Villains.Count);
			__builder.CloseElement();
			__builder.AddContent(214, " scenarios");
			__builder.CloseElement();
			__builder.AddMarkupContent(215, "\n                        ");
			__builder.OpenElement(216, "span");
			__builder.OpenElement(217, "b");
			__builder.AddAttribute(218, "class", "t-num");
			__builder.AddContent(219, index.Sets.Count);
			__builder.CloseElement();
			__builder.AddContent(220, " modular sets");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(221, "\n\n            ");
		__builder.OpenElement(222, "div");
		__builder.AddAttribute(223, "class", "clx-toolbar");
		__builder.OpenElement(224, "div");
		__builder.AddAttribute(225, "class", "clx-tabs");
		__builder.AddAttribute(226, "role", "tablist");
		string[] array2 = new string[3] { "heroes", "villains", "sets" };
		foreach (string tab in array2)
		{
			__builder.OpenElement(227, "button");
			__builder.AddAttribute(228, "type", "button");
			__builder.AddAttribute(229, "role", "tab");
			__builder.AddAttribute(230, "aria-selected", (Tab == tab) ? "true" : "false");
			__builder.AddAttribute(231, "class", "clx-tab " + ((Tab == tab) ? "is-on" : ""));
			__builder.AddAttribute(232, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetTab(tab);
			}));
			__builder.AddContent(233, TabLabel(tab));
			__builder.AddContent(234, " ");
			__builder.OpenElement(235, "span");
			__builder.AddAttribute(236, "class", "clx-tab__n");
			__builder.AddContent(237, Entries(tab).Count);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(238, "\n                ");
		__builder.OpenElement(239, "div");
		__builder.AddAttribute(240, "class", "clx-tools");
		__builder.OpenElement(241, "label");
		__builder.AddAttribute(242, "class", "clx-search");
		__builder.OpenComponent<Glyph>(243);
		__builder.AddComponentParameter(244, "Name", "search");
		__builder.AddComponentParameter(245, "Size", RuntimeHelpers.TypeCheck(16));
		__builder.AddComponentParameter(246, "Class", "clx-search__icon");
		__builder.CloseComponent();
		__builder.AddMarkupContent(247, "\n                        ");
		__builder.OpenElement(248, "input");
		__builder.AddAttribute(249, "placeholder", "Search " + TabLabel(Tab).ToLowerInvariant());
		__builder.AddAttribute(250, "aria-label", "Search");
		__builder.AddAttribute(251, "value", BindConverter.FormatValue(search));
		__builder.AddAttribute(252, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			search = __value;
		}, search));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(search))
		{
			__builder.OpenElement(253, "button");
			__builder.AddAttribute(254, "type", "button");
			__builder.AddAttribute(255, "class", "clx-search__clear");
			__builder.AddAttribute(256, "aria-label", "Clear search");
			__builder.AddAttribute(257, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				search = string.Empty;
			}));
			__builder.OpenComponent<Glyph>(258);
			__builder.AddComponentParameter(259, "Name", "close");
			__builder.AddComponentParameter(260, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		if (index == null)
		{
			if (indexError != null)
			{
				__builder.OpenElement(261, "p");
				__builder.AddAttribute(262, "class", "t-prose t-ink-3");
				__builder.AddContent(263, indexError);
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(264, "div");
				__builder.AddAttribute(265, "class", "clx-tiles");
				for (int num4 = 0; num4 < 12; num4++)
				{
					__builder.AddMarkupContent(266, "<div class=\"clx-skel clx-skel--tile\"></div>");
				}
				__builder.CloseElement();
			}
		}
		else
		{
			List<CardLibraryEntryDto> list2 = Filtered.ToList();
			if (list2.Count == 0)
			{
				__builder.OpenElement(267, "div");
				__builder.AddAttribute(268, "class", "clx-empty");
				__builder.OpenElement(269, "p");
				__builder.AddAttribute(270, "class", "t-prose");
				__builder.AddMarkupContent(271, "Nothing matches “");
				__builder.AddContent(272, search.Trim());
				__builder.AddMarkupContent(273, "”.");
				__builder.CloseElement();
				__builder.AddMarkupContent(274, "\n                        ");
				__builder.OpenElement(275, "button");
				__builder.AddAttribute(276, "type", "button");
				__builder.AddAttribute(277, "class", "clx-chip");
				__builder.AddAttribute(278, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)Reset));
				__builder.AddContent(279, "Clear the search");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(280, "div");
			__builder.AddAttribute(281, "class", "clx-tiles");
			foreach (CardLibraryEntryDto item11 in list2.Where((CardLibraryEntryDto e) => !e.IsCustom))
			{
				__builder.AddContent(282, Tile(item11));
			}
			__builder.CloseElement();
			if (list2.Any((CardLibraryEntryDto e) => e.IsCustom))
			{
				__builder.OpenElement(283, "div");
				__builder.AddAttribute(284, "class", "clx-group");
				__builder.AddMarkupContent(285, "<h2 class=\"t-label\">Custom <span class=\"t-ink-3\">fan-made</span></h2>\n                        ");
				__builder.OpenComponent<Button>(286);
				__builder.AddComponentParameter(287, "Weight", "quiet");
				__builder.AddComponentParameter(288, "Size", "sm");
				__builder.AddComponentParameter(289, "Href", "/creators");
				__builder.AddAttribute(290, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(291, "By creator");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.AddMarkupContent(292, "\n                    ");
				__builder.OpenElement(293, "div");
				__builder.AddAttribute(294, "class", "clx-tiles");
				foreach (CardLibraryEntryDto item12 in list2.Where((CardLibraryEntryDto e) => e.IsCustom))
				{
					__builder.AddContent(295, Tile(item12));
				}
				__builder.CloseElement();
			}
			if (Entries(Tab, includeHidden: true).Any((CardLibraryEntryDto e) => e.IsCustom))
			{
				__builder.OpenComponent<CustomContentToggle>(296);
				__builder.AddComponentParameter(297, "Class", "clx-custom");
				__builder.AddComponentParameter(298, "OnChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)StateHasChanged)));
				__builder.CloseComponent();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private List<CardLibraryEntryDto> Entries(string tab, bool includeHidden = false)
	{
		List<CardLibraryEntryDto> list;
		if (tab == "villains")
		{
			list = index?.Villains ?? new List<CardLibraryEntryDto>();
		}
		else
		{
			list = ((!(tab == "sets")) ? (index?.Heroes ?? new List<CardLibraryEntryDto>()) : (index?.Sets ?? new List<CardLibraryEntryDto>()));
		}
		List<CardLibraryEntryDto> list2 = list;
		if (!includeHidden && !Custom.ShowCustom)
		{
			return list2.Where((CardLibraryEntryDto e) => !e.IsCustom).ToList();
		}
		return list2;
	}

	private RenderFragment Tile(CardLibraryEntryDto entry)
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(299, "a");
			__builder2.AddAttribute(300, "class", "clx-tile");
			__builder2.AddAttribute(301, "href", Href(Tab, entry.Id));
			__builder2.SetKey(entry.Id);
			__builder2.OpenElement(302, "span");
			__builder2.AddAttribute(303, "class", "clx-tile__art");
			if (!string.IsNullOrEmpty(entry.ImageUrl))
			{
				__builder2.OpenElement(304, "img");
				__builder2.AddAttribute(305, "src", entry.ImageUrl);
				__builder2.AddAttribute(306, "alt");
				__builder2.AddAttribute(307, "loading", "lazy");
				__builder2.CloseElement();
			}
			CasCatalog.Cycle cycle = CasFor(Tab, entry.Id);
			if ((object)cycle != null)
			{
				__builder2.OpenElement(308, "span");
				__builder2.AddAttribute(309, "class", "clx-pill clx-tile__pill");
				__builder2.AddContent(310, CasCatalog.Pill(cycle));
				__builder2.CloseElement();
			}
			__builder2.CloseElement();
			__builder2.AddMarkupContent(311, "\n            ");
			__builder2.OpenElement(312, "span");
			__builder2.AddAttribute(313, "class", "clx-tile__meta");
			__builder2.OpenElement(314, "span");
			__builder2.AddAttribute(315, "class", "clx-tile__name");
			__builder2.AddContent(316, entry.Name);
			__builder2.CloseElement();
			__builder2.AddMarkupContent(317, "\n                ");
			__builder2.OpenElement(318, "span");
			__builder2.AddAttribute(319, "class", "clx-tile__sub");
			if (!string.IsNullOrEmpty(entry.Subtitle))
			{
				__builder2.OpenElement(320, "span");
				__builder2.AddAttribute(321, "class", "clx-tile__ego");
				__builder2.AddContent(322, entry.Subtitle);
				__builder2.CloseElement();
			}
			__builder2.OpenElement(323, "span");
			__builder2.AddAttribute(324, "class", "clx-tile__count");
			__builder2.AddContent(325, entry.CardCount);
			__builder2.AddContent(326, " cards");
			__builder2.CloseElement();
			__builder2.CloseElement();
			__builder2.CloseElement();
			__builder2.CloseElement();
		};
	}

	private static string TabLabel(string tab)
	{
		if (!(tab == "villains"))
		{
			if (tab == "sets")
			{
				return "Modular sets";
			}
			return "Heroes";
		}
		return "Scenarios";
	}

	private static string KindLabel(string kind)
	{
		if (!(kind == "villain"))
		{
			if (kind == "set")
			{
				return "Modular set";
			}
			return "Hero";
		}
		return "Scenario";
	}

	private static CasCatalog.Cycle? CasFor(string tab, string? id)
	{
		if (!(tab == "heroes"))
		{
			if (tab == "villains")
			{
				return CasCatalog.ForVillain(id);
			}
			return null;
		}
		return CasCatalog.ForHero(id);
	}

	private static string Href(string tab, string id)
	{
		if (!(tab == "villains"))
		{
			if (tab == "sets")
			{
				return "/cards?set=" + Uri.EscapeDataString(id);
			}
			return "/cards?hero=" + Uri.EscapeDataString(id);
		}
		return "/cards?villain=" + Uri.EscapeDataString(id);
	}

	private static List<CardLibraryCardDto> Covers(CardLibraryDetailDto d)
	{
		List<List<CardLibraryCardDto>> source = d.Sections.Select((CardLibrarySectionDto s) => s.Cards.Where((CardLibraryCardDto c) => !string.IsNullOrEmpty(c.ImageUrl)).ToList()).ToList();
		string kind = d.Kind;
		if (!(kind == "hero"))
		{
			if (kind == "villain")
			{
				return (from cards in source.Take(2)
					select cards.FirstOrDefault() into c
					where c != null
					select (c)).ToList();
			}
			return source.SelectMany((List<CardLibraryCardDto> c) => c).Take(1).ToList();
		}
		return source.FirstOrDefault()?.Take(2).ToList() ?? new List<CardLibraryCardDto>();
	}

	private void Open(CardLibraryCardDto card)
	{
		int val = viewerCards.FindIndex((CardViewer.ViewerCard v) => v.ImageUrl == card.ImageUrl && v.Name == card.Name);
		viewIndex = Math.Max(0, val);
	}

	private async Task JumpTo(int section)
	{
		if (section < sectionRefs.Length)
		{
			try
			{
				await sectionRefs[section].FocusAsync();
			}
			catch
			{
			}
		}
	}

	private void SetTab(string tab)
	{
		search = "";
		Nav.NavigateTo("/cards?tab=" + tab, forceLoad: false, replace: true);
	}

	private void Reset()
	{
		search = "";
	}

	protected override async Task OnParametersSetAsync()
	{
		if (Selected == null)
		{
			detail = null;
			_loadedKey = null;
			viewIndex = -1;
			if (index == null)
			{
				await LoadIndexAsync();
			}
			return;
		}
		string text = SelectedKind + ":" + Selected;
		if (text == _loadedKey)
		{
			return;
		}
		_loadedKey = text;
		detailLoading = true;
		detail = null;
		viewIndex = -1;
		try
		{
			string selectedKind = SelectedKind;
			string text2;
			if (selectedKind == "heroes")
			{
				text2 = "api/library/hero?name=" + Uri.EscapeDataString(Selected);
			}
			else
			{
				text2 = ((!(selectedKind == "villains")) ? ("api/library/set/" + Uri.EscapeDataString(Selected)) : ("api/library/villain/" + Uri.EscapeDataString(Selected)));
			}
			string requestUri = text2;
			HttpResponseMessage httpResponseMessage = await Http.GetAsync(requestUri);
			CardLibraryDetailDto cardLibraryDetailDto = ((!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<CardLibraryDetailDto>()));
			detail = cardLibraryDetailDto;
		}
		catch
		{
			detail = null;
		}
		finally
		{
			detailLoading = false;
		}
		BuildViewerCards();
		sectionRefs = new ElementReference[detail?.Sections.Count ?? 0];
	}

	private void BuildViewerCards()
	{
		viewerCards = detail?.Sections.SelectMany((CardLibrarySectionDto s) => from c in Ordered(s)
			select new CardViewer.ViewerCard(c.Name, c.Type, s.Title, c.ImageUrl, c.Quantity)).ToList() ?? new List<CardViewer.ViewerCard>();
	}

	private IEnumerable<CardLibraryCardDto> Ordered(CardLibrarySectionDto section)
	{
		if (!sortAz || section.FixedOrder)
		{
			return section.Cards;
		}
		return section.Cards.OrderBy((CardLibraryCardDto c) => c.Name, StringComparer.OrdinalIgnoreCase);
	}

	private void SetOrder(bool az)
	{
		sortAz = az;
		viewIndex = -1;
		BuildViewerCards();
	}

	private async Task LoadIndexAsync()
	{
		_ = 1;
		try
		{
			index = await Http.GetFromJsonAsync<CardLibraryIndexDto>("api/library");
			await Custom.LoadAsync();
		}
		catch
		{
			indexError = "The library could not be loaded. Try again in a moment.";
		}
	}
}
