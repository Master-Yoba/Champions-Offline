using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[Authorize]
[Route("/history")]
public class GameHistory : ComponentBase
{
	public class GameHistoryResponse
	{
		public List<CompletedGameSummaryDto> Games { get; set; } = new List<CompletedGameSummaryDto>();

		public int TotalCount { get; set; }

		public int Page { get; set; }

		public int PageSize { get; set; }

		public int TotalPages { get; set; }

		public bool IsAdmin { get; set; }

		public string Scope { get; set; } = "mine";

		public int HiddenCount { get; set; }
	}

	public class CompletedGameSummaryDto
	{
		public Guid Id { get; set; }

		public string GameSessionId { get; set; } = "";

		public string Result { get; set; } = "";

		public string ResultMessage { get; set; } = "";

		public int TotalTurns { get; set; }

		public TimeSpan GameDuration { get; set; }

		public DateTime CompletedAt { get; set; }

		public string HeroName { get; set; } = "";

		public string AspectName { get; set; } = "";

		public string? DeckName { get; set; }

		public long? MarvelCdbDeckId { get; set; }

		public string VillainName { get; set; } = "";

		public string Difficulty { get; set; } = "";

		public List<string> Modules { get; set; } = new List<string>();

		public string DifficultyLabel { get; set; } = "";

		public string DifficultyText
		{
			get
			{
				if (!string.IsNullOrEmpty(DifficultyLabel))
				{
					return DifficultyLabel;
				}
				return Difficulty;
			}
		}

		public int TotalDamageDealt { get; set; }

		public int TotalThreatRemoved { get; set; }

		public Guid? ChallengeLinkId { get; set; }

		public Guid? ReplayId { get; set; }

		public string Username { get; set; } = "Guest";

		public List<string> HeroNames { get; set; } = new List<string>();

		public int PlayerCount { get; set; } = 1;

		public List<string> HeroAspects { get; set; } = new List<string>();

		public string HeroLabel
		{
			get
			{
				if (HeroNames.Count <= 1)
				{
					return HeroName;
				}
				return string.Join(" & ", HeroNames);
			}
		}

		public string HeroAspectLabel
		{
			get
			{
				if (HeroNames.Count <= 1)
				{
					return HeroName + " (" + AspectName + ")";
				}
				return string.Join(" & ", HeroNames.Select((string h, int i) => (!string.IsNullOrEmpty(AspectOfSeat(i))) ? (h + " (" + AspectOfSeat(i) + ")") : h));
			}
		}

		public string AspectOfSeat(int i)
		{
			if (i >= HeroAspects.Count)
			{
				if (i != 0)
				{
					return "";
				}
				return AspectName;
			}
			return HeroAspects[i];
		}
	}

	public class CompletedGameDetailDto : CompletedGameSummaryDto
	{
		public int FinalHeroHealth { get; set; }

		public int MaxHeroHealth { get; set; }

		public int VillainStage { get; set; }

		public int VillainHealth { get; set; }

		public int VillainMaxHealth { get; set; }

		public int MainSchemeStage { get; set; }

		public int MainSchemeThreat { get; set; }

		public int TotalAttacks { get; set; }

		public int AttacksDefended { get; set; }

		public int AttacksUndefended { get; set; }

		public int TotalCardsPlayed { get; set; }

		public int TotalCardsDrawn { get; set; }

		public int EventsPlayed { get; set; }

		public int UpgradesPlayed { get; set; }

		public int SupportsPlayed { get; set; }

		public int AlliesPlayed { get; set; }

		public int EncounterCardsDrawn { get; set; }

		public int MinionsDefeated { get; set; }

		public int SideSchemesDefeated { get; set; }

		public int BoostCardsDrawn { get; set; }

		public int TimesStunned { get; set; }

		public int TimesConfused { get; set; }

		public int TimesTough { get; set; }

		public int TimesFlipped { get; set; }

		public int AlliesDefeated { get; set; }

		public List<CardStatDto> HeroCardStats { get; set; } = new List<CardStatDto>();

		public List<CardStatDto> VillainCardStats { get; set; } = new List<CardStatDto>();

		public List<SeatContributionDto> Seats { get; set; } = new List<SeatContributionDto>();
	}

	public class SeatContributionDto
	{
		public int PlayerNumber { get; set; }

		public string HeroName { get; set; } = "";

		public string AspectName { get; set; } = "";

		public int FinalHeroHealth { get; set; }

		public int MaxHeroHealth { get; set; }

		public int DamageToVillains { get; set; }

		public int DamageToMinions { get; set; }

		public int ThreatFromMainSchemes { get; set; }

		public int ThreatFromSideSchemes { get; set; }

		public int DamagePrevented { get; set; }

		public int AttacksDefended { get; set; }

		public int CardsPlayed { get; set; }
	}

	public class CardStatDto
	{
		public string CardName { get; set; } = "";

		public string CardType { get; set; } = "";

		public string? Aspect { get; set; }

		public int TimesPlayed { get; set; }

		public int TimesDrawn { get; set; }

		public int TimesRevealed { get; set; }
	}

	public class AggregateStatsDto
	{
		public int TotalGames { get; set; }

		public int Wins { get; set; }

		public int Losses { get; set; }

		public double WinRate { get; set; }

		public double AverageTurns { get; set; }
	}

	public class FilterOptionsDto
	{
		public List<string> Heroes { get; set; } = new List<string>();

		public List<string> Villains { get; set; } = new List<string>();

		public List<string> Aspects { get; set; } = new List<string>();

		public List<string> Difficulties { get; set; } = new List<string>();

		public List<ModuleOptionDto> Modules { get; set; } = new List<ModuleOptionDto>();
	}

	public class ModuleOptionDto
	{
		public string Id { get; set; } = "";

		public string Name { get; set; } = "";
	}

	private List<CompletedGameSummaryDto>? games;

	private CompletedGameDetailDto? selectedGame;

	private AggregateStatsDto? aggregateStats;

	private FilterOptionsDto filterOptions = new FilterOptionsDto();

	private string heroFilter = "";

	private string villainFilter = "";

	private string aspectFilter = "";

	private string resultFilter = "";

	private string difficultyFilter = "";

	private string moduleFilter = "";

	private int currentPage = 1;

	private int pageSize = 20;

	private int totalCount;

	private int totalPages;

	private bool isLoading = true;

	private string? loadError;

	private bool isAdmin;

	private string scope = "mine";

	private bool showHidden;

	private int hiddenCount;

	private Guid? hidingId;

	private bool HasFilter
	{
		get
		{
			if (string.IsNullOrEmpty(heroFilter) && string.IsNullOrEmpty(villainFilter) && string.IsNullOrEmpty(aspectFilter) && string.IsNullOrEmpty(resultFilter) && string.IsNullOrEmpty(difficultyFilter))
			{
				return !string.IsNullOrEmpty(moduleFilter);
			}
			return true;
		}
	}

	private string DetailTitle
	{
		get
		{
			if (selectedGame != null)
			{
				return selectedGame.HeroName + " vs " + selectedGame.VillainName;
			}
			return "";
		}
	}

	private bool ShowingEveryone
	{
		get
		{
			if (isAdmin)
			{
				return scope == "all";
			}
			return false;
		}
	}

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddContent(2, "Game History - Marvel Champions");
		}));
		__builder.CloseComponent();
		if (Ui.IsV2)
		{
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "page");
			__builder.OpenElement(5, "div");
			__builder.AddAttribute(6, "class", "page__inner cyc");
			__builder.OpenElement(7, "a");
			__builder.AddAttribute(8, "class", "cyc__back t-label");
			__builder.AddAttribute(9, "href", "/");
			__builder.OpenComponent<Glyph>(10);
			__builder.AddComponentParameter(11, "Name", "chevron-right");
			__builder.AddComponentParameter(12, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.AddComponentParameter(13, "Class", "cyc__backicon");
			__builder.CloseComponent();
			__builder.AddContent(14, " Play");
			__builder.CloseElement();
			__builder.AddMarkupContent(15, "\n\n    ");
			__builder.OpenElement(16, "header");
			__builder.AddAttribute(17, "class", "cyc__head");
			__builder.OpenElement(18, "div");
			__builder.OpenElement(19, "div");
			__builder.AddAttribute(20, "class", "page__eyebrow");
			RenderTreeBuilder renderTreeBuilder = __builder;
			string textContent;
			if (ShowingEveryone)
			{
				textContent = "Every game on the platform";
			}
			else
			{
				textContent = (showHidden ? "Games you hid from this list" : "Every game you have finished");
			}
			renderTreeBuilder.AddContent(21, textContent);
			__builder.CloseElement();
			__builder.AddMarkupContent(22, "\n        ");
			__builder.AddMarkupContent(23, "<h1 class=\"page__title\">History</h1>");
			__builder.CloseElement();
			__builder.CloseElement();
			if (aggregateStats != null)
			{
				__builder.OpenElement(24, "dl");
				__builder.AddAttribute(25, "class", "tally");
				__builder.OpenElement(26, "div");
				__builder.AddMarkupContent(27, "<dt>Games</dt>");
				__builder.OpenElement(28, "dd");
				__builder.AddAttribute(29, "class", "t-num");
				__builder.AddContent(30, aggregateStats.TotalGames);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(31, "\n        ");
				__builder.OpenElement(32, "div");
				__builder.AddMarkupContent(33, "<dt>Won</dt>");
				__builder.OpenElement(34, "dd");
				__builder.AddAttribute(35, "class", "t-num t-ok");
				__builder.AddContent(36, aggregateStats.Wins);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(37, "\n        ");
				__builder.OpenElement(38, "div");
				__builder.AddMarkupContent(39, "<dt>Lost</dt>");
				__builder.OpenElement(40, "dd");
				__builder.AddAttribute(41, "class", "t-num t-danger");
				__builder.AddContent(42, aggregateStats.Losses);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(43, "\n        ");
				__builder.OpenElement(44, "div");
				__builder.AddMarkupContent(45, "<dt>Win rate</dt>");
				__builder.OpenElement(46, "dd");
				__builder.AddAttribute(47, "class", "t-num");
				__builder.AddContent(48, aggregateStats.WinRate.ToString("F1"));
				__builder.AddMarkupContent(49, "<span class=\"t-num__of\">%</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(50, "\n        ");
				__builder.OpenElement(51, "div");
				__builder.AddMarkupContent(52, "<dt>Avg turns</dt>");
				__builder.OpenElement(53, "dd");
				__builder.AddAttribute(54, "class", "t-num");
				__builder.AddContent(55, aggregateStats.AverageTurns.ToString("F1"));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(56, "div");
			__builder.AddAttribute(57, "class", "sift");
			if (isAdmin)
			{
				__builder.OpenElement(58, "div");
				__builder.AddAttribute(59, "class", "field");
				__builder.AddMarkupContent(60, "<span class=\"t-label\">Players</span>\n          ");
				__builder.OpenElement(61, "button");
				__builder.AddAttribute(62, "type", "button");
				__builder.AddAttribute(63, "class", "btn btn--quiet");
				__builder.AddAttribute(64, "aria-pressed", ShowingEveryone);
				__builder.AddAttribute(65, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ToggleScope));
				__builder.AddContent(66, ShowingEveryone ? "Show just mine" : "Show all players");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(67, "label");
			__builder.AddAttribute(68, "class", "field");
			__builder.AddMarkupContent(69, "<span class=\"t-label\">Hero</span>\n        ");
			__builder.OpenElement(70, "select");
			__builder.AddAttribute(71, "class", "field__input");
			__builder.AddAttribute(72, "value", BindConverter.FormatValue(heroFilter));
			__builder.AddAttribute(73, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
			{
				heroFilter = __value;
				return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
			}, heroFilter), heroFilter));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(74, "option");
			__builder.AddAttribute(75, "value");
			__builder.AddContent(76, "Any");
			__builder.CloseElement();
			foreach (string hero in filterOptions.Heroes)
			{
				__builder.OpenElement(77, "option");
				__builder.AddAttribute(78, "value", hero);
				__builder.AddContent(79, hero);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(80, "\n      ");
			__builder.OpenElement(81, "label");
			__builder.AddAttribute(82, "class", "field");
			__builder.AddMarkupContent(83, "<span class=\"t-label\">Villain</span>\n        ");
			__builder.OpenElement(84, "select");
			__builder.AddAttribute(85, "class", "field__input");
			__builder.AddAttribute(86, "value", BindConverter.FormatValue(villainFilter));
			__builder.AddAttribute(87, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
			{
				villainFilter = __value;
				return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
			}, villainFilter), villainFilter));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(88, "option");
			__builder.AddAttribute(89, "value");
			__builder.AddContent(90, "Any");
			__builder.CloseElement();
			foreach (string villain in filterOptions.Villains)
			{
				__builder.OpenElement(91, "option");
				__builder.AddAttribute(92, "value", villain);
				__builder.AddContent(93, villain);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(94, "\n      ");
			__builder.OpenElement(95, "label");
			__builder.AddAttribute(96, "class", "field");
			__builder.AddMarkupContent(97, "<span class=\"t-label\">Aspect</span>\n        ");
			__builder.OpenElement(98, "select");
			__builder.AddAttribute(99, "class", "field__input");
			__builder.AddAttribute(100, "value", BindConverter.FormatValue(aspectFilter));
			__builder.AddAttribute(101, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
			{
				aspectFilter = __value;
				return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
			}, aspectFilter), aspectFilter));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(102, "option");
			__builder.AddAttribute(103, "value");
			__builder.AddContent(104, "Any");
			__builder.CloseElement();
			foreach (string aspect in filterOptions.Aspects)
			{
				__builder.OpenElement(105, "option");
				__builder.AddAttribute(106, "value", aspect);
				__builder.AddContent(107, aspect);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(108, "\n      ");
			__builder.OpenElement(109, "label");
			__builder.AddAttribute(110, "class", "field");
			__builder.AddMarkupContent(111, "<span class=\"t-label\">Result</span>\n        ");
			__builder.OpenElement(112, "select");
			__builder.AddAttribute(113, "class", "field__input");
			__builder.AddAttribute(114, "value", BindConverter.FormatValue(resultFilter));
			__builder.AddAttribute(115, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
			{
				resultFilter = __value;
				return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
			}, resultFilter), resultFilter));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(116, "option");
			__builder.AddAttribute(117, "value");
			__builder.AddContent(118, "Any");
			__builder.CloseElement();
			__builder.AddMarkupContent(119, "\n          ");
			__builder.OpenElement(120, "option");
			__builder.AddAttribute(121, "value", "Victory");
			__builder.AddContent(122, "Won");
			__builder.CloseElement();
			__builder.AddMarkupContent(123, "\n          ");
			__builder.OpenElement(124, "option");
			__builder.AddAttribute(125, "value", "Defeat");
			__builder.AddContent(126, "Lost");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(127, "\n      ");
			__builder.OpenElement(128, "label");
			__builder.AddAttribute(129, "class", "field");
			__builder.AddMarkupContent(130, "<span class=\"t-label\">Difficulty</span>\n        ");
			__builder.OpenElement(131, "select");
			__builder.AddAttribute(132, "class", "field__input");
			__builder.AddAttribute(133, "value", BindConverter.FormatValue(difficultyFilter));
			__builder.AddAttribute(134, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
			{
				difficultyFilter = __value;
				return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
			}, difficultyFilter), difficultyFilter));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(135, "option");
			__builder.AddAttribute(136, "value");
			__builder.AddContent(137, "Any");
			__builder.CloseElement();
			foreach (string difficulty in filterOptions.Difficulties)
			{
				__builder.OpenElement(138, "option");
				__builder.AddAttribute(139, "value", difficulty);
				__builder.AddContent(140, difficulty);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(141, "\n      ");
			__builder.OpenElement(142, "label");
			__builder.AddAttribute(143, "class", "field");
			__builder.AddMarkupContent(144, "<span class=\"t-label\">Modular set</span>\n        ");
			__builder.OpenElement(145, "select");
			__builder.AddAttribute(146, "class", "field__input");
			__builder.AddAttribute(147, "value", BindConverter.FormatValue(moduleFilter));
			__builder.AddAttribute(148, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
			{
				moduleFilter = __value;
				return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
			}, moduleFilter), moduleFilter));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(149, "option");
			__builder.AddAttribute(150, "value");
			__builder.AddContent(151, "Any");
			__builder.CloseElement();
			foreach (ModuleOptionDto module in filterOptions.Modules)
			{
				__builder.OpenElement(152, "option");
				__builder.AddAttribute(153, "value", module.Id);
				__builder.AddContent(154, module.Name);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			if (HasFilter)
			{
				__builder.OpenComponent<Button>(155);
				__builder.AddComponentParameter(156, "Weight", "quiet");
				__builder.AddComponentParameter(157, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ClearFilters)));
				__builder.AddAttribute(158, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(159, "Clear");
				}));
				__builder.CloseComponent();
			}
			if (!ShowingEveryone && (showHidden || hiddenCount > 0))
			{
				__builder.OpenComponent<Button>(160);
				__builder.AddComponentParameter(161, "Weight", "quiet");
				__builder.AddComponentParameter(162, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ToggleHidden)));
				__builder.AddAttribute(163, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(164, showHidden ? "Back to your games" : $"Show hidden games ({hiddenCount})");
				}));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			if (isLoading)
			{
				__builder.OpenElement(165, "p");
				__builder.AddAttribute(166, "class", "t-prose t-ink-3");
				__builder.AddContent(167, ShowingEveryone ? "Loading games…" : "Loading your games…");
				__builder.CloseElement();
			}
			else if (loadError != null)
			{
				__builder.OpenElement(168, "p");
				__builder.AddAttribute(169, "class", "t-prose t-danger");
				__builder.AddContent(170, loadError);
				__builder.CloseElement();
				__builder.AddMarkupContent(171, "\n      ");
				__builder.OpenComponent<Button>(172);
				__builder.AddComponentParameter(173, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LoadGames)));
				__builder.AddAttribute(174, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(175, "Try again");
				}));
				__builder.CloseComponent();
			}
			else if (games == null || games.Count == 0)
			{
				__builder.OpenElement(176, "p");
				__builder.AddAttribute(177, "class", "t-prose t-ink-3");
				RenderTreeBuilder renderTreeBuilder2 = __builder;
				string textContent2;
				if (showHidden)
				{
					textContent2 = (HasFilter ? "No hidden games match those filters." : "No hidden games.");
				}
				else if (HasFilter)
				{
					textContent2 = "No games match those filters.";
				}
				else
				{
					textContent2 = (ShowingEveryone ? "No finished games on the platform yet." : "No finished games yet. Play one and it shows up here.");
				}
				renderTreeBuilder2.AddContent(178, textContent2);
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(179, "ul");
				__builder.AddAttribute(180, "class", "games");
				foreach (CompletedGameSummaryDto game3 in games)
				{
					CompletedGameSummaryDto game = game3;
					bool flag = game.Result == "Victory";
					__builder.OpenElement(181, "li");
					__builder.AddAttribute(182, "class", "game " + (flag ? "is-won" : "is-lost"));
					__builder.OpenElement(183, "div");
					__builder.AddAttribute(184, "class", "game__line");
					__builder.OpenElement(185, "span");
					__builder.AddAttribute(186, "class", "game__result t-label");
					__builder.AddContent(187, flag ? "Won" : "Lost");
					__builder.CloseElement();
					__builder.AddMarkupContent(188, "\n              ");
					__builder.OpenElement(189, "span");
					__builder.AddAttribute(190, "class", "game__matchup");
					if (game.HeroNames.Count > 1)
					{
						for (int num = 0; num < game.HeroNames.Count; num++)
						{
							if (num > 0)
							{
								__builder.AddContent(191, " & ");
							}
							__builder.OpenElement(192, "b");
							__builder.AddContent(193, game.HeroNames[num]);
							__builder.CloseElement();
							__builder.AddMarkupContent(194, "\n                    ");
							__builder.OpenElement(195, "span");
							__builder.AddAttribute(196, "class", "t-ink-3");
							__builder.AddContent(197, game.AspectOfSeat(num));
							__builder.CloseElement();
						}
					}
					else
					{
						__builder.OpenElement(198, "b");
						__builder.AddContent(199, game.HeroLabel);
						__builder.CloseElement();
						__builder.AddMarkupContent(200, "\n                  ");
						__builder.OpenElement(201, "span");
						__builder.AddAttribute(202, "class", "t-ink-3");
						__builder.AddContent(203, game.AspectName);
						__builder.CloseElement();
					}
					__builder.AddMarkupContent(204, "<span class=\"game__vs\">vs</span>\n                ");
					__builder.OpenElement(205, "b");
					__builder.AddContent(206, game.VillainName);
					__builder.CloseElement();
					__builder.AddMarkupContent(207, "\n                ");
					__builder.OpenElement(208, "span");
					__builder.AddAttribute(209, "class", "t-ink-3");
					__builder.AddContent(210, game.DifficultyText);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(211, "\n              ");
					__builder.OpenElement(212, "span");
					__builder.AddAttribute(213, "class", "game__when t-small t-ink-3");
					__builder.AddContent(214, game.CompletedAt.ToLocalTime().ToString("MMM d, yyyy"));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(215, "\n            ");
					__builder.OpenElement(216, "div");
					__builder.AddAttribute(217, "class", "game__line game__line--sub");
					__builder.OpenElement(218, "span");
					__builder.AddAttribute(219, "class", "t-small t-ink-3");
					__builder.AddContent(220, game.TotalTurns);
					__builder.AddContent(221, " turns · ");
					__builder.AddContent(222, game.TotalDamageDealt);
					__builder.AddMarkupContent(223, " damage &middot;\n                ");
					__builder.AddContent(224, game.TotalThreatRemoved);
					__builder.AddContent(225, " thwarted · ");
					__builder.AddContent(226, FormatDuration(game.GameDuration));
					if (game.Modules.Count > 0)
					{
						__builder.AddContent(227, " · ");
						__builder.OpenElement(228, "span");
						__builder.AddAttribute(229, "class", "game__mods");
						__builder.AddContent(230, string.Join(", ", game.Modules));
						__builder.CloseElement();
					}
					if (game.ChallengeLinkId.HasValue)
					{
						__builder.AddContent(231, " · challenge");
					}
					if (!string.IsNullOrEmpty(game.Username))
					{
						__builder.AddContent(232, " · ");
						__builder.AddContent(233, game.Username);
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(234, "\n              ");
					__builder.OpenElement(235, "span");
					__builder.AddAttribute(236, "class", "game__acts");
					__builder.OpenComponent<Button>(237);
					__builder.AddComponentParameter(238, "Size", "sm");
					__builder.AddComponentParameter(239, "Weight", "quiet");
					__builder.AddComponentParameter(240, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ShowGameDetails(game.Id))));
					__builder.AddAttribute(241, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						renderTreeBuilder3.AddContent(242, "Details");
					}));
					__builder.CloseComponent();
					if (game.ReplayId.HasValue)
					{
						__builder.OpenComponent<Button>(243);
						__builder.AddComponentParameter(244, "Size", "sm");
						__builder.AddComponentParameter(245, "Weight", "quiet");
						__builder.AddComponentParameter(246, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							WatchReplay(game.ReplayId.Value);
						})));
						__builder.AddAttribute(247, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
						{
							renderTreeBuilder3.AddContent(248, "Replay");
						}));
						__builder.CloseComponent();
						__builder.AddMarkupContent(249, "\n                  ");
						__builder.OpenComponent<Button>(250);
						__builder.AddComponentParameter(251, "Size", "sm");
						__builder.AddComponentParameter(252, "Weight", "quiet");
						__builder.AddComponentParameter(253, "Title", "Copy a link to this replay");
						__builder.AddComponentParameter(254, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => CopyReplayLink(game.ReplayId.Value))));
						__builder.AddAttribute(255, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
						{
							renderTreeBuilder3.AddContent(256, "Copy link");
						}));
						__builder.CloseComponent();
					}
					if (!ShowingEveryone)
					{
						__builder.OpenComponent<Button>(257);
						__builder.AddComponentParameter(258, "Size", "sm");
						__builder.AddComponentParameter(259, "Weight", "quiet");
						__builder.AddComponentParameter(260, "Disabled", RuntimeHelpers.TypeCheck(hidingId == game.Id));
						__builder.AddComponentParameter(261, "Title", RuntimeHelpers.TypeCheck(showHidden ? "Put this game back in your history" : "Take this game out of this list. Your stats still count it."));
						__builder.AddComponentParameter(262, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => SetHidden(game.Id, !showHidden))));
						__builder.AddAttribute(263, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
						{
							renderTreeBuilder3.AddContent(264, showHidden ? "Show in history" : "Hide from history");
						}));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (totalPages > 1)
				{
					__builder.OpenElement(265, "nav");
					__builder.AddAttribute(266, "class", "pager");
					__builder.AddAttribute(267, "aria-label", "Pages");
					__builder.OpenComponent<Button>(268);
					__builder.AddComponentParameter(269, "Size", "sm");
					__builder.AddComponentParameter(270, "Disabled", RuntimeHelpers.TypeCheck(currentPage == 1));
					__builder.AddComponentParameter(271, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ChangePage(1))));
					__builder.AddAttribute(272, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						renderTreeBuilder3.AddContent(273, "First");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(274, "\n          ");
					__builder.OpenComponent<Button>(275);
					__builder.AddComponentParameter(276, "Size", "sm");
					__builder.AddComponentParameter(277, "Disabled", RuntimeHelpers.TypeCheck(currentPage == 1));
					__builder.AddComponentParameter(278, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ChangePage(currentPage - 1))));
					__builder.AddAttribute(279, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						renderTreeBuilder3.AddContent(280, "Previous");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(281, "\n          ");
					__builder.OpenElement(282, "span");
					__builder.AddAttribute(283, "class", "t-small t-ink-3");
					__builder.AddContent(284, "Page ");
					__builder.AddContent(285, currentPage);
					__builder.AddContent(286, " of ");
					__builder.AddContent(287, totalPages);
					__builder.AddContent(288, " · ");
					__builder.AddContent(289, totalCount);
					__builder.AddContent(290, " games");
					__builder.CloseElement();
					__builder.AddMarkupContent(291, "\n          ");
					__builder.OpenComponent<Button>(292);
					__builder.AddComponentParameter(293, "Size", "sm");
					__builder.AddComponentParameter(294, "Disabled", RuntimeHelpers.TypeCheck(currentPage == totalPages));
					__builder.AddComponentParameter(295, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ChangePage(currentPage + 1))));
					__builder.AddAttribute(296, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						renderTreeBuilder3.AddContent(297, "Next");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(298, "\n          ");
					__builder.OpenComponent<Button>(299);
					__builder.AddComponentParameter(300, "Size", "sm");
					__builder.AddComponentParameter(301, "Disabled", RuntimeHelpers.TypeCheck(currentPage == totalPages));
					__builder.AddComponentParameter(302, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ChangePage(totalPages))));
					__builder.AddAttribute(303, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						renderTreeBuilder3.AddContent(304, "Last");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenComponent<Sheet>(305);
			__builder.AddComponentParameter(306, "Open", RuntimeHelpers.TypeCheck(selectedGame != null));
			__builder.AddComponentParameter(307, "Title", RuntimeHelpers.TypeCheck(DetailTitle));
			__builder.AddComponentParameter(308, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)CloseDetails)));
			__builder.AddComponentParameter(309, "Class", "sheet--pile");
			__builder.AddAttribute(310, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
			{
				if (selectedGame != null)
				{
					renderTreeBuilder3.OpenElement(311, "p");
					renderTreeBuilder3.AddAttribute(312, "class", "t-prose");
					renderTreeBuilder3.OpenElement(313, "b");
					renderTreeBuilder3.AddAttribute(314, "class", (selectedGame.Result == "Victory") ? "t-ok" : "t-danger");
					renderTreeBuilder3.AddContent(315, selectedGame.Result);
					renderTreeBuilder3.CloseElement();
					if (!string.IsNullOrEmpty(selectedGame.ResultMessage))
					{
						renderTreeBuilder3.AddContent(316, " — ");
						renderTreeBuilder3.AddContent(317, selectedGame.ResultMessage);
					}
					renderTreeBuilder3.CloseElement();
					renderTreeBuilder3.OpenElement(318, "div");
					renderTreeBuilder3.AddAttribute(319, "class", "facts");
					renderTreeBuilder3.AddContent(320, Facts("Hero", new (string, string)[4]
					{
						((selectedGame.HeroNames.Count > 1) ? "Heroes" : "Hero", selectedGame.HeroAspectLabel),
						("Final health", $"{selectedGame.FinalHeroHealth} / {selectedGame.MaxHeroHealth}"),
						("Times flipped", selectedGame.TimesFlipped.ToString()),
						("Allies defeated", selectedGame.AlliesDefeated.ToString())
					}));
					renderTreeBuilder3.AddMarkupContent(321, "\n\n      ");
					renderTreeBuilder3.AddContent(322, Facts("Villain", new (string, string)[5]
					{
						("Villain", $"{selectedGame.VillainName} (stage {selectedGame.VillainStage})"),
						("Difficulty", selectedGame.DifficultyText),
						("Modular sets", (selectedGame.Modules.Count > 0) ? string.Join(", ", selectedGame.Modules) : "None"),
						("Final health", $"{selectedGame.VillainHealth} / {selectedGame.VillainMaxHealth}"),
						("Scheme threat", $"{selectedGame.MainSchemeThreat} (stage {selectedGame.MainSchemeStage})")
					}));
					renderTreeBuilder3.AddMarkupContent(323, "\n\n      ");
					renderTreeBuilder3.AddContent(324, Facts("Combat", new (string, string)[4]
					{
						("Damage dealt", selectedGame.TotalDamageDealt.ToString()),
						("Threat removed", selectedGame.TotalThreatRemoved.ToString()),
						("Attacks defended", selectedGame.AttacksDefended.ToString()),
						("Attacks undefended", selectedGame.AttacksUndefended.ToString())
					}));
					renderTreeBuilder3.AddMarkupContent(325, "\n\n      ");
					renderTreeBuilder3.AddContent(326, Facts("Cards", new (string, string)[4]
					{
						("Played", selectedGame.TotalCardsPlayed.ToString()),
						("Drawn", selectedGame.TotalCardsDrawn.ToString()),
						("Events / upgrades / supports", $"{selectedGame.EventsPlayed} / {selectedGame.UpgradesPlayed} / {selectedGame.SupportsPlayed}"),
						("Allies played", selectedGame.AlliesPlayed.ToString())
					}));
					renderTreeBuilder3.AddMarkupContent(327, "\n\n      ");
					renderTreeBuilder3.AddContent(328, Facts("Encounter", new (string, string)[4]
					{
						("Encounter cards", selectedGame.EncounterCardsDrawn.ToString()),
						("Minions defeated", selectedGame.MinionsDefeated.ToString()),
						("Side schemes cleared", selectedGame.SideSchemesDefeated.ToString()),
						("Boost cards", selectedGame.BoostCardsDrawn.ToString())
					}));
					renderTreeBuilder3.AddMarkupContent(329, "\n\n      ");
					renderTreeBuilder3.AddContent(330, Facts("Status", new (string, string)[3]
					{
						("Times stunned", selectedGame.TimesStunned.ToString()),
						("Times confused", selectedGame.TimesConfused.ToString()),
						("Times tough", selectedGame.TimesTough.ToString())
					}));
					renderTreeBuilder3.CloseElement();
					if (selectedGame.Seats.Count > 1)
					{
						renderTreeBuilder3.AddMarkupContent(331, "<h3 class=\"t-label t-label--lg\" style=\"margin-top:var(--s-5)\">By hero</h3>\n      ");
						renderTreeBuilder3.OpenElement(332, "div");
						renderTreeBuilder3.AddAttribute(333, "class", "facts");
						renderTreeBuilder3.AddAttribute(334, "style", "margin-top:var(--s-2)");
						foreach (SeatContributionDto seat in selectedGame.Seats)
						{
							renderTreeBuilder3.AddContent(335, Facts(string.IsNullOrEmpty(seat.AspectName) ? seat.HeroName : (seat.HeroName + " (" + seat.AspectName + ")"), SeatRows(selectedGame, seat)));
						}
						renderTreeBuilder3.CloseElement();
					}
					List<CardStatDto> heroCardStats2 = selectedGame.HeroCardStats;
					if (heroCardStats2 != null && heroCardStats2.Any())
					{
						renderTreeBuilder3.AddMarkupContent(336, "<h3 class=\"t-label t-label--lg\" style=\"margin-top:var(--s-5)\">Most played cards</h3>\n      ");
						renderTreeBuilder3.OpenElement(337, "ul");
						renderTreeBuilder3.AddAttribute(338, "class", "chal chal--flat");
						renderTreeBuilder3.AddAttribute(339, "style", "margin-top:var(--s-2)");
						foreach (CardStatDto item in selectedGame.HeroCardStats.Take(10))
						{
							renderTreeBuilder3.OpenElement(340, "li");
							renderTreeBuilder3.OpenElement(341, "div");
							renderTreeBuilder3.AddAttribute(342, "class", "chal__row");
							renderTreeBuilder3.AddAttribute(343, "style", "cursor:default");
							renderTreeBuilder3.AddMarkupContent(344, "<span class=\"chal__mark\"></span>\n              ");
							renderTreeBuilder3.OpenElement(345, "span");
							renderTreeBuilder3.AddAttribute(346, "class", "chal__body");
							renderTreeBuilder3.OpenElement(347, "span");
							renderTreeBuilder3.AddAttribute(348, "class", "chal__name");
							renderTreeBuilder3.AddContent(349, item.CardName);
							renderTreeBuilder3.CloseElement();
							renderTreeBuilder3.CloseElement();
							renderTreeBuilder3.AddMarkupContent(350, "\n              ");
							renderTreeBuilder3.OpenElement(351, "span");
							renderTreeBuilder3.AddAttribute(352, "class", "chal__best t-label");
							renderTreeBuilder3.AddContent(353, item.TimesPlayed);
							renderTreeBuilder3.AddContent(354, "×");
							renderTreeBuilder3.CloseElement();
							renderTreeBuilder3.CloseElement();
							renderTreeBuilder3.CloseElement();
						}
						renderTreeBuilder3.CloseElement();
					}
					if (selectedGame.ReplayId.HasValue)
					{
						renderTreeBuilder3.OpenElement(355, "div");
						renderTreeBuilder3.AddAttribute(356, "style", "margin-top:var(--s-5)");
						renderTreeBuilder3.OpenComponent<Button>(357);
						renderTreeBuilder3.AddComponentParameter(358, "Weight", "primary");
						renderTreeBuilder3.AddComponentParameter(359, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							WatchReplay(selectedGame.ReplayId.Value);
						})));
						renderTreeBuilder3.AddAttribute(360, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder4) =>
						{
							renderTreeBuilder4.AddContent(361, "Watch the replay");
						}));
						renderTreeBuilder3.CloseComponent();
						renderTreeBuilder3.CloseElement();
					}
				}
			}));
			__builder.CloseComponent();
			return;
		}
		__builder.OpenElement(362, "div");
		__builder.AddAttribute(363, "class", "history-container");
		__builder.OpenElement(364, "header");
		__builder.AddAttribute(365, "class", "history-header");
		__builder.OpenElement(366, "nav");
		__builder.AddAttribute(367, "class", "header-nav");
		__builder.OpenElement(368, "button");
		__builder.AddAttribute(369, "class", "nav-back");
		__builder.AddAttribute(370, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Navigation.NavigateTo("/");
		}));
		__builder.AddMarkupContent(371, "<span>&larr;</span> Home\n            ");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(372, "\n        ");
		__builder.AddMarkupContent(373, "<h1>Game History</h1>\n        ");
		__builder.AddMarkupContent(374, "<p class=\"subtitle\">Browse completed games, view stats, and watch replays</p>");
		__builder.CloseElement();
		__builder.AddMarkupContent(375, "\n\n    \n    ");
		__builder.OpenElement(376, "section");
		__builder.AddAttribute(377, "class", "filters-section");
		__builder.OpenElement(378, "div");
		__builder.AddAttribute(379, "class", "filters-row");
		if (isAdmin)
		{
			__builder.OpenElement(380, "div");
			__builder.AddAttribute(381, "class", "filter-group");
			__builder.AddMarkupContent(382, "<label>Players</label>\n                    ");
			__builder.OpenElement(383, "button");
			__builder.AddAttribute(384, "type", "button");
			__builder.AddAttribute(385, "aria-pressed", ShowingEveryone);
			__builder.AddAttribute(386, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ToggleScope));
			__builder.AddContent(387, ShowingEveryone ? "Show just mine" : "Show all players");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(388, "div");
		__builder.AddAttribute(389, "class", "filter-group");
		__builder.AddMarkupContent(390, "<label>Hero</label>\n                ");
		__builder.OpenElement(391, "select");
		__builder.AddAttribute(392, "value", BindConverter.FormatValue(heroFilter));
		__builder.AddAttribute(393, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
		{
			heroFilter = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
		}, heroFilter), heroFilter));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(394, "option");
		__builder.AddAttribute(395, "value");
		__builder.AddContent(396, "All Heroes");
		__builder.CloseElement();
		foreach (string hero2 in filterOptions.Heroes)
		{
			__builder.OpenElement(397, "option");
			__builder.AddAttribute(398, "value", hero2);
			__builder.AddContent(399, hero2);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(400, "\n\n            ");
		__builder.OpenElement(401, "div");
		__builder.AddAttribute(402, "class", "filter-group");
		__builder.AddMarkupContent(403, "<label>Villain</label>\n                ");
		__builder.OpenElement(404, "select");
		__builder.AddAttribute(405, "value", BindConverter.FormatValue(villainFilter));
		__builder.AddAttribute(406, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
		{
			villainFilter = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
		}, villainFilter), villainFilter));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(407, "option");
		__builder.AddAttribute(408, "value");
		__builder.AddContent(409, "All Villains");
		__builder.CloseElement();
		foreach (string villain2 in filterOptions.Villains)
		{
			__builder.OpenElement(410, "option");
			__builder.AddAttribute(411, "value", villain2);
			__builder.AddContent(412, villain2);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(413, "\n\n            ");
		__builder.OpenElement(414, "div");
		__builder.AddAttribute(415, "class", "filter-group");
		__builder.AddMarkupContent(416, "<label>Aspect</label>\n                ");
		__builder.OpenElement(417, "select");
		__builder.AddAttribute(418, "value", BindConverter.FormatValue(aspectFilter));
		__builder.AddAttribute(419, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
		{
			aspectFilter = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
		}, aspectFilter), aspectFilter));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(420, "option");
		__builder.AddAttribute(421, "value");
		__builder.AddContent(422, "All Aspects");
		__builder.CloseElement();
		foreach (string aspect2 in filterOptions.Aspects)
		{
			__builder.OpenElement(423, "option");
			__builder.AddAttribute(424, "value", aspect2);
			__builder.AddContent(425, aspect2);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(426, "\n\n            ");
		__builder.OpenElement(427, "div");
		__builder.AddAttribute(428, "class", "filter-group");
		__builder.AddMarkupContent(429, "<label>Result</label>\n                ");
		__builder.OpenElement(430, "select");
		__builder.AddAttribute(431, "value", BindConverter.FormatValue(resultFilter));
		__builder.AddAttribute(432, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
		{
			resultFilter = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
		}, resultFilter), resultFilter));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(433, "option");
		__builder.AddAttribute(434, "value");
		__builder.AddContent(435, "All Results");
		__builder.CloseElement();
		__builder.AddMarkupContent(436, "\n                    ");
		__builder.OpenElement(437, "option");
		__builder.AddAttribute(438, "value", "Victory");
		__builder.AddContent(439, "Victory");
		__builder.CloseElement();
		__builder.AddMarkupContent(440, "\n                    ");
		__builder.OpenElement(441, "option");
		__builder.AddAttribute(442, "value", "Defeat");
		__builder.AddContent(443, "Defeat");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(444, "\n\n            ");
		__builder.OpenElement(445, "div");
		__builder.AddAttribute(446, "class", "filter-group");
		__builder.AddMarkupContent(447, "<label>Modular Set</label>\n                ");
		__builder.OpenElement(448, "select");
		__builder.AddAttribute(449, "value", BindConverter.FormatValue(moduleFilter));
		__builder.AddAttribute(450, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
		{
			moduleFilter = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
		}, moduleFilter), moduleFilter));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(451, "option");
		__builder.AddAttribute(452, "value");
		__builder.AddContent(453, "All Modular Sets");
		__builder.CloseElement();
		foreach (ModuleOptionDto module2 in filterOptions.Modules)
		{
			__builder.OpenElement(454, "option");
			__builder.AddAttribute(455, "value", module2.Id);
			__builder.AddContent(456, module2.Name);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(457, "\n\n            ");
		__builder.OpenElement(458, "div");
		__builder.AddAttribute(459, "class", "filter-group");
		__builder.AddMarkupContent(460, "<label>Difficulty</label>\n                ");
		__builder.OpenElement(461, "select");
		__builder.AddAttribute(462, "value", BindConverter.FormatValue(difficultyFilter));
		__builder.AddAttribute(463, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
		{
			difficultyFilter = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
		}, difficultyFilter), difficultyFilter));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(464, "option");
		__builder.AddAttribute(465, "value");
		__builder.AddContent(466, "All Difficulties");
		__builder.CloseElement();
		foreach (string difficulty2 in filterOptions.Difficulties)
		{
			__builder.OpenElement(467, "option");
			__builder.AddAttribute(468, "value", difficulty2);
			__builder.AddContent(469, difficulty2);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(470, "\n\n            ");
		__builder.OpenElement(471, "button");
		__builder.AddAttribute(472, "class", "clear-filters-btn");
		__builder.AddAttribute(473, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ClearFilters));
		__builder.AddContent(474, "Clear Filters");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		if (aggregateStats != null && aggregateStats.TotalGames > 0)
		{
			__builder.OpenElement(475, "section");
			__builder.AddAttribute(476, "class", "stats-summary");
			__builder.OpenElement(477, "div");
			__builder.AddAttribute(478, "class", "stat-card");
			__builder.OpenElement(479, "span");
			__builder.AddAttribute(480, "class", "stat-value");
			__builder.AddContent(481, aggregateStats.TotalGames);
			__builder.CloseElement();
			__builder.AddMarkupContent(482, "\n                ");
			__builder.AddMarkupContent(483, "<span class=\"stat-label\">Total Games</span>");
			__builder.CloseElement();
			__builder.AddMarkupContent(484, "\n            ");
			__builder.OpenElement(485, "div");
			__builder.AddAttribute(486, "class", "stat-card win");
			__builder.OpenElement(487, "span");
			__builder.AddAttribute(488, "class", "stat-value");
			__builder.AddContent(489, aggregateStats.Wins);
			__builder.CloseElement();
			__builder.AddMarkupContent(490, "\n                ");
			__builder.AddMarkupContent(491, "<span class=\"stat-label\">Wins</span>");
			__builder.CloseElement();
			__builder.AddMarkupContent(492, "\n            ");
			__builder.OpenElement(493, "div");
			__builder.AddAttribute(494, "class", "stat-card loss");
			__builder.OpenElement(495, "span");
			__builder.AddAttribute(496, "class", "stat-value");
			__builder.AddContent(497, aggregateStats.Losses);
			__builder.CloseElement();
			__builder.AddMarkupContent(498, "\n                ");
			__builder.AddMarkupContent(499, "<span class=\"stat-label\">Losses</span>");
			__builder.CloseElement();
			__builder.AddMarkupContent(500, "\n            ");
			__builder.OpenElement(501, "div");
			__builder.AddAttribute(502, "class", "stat-card");
			__builder.OpenElement(503, "span");
			__builder.AddAttribute(504, "class", "stat-value");
			__builder.AddContent(505, aggregateStats.WinRate.ToString("F1"));
			__builder.AddContent(506, "%");
			__builder.CloseElement();
			__builder.AddMarkupContent(507, "\n                ");
			__builder.AddMarkupContent(508, "<span class=\"stat-label\">Win Rate</span>");
			__builder.CloseElement();
			__builder.AddMarkupContent(509, "\n            ");
			__builder.OpenElement(510, "div");
			__builder.AddAttribute(511, "class", "stat-card");
			__builder.OpenElement(512, "span");
			__builder.AddAttribute(513, "class", "stat-value");
			__builder.AddContent(514, aggregateStats.AverageTurns.ToString("F1"));
			__builder.CloseElement();
			__builder.AddMarkupContent(515, "\n                ");
			__builder.AddMarkupContent(516, "<span class=\"stat-label\">Avg Turns</span>");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(517, "section");
		__builder.AddAttribute(518, "class", "games-section");
		if (isLoading)
		{
			__builder.AddMarkupContent(519, "<div class=\"loading\">Loading games...</div>");
		}
		else if (loadError != null)
		{
			__builder.OpenElement(520, "div");
			__builder.AddAttribute(521, "class", "no-games");
			__builder.OpenElement(522, "p");
			__builder.AddContent(523, loadError);
			__builder.CloseElement();
			__builder.AddMarkupContent(524, "\n                ");
			__builder.OpenElement(525, "button");
			__builder.AddAttribute(526, "class", "clear-filters-btn");
			__builder.AddAttribute(527, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LoadGames));
			__builder.AddContent(528, "Try again");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else if (games == null || !games.Any())
		{
			__builder.OpenElement(529, "div");
			__builder.AddAttribute(530, "class", "no-games");
			__builder.AddMarkupContent(531, "<p>No games found matching your filters.</p>");
			if (!string.IsNullOrEmpty(heroFilter) || !string.IsNullOrEmpty(villainFilter) || !string.IsNullOrEmpty(resultFilter))
			{
				__builder.OpenElement(532, "button");
				__builder.AddAttribute(533, "class", "clear-filters-btn");
				__builder.AddAttribute(534, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ClearFilters));
				__builder.AddContent(535, "Clear Filters");
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(536, "div");
			__builder.AddAttribute(537, "class", "games-list");
			foreach (CompletedGameSummaryDto game2 in games)
			{
				__builder.OpenElement(538, "div");
				__builder.AddAttribute(539, "class", "game-card " + ((game2.Result == "Victory") ? "victory" : "defeat"));
				__builder.OpenElement(540, "div");
				__builder.AddAttribute(541, "class", "game-header");
				__builder.OpenElement(542, "span");
				__builder.AddAttribute(543, "class", "result-badge " + game2.Result.ToLower());
				__builder.AddContent(544, game2.Result);
				__builder.CloseElement();
				__builder.AddMarkupContent(545, "\n                            ");
				__builder.OpenElement(546, "span");
				__builder.AddAttribute(547, "class", "player-username");
				__builder.AddAttribute(548, "title", "Player who completed this game");
				__builder.AddMarkupContent(549, "&#128100; ");
				__builder.AddContent(550, game2.Username);
				__builder.CloseElement();
				__builder.AddMarkupContent(551, "\n                            ");
				__builder.OpenElement(552, "span");
				__builder.AddAttribute(553, "class", "game-date");
				__builder.AddContent(554, game2.CompletedAt.ToLocalTime().ToString("MMM d, yyyy h:mm tt"));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(555, "\n\n                        ");
				__builder.OpenElement(556, "div");
				__builder.AddAttribute(557, "class", "game-matchup");
				__builder.OpenElement(558, "div");
				__builder.AddAttribute(559, "class", "hero-info");
				if (game2.HeroNames.Count > 1)
				{
					for (int num2 = 0; num2 < game2.HeroNames.Count; num2++)
					{
						string text = game2.AspectOfSeat(num2);
						if (num2 > 0)
						{
							__builder.AddMarkupContent(560, "<span class=\"vs\">&amp;</span>");
						}
						__builder.OpenElement(561, "span");
						__builder.AddAttribute(562, "class", "hero-name");
						__builder.AddContent(563, game2.HeroNames[num2]);
						__builder.CloseElement();
						__builder.AddMarkupContent(564, "\n                                        ");
						__builder.OpenElement(565, "span");
						__builder.AddAttribute(566, "class", "aspect-badge " + text.ToLower());
						__builder.AddContent(567, text);
						__builder.CloseElement();
					}
				}
				else
				{
					__builder.OpenElement(568, "span");
					__builder.AddAttribute(569, "class", "hero-name");
					__builder.AddContent(570, game2.HeroLabel);
					__builder.CloseElement();
					__builder.AddMarkupContent(571, "\n                                    ");
					__builder.OpenElement(572, "span");
					__builder.AddAttribute(573, "class", "aspect-badge " + game2.AspectName.ToLower());
					__builder.AddContent(574, game2.AspectName);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(575, "\n                            ");
				__builder.AddMarkupContent(576, "<span class=\"vs\">vs</span>\n                            ");
				__builder.OpenElement(577, "div");
				__builder.AddAttribute(578, "class", "villain-info");
				__builder.OpenElement(579, "span");
				__builder.AddAttribute(580, "class", "villain-name");
				__builder.AddContent(581, game2.VillainName);
				__builder.CloseElement();
				__builder.AddMarkupContent(582, "\n                                ");
				__builder.OpenElement(583, "span");
				__builder.AddAttribute(584, "class", "difficulty-badge");
				__builder.AddContent(585, game2.DifficultyText);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				if (game2.Modules.Count > 0)
				{
					__builder.OpenElement(586, "div");
					__builder.AddAttribute(587, "class", "game-modules");
					__builder.AddContent(588, string.Join(" · ", game2.Modules));
					__builder.CloseElement();
				}
				__builder.OpenElement(589, "div");
				__builder.AddAttribute(590, "class", "game-stats");
				__builder.OpenElement(591, "span");
				__builder.AddAttribute(592, "class", "stat");
				__builder.AddMarkupContent(593, "<span class=\"stat-icon\">&#128260;</span>\n                                ");
				__builder.AddContent(594, game2.TotalTurns);
				__builder.AddMarkupContent(595, " turns\n                            ");
				__builder.CloseElement();
				__builder.AddMarkupContent(596, "\n                            ");
				__builder.OpenElement(597, "span");
				__builder.AddAttribute(598, "class", "stat");
				__builder.AddMarkupContent(599, "<span class=\"stat-icon\">&#9889;</span>\n                                ");
				__builder.AddContent(600, game2.TotalDamageDealt);
				__builder.AddMarkupContent(601, " dmg\n                            ");
				__builder.CloseElement();
				__builder.AddMarkupContent(602, "\n                            ");
				__builder.OpenElement(603, "span");
				__builder.AddAttribute(604, "class", "stat");
				__builder.AddMarkupContent(605, "<span class=\"stat-icon\">&#128737;</span>\n                                ");
				__builder.AddContent(606, game2.TotalThreatRemoved);
				__builder.AddMarkupContent(607, " thwart\n                            ");
				__builder.CloseElement();
				__builder.AddMarkupContent(608, "\n                            ");
				__builder.OpenElement(609, "span");
				__builder.AddAttribute(610, "class", "stat duration");
				__builder.AddMarkupContent(611, "<span class=\"stat-icon\">&#128337;</span>\n                                ");
				__builder.AddContent(612, FormatDuration(game2.GameDuration));
				__builder.CloseElement();
				__builder.CloseElement();
				if (game2.ChallengeLinkId.HasValue)
				{
					__builder.AddMarkupContent(613, "<div class=\"challenge-indicator\"><span class=\"challenge-badge\">&#127942; Challenge Game</span></div>");
				}
				__builder.OpenElement(614, "div");
				__builder.AddAttribute(615, "class", "game-actions");
				__builder.OpenElement(616, "button");
				__builder.AddAttribute(617, "class", "action-btn details");
				__builder.AddAttribute(618, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ShowGameDetails(game2.Id)));
				__builder.AddMarkupContent(619, "\n                                View Details\n                            ");
				__builder.CloseElement();
				if (game2.ReplayId.HasValue)
				{
					__builder.OpenElement(620, "button");
					__builder.AddAttribute(621, "class", "action-btn replay");
					__builder.AddAttribute(622, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						WatchReplay(game2.ReplayId.Value);
					}));
					__builder.AddMarkupContent(623, "\n                                    Watch Replay\n                                ");
					__builder.CloseElement();
					__builder.AddMarkupContent(624, "\n                                ");
					__builder.OpenElement(625, "button");
					__builder.AddAttribute(626, "class", "action-btn copy-link");
					__builder.AddAttribute(627, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => CopyReplayLink(game2.ReplayId.Value)));
					__builder.AddAttribute(628, "title", "Copy replay link");
					__builder.AddMarkupContent(629, "\n                                    Copy Link\n                                ");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (game2.ReplayId.HasValue)
				{
					__builder.OpenElement(630, "div");
					__builder.AddAttribute(631, "class", "replay-link");
					__builder.OpenElement(632, "a");
					__builder.AddAttribute(633, "href", "/replay/" + game2.ReplayId.ToString());
					__builder.AddAttribute(634, "target", "_blank");
					__builder.AddContent(635, GetReplayUrl(game2.ReplayId.Value));
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (totalPages > 1)
			{
				__builder.OpenElement(636, "div");
				__builder.AddAttribute(637, "class", "pagination");
				__builder.OpenElement(638, "button");
				__builder.AddAttribute(639, "class", "page-btn");
				__builder.AddAttribute(640, "disabled", currentPage == 1);
				__builder.AddAttribute(641, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ChangePage(1)));
				__builder.AddMarkupContent(642, "\n                        First\n                    ");
				__builder.CloseElement();
				__builder.AddMarkupContent(643, "\n                    ");
				__builder.OpenElement(644, "button");
				__builder.AddAttribute(645, "class", "page-btn");
				__builder.AddAttribute(646, "disabled", currentPage == 1);
				__builder.AddAttribute(647, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ChangePage(currentPage - 1)));
				__builder.AddMarkupContent(648, "\n                        Prev\n                    ");
				__builder.CloseElement();
				__builder.AddMarkupContent(649, "\n                    ");
				__builder.OpenElement(650, "span");
				__builder.AddAttribute(651, "class", "page-info");
				__builder.AddContent(652, "Page ");
				__builder.AddContent(653, currentPage);
				__builder.AddContent(654, " of ");
				__builder.AddContent(655, totalPages);
				__builder.AddContent(656, " (");
				__builder.AddContent(657, totalCount);
				__builder.AddContent(658, " games)");
				__builder.CloseElement();
				__builder.AddMarkupContent(659, "\n                    ");
				__builder.OpenElement(660, "button");
				__builder.AddAttribute(661, "class", "page-btn");
				__builder.AddAttribute(662, "disabled", currentPage == totalPages);
				__builder.AddAttribute(663, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ChangePage(currentPage + 1)));
				__builder.AddMarkupContent(664, "\n                        Next\n                    ");
				__builder.CloseElement();
				__builder.AddMarkupContent(665, "\n                    ");
				__builder.OpenElement(666, "button");
				__builder.AddAttribute(667, "class", "page-btn");
				__builder.AddAttribute(668, "disabled", currentPage == totalPages);
				__builder.AddAttribute(669, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ChangePage(totalPages)));
				__builder.AddMarkupContent(670, "\n                        Last\n                    ");
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		if (selectedGame != null)
		{
			__builder.OpenElement(671, "div");
			__builder.AddAttribute(672, "class", "modal-overlay");
			__builder.AddAttribute(673, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseDetails));
			__builder.OpenElement(674, "div");
			__builder.AddAttribute(675, "class", "modal-content");
			__builder.AddEventStopPropagationAttribute(676, "onclick", value: true);
			__builder.OpenElement(677, "button");
			__builder.AddAttribute(678, "class", "close-btn");
			__builder.AddAttribute(679, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseDetails));
			__builder.AddContent(680, "X");
			__builder.CloseElement();
			__builder.AddMarkupContent(681, "\n                ");
			__builder.AddMarkupContent(682, "<h2>Game Details</h2>\n\n                ");
			__builder.OpenElement(683, "div");
			__builder.AddAttribute(684, "class", "detail-section");
			__builder.OpenElement(685, "h3");
			__builder.AddContent(686, "Result: ");
			__builder.OpenElement(687, "span");
			__builder.AddAttribute(688, "class", selectedGame.Result.ToLower());
			__builder.AddContent(689, selectedGame.Result);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(690, "\n                    ");
			__builder.OpenElement(691, "p");
			__builder.AddContent(692, selectedGame.ResultMessage);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(693, "\n\n                ");
			__builder.OpenElement(694, "div");
			__builder.AddAttribute(695, "class", "detail-grid");
			__builder.OpenElement(696, "div");
			__builder.AddAttribute(697, "class", "detail-column");
			__builder.AddMarkupContent(698, "<h4>Hero Stats</h4>\n                        ");
			__builder.OpenElement(699, "dl");
			__builder.OpenElement(700, "dt");
			__builder.AddContent(701, (selectedGame.HeroNames.Count > 1) ? "Heroes" : "Hero");
			__builder.CloseElement();
			__builder.OpenElement(702, "dd");
			__builder.AddContent(703, selectedGame.HeroAspectLabel);
			__builder.CloseElement();
			__builder.AddMarkupContent(704, "\n                            ");
			__builder.AddMarkupContent(705, "<dt>Final Health</dt>");
			__builder.OpenElement(706, "dd");
			__builder.AddContent(707, selectedGame.FinalHeroHealth);
			__builder.AddContent(708, " / ");
			__builder.AddContent(709, selectedGame.MaxHeroHealth);
			__builder.CloseElement();
			__builder.AddMarkupContent(710, "\n                            ");
			__builder.AddMarkupContent(711, "<dt>Times Flipped</dt>");
			__builder.OpenElement(712, "dd");
			__builder.AddContent(713, selectedGame.TimesFlipped);
			__builder.CloseElement();
			__builder.AddMarkupContent(714, "\n                            ");
			__builder.AddMarkupContent(715, "<dt>Allies Defeated</dt>");
			__builder.OpenElement(716, "dd");
			__builder.AddContent(717, selectedGame.AlliesDefeated);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(718, "\n                    ");
			__builder.OpenElement(719, "div");
			__builder.AddAttribute(720, "class", "detail-column");
			__builder.AddMarkupContent(721, "<h4>Villain Stats</h4>\n                        ");
			__builder.OpenElement(722, "dl");
			__builder.AddMarkupContent(723, "<dt>Villain</dt>");
			__builder.OpenElement(724, "dd");
			__builder.AddContent(725, selectedGame.VillainName);
			__builder.AddContent(726, " (Stage ");
			__builder.AddContent(727, selectedGame.VillainStage);
			__builder.AddContent(728, ")");
			__builder.CloseElement();
			__builder.AddMarkupContent(729, "\n                            ");
			__builder.AddMarkupContent(730, "<dt>Difficulty</dt>");
			__builder.OpenElement(731, "dd");
			__builder.AddContent(732, selectedGame.DifficultyText);
			__builder.CloseElement();
			__builder.AddMarkupContent(733, "\n                            ");
			__builder.AddMarkupContent(734, "<dt>Modular Sets</dt>");
			__builder.OpenElement(735, "dd");
			__builder.AddContent(736, (selectedGame.Modules.Count > 0) ? string.Join(", ", selectedGame.Modules) : "None");
			__builder.CloseElement();
			__builder.AddMarkupContent(737, "\n                            ");
			__builder.AddMarkupContent(738, "<dt>Final Health</dt>");
			__builder.OpenElement(739, "dd");
			__builder.AddContent(740, selectedGame.VillainHealth);
			__builder.AddContent(741, " / ");
			__builder.AddContent(742, selectedGame.VillainMaxHealth);
			__builder.CloseElement();
			__builder.AddMarkupContent(743, "\n                            ");
			__builder.AddMarkupContent(744, "<dt>Scheme Threat</dt>");
			__builder.OpenElement(745, "dd");
			__builder.AddContent(746, selectedGame.MainSchemeThreat);
			__builder.AddContent(747, " (Stage ");
			__builder.AddContent(748, selectedGame.MainSchemeStage);
			__builder.AddContent(749, ")");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(750, "\n\n                ");
			__builder.OpenElement(751, "div");
			__builder.AddAttribute(752, "class", "detail-grid");
			__builder.OpenElement(753, "div");
			__builder.AddAttribute(754, "class", "detail-column");
			__builder.AddMarkupContent(755, "<h4>Combat Stats</h4>\n                        ");
			__builder.OpenElement(756, "dl");
			__builder.AddMarkupContent(757, "<dt>Damage Dealt</dt>");
			__builder.OpenElement(758, "dd");
			__builder.AddContent(759, selectedGame.TotalDamageDealt);
			__builder.CloseElement();
			__builder.AddMarkupContent(760, "\n                            ");
			__builder.AddMarkupContent(761, "<dt>Threat Removed</dt>");
			__builder.OpenElement(762, "dd");
			__builder.AddContent(763, selectedGame.TotalThreatRemoved);
			__builder.CloseElement();
			__builder.AddMarkupContent(764, "\n                            ");
			__builder.AddMarkupContent(765, "<dt>Attacks Defended</dt>");
			__builder.OpenElement(766, "dd");
			__builder.AddContent(767, selectedGame.AttacksDefended);
			__builder.CloseElement();
			__builder.AddMarkupContent(768, "\n                            ");
			__builder.AddMarkupContent(769, "<dt>Attacks Undefended</dt>");
			__builder.OpenElement(770, "dd");
			__builder.AddContent(771, selectedGame.AttacksUndefended);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(772, "\n                    ");
			__builder.OpenElement(773, "div");
			__builder.AddAttribute(774, "class", "detail-column");
			__builder.AddMarkupContent(775, "<h4>Card Stats</h4>\n                        ");
			__builder.OpenElement(776, "dl");
			__builder.AddMarkupContent(777, "<dt>Cards Played</dt>");
			__builder.OpenElement(778, "dd");
			__builder.AddContent(779, selectedGame.TotalCardsPlayed);
			__builder.CloseElement();
			__builder.AddMarkupContent(780, "\n                            ");
			__builder.AddMarkupContent(781, "<dt>Cards Drawn</dt>");
			__builder.OpenElement(782, "dd");
			__builder.AddContent(783, selectedGame.TotalCardsDrawn);
			__builder.CloseElement();
			__builder.AddMarkupContent(784, "\n                            ");
			__builder.AddMarkupContent(785, "<dt>Events/Upgrades/Supports</dt>");
			__builder.OpenElement(786, "dd");
			__builder.AddContent(787, selectedGame.EventsPlayed);
			__builder.AddContent(788, " / ");
			__builder.AddContent(789, selectedGame.UpgradesPlayed);
			__builder.AddContent(790, " / ");
			__builder.AddContent(791, selectedGame.SupportsPlayed);
			__builder.CloseElement();
			__builder.AddMarkupContent(792, "\n                            ");
			__builder.AddMarkupContent(793, "<dt>Allies Played</dt>");
			__builder.OpenElement(794, "dd");
			__builder.AddContent(795, selectedGame.AlliesPlayed);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(796, "\n\n                ");
			__builder.OpenElement(797, "div");
			__builder.AddAttribute(798, "class", "detail-grid");
			__builder.OpenElement(799, "div");
			__builder.AddAttribute(800, "class", "detail-column");
			__builder.AddMarkupContent(801, "<h4>Encounter Stats</h4>\n                        ");
			__builder.OpenElement(802, "dl");
			__builder.AddMarkupContent(803, "<dt>Encounter Cards</dt>");
			__builder.OpenElement(804, "dd");
			__builder.AddContent(805, selectedGame.EncounterCardsDrawn);
			__builder.CloseElement();
			__builder.AddMarkupContent(806, "\n                            ");
			__builder.AddMarkupContent(807, "<dt>Minions Defeated</dt>");
			__builder.OpenElement(808, "dd");
			__builder.AddContent(809, selectedGame.MinionsDefeated);
			__builder.CloseElement();
			__builder.AddMarkupContent(810, "\n                            ");
			__builder.AddMarkupContent(811, "<dt>Side Schemes Cleared</dt>");
			__builder.OpenElement(812, "dd");
			__builder.AddContent(813, selectedGame.SideSchemesDefeated);
			__builder.CloseElement();
			__builder.AddMarkupContent(814, "\n                            ");
			__builder.AddMarkupContent(815, "<dt>Boost Cards</dt>");
			__builder.OpenElement(816, "dd");
			__builder.AddContent(817, selectedGame.BoostCardsDrawn);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(818, "\n                    ");
			__builder.OpenElement(819, "div");
			__builder.AddAttribute(820, "class", "detail-column");
			__builder.AddMarkupContent(821, "<h4>Status Effects</h4>\n                        ");
			__builder.OpenElement(822, "dl");
			__builder.AddMarkupContent(823, "<dt>Times Stunned</dt>");
			__builder.OpenElement(824, "dd");
			__builder.AddContent(825, selectedGame.TimesStunned);
			__builder.CloseElement();
			__builder.AddMarkupContent(826, "\n                            ");
			__builder.AddMarkupContent(827, "<dt>Times Confused</dt>");
			__builder.OpenElement(828, "dd");
			__builder.AddContent(829, selectedGame.TimesConfused);
			__builder.CloseElement();
			__builder.AddMarkupContent(830, "\n                            ");
			__builder.AddMarkupContent(831, "<dt>Times Tough</dt>");
			__builder.OpenElement(832, "dd");
			__builder.AddContent(833, selectedGame.TimesTough);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			List<CardStatDto> heroCardStats = selectedGame.HeroCardStats;
			if (heroCardStats != null && heroCardStats.Any())
			{
				__builder.OpenElement(834, "div");
				__builder.AddAttribute(835, "class", "card-stats-section");
				__builder.AddMarkupContent(836, "<h4>Most Played Hero Cards</h4>\n                        ");
				__builder.OpenElement(837, "div");
				__builder.AddAttribute(838, "class", "card-stats-list");
				foreach (CardStatDto item2 in selectedGame.HeroCardStats.Take(10))
				{
					__builder.OpenElement(839, "div");
					__builder.AddAttribute(840, "class", "card-stat-item");
					__builder.OpenElement(841, "span");
					__builder.AddAttribute(842, "class", "card-name");
					__builder.AddContent(843, item2.CardName);
					__builder.CloseElement();
					__builder.AddMarkupContent(844, "\n                                    ");
					__builder.OpenElement(845, "span");
					__builder.AddAttribute(846, "class", "card-count");
					__builder.AddContent(847, item2.TimesPlayed);
					__builder.AddContent(848, " x");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (selectedGame.ReplayId.HasValue)
			{
				__builder.OpenElement(849, "div");
				__builder.AddAttribute(850, "class", "modal-actions");
				__builder.OpenElement(851, "button");
				__builder.AddAttribute(852, "class", "action-btn replay");
				__builder.AddAttribute(853, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					WatchReplay(selectedGame.ReplayId.Value);
				}));
				__builder.AddMarkupContent(854, "\n                            Watch Replay\n                        ");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(855, "<style>\n    .history-container {\n        max-width: 1400px;\n        margin: 0 auto;\n        padding: 20px;\n    }\n\n    .history-header {\n        text-align: center;\n        margin-bottom: 30px;\n    }\n\n    .header-nav {\n        display: flex;\n        justify-content: flex-start;\n        margin-bottom: 1.5rem;\n    }\n\n    .nav-back {\n        display: flex;\n        align-items: center;\n        gap: 0.5rem;\n        background: transparent;\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        color: rgba(255, 255, 255, 0.7);\n        padding: 0.5rem 1rem;\n        border-radius: 6px;\n        cursor: pointer;\n        transition: all 0.2s;\n        font-size: 0.9rem;\n    }\n\n    .nav-back:hover {\n        background: rgba(255, 255, 255, 0.1);\n        color: #fff;\n    }\n\n    .history-header h1 {\n        color: #e8e8e8;\n        font-size: 2.5rem;\n        margin-bottom: 10px;\n    }\n\n    .subtitle {\n        color: #888;\n        font-size: 1.1rem;\n    }\n\n    /* Filters */\n    .filters-section {\n        background: #1a1a2e;\n        border-radius: 12px;\n        padding: 20px;\n        margin-bottom: 20px;\n    }\n\n    .filters-row {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 15px;\n        align-items: flex-end;\n    }\n\n    .filter-group {\n        display: flex;\n        flex-direction: column;\n        gap: 5px;\n    }\n\n    .filter-group label {\n        color: #888;\n        font-size: 0.85rem;\n    }\n\n    .filter-group select {\n        background: #252540;\n        border: 1px solid #3a3a5a;\n        border-radius: 6px;\n        padding: 8px 12px;\n        color: #e8e8e8;\n        min-width: 150px;\n    }\n\n    .clear-filters-btn {\n        background: #3a3a5a;\n        border: none;\n        border-radius: 6px;\n        padding: 8px 16px;\n        color: #e8e8e8;\n        cursor: pointer;\n        transition: background 0.2s;\n    }\n\n    .clear-filters-btn:hover {\n        background: #4a4a6a;\n    }\n\n    /* Stats Summary */\n    .stats-summary {\n        display: flex;\n        gap: 15px;\n        margin-bottom: 20px;\n        flex-wrap: wrap;\n    }\n\n    .stat-card {\n        background: #1a1a2e;\n        border-radius: 10px;\n        padding: 15px 25px;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        min-width: 100px;\n    }\n\n    .stat-card.win .stat-value {\n        color: #4ade80;\n    }\n\n    .stat-card.loss .stat-value {\n        color: #f87171;\n    }\n\n    .stat-value {\n        font-size: 1.8rem;\n        font-weight: bold;\n        color: #60a5fa;\n    }\n\n    .stat-label {\n        color: #888;\n        font-size: 0.85rem;\n        margin-top: 5px;\n    }\n\n    /* Games List */\n    .games-section {\n        margin-top: 20px;\n    }\n\n    .loading, .no-games {\n        text-align: center;\n        padding: 40px;\n        color: #888;\n    }\n\n    .games-list {\n        display: grid;\n        gap: 15px;\n    }\n\n    .game-card {\n        background: #1a1a2e;\n        border-radius: 12px;\n        padding: 20px;\n        border-left: 4px solid #888;\n        transition: transform 0.2s;\n    }\n\n    .game-card:hover {\n        transform: translateX(5px);\n    }\n\n    .game-card.victory {\n        border-left-color: #4ade80;\n    }\n\n    .game-card.defeat {\n        border-left-color: #f87171;\n    }\n\n    .game-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 15px;\n    }\n\n    .result-badge {\n        padding: 4px 12px;\n        border-radius: 20px;\n        font-size: 0.85rem;\n        font-weight: bold;\n        text-transform: uppercase;\n    }\n\n    .result-badge.victory {\n        background: rgba(74, 222, 128, 0.2);\n        color: #4ade80;\n    }\n\n    .result-badge.defeat {\n        background: rgba(248, 113, 113, 0.2);\n        color: #f87171;\n    }\n\n    .game-date {\n        color: #888;\n        font-size: 0.9rem;\n    }\n\n    .player-username {\n        color: #a0a0a0;\n        font-size: 0.85rem;\n        padding: 2px 8px;\n        background: rgba(255, 255, 255, 0.06);\n        border-radius: 12px;\n        margin-left: auto;\n        margin-right: 12px;\n    }\n\n    .game-matchup {\n        display: flex;\n        align-items: center;\n        gap: 15px;\n        margin-bottom: 15px;\n    }\n\n    .hero-info, .villain-info {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n    }\n\n    .hero-name, .villain-name {\n        font-size: 1.2rem;\n        color: #e8e8e8;\n        font-weight: 500;\n    }\n\n    .vs {\n        color: #888;\n        font-style: italic;\n    }\n\n    .aspect-badge {\n        padding: 2px 8px;\n        border-radius: 4px;\n        font-size: 0.75rem;\n        text-transform: uppercase;\n    }\n\n    .aspect-badge.aggression { background: rgba(239, 68, 68, 0.3); color: #ef4444; }\n    .aspect-badge.justice { background: rgba(251, 191, 36, 0.3); color: #fbbf24; }\n    .aspect-badge.leadership { background: rgba(59, 130, 246, 0.3); color: #3b82f6; }\n    .aspect-badge.protection { background: rgba(34, 197, 94, 0.3); color: #22c55e; }\n    .aspect-badge.basic { background: rgba(156, 163, 175, 0.3); color: #9ca3af; }\n\n    .difficulty-badge {\n        padding: 2px 8px;\n        border-radius: 4px;\n        font-size: 0.75rem;\n        background: rgba(139, 92, 246, 0.3);\n        color: #8b5cf6;\n    }\n\n    .game-modules {\n        margin-top: 6px;\n        font-size: 0.8rem;\n        color: var(--ink-3, #9aa);\n        overflow-wrap: anywhere;\n    }\n\n    .game-stats {\n        display: flex;\n        gap: 20px;\n        flex-wrap: wrap;\n        margin-bottom: 15px;\n    }\n\n    .game-stats .stat {\n        color: #888;\n        font-size: 0.9rem;\n        display: flex;\n        align-items: center;\n        gap: 5px;\n    }\n\n    .stat-icon {\n        font-style: normal;\n        font-size: 0.9rem;\n        opacity: 0.7;\n    }\n\n    .challenge-indicator {\n        margin-top: 10px;\n        padding-top: 10px;\n        border-top: 1px solid rgba(255, 255, 255, 0.05);\n    }\n\n    .challenge-badge {\n        display: inline-flex;\n        align-items: center;\n        gap: 6px;\n        background: rgba(251, 191, 36, 0.15);\n        border: 1px solid rgba(251, 191, 36, 0.3);\n        color: #fbbf24;\n        padding: 4px 10px;\n        border-radius: 12px;\n        font-size: 0.8rem;\n        font-weight: 500;\n    }\n\n    .game-actions {\n        display: flex;\n        gap: 10px;\n    }\n\n    .action-btn {\n        padding: 8px 16px;\n        border-radius: 6px;\n        border: none;\n        cursor: pointer;\n        font-size: 0.9rem;\n        transition: all 0.2s;\n    }\n\n    .action-btn.details {\n        background: #3a3a5a;\n        color: #e8e8e8;\n    }\n\n    .action-btn.details:hover {\n        background: #4a4a6a;\n    }\n\n    .action-btn.replay {\n        background: #3b82f6;\n        color: white;\n    }\n\n    .action-btn.replay:hover {\n        background: #2563eb;\n    }\n\n    .action-btn.copy-link {\n        background: #6b7280;\n        color: white;\n    }\n\n    .action-btn.copy-link:hover {\n        background: #4b5563;\n    }\n\n    .replay-link {\n        margin-top: 10px;\n        padding: 8px 12px;\n        background: #252540;\n        border-radius: 6px;\n        font-size: 0.85rem;\n        overflow: hidden;\n        text-overflow: ellipsis;\n    }\n\n    .replay-link a {\n        color: #60a5fa;\n        text-decoration: none;\n        word-break: break-all;\n    }\n\n    .replay-link a:hover {\n        text-decoration: underline;\n    }\n\n    /* Pagination */\n    .pagination {\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        gap: 10px;\n        margin-top: 20px;\n        padding: 20px;\n    }\n\n    .page-btn {\n        padding: 8px 16px;\n        border-radius: 6px;\n        border: 1px solid #3a3a5a;\n        background: #1a1a2e;\n        color: #e8e8e8;\n        cursor: pointer;\n    }\n\n    .page-btn:disabled {\n        opacity: 0.5;\n        cursor: not-allowed;\n    }\n\n    .page-btn:not(:disabled):hover {\n        background: #252540;\n    }\n\n    .page-info {\n        color: #888;\n        padding: 0 20px;\n    }\n\n    /* Modal */\n    .modal-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.8);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        z-index: 1000;\n        padding: 20px;\n    }\n\n    .modal-content {\n        background: #1a1a2e;\n        border-radius: 16px;\n        padding: 30px;\n        max-width: 800px;\n        max-height: 90vh;\n        overflow-y: auto;\n        position: relative;\n        width: 100%;\n    }\n\n    .close-btn {\n        position: absolute;\n        top: 15px;\n        right: 15px;\n        background: #3a3a5a;\n        border: none;\n        border-radius: 50%;\n        width: 32px;\n        height: 32px;\n        color: #e8e8e8;\n        cursor: pointer;\n        font-weight: bold;\n    }\n\n    .close-btn:hover {\n        background: #4a4a6a;\n    }\n\n    .modal-content h2 {\n        color: #e8e8e8;\n        margin-bottom: 20px;\n    }\n\n    .detail-section {\n        margin-bottom: 20px;\n        padding-bottom: 20px;\n        border-bottom: 1px solid #3a3a5a;\n    }\n\n    .detail-section h3 {\n        color: #e8e8e8;\n    }\n\n    .detail-section .victory {\n        color: #4ade80;\n    }\n\n    .detail-section .defeat {\n        color: #f87171;\n    }\n\n    .detail-grid {\n        display: grid;\n        grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));\n        gap: 20px;\n        margin-bottom: 20px;\n    }\n\n    .detail-column h4 {\n        color: #60a5fa;\n        margin-bottom: 10px;\n        padding-bottom: 5px;\n        border-bottom: 1px solid #3a3a5a;\n    }\n\n    .detail-column dl {\n        display: grid;\n        grid-template-columns: auto 1fr;\n        gap: 8px;\n    }\n\n    .detail-column dt {\n        color: #888;\n    }\n\n    .detail-column dd {\n        color: #e8e8e8;\n        margin: 0;\n        text-align: right;\n    }\n\n    .card-stats-section {\n        margin-top: 20px;\n        padding-top: 20px;\n        border-top: 1px solid #3a3a5a;\n    }\n\n    .card-stats-section h4 {\n        color: #60a5fa;\n        margin-bottom: 15px;\n    }\n\n    .card-stats-list {\n        display: grid;\n        grid-template-columns: repeat(auto-fill, minmax(200px, 1fr));\n        gap: 10px;\n    }\n\n    .card-stat-item {\n        display: flex;\n        justify-content: space-between;\n        background: #252540;\n        padding: 8px 12px;\n        border-radius: 6px;\n    }\n\n    .card-name {\n        color: #e8e8e8;\n    }\n\n    .card-count {\n        color: #60a5fa;\n        font-weight: bold;\n    }\n\n    .modal-actions {\n        margin-top: 20px;\n        text-align: center;\n    }\n</style>");
	}

	private RenderFragment Facts(string title, (string Label, string Value)[] rows)
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(856, "section");
			__builder2.AddAttribute(857, "class", "facts__group");
			__builder2.OpenElement(858, "h3");
			__builder2.AddAttribute(859, "class", "t-label");
			__builder2.AddContent(860, title);
			__builder2.CloseElement();
			__builder2.AddMarkupContent(861, "\n            ");
			__builder2.OpenElement(862, "dl");
			(string, string)[] array = rows;
			for (int i = 0; i < array.Length; i++)
			{
				(string, string) tuple = array[i];
				__builder2.OpenElement(863, "div");
				__builder2.OpenElement(864, "dt");
				__builder2.AddContent(865, tuple.Item1);
				__builder2.CloseElement();
				__builder2.OpenElement(866, "dd");
				__builder2.AddContent(867, tuple.Item2);
				__builder2.CloseElement();
				__builder2.CloseElement();
			}
			__builder2.CloseElement();
			__builder2.CloseElement();
		};
	}

	private static (string, string)[] SeatRows(CompletedGameDetailDto game, SeatContributionDto seat)
	{
		int whole = game.Seats.Sum((SeatContributionDto s) => s.DamageToVillains + s.DamageToMinions);
		int whole2 = game.Seats.Sum((SeatContributionDto s) => s.ThreatFromMainSchemes + s.ThreatFromSideSchemes);
		return new (string, string)[10]
		{
			("Health left", (seat.MaxHeroHealth > 0) ? $"{seat.FinalHeroHealth} / {seat.MaxHeroHealth}" : "–"),
			("Damage to villain", seat.DamageToVillains.ToString()),
			("Damage to minions", seat.DamageToMinions.ToString()),
			("Threat from main scheme", seat.ThreatFromMainSchemes.ToString()),
			("Threat from side schemes", seat.ThreatFromSideSchemes.ToString()),
			("Damage prevented", seat.DamagePrevented.ToString()),
			("Attacks defended", seat.AttacksDefended.ToString()),
			("Cards played", seat.CardsPlayed.ToString()),
			("Share of team damage", Share(seat.DamageToVillains + seat.DamageToMinions, whole)),
			("Share of team threat", Share(seat.ThreatFromMainSchemes + seat.ThreatFromSideSchemes, whole2))
		};
		static string Share(int part, int num)
		{
			if (num > 0)
			{
				return $"{Math.Round(100.0 * (double)part / (double)num)}%";
			}
			return "–";
		}
	}

	private async Task ToggleHidden()
	{
		showHidden = !showHidden;
		currentPage = 1;
		await LoadGames();
	}

	private async Task SetHidden(Guid id, bool hide)
	{
		if (hidingId.HasValue)
		{
			return;
		}
		hidingId = id;
		try
		{
			if (!(await Http.PutAsync($"api/games/{id}/hidden?hide={(hide ? "true" : "false")}", null)).IsSuccessStatusCode)
			{
				ToastService.ShowError(hide ? "Couldn't hide that game." : "Couldn't put that game back.");
				return;
			}
			ToastService.ShowSuccess(hide ? "Hidden from your history. Your stats still count it." : "Back in your history.");
		}
		catch
		{
			ToastService.ShowError(hide ? "Couldn't hide that game." : "Couldn't put that game back.");
			return;
		}
		finally
		{
			hidingId = null;
		}
		await LoadGames();
		List<CompletedGameSummaryDto> list = games;
		if (list != null && list.Count == 0 && currentPage > 1)
		{
			currentPage = Math.Max(1, totalPages);
			await LoadGames();
		}
		if (showHidden && hiddenCount == 0)
		{
			showHidden = false;
			await LoadGames();
		}
	}

	protected override async Task OnInitializedAsync()
	{
		await LoadFilterOptions();
		await LoadGames();
	}

	private async Task LoadFilterOptions()
	{
		try
		{
			filterOptions = (await Http.GetFromJsonAsync<FilterOptionsDto>("api/games/filters?scope=" + scope)) ?? new FilterOptionsDto();
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error loading filter options: " + ex.Message);
		}
	}

	private async Task ToggleScope()
	{
		scope = (ShowingEveryone ? "mine" : "all");
		showHidden = false;
		currentPage = 1;
		await LoadFilterOptions();
		await LoadGames();
	}

	private async Task LoadGames()
	{
		isLoading = true;
		loadError = null;
		StateHasChanged();
		try
		{
			List<string> list = new List<string>
			{
				$"page={currentPage}",
				$"pageSize={pageSize}",
				"scope=" + scope
			};
			if (!string.IsNullOrEmpty(heroFilter))
			{
				list.Add("heroName=" + Uri.EscapeDataString(heroFilter));
			}
			if (!string.IsNullOrEmpty(villainFilter))
			{
				list.Add("villainName=" + Uri.EscapeDataString(villainFilter));
			}
			if (!string.IsNullOrEmpty(aspectFilter))
			{
				list.Add("aspectName=" + Uri.EscapeDataString(aspectFilter));
			}
			if (!string.IsNullOrEmpty(resultFilter))
			{
				list.Add("result=" + Uri.EscapeDataString(resultFilter));
			}
			if (!string.IsNullOrEmpty(difficultyFilter))
			{
				list.Add("difficulty=" + Uri.EscapeDataString(difficultyFilter));
			}
			if (!string.IsNullOrEmpty(moduleFilter))
			{
				list.Add("module=" + Uri.EscapeDataString(moduleFilter));
			}
			string query = string.Join("&", list);
			string text = ((showHidden && !ShowingEveryone) ? (query + "&hidden=true") : query);
			GameHistoryResponse gameHistoryResponse = await Http.GetFromJsonAsync<GameHistoryResponse>("api/games?" + text);
			if (gameHistoryResponse != null)
			{
				games = gameHistoryResponse.Games;
				totalCount = gameHistoryResponse.TotalCount;
				totalPages = gameHistoryResponse.TotalPages;
				isAdmin = gameHistoryResponse.IsAdmin;
				scope = ((gameHistoryResponse.Scope == "all") ? "all" : "mine");
				hiddenCount = gameHistoryResponse.HiddenCount;
			}
			await LoadAggregateStats(query);
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error loading games: " + ex.Message);
			loadError = "Could not load game history.";
			games = null;
			ToastService.ShowError("Failed to load game history");
		}
		finally
		{
			isLoading = false;
			StateHasChanged();
		}
	}

	private async Task LoadAggregateStats(string query)
	{
		try
		{
			aggregateStats = await Http.GetFromJsonAsync<AggregateStatsDto>("api/games/stats?" + query);
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error loading stats: " + ex.Message);
		}
	}

	private async Task ApplyFilters()
	{
		currentPage = 1;
		await LoadGames();
	}

	private async Task ClearFilters()
	{
		heroFilter = "";
		villainFilter = "";
		aspectFilter = "";
		resultFilter = "";
		difficultyFilter = "";
		moduleFilter = "";
		currentPage = 1;
		await LoadGames();
	}

	private async Task ChangePage(int page)
	{
		currentPage = page;
		await LoadGames();
	}

	private async Task ShowGameDetails(Guid gameId)
	{
		try
		{
			selectedGame = await Http.GetFromJsonAsync<CompletedGameDetailDto>($"api/games/{gameId}");
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error loading game details: " + ex.Message);
			ToastService.ShowError("Failed to load game details");
		}
	}

	private void CloseDetails()
	{
		selectedGame = null;
	}

	private void WatchReplay(Guid replayId)
	{
		Navigation.NavigateTo($"/replay/{replayId}");
	}

	private string GetReplayUrl(Guid replayId)
	{
		string value = Navigation.BaseUri.TrimEnd('/');
		return $"{value}/replay/{replayId}";
	}

	private async Task CopyReplayLink(Guid replayId)
	{
		try
		{
			string replayUrl = GetReplayUrl(replayId);
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", replayUrl);
			ToastService.ShowSuccess("Replay link copied to clipboard!");
		}
		catch
		{
			ToastService.ShowError("Failed to copy link");
		}
	}

	private string FormatDuration(TimeSpan duration)
	{
		if (!(duration.TotalHours >= 1.0))
		{
			if (!(duration.TotalMinutes >= 1.0))
			{
				return $"{(int)duration.TotalSeconds}s";
			}
			return $"{(int)duration.TotalMinutes}m {duration.Seconds}s";
		}
		return $"{(int)duration.TotalHours}h {duration.Minutes}m";
	}
}
