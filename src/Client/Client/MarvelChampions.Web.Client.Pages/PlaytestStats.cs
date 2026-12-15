using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[Authorize(Roles = "Admin")]
[Route("/playtest/stats")]
public class PlaytestStats : ComponentBase
{
	public class PlaytestStatsResponse
	{
		public PlaytestSummary Summary { get; set; } = new PlaytestSummary();

		public List<VillainBreakdown> PerVillain { get; set; } = new List<VillainBreakdown>();

		public List<HeroBreakdown> PerHero { get; set; } = new List<HeroBreakdown>();

		public List<MatrixCell> Matrix { get; set; } = new List<MatrixCell>();

		public List<CardBreakdown> HeroCards { get; set; } = new List<CardBreakdown>();

		public List<EncounterCardBreakdown> EncounterCards { get; set; } = new List<EncounterCardBreakdown>();

		public List<RecentGame> RecentGames { get; set; } = new List<RecentGame>();
	}

	public class PlaytestSummary
	{
		public int TotalGames { get; set; }

		public int Wins { get; set; }

		public int Losses { get; set; }

		public double WinRate { get; set; }

		public double AvgTurns { get; set; }

		public double AvgHeroHpPctRemaining { get; set; }

		public double AvgDurationMinutes { get; set; }

		public int SinceDays { get; set; }
	}

	public class VillainBreakdown
	{
		public string VillainName { get; set; } = "";

		public int Games { get; set; }

		public int Wins { get; set; }

		public double WinRate { get; set; }

		public double AvgTurns { get; set; }

		public double AvgHeroHpPctRemaining { get; set; }
	}

	public class HeroBreakdown
	{
		public string HeroName { get; set; } = "";

		public int Games { get; set; }

		public int Wins { get; set; }

		public double WinRate { get; set; }

		public double AvgTurns { get; set; }
	}

	public class MatrixCell
	{
		public string HeroName { get; set; } = "";

		public string VillainName { get; set; } = "";

		public int Games { get; set; }

		public double WinRate { get; set; }
	}

	public class CardBreakdown
	{
		public string CardName { get; set; } = "";

		public string CardType { get; set; } = "";

		public string Aspect { get; set; } = "";

		public int GamesAppearedIn { get; set; }

		public int TimesPlayed { get; set; }

		public int TimesDrawn { get; set; }

		public double AvgPlayTurn { get; set; }

		public double PlayToDrawRatio { get; set; }

		public double WinRateWhenPlayed { get; set; }
	}

	public class EncounterCardBreakdown
	{
		public string CardName { get; set; } = "";

		public string CardType { get; set; } = "";

		public int TimesRevealed { get; set; }

		public int GamesAppearedIn { get; set; }

		public double AvgFirstTurn { get; set; }

		public int TotalDamageDealt { get; set; }

		public int TotalThreatPlaced { get; set; }
	}

	public class RecentGame
	{
		public DateTime CompletedAt { get; set; }

		public string Username { get; set; } = "";

		public string HeroName { get; set; } = "";

		public string Aspect { get; set; } = "";

		public string VillainName { get; set; } = "";

		public string Result { get; set; } = "";

		public int Turns { get; set; }

		public int HeroHpPctRemaining { get; set; }
	}

	private PlaytestStatsResponse? stats;

	private bool isLoading;

	private string? errorMessage;

	private string filterHero = "";

	private string filterVillain = "";

	private int filterSinceDays = 90;

	private string cardFilter = "";

	private string encCardFilter = "";

	private IEnumerable<CardBreakdown> FilteredHeroCards
	{
		get
		{
			if (stats != null)
			{
				if (!string.IsNullOrWhiteSpace(cardFilter))
				{
					return stats.HeroCards.Where((CardBreakdown c) => c.CardName.Contains(cardFilter, StringComparison.OrdinalIgnoreCase));
				}
				return stats.HeroCards;
			}
			return Enumerable.Empty<CardBreakdown>();
		}
	}

	private IEnumerable<EncounterCardBreakdown> FilteredEncounterCards
	{
		get
		{
			if (stats != null)
			{
				if (!string.IsNullOrWhiteSpace(encCardFilter))
				{
					return stats.EncounterCards.Where((EncounterCardBreakdown c) => c.CardName.Contains(encCardFilter, StringComparison.OrdinalIgnoreCase));
				}
				return stats.EncounterCards;
			}
			return Enumerable.Empty<EncounterCardBreakdown>();
		}
	}

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Admin · Playtest Stats");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/playtest");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Playtest");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Admin</div>\n        <h1 class=\"page__title\">Playtest stats</h1>\n        <p class=\"page__sub\">Designed-for-designers feedback dashboard. Aggregates completed games — filter to slice by hero, scenario, and time window. Alter-ego forms roll up into their hero; villain cards/sides roll up into their scenario.</p></div></header>\n\n    ");
		__builder.OpenElement(18, "section");
		__builder.AddAttribute(19, "class", "sift");
		__builder.OpenElement(20, "label");
		__builder.AddAttribute(21, "class", "field");
		__builder.AddMarkupContent(22, "<span class=\"t-label\">Hero</span>\n        ");
		__builder.OpenElement(23, "input");
		__builder.AddAttribute(24, "class", "field__input");
		__builder.AddAttribute(25, "type", "text");
		__builder.AddAttribute(26, "placeholder", "any hero");
		__builder.AddAttribute(27, "value", BindConverter.FormatValue(filterHero));
		__builder.AddAttribute(28, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			filterHero = __value;
		}, filterHero));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(29, "\n      ");
		__builder.OpenElement(30, "label");
		__builder.AddAttribute(31, "class", "field");
		__builder.AddMarkupContent(32, "<span class=\"t-label\">Scenario</span>\n        ");
		__builder.OpenElement(33, "input");
		__builder.AddAttribute(34, "class", "field__input");
		__builder.AddAttribute(35, "type", "text");
		__builder.AddAttribute(36, "placeholder", "any scenario");
		__builder.AddAttribute(37, "value", BindConverter.FormatValue(filterVillain));
		__builder.AddAttribute(38, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			filterVillain = __value;
		}, filterVillain));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(39, "\n      ");
		__builder.OpenElement(40, "label");
		__builder.AddAttribute(41, "class", "field");
		__builder.AddMarkupContent(42, "<span class=\"t-label\">Since</span>\n        ");
		__builder.OpenElement(43, "select");
		__builder.AddAttribute(44, "class", "field__input");
		__builder.AddAttribute(45, "value", BindConverter.FormatValue(filterSinceDays));
		__builder.AddAttribute(46, "onchange", EventCallback.Factory.CreateBinder(this, (int __value) =>
		{
			filterSinceDays = __value;
		}, filterSinceDays));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(47, "option");
		__builder.AddAttribute(48, "value", "7");
		__builder.AddContent(49, "Last 7 days");
		__builder.CloseElement();
		__builder.AddMarkupContent(50, "\n          ");
		__builder.OpenElement(51, "option");
		__builder.AddAttribute(52, "value", "30");
		__builder.AddContent(53, "Last 30 days");
		__builder.CloseElement();
		__builder.AddMarkupContent(54, "\n          ");
		__builder.OpenElement(55, "option");
		__builder.AddAttribute(56, "value", "90");
		__builder.AddContent(57, "Last 90 days");
		__builder.CloseElement();
		__builder.AddMarkupContent(58, "\n          ");
		__builder.OpenElement(59, "option");
		__builder.AddAttribute(60, "value", "365");
		__builder.AddContent(61, "Last 365 days");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(62, "\n      ");
		__builder.OpenComponent<Button>(63);
		__builder.AddComponentParameter(64, "Weight", "primary");
		__builder.AddComponentParameter(65, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LoadStats)));
		__builder.AddComponentParameter(66, "Disabled", RuntimeHelpers.TypeCheck(isLoading));
		__builder.AddAttribute(67, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(68, isLoading ? "Loading…" : "Apply");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (errorMessage != null)
		{
			__builder.OpenElement(69, "p");
			__builder.AddAttribute(70, "class", "t-small t-danger");
			__builder.AddContent(71, errorMessage);
			__builder.CloseElement();
		}
		if (stats != null)
		{
			__builder.OpenElement(72, "dl");
			__builder.AddAttribute(73, "class", "pts-sum");
			__builder.OpenElement(74, "div");
			__builder.AddMarkupContent(75, "<dt class=\"t-label\">Games</dt>");
			__builder.OpenElement(76, "dd");
			__builder.AddAttribute(77, "class", "t-num t-num--xl");
			__builder.AddContent(78, stats.Summary.TotalGames);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(79, "\n        ");
			__builder.OpenElement(80, "div");
			__builder.AddMarkupContent(81, "<dt class=\"t-label\">Win rate</dt>");
			__builder.OpenElement(82, "dd");
			__builder.AddAttribute(83, "class", "t-num t-num--xl");
			__builder.AddContent(84, stats.Summary.WinRate);
			__builder.AddContent(85, "%");
			__builder.CloseElement();
			__builder.AddMarkupContent(86, "\n          ");
			__builder.OpenElement(87, "dd");
			__builder.AddAttribute(88, "class", "t-tiny t-ink-3");
			__builder.AddContent(89, stats.Summary.Wins);
			__builder.AddMarkupContent(90, " W · ");
			__builder.AddContent(91, stats.Summary.Losses);
			__builder.AddContent(92, " L");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(93, "\n        ");
			__builder.OpenElement(94, "div");
			__builder.AddMarkupContent(95, "<dt class=\"t-label\">Avg turns</dt>");
			__builder.OpenElement(96, "dd");
			__builder.AddAttribute(97, "class", "t-num t-num--xl");
			__builder.AddContent(98, stats.Summary.AvgTurns);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(99, "\n        ");
			__builder.OpenElement(100, "div");
			__builder.AddMarkupContent(101, "<dt class=\"t-label\">Avg hero HP left</dt>");
			__builder.OpenElement(102, "dd");
			__builder.AddAttribute(103, "class", "t-num t-num--xl");
			__builder.AddContent(104, stats.Summary.AvgHeroHpPctRemaining);
			__builder.AddContent(105, "%");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(106, "\n        ");
			__builder.OpenElement(107, "div");
			__builder.AddMarkupContent(108, "<dt class=\"t-label\">Avg duration</dt>");
			__builder.OpenElement(109, "dd");
			__builder.AddAttribute(110, "class", "t-num t-num--xl");
			__builder.AddContent(111, stats.Summary.AvgDurationMinutes);
			__builder.AddContent(112, " m");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(113, "div");
			__builder.AddAttribute(114, "class", "pts-two");
			__builder.OpenElement(115, "section");
			__builder.AddAttribute(116, "class", "pts-panel");
			__builder.AddMarkupContent(117, "<h2 class=\"t-label t-label--lg\">Per scenario</h2>\n          ");
			__builder.AddMarkupContent(118, "<p class=\"pts-hint\">Win rate &gt;65% = hero-favored. &lt;35% = villain-favored. Either extreme is a balance signal. Games are grouped by scenario, not by individual villain card/side.</p>\n          ");
			__builder.OpenElement(119, "div");
			__builder.AddAttribute(120, "class", "tbl-wrap");
			__builder.OpenElement(121, "table");
			__builder.AddAttribute(122, "class", "tbl");
			__builder.AddMarkupContent(123, "<thead><tr><th>Scenario</th>\n                  <th class=\"num\">Games</th>\n                  <th class=\"num\">Win rate</th>\n                  <th class=\"num\">Avg turns</th>\n                  <th class=\"num\">Avg HP%</th></tr></thead>\n              ");
			__builder.OpenElement(124, "tbody");
			foreach (VillainBreakdown item in stats.PerVillain)
			{
				__builder.OpenElement(125, "tr");
				__builder.OpenElement(126, "td");
				__builder.AddContent(127, item.VillainName);
				__builder.CloseElement();
				__builder.AddMarkupContent(128, "\n                    ");
				__builder.OpenElement(129, "td");
				__builder.AddAttribute(130, "class", "num");
				__builder.AddContent(131, item.Games);
				__builder.CloseElement();
				__builder.AddMarkupContent(132, "\n                    ");
				__builder.OpenElement(133, "td");
				__builder.AddAttribute(134, "class", "num " + WinRateClass(item.WinRate));
				__builder.AddContent(135, item.WinRate);
				__builder.AddContent(136, "%");
				__builder.CloseElement();
				__builder.AddMarkupContent(137, "\n                    ");
				__builder.OpenElement(138, "td");
				__builder.AddAttribute(139, "class", "num");
				__builder.AddContent(140, item.AvgTurns);
				__builder.CloseElement();
				__builder.AddMarkupContent(141, "\n                    ");
				__builder.OpenElement(142, "td");
				__builder.AddAttribute(143, "class", "num");
				__builder.AddContent(144, item.AvgHeroHpPctRemaining);
				__builder.AddContent(145, "%");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(146, "\n\n        ");
			__builder.OpenElement(147, "section");
			__builder.AddAttribute(148, "class", "pts-panel");
			__builder.AddMarkupContent(149, "<h2 class=\"t-label t-label--lg\">Per hero</h2>\n          ");
			__builder.AddMarkupContent(150, "<p class=\"pts-hint\">Compare heroes against the same villain pool — outliers may indicate balance issues.</p>\n          ");
			__builder.OpenElement(151, "div");
			__builder.AddAttribute(152, "class", "tbl-wrap");
			__builder.OpenElement(153, "table");
			__builder.AddAttribute(154, "class", "tbl");
			__builder.AddMarkupContent(155, "<thead><tr><th>Hero</th>\n                  <th class=\"num\">Games</th>\n                  <th class=\"num\">Win rate</th>\n                  <th class=\"num\">Avg turns</th></tr></thead>\n              ");
			__builder.OpenElement(156, "tbody");
			foreach (HeroBreakdown item2 in stats.PerHero)
			{
				__builder.OpenElement(157, "tr");
				__builder.OpenElement(158, "td");
				__builder.AddContent(159, item2.HeroName);
				__builder.CloseElement();
				__builder.AddMarkupContent(160, "\n                    ");
				__builder.OpenElement(161, "td");
				__builder.AddAttribute(162, "class", "num");
				__builder.AddContent(163, item2.Games);
				__builder.CloseElement();
				__builder.AddMarkupContent(164, "\n                    ");
				__builder.OpenElement(165, "td");
				__builder.AddAttribute(166, "class", "num " + WinRateClass(item2.WinRate));
				__builder.AddContent(167, item2.WinRate);
				__builder.AddContent(168, "%");
				__builder.CloseElement();
				__builder.AddMarkupContent(169, "\n                    ");
				__builder.OpenElement(170, "td");
				__builder.AddAttribute(171, "class", "num");
				__builder.AddContent(172, item2.AvgTurns);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(173, "section");
			__builder.AddAttribute(174, "class", "pts-panel");
			__builder.AddMarkupContent(175, "<h2 class=\"t-label t-label--lg\">Hero cards — play &amp; win rates</h2>\n        ");
			__builder.AddMarkupContent(176, "<p class=\"pts-hint\"><strong>Play / draw %</strong> below ~50% means the card is often stuck in hand (or discarded as resource).\n          <strong>Win rate when played</strong> &lt;40% may indicate a trap card.\n          Cards with very low <strong>games-in</strong> haven't seen enough data.\n        </p>\n        ");
			__builder.OpenElement(177, "input");
			__builder.AddAttribute(178, "type", "search");
			__builder.AddAttribute(179, "class", "field__input pts-filter");
			__builder.AddAttribute(180, "placeholder", "Filter card name…");
			__builder.AddAttribute(181, "aria-label", "Filter hero cards");
			__builder.AddAttribute(182, "value", BindConverter.FormatValue(cardFilter));
			__builder.AddAttribute(183, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				cardFilter = __value;
			}, cardFilter));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(184, "\n        ");
			__builder.OpenElement(185, "div");
			__builder.AddAttribute(186, "class", "tbl-wrap pts-scroll");
			__builder.OpenElement(187, "table");
			__builder.AddAttribute(188, "class", "tbl pts-sticky");
			__builder.AddMarkupContent(189, "<thead><tr><th>Card</th>\n                <th>Type</th>\n                <th>Aspect</th>\n                <th class=\"num\">Games in</th>\n                <th class=\"num\">Plays</th>\n                <th class=\"num\">Draws</th>\n                <th class=\"num\">Play/draw</th>\n                <th class=\"num\">Avg play turn</th>\n                <th class=\"num\">Win % when played</th></tr></thead>\n            ");
			__builder.OpenElement(190, "tbody");
			foreach (CardBreakdown filteredHeroCard in FilteredHeroCards)
			{
				__builder.OpenElement(191, "tr");
				__builder.OpenElement(192, "td");
				__builder.AddContent(193, filteredHeroCard.CardName);
				__builder.CloseElement();
				__builder.AddMarkupContent(194, "\n                  ");
				__builder.OpenElement(195, "td");
				__builder.AddContent(196, filteredHeroCard.CardType);
				__builder.CloseElement();
				__builder.AddMarkupContent(197, "\n                  ");
				__builder.OpenElement(198, "td");
				__builder.AddContent(199, filteredHeroCard.Aspect);
				__builder.CloseElement();
				__builder.AddMarkupContent(200, "\n                  ");
				__builder.OpenElement(201, "td");
				__builder.AddAttribute(202, "class", "num");
				__builder.AddContent(203, filteredHeroCard.GamesAppearedIn);
				__builder.CloseElement();
				__builder.AddMarkupContent(204, "\n                  ");
				__builder.OpenElement(205, "td");
				__builder.AddAttribute(206, "class", "num");
				__builder.AddContent(207, filteredHeroCard.TimesPlayed);
				__builder.CloseElement();
				__builder.AddMarkupContent(208, "\n                  ");
				__builder.OpenElement(209, "td");
				__builder.AddAttribute(210, "class", "num");
				__builder.AddContent(211, filteredHeroCard.TimesDrawn);
				__builder.CloseElement();
				__builder.AddMarkupContent(212, "\n                  ");
				__builder.OpenElement(213, "td");
				__builder.AddAttribute(214, "class", "num " + PlayRateClass(filteredHeroCard.PlayToDrawRatio));
				__builder.AddContent(215, filteredHeroCard.PlayToDrawRatio);
				__builder.AddContent(216, "%");
				__builder.CloseElement();
				__builder.AddMarkupContent(217, "\n                  ");
				__builder.OpenElement(218, "td");
				__builder.AddAttribute(219, "class", "num");
				__builder.AddContent(220, Math.Round(filteredHeroCard.AvgPlayTurn, 1));
				__builder.CloseElement();
				__builder.AddMarkupContent(221, "\n                  ");
				__builder.OpenElement(222, "td");
				__builder.AddAttribute(223, "class", "num " + WinRateClass(filteredHeroCard.WinRateWhenPlayed));
				__builder.AddContent(224, filteredHeroCard.WinRateWhenPlayed);
				__builder.AddContent(225, "%");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(226, "section");
			__builder.AddAttribute(227, "class", "pts-panel");
			__builder.AddMarkupContent(228, "<h2 class=\"t-label t-label--lg\">Encounter cards</h2>\n        ");
			__builder.AddMarkupContent(229, "<p class=\"pts-hint\">Most-revealed encounter cards. Use this to spot which villain cards drive games and which threats hit hardest.</p>\n        ");
			__builder.OpenElement(230, "input");
			__builder.AddAttribute(231, "type", "search");
			__builder.AddAttribute(232, "class", "field__input pts-filter");
			__builder.AddAttribute(233, "placeholder", "Filter card name…");
			__builder.AddAttribute(234, "aria-label", "Filter encounter cards");
			__builder.AddAttribute(235, "value", BindConverter.FormatValue(encCardFilter));
			__builder.AddAttribute(236, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				encCardFilter = __value;
			}, encCardFilter));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(237, "\n        ");
			__builder.OpenElement(238, "div");
			__builder.AddAttribute(239, "class", "tbl-wrap pts-scroll");
			__builder.OpenElement(240, "table");
			__builder.AddAttribute(241, "class", "tbl pts-sticky");
			__builder.AddMarkupContent(242, "<thead><tr><th>Card</th>\n                <th>Type</th>\n                <th class=\"num\">Reveals</th>\n                <th class=\"num\">Games in</th>\n                <th class=\"num\">Avg first turn</th>\n                <th class=\"num\">Total damage</th>\n                <th class=\"num\">Total threat</th></tr></thead>\n            ");
			__builder.OpenElement(243, "tbody");
			foreach (EncounterCardBreakdown filteredEncounterCard in FilteredEncounterCards)
			{
				__builder.OpenElement(244, "tr");
				__builder.OpenElement(245, "td");
				__builder.AddContent(246, filteredEncounterCard.CardName);
				__builder.CloseElement();
				__builder.AddMarkupContent(247, "\n                  ");
				__builder.OpenElement(248, "td");
				__builder.AddContent(249, filteredEncounterCard.CardType);
				__builder.CloseElement();
				__builder.AddMarkupContent(250, "\n                  ");
				__builder.OpenElement(251, "td");
				__builder.AddAttribute(252, "class", "num");
				__builder.AddContent(253, filteredEncounterCard.TimesRevealed);
				__builder.CloseElement();
				__builder.AddMarkupContent(254, "\n                  ");
				__builder.OpenElement(255, "td");
				__builder.AddAttribute(256, "class", "num");
				__builder.AddContent(257, filteredEncounterCard.GamesAppearedIn);
				__builder.CloseElement();
				__builder.AddMarkupContent(258, "\n                  ");
				__builder.OpenElement(259, "td");
				__builder.AddAttribute(260, "class", "num");
				__builder.AddContent(261, Math.Round(filteredEncounterCard.AvgFirstTurn, 1));
				__builder.CloseElement();
				__builder.AddMarkupContent(262, "\n                  ");
				__builder.OpenElement(263, "td");
				__builder.AddAttribute(264, "class", "num");
				__builder.AddContent(265, filteredEncounterCard.TotalDamageDealt);
				__builder.CloseElement();
				__builder.AddMarkupContent(266, "\n                  ");
				__builder.OpenElement(267, "td");
				__builder.AddAttribute(268, "class", "num");
				__builder.AddContent(269, filteredEncounterCard.TotalThreatPlaced);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(270, "section");
			__builder.AddAttribute(271, "class", "pts-panel");
			__builder.AddMarkupContent(272, "<h2 class=\"t-label t-label--lg\">Recent games</h2>\n        ");
			__builder.OpenElement(273, "div");
			__builder.AddAttribute(274, "class", "tbl-wrap");
			__builder.OpenElement(275, "table");
			__builder.AddAttribute(276, "class", "tbl");
			__builder.AddMarkupContent(277, "<thead><tr><th>When</th>\n                <th>User</th>\n                <th>Hero</th>\n                <th>Aspect</th>\n                <th>Scenario</th>\n                <th>Result</th>\n                <th class=\"num\">Turns</th>\n                <th class=\"num\">HP%</th></tr></thead>\n            ");
			__builder.OpenElement(278, "tbody");
			foreach (RecentGame recentGame in stats.RecentGames)
			{
				__builder.OpenElement(279, "tr");
				__builder.OpenElement(280, "td");
				__builder.AddContent(281, recentGame.CompletedAt.ToLocalTime().ToString("MM/dd HH:mm"));
				__builder.CloseElement();
				__builder.AddMarkupContent(282, "\n                  ");
				__builder.OpenElement(283, "td");
				__builder.AddContent(284, recentGame.Username);
				__builder.CloseElement();
				__builder.AddMarkupContent(285, "\n                  ");
				__builder.OpenElement(286, "td");
				__builder.AddContent(287, recentGame.HeroName);
				__builder.CloseElement();
				__builder.AddMarkupContent(288, "\n                  ");
				__builder.OpenElement(289, "td");
				__builder.AddContent(290, recentGame.Aspect);
				__builder.CloseElement();
				__builder.AddMarkupContent(291, "\n                  ");
				__builder.OpenElement(292, "td");
				__builder.AddContent(293, recentGame.VillainName);
				__builder.CloseElement();
				__builder.AddMarkupContent(294, "\n                  ");
				__builder.OpenElement(295, "td");
				__builder.AddAttribute(296, "class", recentGame.Result.Contains("Victory", StringComparison.OrdinalIgnoreCase) ? "pts-good" : "pts-bad");
				__builder.AddContent(297, recentGame.Result);
				__builder.CloseElement();
				__builder.AddMarkupContent(298, "\n                  ");
				__builder.OpenElement(299, "td");
				__builder.AddAttribute(300, "class", "num");
				__builder.AddContent(301, recentGame.Turns);
				__builder.CloseElement();
				__builder.AddMarkupContent(302, "\n                  ");
				__builder.OpenElement(303, "td");
				__builder.AddAttribute(304, "class", "num");
				__builder.AddContent(305, recentGame.HeroHpPctRemaining);
				__builder.AddContent(306, "%");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else if (!isLoading)
		{
			__builder.AddMarkupContent(307, "<p class=\"t-prose t-ink-3\">No data yet — adjust filters and apply.</p>");
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		await LoadStats();
	}

	private async Task LoadStats()
	{
		isLoading = true;
		errorMessage = null;
		try
		{
			string text = $"api/playtest/stats?sinceDays={filterSinceDays}";
			if (!string.IsNullOrWhiteSpace(filterHero))
			{
				text = text + "&hero=" + Uri.EscapeDataString(filterHero.Trim());
			}
			if (!string.IsNullOrWhiteSpace(filterVillain))
			{
				text = text + "&villain=" + Uri.EscapeDataString(filterVillain.Trim());
			}
			stats = await Http.GetFromJsonAsync<PlaytestStatsResponse>(text);
		}
		catch (Exception ex)
		{
			errorMessage = "Could not load stats: " + ex.Message;
		}
		finally
		{
			isLoading = false;
		}
	}

	private string WinRateClass(double rate)
	{
		if (!(rate >= 65.0))
		{
			if (!(rate <= 35.0))
			{
				return "";
			}
			return "pts-bad";
		}
		return "pts-good";
	}

	private string PlayRateClass(double rate)
	{
		if (!(rate >= 70.0))
		{
			if (!(rate <= 40.0))
			{
				return "";
			}
			return "pts-warn";
		}
		return "pts-good";
	}
}
