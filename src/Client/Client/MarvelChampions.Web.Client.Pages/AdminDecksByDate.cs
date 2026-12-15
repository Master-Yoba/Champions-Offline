using System;
using System.Collections.Generic;
using System.Globalization;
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
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[Authorize(Roles = "Admin")]
[Route("/admin/decks-by-date")]
public class AdminDecksByDate : ComponentBase
{
	private DateOnly dateInput = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1.0));

	private int drawCount = 5;

	private MarvelCdbDecksByDateDto? day;

	private bool isFetching;

	private string? fetchError;

	private readonly List<MarvelCdbDeckSummaryDto> drawn = new List<MarvelCdbDeckSummaryDto>();

	private readonly Random random = new Random();

	private readonly HashSet<long> expanded = new HashSet<long>();

	private readonly HashSet<long> loadingCards = new HashSet<long>();

	private readonly Dictionary<long, MarvelCdbDeckCardsDto> cardsBySiteId = new Dictionary<long, MarvelCdbDeckCardsDto>();

	private readonly Dictionary<long, string> cardErrors = new Dictionary<long, string>();

	private string cardView = "list";

	private MarvelCdbDeckCardDto? hoverCard;

	private const int CurveMax = 6;

	private static string TodayText => DateTime.UtcNow.ToString("yyyy-MM-dd");

	private string DateText => dateInput.ToString("yyyy-MM-dd");

	private int EffectiveDrawCount => Math.Clamp(drawCount, 1, 25);

	private List<MarvelCdbDeckSummaryDto> PlayablePool => day?.Decks.Where((MarvelCdbDeckSummaryDto d) => d.Playable).ToList() ?? new List<MarvelCdbDeckSummaryDto>();

	private int UnplayableDayCount => day?.Decks.Count((MarvelCdbDeckSummaryDto d) => !d.Playable) ?? 0;

	private IEnumerable<string> UnplayableHeroNames => from n in (from d in day?.Decks ?? new List<MarvelCdbDeckSummaryDto>()
			where !d.Playable
			select d.HeroName).Distinct()
		orderby n
		select n;

	private int RemainingCount => PlayablePool.Count - drawn.Count;

	private string HeroBreakdown
	{
		get
		{
			if (day == null || PlayablePool.Count == 0)
			{
				return "";
			}
			IEnumerable<string> values = from g in (from d in PlayablePool
					group d by d.HeroName into g
					orderby g.Count() descending, g.Key
					select g).Take(6)
				select $"{g.Key} ×{g.Count()}";
			int num = PlayablePool.Select((MarvelCdbDeckSummaryDto d) => d.HeroName).Distinct().Count();
			return $"{num} heroes — {string.Join(", ", values)}" + ((num > 6) ? ", …" : "");
		}
	}

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Admin · Deck of the Day");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page admdod");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/test");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Back");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Admin</div>\n        <h1 class=\"page__title\">Deck of the Day</h1>\n        <p class=\"page__sub\">\n          Pull every decklist published to MarvelCDB on a given date, then draw a\n          handful at random to record.\n        </p>\n        <p class=\"t-small t-ink-3 adm__note\">\n          Every deck is checked against the engine as the day loads, so unplayable\n          heroes are out of the pool before you draw. One request per date, then cached.\n        </p></div></header>\n\n        ");
		__builder.OpenElement(18, "section");
		__builder.AddAttribute(19, "class", "adm__section");
		__builder.OpenElement(20, "div");
		__builder.AddAttribute(21, "class", "adm__form");
		__builder.OpenElement(22, "label");
		__builder.AddAttribute(23, "class", "field");
		__builder.AddMarkupContent(24, "<span class=\"t-label\">Date</span>\n                    ");
		__builder.OpenElement(25, "input");
		__builder.AddAttribute(26, "class", "field__input");
		__builder.AddAttribute(27, "type", "date");
		__builder.AddAttribute(28, "max", TodayText);
		__builder.AddAttribute(29, "value", BindConverter.FormatValue(dateInput, "yyyy-MM-dd", CultureInfo.InvariantCulture));
		__builder.AddAttribute(30, "onchange", EventCallback.Factory.CreateBinder(this, (DateOnly __value) =>
		{
			dateInput = __value;
		}, dateInput, "yyyy-MM-dd", CultureInfo.InvariantCulture));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(31, "\n                ");
		__builder.OpenElement(32, "label");
		__builder.AddAttribute(33, "class", "field");
		__builder.AddMarkupContent(34, "<span class=\"t-label\">How many to draw</span>\n                    ");
		__builder.OpenElement(35, "input");
		__builder.AddAttribute(36, "class", "field__input");
		__builder.AddAttribute(37, "type", "number");
		__builder.AddAttribute(38, "min", "1");
		__builder.AddAttribute(39, "max", "25");
		__builder.AddAttribute(40, "value", BindConverter.FormatValue(drawCount, CultureInfo.InvariantCulture));
		__builder.AddAttribute(41, "onchange", EventCallback.Factory.CreateBinder(this, (int __value) =>
		{
			drawCount = __value;
		}, drawCount, CultureInfo.InvariantCulture));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(42, "\n            ");
		__builder.OpenElement(43, "div");
		__builder.AddAttribute(44, "class", "row row--2 row--wrap adm__panelacts adm__panelacts--start");
		__builder.OpenElement(45, "button");
		__builder.AddAttribute(46, "class", "btn btn--primary");
		__builder.AddAttribute(47, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Fetch(refresh: false)));
		__builder.AddAttribute(48, "disabled", isFetching);
		__builder.AddContent(49, isFetching ? "Fetching…" : "Fetch decks");
		__builder.CloseElement();
		if (day != null && day.FromCache)
		{
			__builder.OpenElement(50, "button");
			__builder.AddAttribute(51, "class", "btn");
			__builder.AddAttribute(52, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Fetch(refresh: true)));
			__builder.AddAttribute(53, "disabled", isFetching);
			__builder.AddContent(54, "Refresh");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (fetchError != null)
		{
			__builder.OpenElement(55, "p");
			__builder.AddAttribute(56, "class", "t-small t-danger");
			__builder.AddContent(57, fetchError);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (day != null)
		{
			__builder.OpenElement(58, "section");
			__builder.AddAttribute(59, "class", "adm__section");
			__builder.OpenElement(60, "div");
			__builder.AddAttribute(61, "class", "row row--3 row--base row--wrap adm__sechead");
			__builder.OpenElement(62, "h2");
			__builder.AddAttribute(63, "class", "t-h3");
			__builder.AddContent(64, day.Date);
			__builder.AddContent(65, " ");
			__builder.OpenElement(66, "span");
			__builder.AddAttribute(67, "class", "t-ink-3");
			__builder.AddMarkupContent(68, "— ");
			__builder.AddContent(69, day.Decks.Count);
			__builder.AddContent(70, " deck");
			__builder.AddContent(71, (day.Decks.Count == 1) ? "" : "s");
			__builder.CloseElement();
			__builder.CloseElement();
			if (day.FromCache)
			{
				__builder.AddMarkupContent(72, "<span class=\"t-small t-ink-3\">from cache</span>");
			}
			__builder.CloseElement();
			if (day.Decks.Count == 0)
			{
				__builder.AddMarkupContent(73, "<p class=\"t-prose t-ink-3\">Nothing was published that day.</p>");
			}
			else
			{
				__builder.OpenElement(74, "p");
				__builder.AddAttribute(75, "class", "t-small t-ink-3");
				__builder.AddContent(76, PlayablePool.Count);
				__builder.AddMarkupContent(77, " playable · ");
				__builder.AddContent(78, HeroBreakdown);
				__builder.CloseElement();
				if (UnplayableDayCount > 0)
				{
					__builder.OpenElement(79, "p");
					__builder.AddAttribute(80, "class", "t-small t-ink-3");
					__builder.AddContent(81, UnplayableDayCount);
					__builder.AddMarkupContent(82, " excluded (hero not implemented):\n                            ");
					__builder.AddContent(83, string.Join(", ", UnplayableHeroNames));
					__builder.CloseElement();
				}
				__builder.OpenElement(84, "div");
				__builder.AddAttribute(85, "class", "row row--2 row--wrap adm__panelacts adm__panelacts--start");
				__builder.OpenElement(86, "button");
				__builder.AddAttribute(87, "class", "btn btn--primary");
				__builder.AddAttribute(88, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)DrawFresh));
				__builder.AddAttribute(89, "disabled", PlayablePool.Count == 0);
				__builder.AddMarkupContent(90, "\n                            Draw ");
				__builder.AddContent(91, EffectiveDrawCount);
				__builder.CloseElement();
				if (drawn.Count > 0)
				{
					__builder.OpenElement(92, "button");
					__builder.AddAttribute(93, "class", "btn");
					__builder.AddAttribute(94, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)DrawMore));
					__builder.AddAttribute(95, "disabled", RemainingCount == 0);
					__builder.AddMarkupContent(96, "\n                                Draw ");
					__builder.AddContent(97, EffectiveDrawCount);
					__builder.AddMarkupContent(98, " more\n                            ");
					__builder.CloseElement();
					__builder.AddMarkupContent(99, "\n                            ");
					__builder.OpenElement(100, "button");
					__builder.AddAttribute(101, "class", "btn");
					__builder.AddAttribute(102, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)CopyList));
					__builder.AddContent(103, "Copy list");
					__builder.CloseElement();
					__builder.AddMarkupContent(104, "\n                            ");
					__builder.OpenElement(105, "button");
					__builder.AddAttribute(106, "class", "btn btn--danger btn--sm");
					__builder.AddAttribute(107, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ClearDraw));
					__builder.AddContent(108, "Clear");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (drawn.Count > 0)
				{
					__builder.OpenElement(109, "p");
					__builder.AddAttribute(110, "class", "t-small t-ink-3");
					__builder.AddContent(111, drawn.Count);
					__builder.AddMarkupContent(112, " drawn · ");
					__builder.AddContent(113, RemainingCount);
					__builder.AddMarkupContent(114, " still undrawn from this day\n                        ");
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			if (drawn.Count > 0)
			{
				__builder.OpenElement(115, "section");
				__builder.AddAttribute(116, "class", "adm__section");
				__builder.OpenElement(117, "div");
				__builder.AddAttribute(118, "class", "adm__list");
				foreach (MarvelCdbDeckSummaryDto row in drawn)
				{
					__builder.OpenElement(119, "div");
					__builder.AddAttribute(120, "class", "admdod__deck " + (row.HeroUnreleased ? "is-warn" : "is-ok"));
					__builder.OpenElement(121, "div");
					__builder.AddAttribute(122, "class", "admdod__deckrow");
					__builder.OpenElement(123, "div");
					__builder.AddAttribute(124, "class", "adm__itemmain");
					__builder.OpenElement(125, "div");
					__builder.AddAttribute(126, "class", "t-body t-ink-1 adm__itemname");
					__builder.AddContent(127, row.Name);
					__builder.AddMarkupContent(128, "\n                                            ");
					__builder.OpenElement(129, "span");
					__builder.AddAttribute(130, "class", "t-small t-ink-3 admdod__id");
					__builder.AddContent(131, "#");
					__builder.AddContent(132, row.SiteId);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(133, "\n                                        ");
					__builder.OpenElement(134, "div");
					__builder.AddAttribute(135, "class", "t-small");
					__builder.AddContent(136, row.HeroName);
					if (!string.IsNullOrEmpty(row.Aspect))
					{
						__builder.OpenElement(137, "span");
						__builder.AddMarkupContent(138, " · ");
						__builder.AddContent(139, Title(row.Aspect));
						__builder.AddContent(140, string.IsNullOrEmpty(row.Aspect2) ? "" : ("/" + Title(row.Aspect2)));
						__builder.CloseElement();
					}
					__builder.OpenElement(141, "span");
					__builder.AddMarkupContent(142, " · ");
					__builder.AddContent(143, row.CardCount);
					__builder.AddContent(144, " cards");
					__builder.CloseElement();
					__builder.CloseElement();
					if (row.HeroUnreleased)
					{
						__builder.AddMarkupContent(145, "<div class=\"t-small\"><span class=\"admdod__warn\">Unreleased hero — admin only</span></div>");
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(146, "\n                                    ");
					__builder.OpenElement(147, "div");
					__builder.AddAttribute(148, "class", "row row--2 row--wrap adm__acts");
					__builder.OpenElement(149, "button");
					__builder.AddAttribute(150, "class", "btn btn--sm");
					__builder.AddAttribute(151, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleCards(row)));
					__builder.AddContent(152, IsExpanded(row) ? "Hide list" : "Decklist");
					__builder.CloseElement();
					__builder.AddMarkupContent(153, "\n                                        ");
					__builder.OpenElement(154, "a");
					__builder.AddAttribute(155, "class", "btn btn--sm");
					__builder.AddAttribute(156, "href", row.Url);
					__builder.AddAttribute(157, "target", "_blank");
					__builder.AddAttribute(158, "rel", "noopener");
					__builder.AddContent(159, "MarvelCDB");
					__builder.CloseElement();
					__builder.AddMarkupContent(160, "\n                                        ");
					__builder.OpenElement(161, "a");
					__builder.AddAttribute(162, "class", "btn btn--primary btn--sm");
					__builder.AddAttribute(163, "href", "/test?deck=" + row.DeckId);
					__builder.AddAttribute(164, "target", "_blank");
					__builder.AddAttribute(165, "rel", "noopener");
					__builder.AddContent(166, "Play");
					__builder.CloseElement();
					__builder.AddMarkupContent(167, "\n                                        ");
					__builder.OpenElement(168, "button");
					__builder.AddAttribute(169, "class", "btn btn--sm");
					__builder.AddAttribute(170, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						Replace(row);
					}));
					__builder.AddAttribute(171, "disabled", RemainingCount == 0);
					__builder.AddMarkupContent(172, "\n                                            Redraw\n                                        ");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					if (IsExpanded(row))
					{
						__builder.OpenElement(173, "div");
						__builder.AddAttribute(174, "class", "admdod__list");
						string value;
						MarvelCdbDeckCardsDto list;
						if (loadingCards.Contains(row.SiteId))
						{
							__builder.AddMarkupContent(175, "<p class=\"t-small t-ink-3\">Loading decklist…</p>");
						}
						else if (cardErrors.TryGetValue(row.SiteId, out value))
						{
							__builder.OpenElement(176, "p");
							__builder.AddAttribute(177, "class", "t-small t-danger");
							__builder.AddContent(178, value);
							__builder.CloseElement();
						}
						else if (cardsBySiteId.TryGetValue(row.SiteId, out list))
						{
							__builder.OpenElement(179, "div");
							__builder.AddAttribute(180, "class", "admdod__head");
							__builder.OpenElement(181, "div");
							__builder.AddAttribute(182, "class", "admdod__stats");
							__builder.OpenElement(183, "div");
							__builder.AddAttribute(184, "class", "admdod__curve");
							__builder.AddAttribute(185, "title", "Cost curve");
							Dictionary<string, int> dictionary = CostCurve(list);
							int num = dictionary.Values.DefaultIfEmpty(0).Max();
							foreach (KeyValuePair<string, int> item in dictionary)
							{
								__builder.OpenElement(186, "div");
								__builder.AddAttribute(187, "class", "admdod__curvecol");
								__builder.AddAttribute(188, "title", item.Value + " card(s) at cost " + item.Key);
								__builder.OpenElement(189, "div");
								__builder.AddAttribute(190, "class", "admdod__track");
								__builder.OpenElement(191, "div");
								__builder.AddAttribute(192, "class", "admdod__bar");
								__builder.AddAttribute(193, "style", "height:" + ((num != 0) ? (item.Value * 100 / num) : 0) + "%");
								__builder.CloseElement();
								__builder.CloseElement();
								__builder.AddMarkupContent(194, "\n                                                                ");
								__builder.OpenElement(195, "span");
								__builder.AddAttribute(196, "class", "admdod__cost");
								__builder.AddContent(197, item.Key);
								__builder.CloseElement();
								__builder.CloseElement();
							}
							__builder.CloseElement();
							__builder.AddMarkupContent(198, "\n\n                                                    ");
							__builder.OpenElement(199, "div");
							__builder.AddAttribute(200, "class", "admdod__summary");
							__builder.OpenElement(201, "div");
							__builder.AddAttribute(202, "class", "admdod__aspbar");
							foreach (KeyValuePair<string, int> item2 in AspectSplit(list))
							{
								__builder.OpenElement(203, "span");
								__builder.AddAttribute(204, "class", "admdod__slice " + AspectClass(item2.Key));
								__builder.AddAttribute(205, "style", "flex:" + item2.Value);
								__builder.AddAttribute(206, "title", item2.Key + " — " + item2.Value + " card(s)");
								__builder.CloseElement();
							}
							__builder.CloseElement();
							__builder.AddMarkupContent(207, "\n                                                        ");
							__builder.OpenElement(208, "div");
							__builder.AddAttribute(209, "class", "admdod__chips");
							foreach (KeyValuePair<string, int> item3 in AspectSplit(list))
							{
								__builder.OpenElement(210, "span");
								__builder.AddAttribute(211, "class", "admdod__chip " + AspectClass(item3.Key));
								__builder.AddMarkupContent(212, "<span class=\"admdod__dot\"></span>");
								__builder.AddContent(213, item3.Key);
								__builder.AddContent(214, " ");
								__builder.OpenElement(215, "b");
								__builder.AddContent(216, item3.Value);
								__builder.CloseElement();
								__builder.CloseElement();
							}
							__builder.CloseElement();
							__builder.AddMarkupContent(217, "\n                                                        ");
							__builder.OpenElement(218, "div");
							__builder.AddAttribute(219, "class", "admdod__chips is-muted");
							foreach (KeyValuePair<string, int> item4 in TypeSplit(list))
							{
								__builder.OpenElement(220, "span");
								__builder.AddAttribute(221, "class", "admdod__chip");
								__builder.AddContent(222, item4.Key);
								__builder.AddContent(223, " ");
								__builder.OpenElement(224, "b");
								__builder.AddContent(225, item4.Value);
								__builder.CloseElement();
								__builder.CloseElement();
							}
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.AddMarkupContent(226, "\n\n                                                ");
							__builder.OpenElement(227, "div");
							__builder.AddAttribute(228, "class", "admdod__tools");
							__builder.OpenElement(229, "span");
							__builder.AddAttribute(230, "class", "admdod__total");
							__builder.AddContent(231, list.TotalCards);
							__builder.AddContent(232, " cards");
							__builder.CloseElement();
							if (list.Cards.Any((MarvelCdbDeckCardDto c) => !c.Resolved))
							{
								__builder.OpenElement(233, "span");
								__builder.AddAttribute(234, "class", "admdod__warn");
								__builder.AddContent(235, list.Cards.Count((MarvelCdbDeckCardDto c) => !c.Resolved));
								__builder.AddContent(236, " not implemented here");
								__builder.CloseElement();
							}
							__builder.OpenElement(237, "div");
							__builder.AddAttribute(238, "class", "admdod__toggle");
							__builder.OpenElement(239, "button");
							__builder.AddAttribute(240, "class", (cardView == "list") ? "is-on" : "");
							__builder.AddAttribute(241, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								cardView = "list";
							}));
							__builder.AddContent(242, "List");
							__builder.CloseElement();
							__builder.AddMarkupContent(243, "\n                                                        ");
							__builder.OpenElement(244, "button");
							__builder.AddAttribute(245, "class", (cardView == "grid") ? "is-on" : "");
							__builder.AddAttribute(246, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								cardView = "grid";
							}));
							__builder.AddContent(247, "Cards");
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.AddMarkupContent(248, "\n                                                    ");
							__builder.OpenElement(249, "button");
							__builder.AddAttribute(250, "class", "btn btn--quiet btn--sm");
							__builder.AddAttribute(251, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => CopyDecklist(row, list)));
							__builder.AddContent(252, "Copy");
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.CloseElement();
							if (cardView == "grid")
							{
								__builder.OpenElement(253, "div");
								__builder.AddAttribute(254, "class", "admdod__grid");
								foreach (MarvelCdbDeckCardDto card2 in list.Cards)
								{
									__builder.OpenElement(255, "div");
									__builder.AddAttribute(256, "class", "admdod__gcard " + AspectClass(card2.Aspect) + " " + (IsLandscape(card2) ? "is-landscape" : ""));
									__builder.AddAttribute(257, "title", card2.Name);
									if (!string.IsNullOrEmpty(card2.ImageUrl))
									{
										__builder.OpenElement(258, "img");
										__builder.AddAttribute(259, "src", card2.ImageUrl);
										__builder.AddAttribute(260, "alt", card2.Name);
										__builder.AddAttribute(261, "loading", "lazy");
										__builder.CloseElement();
									}
									else
									{
										__builder.OpenElement(262, "div");
										__builder.AddAttribute(263, "class", "admdod__gfall");
										__builder.AddContent(264, card2.Name);
										__builder.CloseElement();
									}
									if (card2.Quantity > 1)
									{
										__builder.OpenElement(265, "span");
										__builder.AddAttribute(266, "class", "admdod__gqty");
										__builder.AddContent(267, card2.Quantity);
										__builder.CloseElement();
									}
									__builder.CloseElement();
								}
								__builder.CloseElement();
							}
							else
							{
								foreach (IGrouping<string, MarvelCdbDeckCardDto> item5 in from c in list.Cards
									group c by (!string.IsNullOrEmpty(c.Type)) ? c.Type : "Other")
								{
									__builder.OpenElement(268, "div");
									__builder.AddAttribute(269, "class", "admdod__group");
									__builder.OpenElement(270, "div");
									__builder.AddAttribute(271, "class", "t-label admdod__grouplabel");
									__builder.AddContent(272, item5.Key);
									__builder.AddMarkupContent(273, "\n                                                            ");
									__builder.OpenElement(274, "span");
									__builder.AddAttribute(275, "class", "t-ink-3");
									__builder.AddContent(276, item5.Sum((MarvelCdbDeckCardDto c) => c.Quantity));
									__builder.CloseElement();
									__builder.CloseElement();
									__builder.AddMarkupContent(277, "\n                                                        ");
									__builder.OpenElement(278, "ul");
									__builder.AddAttribute(279, "class", "admdod__rows");
									foreach (MarvelCdbDeckCardDto card in item5)
									{
										__builder.OpenElement(280, "li");
										__builder.AddAttribute(281, "class", "admdod__row " + AspectClass(card.Aspect) + " " + (IsLandscape(card) ? "is-landscape" : "") + " " + (card.Resolved ? "" : "is-unknown"));
										__builder.AddAttribute(282, "style", ArtStyle(card));
										__builder.AddAttribute(283, "onmouseover", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											hoverCard = card;
										}));
										__builder.AddAttribute(284, "onmouseout", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											hoverCard = null;
										}));
										__builder.OpenElement(285, "span");
										__builder.AddAttribute(286, "class", "admdod__gem");
										__builder.AddContent(287, card.Resolved ? card.Cost.ToString() : "?");
										__builder.CloseElement();
										__builder.AddMarkupContent(288, "\n                                                                    ");
										__builder.OpenElement(289, "span");
										__builder.AddAttribute(290, "class", "admdod__name");
										__builder.AddContent(291, card.Name);
										if (card.IsUnique)
										{
											__builder.AddMarkupContent(292, "<span class=\"admdod__unique\" title=\"Unique\">◆</span>");
										}
										__builder.CloseElement();
										__builder.AddMarkupContent(293, "\n                                                                    ");
										__builder.OpenElement(294, "span");
										__builder.AddAttribute(295, "class", "admdod__pips");
										foreach (string resource in card.Resources)
										{
											__builder.OpenElement(296, "span");
											__builder.AddAttribute(297, "class", "admdod__pip admdod__pip--" + resource.ToLower());
											__builder.AddAttribute(298, "title", resource);
											__builder.CloseElement();
										}
										__builder.CloseElement();
										__builder.AddMarkupContent(299, "\n                                                                    ");
										__builder.OpenElement(300, "span");
										__builder.AddAttribute(301, "class", "admdod__qty");
										__builder.AddContent(302, (card.Quantity > 1) ? $"×{card.Quantity}" : "");
										__builder.CloseElement();
										__builder.CloseElement();
									}
									__builder.CloseElement();
									__builder.CloseElement();
								}
							}
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		if (hoverCard != null && !string.IsNullOrEmpty(hoverCard.ImageUrl))
		{
			__builder.OpenElement(303, "div");
			__builder.AddAttribute(304, "class", "admdod__preview " + (IsLandscape(hoverCard) ? "is-landscape" : ""));
			__builder.OpenElement(305, "img");
			__builder.AddAttribute(306, "src", hoverCard.ImageUrl);
			__builder.AddAttribute(307, "alt", hoverCard.Name);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}

	private static Dictionary<string, int> CostCurve(MarvelCdbDeckCardsDto list)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		for (int i = 0; i <= 6; i++)
		{
			dictionary[(i == 6) ? $"{6}+" : i.ToString()] = 0;
		}
		foreach (MarvelCdbDeckCardDto item in list.Cards.Where((MarvelCdbDeckCardDto c) => c.Resolved))
		{
			int num = Math.Clamp(item.Cost, 0, 6);
			dictionary[(num == 6) ? $"{6}+" : num.ToString()] += item.Quantity;
		}
		return dictionary;
	}

	private static List<KeyValuePair<string, int>> AspectSplit(MarvelCdbDeckCardsDto list)
	{
		return (from c in list.Cards
			group c by (!string.IsNullOrEmpty(c.Aspect)) ? c.Aspect : "Unknown" into g
			select new KeyValuePair<string, int>(g.Key, g.Sum((MarvelCdbDeckCardDto c) => c.Quantity)) into kv
			orderby kv.Value descending, kv.Key
			select kv).ToList();
	}

	private static List<KeyValuePair<string, int>> TypeSplit(MarvelCdbDeckCardsDto list)
	{
		return (from c in list.Cards
			group c by (!string.IsNullOrEmpty(c.Type)) ? c.Type : "Other" into g
			select new KeyValuePair<string, int>(g.Key, g.Sum((MarvelCdbDeckCardDto c) => c.Quantity)) into kv
			orderby kv.Value descending, kv.Key
			select kv).ToList();
	}

	private static bool IsLandscape(MarvelCdbDeckCardDto? card)
	{
		if (card == null)
		{
			return false;
		}
		return card.Type?.Contains("Scheme", StringComparison.OrdinalIgnoreCase) == true;
	}

	private static string AspectClass(string? aspect)
	{
		return "asp-" + aspect?.ToLowerInvariant() switch
		{
			"aggression" => "aggression",
			"justice" => "justice",
			"leadership" => "leadership",
			"protection" => "protection",
			"basic" => "basic",
			"pool" => "pool",
			"hero" => "hero",
			_ => "unknown",
		};
	}

	private static string ArtStyle(MarvelCdbDeckCardDto card)
	{
		if (!string.IsNullOrEmpty(card.ImageUrl) && !IsLandscape(card))
		{
			return "background-image:url('" + card.ImageUrl + "');";
		}
		return "";
	}

	private async Task Fetch(bool refresh)
	{
		if (dateInput > DateOnly.FromDateTime(DateTime.UtcNow))
		{
			fetchError = "That date is in the future.";
			return;
		}
		isFetching = true;
		fetchError = null;
		ClearDraw();
		cardsBySiteId.Clear();
		cardErrors.Clear();
		try
		{
			string requestUri = "api/admin/decks-by-date/" + DateText + (refresh ? "?refresh=true" : "");
			HttpResponseMessage response = await Http.GetAsync(requestUri);
			if (!response.IsSuccessStatusCode)
			{
				day = null;
				fetchError = await response.Content.ReadAsStringAsync();
				if (string.IsNullOrWhiteSpace(fetchError))
				{
					fetchError = $"MarvelCDB lookup failed ({(int)response.StatusCode}).";
				}
			}
			else
			{
				day = await response.Content.ReadFromJsonAsync<MarvelCdbDecksByDateDto>();
			}
		}
		catch (Exception ex)
		{
			day = null;
			fetchError = "Error: " + ex.Message;
		}
		finally
		{
			isFetching = false;
		}
	}

	private void DrawFresh()
	{
		drawn.Clear();
		DrawMore();
	}

	private void DrawMore()
	{
		drawn.AddRange(TakeRandom(EffectiveDrawCount));
	}

	private void Replace(MarvelCdbDeckSummaryDto row)
	{
		int num = drawn.IndexOf(row);
		if (num >= 0)
		{
			MarvelCdbDeckSummaryDto marvelCdbDeckSummaryDto = TakeRandom(1).FirstOrDefault();
			if (marvelCdbDeckSummaryDto != null)
			{
				drawn[num] = marvelCdbDeckSummaryDto;
			}
		}
	}

	private List<MarvelCdbDeckSummaryDto> TakeRandom(int count)
	{
		if (day == null)
		{
			return new List<MarvelCdbDeckSummaryDto>();
		}
		HashSet<long> drawnIds = drawn.Select((MarvelCdbDeckSummaryDto d) => d.DeckId).ToHashSet();
		List<MarvelCdbDeckSummaryDto> list = PlayablePool.Where((MarvelCdbDeckSummaryDto d) => !drawnIds.Contains(d.DeckId)).ToList();
		List<MarvelCdbDeckSummaryDto> list2 = new List<MarvelCdbDeckSummaryDto>();
		for (int num = 0; num < count; num++)
		{
			if (list.Count <= 0)
			{
				break;
			}
			int index = random.Next(list.Count);
			list2.Add(list[index]);
			list.RemoveAt(index);
		}
		return list2;
	}

	private void ClearDraw()
	{
		drawn.Clear();
		expanded.Clear();
		hoverCard = null;
	}

	private bool IsExpanded(MarvelCdbDeckSummaryDto row)
	{
		return expanded.Contains(row.SiteId);
	}

	private async Task ToggleCards(MarvelCdbDeckSummaryDto row)
	{
		if (!expanded.Add(row.SiteId))
		{
			expanded.Remove(row.SiteId);
			hoverCard = null;
		}
		else if (!cardsBySiteId.ContainsKey(row.SiteId) && !loadingCards.Contains(row.SiteId))
		{
			await LoadCards(row);
		}
	}

	private async Task LoadCards(MarvelCdbDeckSummaryDto row)
	{
		if (day == null)
		{
			return;
		}
		loadingCards.Add(row.SiteId);
		cardErrors.Remove(row.SiteId);
		try
		{
			HttpResponseMessage response = await Http.GetAsync($"api/admin/decks-by-date/{day.Date}/{row.SiteId}/cards");
			if (!response.IsSuccessStatusCode)
			{
				string text = await response.Content.ReadAsStringAsync();
				cardErrors[row.SiteId] = (string.IsNullOrWhiteSpace(text) ? $"Couldn't load the decklist ({(int)response.StatusCode})." : text);
			}
			else
			{
				MarvelCdbDeckCardsDto marvelCdbDeckCardsDto = await response.Content.ReadFromJsonAsync<MarvelCdbDeckCardsDto>();
				if (marvelCdbDeckCardsDto != null)
				{
					cardsBySiteId[row.SiteId] = marvelCdbDeckCardsDto;
				}
			}
		}
		catch (Exception ex)
		{
			cardErrors[row.SiteId] = "Error: " + ex.Message;
		}
		finally
		{
			loadingCards.Remove(row.SiteId);
		}
	}

	private async Task CopyDecklist(MarvelCdbDeckSummaryDto row, MarvelCdbDeckCardsDto list)
	{
		List<string> list2 = new List<string> { $"{row.Name} — {row.HeroName} — {row.Url}" };
		list2.AddRange(list.Cards.Select((MarvelCdbDeckCardDto c) => $"{c.Quantity}x {c.Name}"));
		try
		{
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", string.Join("\n", list2));
			ToastService.ShowSuccess($"Copied {list.TotalCards}-card decklist");
		}
		catch
		{
			ToastService.ShowError("Couldn't reach the clipboard");
		}
	}

	private async Task CopyList()
	{
		IEnumerable<string> values = drawn.Select((MarvelCdbDeckSummaryDto d) => $"{d.HeroName} — {d.Name} — {d.Url}");
		string text = string.Join("\n", values);
		try
		{
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", text);
			ToastService.ShowSuccess($"Copied {drawn.Count} decks");
		}
		catch
		{
			ToastService.ShowError("Couldn't reach the clipboard");
		}
	}

	private static string Title(string? s)
	{
		if (!string.IsNullOrEmpty(s))
		{
			return char.ToUpper(s[0]) + s.Substring(1);
		}
		return "";
	}
}
