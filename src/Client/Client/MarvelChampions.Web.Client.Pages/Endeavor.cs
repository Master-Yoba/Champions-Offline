using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.Game;
using MarvelChampions.Web.Client.Components.Home.V2;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/endeavor")]
public class Endeavor : ComponentBase
{
	private class ValidateDeckRequest
	{
		public long? DeckId { get; set; }

		public string? ExpectedHeroId { get; set; }

		public string? ExpectedAspect { get; set; }

		public int? MaxCardId { get; set; }

		public bool Endeavor { get; set; }
	}

	private class DeckValidationResponse
	{
		public bool IsValid { get; set; }

		public string? Error { get; set; }

		public string? DeckName { get; set; }

		public string? HeroName { get; set; }

		public string? Aspect { get; set; }

		public string? Aspect2 { get; set; }

		public List<string> Errors { get; set; } = new List<string>();

		public List<string> Warnings { get; set; } = new List<string>();
	}

	private const string SectionsKey = "endeavor-sections";

	private readonly Dictionary<string, bool> sectionOpen = new Dictionary<string, bool>
	{
		["villains"] = false,
		["heroes"] = false,
		["library"] = true,
		["milestones"] = false,
		["shop"] = true,
		["bonus"] = false
	};

	private string? currentUserId;

	private readonly CardPeek _peek = new CardPeek();

	private bool loaded;

	private bool isAuthenticated;

	private bool isBusy;

	private string? loadError;

	private string? actionError;

	private EndeavorStateDto? state;

	private EndeavorLibraryDto? library;

	private bool libraryOpen;

	private bool resetArmed;

	private bool libraryLoading;

	private string librarySearch = "";

	private const string WhatsNewKey = "endeavor-whats-new-2026-11";

	private bool whatsNewDismissed = true;

	private string? openPoolId;

	private bool closedPoolsOpen;

	private bool switchArmed;

	private EndeavorHeroDto? poolPreview;

	private List<EndeavorCardDto> crateCards = new List<EndeavorCardDto>();

	private string? shopPoolId;

	private PlayerProgressionDto? progression;

	private EndeavorBriefingDto? briefing;

	private EndeavorScenarioDto? rolled;

	private int chosenStandardTier = 1;

	private int chosenExpertTier;

	private string? selectedStarter;

	private string? selectedSecond;

	private bool allowCustomHeroes;

	private int startingBand;

	private string deckInput = "";

	private List<SeatSetup> extraSeats = new List<SeatSetup>();

	private string? seatsBlocking;

	private int endeavorFriends;

	private DeckValidationResponse? deckValidation;

	private long? validatedDeckId;

	private Dictionary<string, ChallengeProgress> ladderProgress = new Dictionary<string, ChallengeProgress>();

	private string? shopError;

	private string wildcardPick = "";

	private string? wildcardError;

	private string rollVillainId = "";

	private string? rollNotice;

	private static Dictionary<string, int>? _villainReleaseIndex;

	[SupplyParameterFromQuery(Name = "deck")]
	public string? DeckQuery { get; set; }

	private IEnumerable<IGrouping<string, EndeavorLibraryCardDto>> LibraryGroups
	{
		get
		{
			if (library == null)
			{
				return Enumerable.Empty<IGrouping<string, EndeavorLibraryCardDto>>();
			}
			string q = librarySearch?.Trim() ?? "";
			return from c in (from c in library.Cards
					where c.Unlocked
					where q.Length == 0 || c.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || c.Aspect.Contains(q, StringComparison.OrdinalIgnoreCase)
					orderby c.Cycle descending
					select c).ThenBy((EndeavorLibraryCardDto c) => c.Aspect, StringComparer.OrdinalIgnoreCase).ThenBy((EndeavorLibraryCardDto c) => c.Name, StringComparer.OrdinalIgnoreCase)
				group c by c.CycleName;
		}
	}

	private string? SalvagePoolName
	{
		get
		{
			string id = state?.SalvagePool;
			if (id == null)
			{
				return null;
			}
			return state.Pools.FirstOrDefault((EndeavorPoolDto p) => p.Id == id)?.Name;
		}
	}

	private EndeavorHeroDto? WildcardHero
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(wildcardPick))
			{
				return state?.LadderHeroOptions.FirstOrDefault((EndeavorHeroDto h) => string.Equals(h.Name, wildcardPick.Trim(), StringComparison.OrdinalIgnoreCase));
			}
			return null;
		}
	}

	private List<string> RolledDeckModules
	{
		get
		{
			List<string> list = new List<string>();
			List<string> list2 = list;
			list2.Add(chosenStandardTier switch
			{
				2 => "Standard II",
				3 => "Standard III",
				_ => "Standard",
			});
			List<string> list3 = list;
			if (chosenExpertTier > 0)
			{
				list3.Add((chosenExpertTier == 2) ? "Expert II" : "Expert");
			}
			return list3.Concat(rolled?.ModuleIds ?? new List<string>()).ToList();
		}
	}

	private int StepUpRp
	{
		get
		{
			int num = ((chosenStandardTier == 2) ? 50 : 0);
			int num2 = ((chosenExpertTier == 2) ? 100 : ((chosenExpertTier == 1) ? 50 : 0));
			EndeavorScenarioDto? endeavorScenarioDto = rolled;
			int num3 = ((endeavorScenarioDto != null && endeavorScenarioDto.IsExpert) ? 50 : 0);
			return Math.Max(0, num + num2 - num3);
		}
	}

	private EndeavorVillainDto? RollVillain
	{
		get
		{
			if (!string.IsNullOrEmpty(rollVillainId))
			{
				return state?.UnlockedVillains.FirstOrDefault((EndeavorVillainDto v) => string.Equals(v.Id, rollVillainId, StringComparison.OrdinalIgnoreCase));
			}
			return null;
		}
	}

	private bool RollVillainHasNone
	{
		get
		{
			EndeavorVillainDto rollVillain = RollVillain;
			if (rollVillain != null)
			{
				return rollVillain.PlayableScenarios == 0;
			}
			return false;
		}
	}

	private IEnumerable<EndeavorVillainDto> UnlockedVillainsByRelease => (state?.UnlockedVillains ?? new List<EndeavorVillainDto>()).OrderBy((EndeavorVillainDto v) => ReleaseIndex(v.Id)).ThenBy((EndeavorVillainDto v) => v.Name, StringComparer.OrdinalIgnoreCase);

	[Inject]
	private ChallengeProgressService LadderProgress { get; set; }

	[Inject]
	private RecentDecksService Recents { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "Endeavor - Marvel Champions");
		}));
		__builder.CloseComponent();
		if (Ui.IsV2)
		{
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "page");
			__builder.OpenElement(5, "div");
			__builder.AddAttribute(6, "class", "page__inner cyc endv");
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
			__builder.AddMarkupContent(18, "<div><div class=\"page__eyebrow\">A campaign that remembers what you've unlocked</div>\n        <h1 class=\"page__title\">Endeavor</h1></div>");
			if (loaded && isAuthenticated)
			{
				EndeavorStateDto? endeavorStateDto = state;
				if (endeavorStateDto != null && endeavorStateDto.HasProfile)
				{
					__builder.OpenElement(19, "div");
					__builder.AddAttribute(20, "class", "cyc__score");
					__builder.OpenElement(21, "span");
					__builder.AddAttribute(22, "class", "t-num t-num--xl");
					__builder.AddContent(23, state.Wins);
					__builder.CloseElement();
					__builder.AddMarkupContent(24, "\n          ");
					__builder.OpenElement(25, "span");
					__builder.AddAttribute(26, "class", "t-label");
					__builder.AddMarkupContent(27, "wins<br>");
					__builder.AddContent(28, state.Losses);
					__builder.AddContent(29, " losses");
					__builder.CloseElement();
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			if (!loaded)
			{
				__builder.AddMarkupContent(30, "<p class=\"t-prose t-ink-3\">Loading your campaign…</p>");
			}
			else if (!isAuthenticated)
			{
				__builder.AddMarkupContent(31, "<p class=\"t-prose\">Endeavor saves your progress to your account.</p>\n      ");
				__builder.OpenElement(32, "div");
				__builder.AddAttribute(33, "style", "margin-top:var(--s-4)");
				__builder.OpenComponent<Button>(34);
				__builder.AddComponentParameter(35, "Href", "/login");
				__builder.AddComponentParameter(36, "Weight", "primary");
				__builder.AddAttribute(37, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(38, "Sign in");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			else if (state == null)
			{
				__builder.OpenElement(39, "p");
				__builder.AddAttribute(40, "class", "t-prose t-danger");
				__builder.AddContent(41, loadError ?? "Could not load Endeavor state.");
				__builder.CloseElement();
			}
			else if (!state.HasProfile)
			{
				__builder.AddMarkupContent(42, "<h2 class=\"cyc__sub t-label t-label--lg\">Recruit your starting hero</h2>");
				__builder.AddMarkupContent(43, "<p class=\"t-prose t-ink-2\">\n        You begin with three villains, the easiest mission pool, the Core Set's cards and two\n        heroes: one from the Core Set and one from wave 1, whose pack is your first pool of cards\n        to farm. Every game moves you toward a new villain. Frontier wins raise your clearance\n        level. Every third win earns a recruitment, and you choose who joins. Each hero you\n        recruit, and each box you beat a villain from, opens another pool.\n      </p>\n      ");
				__builder.OpenElement(44, "div");
				__builder.AddAttribute(45, "class", "heroes");
				IEnumerable<EndeavorHeroDto> enumerable;
				if (state.StarterHeroOptions.Count <= 0)
				{
					enumerable = state.StarterHeroChoices.Select((string x) => new EndeavorHeroDto
					{
						Name = x
					});
				}
				else
				{
					IEnumerable<EndeavorHeroDto> starterHeroOptions = state.StarterHeroOptions;
					enumerable = starterHeroOptions;
				}
				foreach (EndeavorHeroDto item3 in enumerable)
				{
					EndeavorHeroDto hero = item3;
					__builder.OpenElement(46, "button");
					__builder.AddAttribute(47, "type", "button");
					__builder.AddAttribute(48, "class", "hcard " + ((selectedStarter == hero.Name) ? "is-on" : ""));
					__builder.AddAttribute(49, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						selectedStarter = hero.Name;
					}));
					if (!string.IsNullOrEmpty(hero.ImageUrl))
					{
						__builder.OpenElement(50, "img");
						__builder.AddAttribute(51, "class", "hcard__art");
						__builder.AddAttribute(52, "src", hero.ImageUrl);
						__builder.AddAttribute(53, "alt");
						__builder.AddAttribute(54, "loading", "lazy");
						__builder.CloseElement();
					}
					__builder.OpenElement(55, "span");
					__builder.AddAttribute(56, "class", "hcard__name");
					__builder.AddContent(57, hero.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (state.SecondHeroOptions.Count > 0)
				{
					__builder.AddMarkupContent(58, "<h2 class=\"cyc__sub t-label t-label--lg\">Choose a second hero from wave 1</h2>\n        ");
					__builder.AddMarkupContent(59, "<p class=\"t-small t-ink-3\">\n          Your Core Set cards are yours from the start. This hero's pack becomes your first card\n          pool, so your first wins have something to work toward.\n        </p>\n        ");
					__builder.OpenElement(60, "div");
					__builder.AddAttribute(61, "class", "heroes");
					foreach (EndeavorHeroDto secondHeroOption in state.SecondHeroOptions)
					{
						EndeavorHeroDto hero2 = secondHeroOption;
						__builder.OpenElement(62, "button");
						__builder.AddAttribute(63, "type", "button");
						__builder.AddAttribute(64, "class", "hcard " + ((selectedSecond == hero2.Name) ? "is-on" : ""));
						__builder.AddAttribute(65, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							selectedSecond = hero2.Name;
						}));
						if (!string.IsNullOrEmpty(hero2.ImageUrl))
						{
							__builder.OpenElement(66, "img");
							__builder.AddAttribute(67, "class", "hcard__art");
							__builder.AddAttribute(68, "src", hero2.ImageUrl);
							__builder.AddAttribute(69, "alt");
							__builder.AddAttribute(70, "loading", "lazy");
							__builder.CloseElement();
						}
						__builder.OpenElement(71, "span");
						__builder.AddAttribute(72, "class", "hcard__name");
						__builder.AddContent(73, hero2.Name);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.AddMarkupContent(74, "<h2 class=\"cyc__sub t-label t-label--lg\">Starting difficulty</h2>");
				__builder.AddMarkupContent(75, "<p class=\"t-small t-ink-3\">\n        How hard your first missions are. Starting higher means tougher missions that pay more\n        RP and more cards from the start. It doesn't change your heroes or cards.\n      </p>\n      ");
				__builder.OpenElement(76, "div");
				__builder.AddAttribute(77, "class", "cyc__filters");
				(int, string)[] array = new (int, string)[3]
				{
					(0, "Clearance 1 (recommended)"),
					(1, "Clearance 2"),
					(2, "Clearance 3")
				};
				for (int num = 0; num < array.Length; num++)
				{
					(int, string) tuple = array[num];
					int item = tuple.Item1;
					string item2 = tuple.Item2;
					int b = item;
					__builder.OpenElement(78, "button");
					__builder.AddAttribute(79, "type", "button");
					__builder.AddAttribute(80, "class", "cyc__filter " + ((startingBand == b) ? "is-on" : ""));
					__builder.AddAttribute(81, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						startingBand = b;
					}));
					__builder.AddContent(82, item2);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(83, "<h2 class=\"cyc__sub t-label t-label--lg\">Custom heroes</h2>\n      ");
				__builder.AddMarkupContent(84, "<p class=\"t-small t-ink-3\">\n        Custom heroes are made by the community, not by FFG. Include them and you can recruit\n        them in this campaign after the official heroes. Missions with a custom hero still count\n        for your campaign, but they're left out of the community win rates and tier lists. This\n        is set for the whole campaign.\n      </p>\n      ");
				__builder.OpenElement(85, "div");
				__builder.AddAttribute(86, "class", "cyc__filters");
				__builder.OpenElement(87, "button");
				__builder.AddAttribute(88, "type", "button");
				__builder.AddAttribute(89, "class", "cyc__filter " + ((!allowCustomHeroes) ? "is-on" : ""));
				__builder.AddAttribute(90, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					allowCustomHeroes = false;
				}));
				__builder.AddContent(91, "Official heroes only");
				__builder.CloseElement();
				__builder.AddMarkupContent(92, "\n        ");
				__builder.OpenElement(93, "button");
				__builder.AddAttribute(94, "type", "button");
				__builder.AddAttribute(95, "class", "cyc__filter " + (allowCustomHeroes ? "is-on" : ""));
				__builder.AddAttribute(96, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					allowCustomHeroes = true;
				}));
				__builder.AddContent(97, "Include custom heroes");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(98, "\n      ");
				__builder.OpenElement(99, "div");
				__builder.AddAttribute(100, "style", "margin-top:var(--s-4)");
				__builder.OpenComponent<Button>(101);
				__builder.AddComponentParameter(102, "Weight", "primary");
				__builder.AddComponentParameter(103, "Disabled", RuntimeHelpers.TypeCheck(selectedStarter == null || (state.SecondHeroOptions.Count > 0 && selectedSecond == null) || isBusy));
				__builder.AddComponentParameter(104, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)CreateProfile)));
				__builder.AddAttribute(105, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddMarkupContent(106, "\n          Begin the campaign\n        ");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(107, "dl");
				__builder.AddAttribute(108, "class", "tally");
				__builder.OpenElement(109, "div");
				__builder.AddMarkupContent(110, "<dt>Record</dt>");
				__builder.OpenElement(111, "dd");
				__builder.AddAttribute(112, "class", "t-num");
				__builder.AddContent(113, state.Wins);
				__builder.AddMarkupContent(114, "<span class=\"t-num__of\">W</span> ");
				__builder.AddContent(115, state.Losses);
				__builder.AddMarkupContent(116, "<span class=\"t-num__of\">L</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(117, "\n        ");
				__builder.OpenElement(118, "div");
				__builder.AddMarkupContent(119, "<dt>Clearance</dt>");
				__builder.OpenElement(120, "dd");
				__builder.AddAttribute(121, "class", "t-num");
				__builder.AddContent(122, state.MaxBand + 1);
				__builder.AddMarkupContent(123, "<span class=\"t-num__of\">/10</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(124, "\n        ");
				__builder.OpenElement(125, "div");
				__builder.AddMarkupContent(126, "<dt>Mission pool</dt>");
				__builder.OpenElement(127, "dd");
				__builder.AddAttribute(128, "class", "t-num");
				__builder.AddContent(129, state.ScenarioPoolSize);
				__builder.OpenElement(130, "span");
				__builder.AddAttribute(131, "class", "t-num__of");
				__builder.AddContent(132, "/");
				__builder.AddContent(133, state.ScenarioPoolTotal);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(134, "\n        ");
				__builder.OpenElement(135, "div");
				__builder.AddMarkupContent(136, "<dt>Card library</dt>");
				__builder.OpenElement(137, "dd");
				__builder.AddAttribute(138, "class", "t-num");
				__builder.AddContent(139, state.LibraryCardCount);
				__builder.OpenElement(140, "span");
				__builder.AddAttribute(141, "class", "t-num__of");
				__builder.AddContent(142, "/");
				__builder.AddContent(143, state.LibraryCardTotal);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(144, "\n        ");
				__builder.OpenElement(145, "div");
				__builder.AddMarkupContent(146, "<dt>Requisition</dt>");
				__builder.OpenElement(147, "dd");
				__builder.AddAttribute(148, "class", "t-num");
				__builder.AddContent(149, state.RequisitionPoints);
				__builder.AddMarkupContent(150, "<span class=\"t-num__of\">RP</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(151, "p");
				__builder.AddAttribute(152, "class", "t-small t-ink-3");
				__builder.AddAttribute(153, "style", "margin:calc(var(--s-4) * -1) 0 var(--s-5)");
				__builder.AddMarkupContent(154, "\n        Clearance is how hard a mission you may take on: your briefings only offer missions\n        rated up to it. A ");
				__builder.AddMarkupContent(155, "<strong>frontier</strong> mission is one at the very top of that\n        range, and only frontier wins raise it.\n");
				if (state.WinsForNextBand > 0)
				{
					__builder.AddContent(156, state.WinsAtMaxBand);
					__builder.AddContent(157, " of ");
					__builder.AddContent(158, state.WinsForNextBand);
					__builder.AddContent(159, " frontier wins to clearance ");
					__builder.AddContent(160, state.MaxBand + 2);
					__builder.AddMarkupContent(161, ".\n          ");
				}
				__builder.CloseElement();
				if (state.AllowsCustomHeroes)
				{
					__builder.AddMarkupContent(162, "<p class=\"t-small t-ink-3\" style=\"margin:calc(var(--s-4) * -1) 0 var(--s-5)\">\n          Custom heroes are on for this campaign. Missions with one are left out of the community\n          win rates and tier lists.\n        </p>");
				}
				if (state.IsClassic)
				{
					__builder.OpenElement(163, "section");
					__builder.AddAttribute(164, "class", "endv-new");
					__builder.AddMarkupContent(165, "<h2 class=\"t-label t-label--lg\">This campaign plays by the Classic rules</h2>\n          ");
					__builder.AddMarkupContent(166, "<p class=\"t-small\">\n            It carries on exactly as it did when you started it: every win unlocks a villain, beating a\n            villain from a new cycle unlocks that whole cycle's cards, and wins loot cards from the next cycle.\n            New campaigns use the new rules: card pools you choose to farm, buying any card from an open pool,\n            every game counting toward the next villain, and difficulty ratings that compare villains fairly.\n          </p>");
					if (!switchArmed)
					{
						__builder.OpenComponent<Button>(167);
						__builder.AddComponentParameter(168, "Weight", "quiet");
						__builder.AddComponentParameter(169, "Size", "sm");
						__builder.AddComponentParameter(170, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							switchArmed = true;
						})));
						__builder.AddAttribute(171, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(172, "Switch this campaign to the new rules");
						}));
						__builder.CloseComponent();
					}
					else
					{
						__builder.OpenElement(173, "p");
						__builder.AddAttribute(174, "class", "t-small");
						__builder.AddMarkupContent(175, "\n              You keep every card, hero, villain and milestone you have; your unlocked cycles become open,\n              complete pools, and every hero you have recruited brings ");
						__builder.AddContent(176, state.RecruitPackCards);
						__builder.AddMarkupContent(177, " cards from their\n              pack. This can't be undone.\n            ");
						__builder.CloseElement();
						__builder.AddMarkupContent(178, "\n            ");
						__builder.OpenElement(179, "p");
						__builder.AddAttribute(180, "class", "t-small");
						__builder.OpenComponent<Button>(181);
						__builder.AddComponentParameter(182, "Weight", "primary");
						__builder.AddComponentParameter(183, "Size", "sm");
						__builder.AddComponentParameter(184, "Disabled", RuntimeHelpers.TypeCheck(isBusy));
						__builder.AddComponentParameter(185, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)SwitchRules)));
						__builder.AddAttribute(186, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(187, "Switch to the new rules");
						}));
						__builder.CloseComponent();
						__builder.AddMarkupContent(188, "\n              ");
						__builder.OpenComponent<Button>(189);
						__builder.AddComponentParameter(190, "Weight", "quiet");
						__builder.AddComponentParameter(191, "Size", "sm");
						__builder.AddComponentParameter(192, "Disabled", RuntimeHelpers.TypeCheck(isBusy));
						__builder.AddComponentParameter(193, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							switchArmed = false;
						})));
						__builder.AddAttribute(194, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(195, "Stay Classic");
						}));
						__builder.CloseComponent();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				else if (!whatsNewDismissed)
				{
					__builder.OpenElement(196, "section");
					__builder.AddAttribute(197, "class", "endv-new");
					__builder.AddMarkupContent(198, "<h2 class=\"t-label t-label--lg\">What's changed in Endeavor</h2>\n          ");
					__builder.AddMarkupContent(199, "<p class=\"t-small\">Cards come in faster, as asked for on the Discord. Nothing you had was taken away.</p>\n          ");
					__builder.OpenElement(200, "ul");
					__builder.AddAttribute(201, "class", "t-small");
					__builder.OpenElement(202, "li");
					__builder.AddMarkupContent(203, "<strong>Recruits bring cards.</strong> Recruiting a hero gives you ");
					__builder.AddContent(204, state.RecruitPackCards);
					__builder.AddMarkupContent(205, " random cards\n                from their pack. Every hero you had already recruited brought theirs too.");
					__builder.CloseElement();
					__builder.AddMarkupContent(206, "\n            ");
					__builder.AddMarkupContent(207, "<li><strong>Your hero's pack, every game.</strong> Win or lose, each hero you played earns 1 card from\n                their pack. Once you own the whole pack, that card comes from your open pools instead.</li>\n            ");
					__builder.OpenElement(208, "li");
					__builder.AddMarkupContent(209, "<strong>Supply crates.</strong> ");
					__builder.AddContent(210, state.CrateCost);
					__builder.AddContent(211, " RP buys ");
					__builder.AddContent(212, state.CrateSize);
					__builder.AddMarkupContent(213, " random cards you don't own\n                from your open pools. Find them in the shop.");
					__builder.CloseElement();
					__builder.AddMarkupContent(214, "\n            ");
					__builder.OpenElement(215, "li");
					__builder.AddMarkupContent(216, "<strong>Buy a specific card</strong> from the shop too: pick an open pool and buy any card in it\n                for ");
					__builder.AddContent(217, state.DirectBuyCost);
					__builder.AddContent(218, " RP.");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(219, "\n          ");
					__builder.OpenComponent<Button>(220);
					__builder.AddComponentParameter(221, "Weight", "quiet");
					__builder.AddComponentParameter(222, "Size", "sm");
					__builder.AddComponentParameter(223, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)DismissWhatsNew)));
					__builder.AddAttribute(224, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(225, "Got it");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				if (state.PendingRecruitments > 0 && (state.RecruitChoices.Any() || state.RecruitChoiceOptions.Any()))
				{
					__builder.OpenElement(226, "h2");
					__builder.AddAttribute(227, "class", "cyc__sub t-label t-label--lg");
					__builder.AddMarkupContent(228, "\n          Recruitment earned — choose one\n");
					if (state.PendingRecruitments > 1)
					{
						__builder.OpenElement(229, "span");
						__builder.AddAttribute(230, "class", "t-ink-3");
						__builder.AddContent(231, "(");
						__builder.AddContent(232, state.PendingRecruitments);
						__builder.AddContent(233, " to spend)");
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(234, "\n        ");
					__builder.OpenElement(235, "div");
					__builder.AddAttribute(236, "class", "heroes");
					IEnumerable<EndeavorHeroDto> enumerable2;
					if (state.RecruitChoiceOptions.Count <= 0)
					{
						enumerable2 = state.RecruitChoices.Select((string x) => new EndeavorHeroDto
						{
							Name = x
						});
					}
					else
					{
						IEnumerable<EndeavorHeroDto> starterHeroOptions = state.RecruitChoiceOptions;
						enumerable2 = starterHeroOptions;
					}
					foreach (EndeavorHeroDto item4 in enumerable2)
					{
						EndeavorHeroDto hero3 = item4;
						__builder.OpenElement(237, "button");
						__builder.AddAttribute(238, "type", "button");
						__builder.AddAttribute(239, "class", "hcard");
						__builder.AddAttribute(240, "disabled", isBusy);
						__builder.AddAttribute(241, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Recruit(hero3.Name)));
						if (!string.IsNullOrEmpty(hero3.ImageUrl))
						{
							__builder.OpenElement(242, "img");
							__builder.AddAttribute(243, "class", "hcard__art");
							__builder.AddAttribute(244, "src", hero3.ImageUrl);
							__builder.AddAttribute(245, "alt");
							__builder.AddAttribute(246, "loading", "lazy");
							__builder.CloseElement();
						}
						__builder.OpenElement(247, "span");
						__builder.AddAttribute(248, "class", "hcard__name");
						__builder.AddContent(249, hero3.Name);
						__builder.CloseElement();
						string text = RecruitReason(hero3.Name);
						if (text != null && text.Length > 0)
						{
							__builder.OpenElement(250, "span");
							__builder.AddAttribute(251, "class", "t-tiny t-ink-3");
							__builder.AddContent(252, text);
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddContent(253, PoolPreviewButtons(state.RecruitChoiceOptions));
				}
				__builder.OpenElement(254, "section");
				__builder.AddAttribute(255, "class", "brief");
				__builder.OpenElement(256, "div");
				__builder.AddAttribute(257, "class", "brief__text");
				__builder.AddMarkupContent(258, "<h2 class=\"t-label t-label--lg\">Mission briefing</h2>\n          ");
				__builder.OpenElement(259, "p");
				__builder.AddAttribute(260, "class", "t-small t-ink-3");
				EndeavorVillainDto rollVillain = RollVillain;
				if (rollVillain != null)
				{
					__builder.AddContent(261, "Roll up to three ");
					__builder.AddContent(262, rollVillain.Name);
					__builder.AddContent(263, " missions and pick one. Frontier missions count toward your next clearance.");
				}
				else
				{
					__builder.AddContent(264, "Roll three missions from your pool and pick one. Frontier missions count toward your next clearance.");
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(265, "\n        ");
				__builder.OpenElement(266, "div");
				__builder.AddAttribute(267, "class", "brief__roll");
				__builder.OpenElement(268, "label");
				__builder.AddAttribute(269, "class", "brief__villain");
				__builder.AddMarkupContent(270, "<span class=\"t-tiny t-ink-3\">Villain</span>\n            ");
				__builder.OpenElement(271, "select");
				__builder.AddAttribute(272, "class", "field__input");
				__builder.AddAttribute(273, "disabled", isBusy);
				__builder.AddAttribute(274, "value", BindConverter.FormatValue(rollVillainId));
				__builder.AddAttribute(275, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
				{
					rollVillainId = __value;
					return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)RollVillainChanged);
				}, rollVillainId), rollVillainId));
				__builder.SetUpdatesAttributeName("value");
				__builder.OpenElement(276, "option");
				__builder.AddAttribute(277, "value");
				__builder.AddContent(278, "Any villain");
				__builder.CloseElement();
				foreach (EndeavorVillainDto item5 in UnlockedVillainsByRelease)
				{
					__builder.OpenElement(279, "option");
					__builder.AddAttribute(280, "value", item5.Id);
					__builder.AddContent(281, item5.Name);
					__builder.AddContent(282, (item5.PlayableScenarios == 0) ? " (none yet)" : "");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(283, "\n          ");
				__builder.OpenComponent<Button>(284);
				__builder.AddComponentParameter(285, "Weight", "primary");
				__builder.AddComponentParameter(286, "Size", "lg");
				__builder.AddComponentParameter(287, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)RollScenario)));
				__builder.AddComponentParameter(288, "Disabled", RuntimeHelpers.TypeCheck(isBusy || RollVillainHasNone));
				__builder.AddAttribute(289, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(290, (briefing != null || rolled != null) ? "Roll again" : "Roll a briefing");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				if (RollVillainHasNone)
				{
					__builder.OpenElement(291, "p");
					__builder.AddAttribute(292, "class", "brief__note t-small t-ink-2");
					__builder.AddContent(293, "No missions for ");
					__builder.AddContent(294, RollVillain.Name);
					__builder.AddContent(295, " at your clearance yet.");
					__builder.CloseElement();
				}
				else if (!string.IsNullOrEmpty(rollNotice))
				{
					__builder.OpenElement(296, "p");
					__builder.AddAttribute(297, "class", "brief__note t-small t-ink-2");
					__builder.AddContent(298, rollNotice);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (briefing != null && rolled == null)
				{
					__builder.OpenElement(299, "div");
					__builder.AddAttribute(300, "class", "rounds");
					foreach (EndeavorScenarioDto option in briefing.Options)
					{
						EndeavorScenarioDto opt = option;
						__builder.OpenElement(301, "button");
						__builder.AddAttribute(302, "type", "button");
						__builder.AddAttribute(303, "class", "rcard");
						__builder.AddAttribute(304, "disabled", isBusy);
						__builder.AddAttribute(305, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SelectMission(opt)));
						__builder.OpenElement(306, "span");
						__builder.AddAttribute(307, "class", "page__eyebrow");
						__builder.AddContent(308, opt.IsFrontier ? "Frontier" : "Mission");
						__builder.CloseElement();
						__builder.AddMarkupContent(309, "\n              ");
						__builder.OpenElement(310, "span");
						__builder.AddAttribute(311, "class", "rcard__name");
						__builder.AddContent(312, opt.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(313, "\n              ");
						__builder.OpenElement(314, "span");
						__builder.AddAttribute(315, "class", "t-tiny t-ink-3");
						__builder.AddContent(316, "vs ");
						__builder.AddContent(317, opt.VillainName);
						__builder.CloseElement();
						__builder.AddMarkupContent(318, "\n              ");
						__builder.OpenElement(319, "span");
						__builder.AddAttribute(320, "class", "rcard__tag t-label rate r" + RatingClass(opt.Rating));
						__builder.AddContent(321, RatingLabel(opt.Rating));
						__builder.AddContent(322, opt.IsExpert ? " · Expert" : "");
						__builder.CloseElement();
						__builder.AddMarkupContent(323, "\n              ");
						__builder.OpenElement(324, "span");
						__builder.AddAttribute(325, "class", "t-tiny " + (LadderCleared(opt) ? "t-ink-2" : "t-ink-3"));
						__builder.AddAttribute(326, "title", "Your best clear of this scenario on the challenge ladder");
						__builder.AddContent(327, LadderNote(opt));
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				else if (rolled != null)
				{
					__builder.OpenElement(328, "section");
					__builder.AddAttribute(329, "class", "rnd");
					__builder.AddMarkupContent(330, "<div class=\"page__eyebrow\">Selected mission</div>\n          ");
					__builder.OpenElement(331, "h2");
					__builder.AddAttribute(332, "class", "rnd__title");
					__builder.AddContent(333, rolled.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(334, "\n          ");
					__builder.OpenElement(335, "div");
					__builder.AddAttribute(336, "class", "rnd__meta");
					__builder.OpenElement(337, "span");
					__builder.AddMarkupContent(338, "<b>Villain</b> ");
					__builder.AddContent(339, rolled.VillainName);
					__builder.CloseElement();
					__builder.AddMarkupContent(340, "\n            ");
					__builder.OpenElement(341, "span");
					__builder.AddMarkupContent(342, "<b>Rating</b> ");
					__builder.OpenElement(343, "span");
					__builder.AddAttribute(344, "class", "rate r" + RatingClass(rolled.Rating));
					__builder.AddContent(345, RatingLabel(rolled.Rating));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(346, "\n            ");
					__builder.OpenElement(347, "span");
					__builder.AddMarkupContent(348, "<b>Reward</b> +");
					__builder.AddContent(349, rolled.RpReward);
					__builder.AddContent(350, " RP on a win");
					__builder.CloseElement();
					if (rolled.DropCount > 0)
					{
						__builder.OpenElement(351, "span");
						__builder.AddMarkupContent(352, "<b>Drops</b> ");
						__builder.AddContent(353, rolled.DropCount);
						__builder.AddContent(354, " card");
						__builder.AddContent(355, (rolled.DropCount == 1) ? "" : "s");
						__builder.CloseElement();
					}
					__builder.CloseElement();
					if (OrderedModules(rolled).Any())
					{
						__builder.OpenElement(356, "p");
						__builder.AddAttribute(357, "class", "t-small t-ink-2");
						__builder.AddAttribute(358, "style", "margin-top:var(--s-3)");
						__builder.AddContent(359, string.Join(", ", OrderedModules(rolled)));
						__builder.CloseElement();
					}
					__builder.OpenElement(360, "div");
					__builder.AddAttribute(361, "class", "rnd__diff");
					__builder.OpenElement(362, "label");
					__builder.AddMarkupContent(363, "\n              Standard set\n              ");
					__builder.OpenElement(364, "select");
					__builder.AddAttribute(365, "value", BindConverter.FormatValue(chosenStandardTier));
					__builder.AddAttribute(366, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((int __value) =>
					{
						chosenStandardTier = __value;
						return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)TierChanged);
					}, chosenStandardTier), chosenStandardTier));
					__builder.SetUpdatesAttributeName("value");
					__builder.OpenElement(367, "option");
					__builder.AddAttribute(368, "value", "1");
					__builder.AddContent(369, "I");
					__builder.CloseElement();
					__builder.AddMarkupContent(370, "\n                ");
					__builder.OpenElement(371, "option");
					__builder.AddAttribute(372, "value", "2");
					__builder.AddContent(373, "II — harder");
					__builder.CloseElement();
					__builder.AddMarkupContent(374, "\n                ");
					__builder.OpenElement(375, "option");
					__builder.AddAttribute(376, "value", "3");
					__builder.AddContent(377, "III");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(378, "\n            ");
					__builder.OpenElement(379, "label");
					__builder.AddMarkupContent(380, "\n              Expert set\n              ");
					__builder.OpenElement(381, "select");
					__builder.AddAttribute(382, "disabled", rolled.IsExpert);
					__builder.AddAttribute(383, "value", BindConverter.FormatValue(chosenExpertTier));
					__builder.AddAttribute(384, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((int __value) =>
					{
						chosenExpertTier = __value;
						return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)TierChanged);
					}, chosenExpertTier), chosenExpertTier));
					__builder.SetUpdatesAttributeName("value");
					if (!rolled.IsExpert)
					{
						__builder.OpenElement(385, "option");
						__builder.AddAttribute(386, "value", "0");
						__builder.AddContent(387, "None");
						__builder.CloseElement();
					}
					__builder.OpenElement(388, "option");
					__builder.AddAttribute(389, "value", "1");
					__builder.AddContent(390, "Expert I");
					__builder.CloseElement();
					__builder.AddMarkupContent(391, "\n                ");
					__builder.OpenElement(392, "option");
					__builder.AddAttribute(393, "value", "2");
					__builder.AddContent(394, "Expert II");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					if (StepUpRp > 0)
					{
						__builder.OpenElement(395, "span");
						__builder.AddAttribute(396, "class", "t-small t-ink-3");
						__builder.AddContent(397, "+");
						__builder.AddContent(398, StepUpRp);
						__builder.AddContent(399, " RP for the sets chosen");
						__builder.CloseElement();
					}
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(rolled.Notes))
					{
						__builder.OpenElement(400, "p");
						__builder.AddAttribute(401, "class", "t-small t-ink-3");
						__builder.AddAttribute(402, "style", "margin-top:var(--s-2)");
						__builder.AddContent(403, rolled.Notes);
						__builder.CloseElement();
					}
					__builder.OpenElement(404, "div");
					__builder.AddAttribute(405, "style", "margin-block:var(--s-3)");
					__builder.OpenComponent<EncounterDeckPreview>(406);
					__builder.AddComponentParameter(407, "VillainId", RuntimeHelpers.TypeCheck(rolled.VillainId));
					__builder.AddComponentParameter(408, "Title", RuntimeHelpers.TypeCheck(rolled.Name));
					__builder.AddComponentParameter(409, "Modules", RuntimeHelpers.TypeCheck(RolledDeckModules));
					__builder.AddComponentParameter(410, "Expert", RuntimeHelpers.TypeCheck(chosenExpertTier > 0));
					__builder.CloseComponent();
					__builder.CloseElement();
					__builder.AddMarkupContent(411, "\n\n          ");
					__builder.OpenElement(412, "div");
					__builder.AddAttribute(413, "style", "margin-top:var(--s-4)");
					DeckValidationResponse? deckValidationResponse = deckValidation;
					if (deckValidationResponse != null && deckValidationResponse.IsValid)
					{
						__builder.OpenElement(414, "div");
						__builder.AddAttribute(415, "class", "build__ok");
						__builder.OpenElement(416, "span");
						__builder.AddAttribute(417, "class", "build__deckname");
						__builder.AddContent(418, deckValidation.HeroName);
						__builder.CloseElement();
						__builder.AddMarkupContent(419, "\n                ");
						__builder.OpenElement(420, "span");
						__builder.AddAttribute(421, "class", "t-small t-ink-3");
						__builder.AddContent(422, deckValidation.DeckName);
						__builder.CloseElement();
						__builder.AddMarkupContent(423, "\n                ");
						__builder.OpenComponent<Button>(424);
						__builder.AddComponentParameter(425, "Size", "sm");
						__builder.AddComponentParameter(426, "Weight", "quiet");
						__builder.AddComponentParameter(427, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ClearDeck)));
						__builder.AddAttribute(428, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(429, "Change");
						}));
						__builder.CloseComponent();
						__builder.CloseElement();
						if (!HeroLooksUnlocked(deckValidation.HeroName))
						{
							__builder.AddMarkupContent(430, "<p class=\"t-small t-danger\" style=\"margin-top:var(--s-2)\">\n                  You haven't recruited that hero yet.\n                </p>");
						}
					}
					else
					{
						__builder.OpenElement(431, "div");
						__builder.AddAttribute(432, "class", "build__deckentry");
						__builder.OpenElement(433, "input");
						__builder.AddAttribute(434, "class", "field__input");
						__builder.AddAttribute(435, "placeholder", "MarvelCDB or MC4DB deck ID or URL");
						__builder.AddAttribute(436, "onkeyup", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)HandleDeckKeyUp));
						__builder.AddAttribute(437, "value", BindConverter.FormatValue(deckInput));
						__builder.AddAttribute(438, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
						{
							deckInput = __value;
						}, deckInput));
						__builder.SetUpdatesAttributeName("value");
						__builder.CloseElement();
						__builder.AddMarkupContent(439, "\n                ");
						__builder.OpenComponent<Button>(440);
						__builder.AddComponentParameter(441, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ValidateDeck)));
						__builder.AddComponentParameter(442, "Disabled", RuntimeHelpers.TypeCheck(isBusy));
						__builder.AddAttribute(443, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(444, "Import");
						}));
						__builder.CloseComponent();
						__builder.AddMarkupContent(445, "\n                ");
						__builder.OpenComponent<BuiltDeckPicker>(446);
						__builder.AddComponentParameter(447, "Size", "md");
						__builder.AddComponentParameter(448, "Endeavor", RuntimeHelpers.TypeCheck(value: true));
						__builder.AddComponentParameter(449, "Disabled", RuntimeHelpers.TypeCheck(isBusy));
						__builder.AddComponentParameter(450, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)DeckPicked)));
						__builder.CloseComponent();
						__builder.AddMarkupContent(451, "\n                ");
						__builder.OpenComponent<Button>(452);
						__builder.AddComponentParameter(453, "Size", "md");
						__builder.AddComponentParameter(454, "Weight", "quiet");
						__builder.AddComponentParameter(455, "Icon", "deck");
						__builder.AddComponentParameter(456, "Disabled", RuntimeHelpers.TypeCheck(isBusy));
						__builder.AddComponentParameter(457, "Title", "Open the deck builder; this mission stays waiting here");
						__builder.AddComponentParameter(458, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)BuildDeckForMission)));
						__builder.AddAttribute(459, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(460, "Build a deck for this mission");
						}));
						__builder.CloseComponent();
						__builder.CloseElement();
						if (Recents.Decks.Count > 0)
						{
							__builder.OpenElement(461, "div");
							__builder.AddAttribute(462, "class", "build__recent");
							__builder.AddMarkupContent(463, "<span class=\"t-tiny t-ink-3\">Recent</span>");
							foreach (RecentDecksService.RecentDeck deck in Recents.Decks)
							{
								RecentDecksService.RecentDeck rd = deck;
								__builder.OpenComponent<Button>(464);
								__builder.AddComponentParameter(465, "Size", "sm");
								__builder.AddComponentParameter(466, "Weight", "quiet");
								__builder.AddComponentParameter(467, "Disabled", RuntimeHelpers.TypeCheck(isBusy));
								__builder.AddComponentParameter(468, "Title", RuntimeHelpers.TypeCheck(rd.Name + (string.IsNullOrEmpty(rd.Aspect) ? "" : (" · " + rd.Aspect))));
								__builder.AddComponentParameter(469, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => UseRecentDeck(rd))));
								__builder.AddAttribute(470, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
								{
									renderTreeBuilder.AddContent(471, rd.Label);
								}));
								__builder.CloseComponent();
							}
							__builder.CloseElement();
						}
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(472, "\n\n          ");
					__builder.OpenComponent<SeatRows>(473);
					__builder.AddComponentParameter(474, "Seats", RuntimeHelpers.TypeCheck(extraSeats));
					__builder.AddComponentParameter(475, "SeatsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (List<SeatSetup> list5) =>
					{
						extraSeats = list5;
					})));
					__builder.AddComponentParameter(476, "MaxSeats", RuntimeHelpers.TypeCheck(4));
					__builder.AddComponentParameter(477, "Busy", RuntimeHelpers.TypeCheck(isBusy));
					__builder.AddComponentParameter(478, "Friends", RuntimeHelpers.TypeCheck(endeavorFriends));
					__builder.AddComponentParameter(479, "FriendsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (int num2) =>
					{
						endeavorFriends = num2;
					})));
					__builder.AddComponentParameter(480, "BlockingChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string text2) =>
					{
						seatsBlocking = text2;
					})));
					__builder.AddComponentParameter(481, "Endeavor", RuntimeHelpers.TypeCheck(value: true));
					__builder.CloseComponent();
					__builder.AddMarkupContent(482, "\n\n          ");
					__builder.OpenElement(483, "div");
					__builder.AddAttribute(484, "style", "margin-top:var(--s-4);display:flex;gap:var(--s-2)");
					__builder.OpenComponent<Button>(485);
					__builder.AddComponentParameter(486, "Weight", "primary");
					__builder.AddComponentParameter(487, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LaunchMission)));
					__builder.AddComponentParameter(488, "Disabled", RuntimeHelpers.TypeCheck(isBusy || seatsBlocking != null));
					__builder.AddAttribute(489, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(490, "Launch the mission");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(491, "\n            ");
					__builder.OpenComponent<Button>(492);
					__builder.AddComponentParameter(493, "Weight", "quiet");
					__builder.AddComponentParameter(494, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)BackToBriefing)));
					__builder.AddAttribute(495, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(496, "Back to briefing");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(actionError))
					{
						__builder.OpenElement(497, "p");
						__builder.AddAttribute(498, "class", "t-small t-danger");
						__builder.AddContent(499, actionError);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if (state.NextVillain != null || (state.PendingRecruitments <= 0 && state.NextHero != null) || state.LadderHeroes.Any())
				{
					__builder.AddMarkupContent(500, "<h2 class=\"cyc__sub t-label t-label--lg\">Up next</h2>\n        ");
					__builder.OpenElement(501, "div");
					__builder.AddAttribute(502, "class", "upnext");
					if (state.NextVillain != null)
					{
						__builder.OpenElement(503, "div");
						__builder.AddAttribute(504, "class", "upnext__card");
						string nextVillainArt = VillainArt.For(state.NextVillainId);
						if (nextVillainArt != null)
						{
							__builder.OpenElement(505, "img");
							__builder.AddAttribute(506, "class", "upnext__art");
							__builder.AddAttribute(507, "src", nextVillainArt);
							__builder.AddAttribute(508, "alt", "");
							__builder.AddAttribute(509, "loading", "lazy");
							__builder.AddAttribute(510, "data-peek");
							__builder.AddAttribute(511, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, nextVillainArt, state.NextVillain, wide: false)));
							__builder.AddAttribute(512, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								_peek.Clear();
							}));
							__builder.AddAttribute(513, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(nextVillainArt, state.NextVillain, wide: false, e.PointerType)));
							__builder.AddAttribute(514, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							__builder.AddAttribute(515, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							__builder.CloseElement();
						}
						__builder.OpenElement(516, "div");
						__builder.AddAttribute(517, "class", "upnext__body");
						__builder.AddMarkupContent(518, "<span class=\"page__eyebrow\">Next villain</span>\n                ");
						__builder.OpenElement(519, "span");
						__builder.AddAttribute(520, "class", "upnext__name");
						__builder.AddContent(521, state.NextVillain);
						__builder.CloseElement();
						__builder.AddMarkupContent(522, "\n                ");
						__builder.OpenElement(523, "span");
						__builder.AddAttribute(524, "class", "t-tiny t-ink-3");
						if (state.IsClassic)
						{
							__builder.AddContent(525, "Your next win adds it to your pool.");
						}
						else
						{
							__builder.AddContent(526, state.VillainProgress);
							__builder.AddContent(527, " of ");
							__builder.AddContent(528, state.VillainProgressNeeded);
							__builder.AddMarkupContent(529, " progress. A win adds 2, a loss 1,\n                      and a frontier win unlocks it straight away.");
						}
						__builder.AddContent(530, (state.NextVillainMinRating > state.MaxBand) ? $" Its missions open at Clearance {state.NextVillainMinRating + 1}." : "");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.CloseElement();
					}
					if (state.PendingRecruitments <= 0 && state.NextHero != null)
					{
						List<EndeavorHeroDto> list = ((state.RecruitChoiceOptions.Count > 0) ? state.RecruitChoiceOptions : state.RecruitChoices.Select((string x) => new EndeavorHeroDto
						{
							Name = x
						}).ToList());
						__builder.OpenElement(531, "div");
						__builder.AddAttribute(532, "class", "upnext__card");
						__builder.OpenElement(533, "div");
						__builder.AddAttribute(534, "class", "upnext__body");
						__builder.AddMarkupContent(535, "<span class=\"page__eyebrow\">Next recruit</span>\n                ");
						__builder.OpenElement(536, "span");
						__builder.AddAttribute(537, "class", "upnext__name");
						__builder.AddContent(538, state.WinsUntilNextHero);
						__builder.AddContent(539, " win");
						__builder.AddContent(540, (state.WinsUntilNextHero == 1) ? "" : "s");
						__builder.AddContent(541, " away");
						__builder.CloseElement();
						__builder.AddMarkupContent(542, "\n                ");
						__builder.OpenElement(543, "span");
						__builder.AddAttribute(544, "class", "t-tiny t-ink-3");
						__builder.AddContent(545, "You will choose one of ");
						__builder.OpenElement(546, "b");
						__builder.AddContent(547, string.Join(", ", list.Select((EndeavorHeroDto endeavorHeroDto) => endeavorHeroDto.Name)));
						__builder.CloseElement();
						__builder.AddContent(548, ".");
						__builder.CloseElement();
						__builder.AddMarkupContent(549, "\n                ");
						__builder.AddContent(550, PoolPreviewButtons(list));
						if (list.Any((EndeavorHeroDto endeavorHeroDto) => !string.IsNullOrEmpty(endeavorHeroDto.ImageUrl)))
						{
							__builder.OpenElement(551, "div");
							__builder.AddAttribute(552, "class", "upnext__faces");
							foreach (EndeavorHeroDto h in list.Where((EndeavorHeroDto endeavorHeroDto) => !string.IsNullOrEmpty(endeavorHeroDto.ImageUrl)))
							{
								__builder.OpenElement(553, "img");
								__builder.AddAttribute(554, "class", "upnext__face");
								__builder.AddAttribute(555, "src", h.ImageUrl);
								__builder.AddAttribute(556, "alt", h.Name);
								__builder.AddAttribute(557, "title", h.Name);
								__builder.AddAttribute(558, "loading", "lazy");
								__builder.AddAttribute(559, "data-peek");
								__builder.AddAttribute(560, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, h.ImageUrl, h.Name, wide: false)));
								__builder.AddAttribute(561, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									_peek.Clear();
								}));
								__builder.AddAttribute(562, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(h.ImageUrl, h.Name, wide: false, e.PointerType)));
								__builder.AddAttribute(563, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
								{
									_peek.EndPress();
								}));
								__builder.AddAttribute(564, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
								{
									_peek.EndPress();
								}));
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.CloseElement();
					}
					if (state.LadderHeroes.Any())
					{
						__builder.OpenElement(565, "div");
						__builder.AddAttribute(566, "class", "upnext__card upnext__card--wide");
						__builder.OpenElement(567, "div");
						__builder.AddAttribute(568, "class", "upnext__body");
						__builder.AddMarkupContent(569, "<span class=\"page__eyebrow\">Wildcard recruitment</span>\n                ");
						__builder.OpenElement(570, "span");
						__builder.AddAttribute(571, "class", "t-tiny t-ink-3");
						__builder.AddMarkupContent(572, "\n                  Don't want to wait for the ladder? Any hero now for ");
						__builder.AddContent(573, state.WildcardRecruitCost);
						__builder.AddMarkupContent(574, " RP —\n                  you have ");
						__builder.AddContent(575, state.RequisitionPoints);
						__builder.AddMarkupContent(576, ". Wins pay RP, and a harder mission pays more.\n                ");
						__builder.CloseElement();
						__builder.AddMarkupContent(577, "\n                ");
						__builder.OpenElement(578, "div");
						__builder.AddAttribute(579, "class", "sift");
						__builder.AddAttribute(580, "style", "margin:var(--s-3) 0 0");
						__builder.OpenElement(581, "label");
						__builder.AddAttribute(582, "class", "field");
						__builder.AddAttribute(583, "style", "flex:1 1 180px");
						__builder.AddMarkupContent(584, "<span class=\"t-label\">Hero</span>\n                    ");
						__builder.OpenElement(585, "input");
						__builder.AddAttribute(586, "class", "field__input");
						__builder.AddAttribute(587, "placeholder", "Hero name");
						__builder.AddAttribute(588, "value", BindConverter.FormatValue(wildcardPick));
						__builder.AddAttribute(589, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
						{
							wildcardPick = __value;
						}, wildcardPick));
						__builder.SetUpdatesAttributeName("value");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(590, "\n                  ");
						__builder.OpenComponent<Button>(591);
						__builder.AddComponentParameter(592, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)RecruitWildcard)));
						__builder.AddComponentParameter(593, "Disabled", RuntimeHelpers.TypeCheck(string.IsNullOrEmpty(wildcardPick) || isBusy || state.RequisitionPoints < state.WildcardRecruitCost));
						__builder.AddAttribute(594, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddMarkupContent(595, "\n                    Recruit — ");
							renderTreeBuilder.AddContent(596, state.WildcardRecruitCost);
							renderTreeBuilder.AddMarkupContent(597, " RP\n                  ");
						}));
						__builder.CloseComponent();
						EndeavorHeroDto picked = WildcardHero;
						if (picked != null && !string.IsNullOrEmpty(picked.Pack))
						{
							__builder.OpenComponent<Button>(598);
							__builder.AddComponentParameter(599, "Weight", "quiet");
							__builder.AddComponentParameter(600, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ShowPool(picked))));
							__builder.AddAttribute(601, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
							{
								renderTreeBuilder.AddContent(602, "View card pool");
							}));
							__builder.CloseComponent();
						}
						__builder.CloseElement();
						if (!string.IsNullOrEmpty(wildcardError))
						{
							__builder.OpenElement(603, "p");
							__builder.AddAttribute(604, "class", "t-small t-danger");
							__builder.AddContent(605, wildcardError);
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if (state.UnlockedVillains.Any())
				{
					__builder.AddContent(606, SectionHead("villains", "Villains", $"{state.UnlockedVillains.Count} of {state.TotalVillains} unlocked"));
					if (IsOpen("villains"))
					{
						__builder.OpenElement(607, "div");
						__builder.AddAttribute(608, "class", "heroes");
						foreach (EndeavorVillainDto v in state.UnlockedVillains)
						{
							bool flag = v.PlayableScenarios == 0;
							string art = VillainArt.For(v.Id);
							__builder.OpenElement(609, "div");
							__builder.AddAttribute(610, "class", "hcard hcard--static " + (flag ? "is-locked" : ""));
							__builder.AddAttribute(611, "title", flag ? $"Unlocked — missions open at Clearance {v.MinRating + 1}" : "In your pool — missions available now");
							__builder.AddAttribute(612, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, art, v.Name, wide: false)));
							__builder.AddAttribute(613, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								_peek.Clear();
							}));
							__builder.AddAttribute(614, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(art, v.Name, wide: false, e.PointerType)));
							__builder.AddAttribute(615, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							__builder.AddAttribute(616, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							if (!string.IsNullOrEmpty(art))
							{
								__builder.OpenElement(617, "img");
								__builder.AddAttribute(618, "class", "hcard__art");
								__builder.AddAttribute(619, "src", art);
								__builder.AddAttribute(620, "alt");
								__builder.AddAttribute(621, "loading", "lazy");
								__builder.CloseElement();
							}
							__builder.OpenElement(622, "span");
							__builder.AddAttribute(623, "class", "hcard__name");
							__builder.AddContent(624, v.Name);
							__builder.CloseElement();
							if (flag)
							{
								__builder.OpenElement(625, "span");
								__builder.AddAttribute(626, "class", "t-tiny t-ink-3");
								__builder.AddContent(627, "Clearance ");
								__builder.AddContent(628, v.MinRating + 1);
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.AddMarkupContent(629, "\n          ");
						__builder.OpenElement(630, "p");
						__builder.AddAttribute(631, "class", "t-small t-ink-3");
						__builder.AddAttribute(632, "style", "margin-top:var(--s-3)");
						__builder.AddContent(633, state.IsClassic ? "Every win adds the next villain to your pool." : "Every game moves you toward the next villain: a win is half of one, a loss a quarter, and a frontier win unlocks one straight away.");
						__builder.AddMarkupContent(634, "\n            One showing a Clearance level is\n            already unlocked — its missions open once you reach that level.\n          ");
						__builder.CloseElement();
					}
				}
				if (state.UnlockedHeroes.Any() || state.LadderHeroes.Any())
				{
					__builder.AddContent(635, SectionHead("heroes", "Heroes", $"{state.UnlockedHeroes.Count} recruited"));
					if (IsOpen("heroes"))
					{
						__builder.OpenElement(636, "div");
						__builder.AddAttribute(637, "class", "heroes");
						foreach (string unlockedHero in state.UnlockedHeroes)
						{
							string hero4 = unlockedHero;
							string art2 = state.UnlockedHeroOptions.FirstOrDefault((EndeavorHeroDto endeavorHeroDto) => endeavorHeroDto.Name == hero4)?.ImageUrl;
							__builder.OpenElement(638, "button");
							__builder.AddAttribute(639, "type", "button");
							__builder.AddAttribute(640, "class", "hcard " + ((hero4 == state.StarterHero) ? "is-on" : ""));
							__builder.AddAttribute(641, "title", (hero4 == state.StarterHero) ? "Your starting hero — open the deck builder" : "Recruited — open the deck builder");
							__builder.AddAttribute(642, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								BuildDeckFor(hero4);
							}));
							__builder.AddAttribute(643, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, art2, hero4, wide: false)));
							__builder.AddAttribute(644, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								_peek.Clear();
							}));
							__builder.AddAttribute(645, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(art2, hero4, wide: false, e.PointerType)));
							__builder.AddAttribute(646, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							__builder.AddAttribute(647, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							if (!string.IsNullOrEmpty(art2))
							{
								__builder.OpenElement(648, "img");
								__builder.AddAttribute(649, "class", "hcard__art");
								__builder.AddAttribute(650, "src", art2);
								__builder.AddAttribute(651, "alt");
								__builder.AddAttribute(652, "loading", "lazy");
								__builder.CloseElement();
							}
							__builder.OpenElement(653, "span");
							__builder.AddAttribute(654, "class", "hcard__name");
							__builder.AddContent(655, hero4);
							__builder.CloseElement();
							__builder.AddMarkupContent(656, "\n                ");
							__builder.AddMarkupContent(657, "<span class=\"t-tiny t-ink-3\">Build a deck</span>");
							__builder.CloseElement();
						}
						foreach (string ladderHero in state.LadderHeroes)
						{
							string hero5 = ladderHero;
							string art3 = state.LadderHeroOptions.FirstOrDefault((EndeavorHeroDto endeavorHeroDto) => endeavorHeroDto.Name == hero5)?.ImageUrl;
							bool flag2 = hero5 == state.NextHero;
							__builder.OpenElement(658, "button");
							__builder.AddAttribute(659, "type", "button");
							__builder.AddAttribute(660, "class", "hcard hcard--link is-locked " + (flag2 ? "is-next" : ""));
							__builder.AddAttribute(661, "title", flag2 ? $"Next recruit — {state.WinsUntilNextHero} win{((state.WinsUntilNextHero == 1) ? "" : "s")} away, or {state.WildcardRecruitCost} RP now" : $"Not recruited — {state.WildcardRecruitCost} RP to recruit now");
							__builder.AddAttribute(662, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								wildcardPick = hero5;
							}));
							__builder.AddAttribute(663, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, art3, hero5, wide: false)));
							__builder.AddAttribute(664, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								_peek.Clear();
							}));
							__builder.AddAttribute(665, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(art3, hero5, wide: false, e.PointerType)));
							__builder.AddAttribute(666, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							__builder.AddAttribute(667, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							if (!string.IsNullOrEmpty(art3))
							{
								__builder.OpenElement(668, "img");
								__builder.AddAttribute(669, "class", "hcard__art");
								__builder.AddAttribute(670, "src", art3);
								__builder.AddAttribute(671, "alt");
								__builder.AddAttribute(672, "loading", "lazy");
								__builder.CloseElement();
							}
							__builder.OpenElement(673, "span");
							__builder.AddAttribute(674, "class", "hcard__name");
							__builder.AddContent(675, hero5);
							__builder.CloseElement();
							__builder.AddMarkupContent(676, "\n                ");
							__builder.OpenElement(677, "span");
							__builder.AddAttribute(678, "class", "t-tiny t-ink-3");
							__builder.AddContent(679, flag2 ? "Next recruit" : "Wildcard");
							__builder.CloseElement();
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.AddMarkupContent(680, "\n          ");
						__builder.AddMarkupContent(681, "<p class=\"t-small t-ink-3\" style=\"margin-top:var(--s-3)\">\n            A recruited hero opens the deck builder. A locked hero fills in the wildcard form above.\n          </p>");
					}
				}
				__builder.AddContent(682, SectionHead("library", "Card library", $"{state.LibraryCardCount} of {state.LibraryCardTotal} cards"));
				if (IsOpen("library"))
				{
					List<EndeavorCardDto> list2 = state.BonusCards.Where((EndeavorCardDto endeavorCardDto) => endeavorCardDto.IsNew).ToList();
					if (list2.Count > 0)
					{
						__builder.OpenElement(683, "h3");
						__builder.AddAttribute(684, "class", "cyc__sub t-label");
						__builder.AddContent(685, "New from your last 5 missions ");
						__builder.OpenElement(686, "span");
						__builder.AddAttribute(687, "class", "t-ink-3");
						__builder.AddContent(688, list2.Count);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(689, "\n        ");
						__builder.OpenElement(690, "div");
						__builder.AddAttribute(691, "class", "lib");
						foreach (EndeavorCardDto c in list2)
						{
							__builder.OpenElement(692, "span");
							__builder.AddAttribute(693, "class", "lib__card " + AspectClass(c.Aspect) + " is-new");
							__builder.AddAttribute(694, "title", c.Aspect);
							__builder.AddAttribute(695, "data-peek");
							__builder.AddAttribute(696, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, c.ImageUrl, c.Name, wide: false)));
							__builder.AddAttribute(697, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								_peek.Clear();
							}));
							__builder.AddAttribute(698, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(c.ImageUrl, c.Name, wide: false, e.PointerType)));
							__builder.AddAttribute(699, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							__builder.AddAttribute(700, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							__builder.AddContent(701, c.Name);
							__builder.AddMarkupContent(702, "<span class=\"lib__new\">New</span>");
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.OpenElement(703, "p");
					__builder.AddAttribute(704, "class", "t-small t-ink-3");
					__builder.AddContent(705, state.LibraryCardCount);
					__builder.AddContent(706, " of ");
					__builder.AddContent(707, state.LibraryCardTotal);
					__builder.AddMarkupContent(708, " cards are deck-legal, everything\n        through ");
					__builder.OpenElement(709, "strong");
					__builder.AddContent(710, state.MaxCycleName);
					__builder.CloseElement();
					__builder.AddMarkupContent(711, ".\n        ");
					__builder.OpenComponent<Button>(712);
					__builder.AddComponentParameter(713, "Weight", "quiet");
					__builder.AddComponentParameter(714, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ToggleLibrary)));
					__builder.AddAttribute(715, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(716, libraryOpen ? "Hide them" : "See them");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
					if (state.IsClassic)
					{
						if (state.NextCycleName != null)
						{
							__builder.OpenElement(717, "p");
							__builder.AddAttribute(718, "class", "t-small t-ink-3");
							__builder.AddMarkupContent(719, "\n            Beat a villain from ");
							__builder.OpenElement(720, "strong");
							__builder.AddContent(721, state.NextCycleName);
							__builder.CloseElement();
							__builder.AddMarkupContent(722, " and its whole card pool\n            opens at once. Until then, every win loots a few of its cards early.\n          ");
							__builder.CloseElement();
						}
					}
					else
					{
						__builder.AddMarkupContent(723, "<h3 class=\"cyc__sub t-label\">Card pools</h3>\n      ");
						__builder.OpenElement(724, "p");
						__builder.AddAttribute(725, "class", "t-small t-ink-3");
						string salvagePoolName = SalvagePoolName;
						if (salvagePoolName != null)
						{
							__builder.AddContent(726, "Wins pay out cards you don't own from ");
							__builder.OpenElement(727, "strong");
							__builder.AddContent(728, salvagePoolName);
							__builder.CloseElement();
							__builder.AddContent(729, ". A loss pays 1.");
						}
						else
						{
							__builder.AddMarkupContent(730, "You aren't farming a pool, so wins pay out cards you don't own picked at random from\n            ");
							__builder.AddMarkupContent(731, "<strong>all your open pools</strong>, and a loss pays 1. Choose \"Farm this\" on a pool to aim them.");
						}
						__builder.AddMarkupContent(732, "        Every game, win or lose, also pays 1 card from the pack of each hero you played.\n        You can buy any card in an open pool for ");
						__builder.AddContent(733, state.DirectBuyCost);
						__builder.AddMarkupContent(734, " RP, here or in the shop below.\n      ");
						__builder.CloseElement();
						__builder.AddMarkupContent(735, "\n      ");
						__builder.OpenElement(736, "div");
						__builder.AddAttribute(737, "class", "pools");
						foreach (EndeavorPoolDto item6 in state.Pools.Where((EndeavorPoolDto p) => p.Open && p.Owned < p.Total))
						{
							EndeavorPoolDto pl = item6;
							bool flag3 = state.SalvagePool == pl.Id;
							__builder.OpenElement(738, "div");
							__builder.AddAttribute(739, "class", "pool " + (flag3 ? "is-target" : ""));
							__builder.OpenElement(740, "span");
							__builder.OpenElement(741, "span");
							__builder.AddAttribute(742, "class", "pool__name");
							__builder.AddContent(743, pl.Name);
							__builder.CloseElement();
							__builder.AddMarkupContent(744, "\n              ");
							__builder.OpenElement(745, "span");
							__builder.AddAttribute(746, "class", "t-tiny t-ink-3");
							__builder.AddContent(747, pl.Owned);
							__builder.AddContent(748, " / ");
							__builder.AddContent(749, pl.Total);
							__builder.AddMarkupContent(750, " · ");
							__builder.AddContent(751, pl.CycleName);
							__builder.AddContent(752, flag3 ? " · farming" : "");
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.AddMarkupContent(753, "\n            ");
							__builder.OpenElement(754, "span");
							__builder.AddAttribute(755, "class", "pool__actions");
							if (flag3)
							{
								__builder.OpenComponent<Button>(756);
								__builder.AddComponentParameter(757, "Size", "sm");
								__builder.AddComponentParameter(758, "Weight", "quiet");
								__builder.AddComponentParameter(759, "Disabled", RuntimeHelpers.TypeCheck(isBusy));
								__builder.AddComponentParameter(760, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => SetSalvage(null))));
								__builder.AddAttribute(761, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
								{
									renderTreeBuilder.AddContent(762, "Stop farming");
								}));
								__builder.CloseComponent();
							}
							else
							{
								__builder.OpenComponent<Button>(763);
								__builder.AddComponentParameter(764, "Size", "sm");
								__builder.AddComponentParameter(765, "Disabled", RuntimeHelpers.TypeCheck(isBusy));
								__builder.AddComponentParameter(766, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => SetSalvage(pl.Id))));
								__builder.AddAttribute(767, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
								{
									renderTreeBuilder.AddContent(768, "Farm this");
								}));
								__builder.CloseComponent();
							}
							__builder.OpenComponent<Button>(769);
							__builder.AddComponentParameter(770, "Size", "sm");
							__builder.AddComponentParameter(771, "Weight", "quiet");
							__builder.AddComponentParameter(772, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => TogglePool(pl.Id))));
							__builder.AddAttribute(773, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
							{
								renderTreeBuilder.AddContent(774, (openPoolId == pl.Id) ? "Hide cards" : "Cards");
							}));
							__builder.CloseComponent();
							__builder.CloseElement();
							__builder.AddMarkupContent(775, "\n            ");
							__builder.OpenElement(776, "span");
							__builder.AddAttribute(777, "class", "pool__bar");
							__builder.OpenElement(778, "span");
							__builder.AddAttribute(779, "class", "pool__fill");
							__builder.AddAttribute(780, "style", "width:" + ((pl.Total != 0) ? (pl.Owned * 100 / pl.Total) : 0) + "%");
							__builder.CloseElement();
							__builder.CloseElement();
							if (openPoolId == pl.Id)
							{
								__builder.OpenElement(781, "div");
								__builder.AddAttribute(782, "class", "pool__cards");
								if (library == null)
								{
									__builder.OpenElement(783, "p");
									__builder.AddAttribute(784, "class", "t-small t-ink-3");
									__builder.AddContent(785, libraryLoading ? "Loading cards…" : "Could not load the cards.");
									__builder.CloseElement();
								}
								else
								{
									__builder.OpenElement(786, "div");
									__builder.AddAttribute(787, "class", "lib");
									foreach (EndeavorLibraryCardDto item7 in from endeavorLibraryCardDto in library.Cards
										where endeavorLibraryCardDto.Pack == pl.Id
										orderby endeavorLibraryCardDto.Unlocked, endeavorLibraryCardDto.Aspect, endeavorLibraryCardDto.Name
										select endeavorLibraryCardDto)
									{
										EndeavorLibraryCardDto card = item7;
										if (card.Unlocked)
										{
											__builder.OpenElement(788, "span");
											__builder.AddAttribute(789, "class", "lib__card " + AspectClass(card.Aspect) + " " + (card.IsNew ? "is-new" : ""));
											__builder.AddAttribute(790, "title", card.Aspect + " — owned");
											__builder.AddAttribute(791, "data-peek");
											__builder.AddAttribute(792, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, card.ImageUrl, card.Name, wide: false)));
											__builder.AddAttribute(793, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
											{
												_peek.Clear();
											}));
											__builder.AddAttribute(794, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(card.ImageUrl, card.Name, wide: false, e.PointerType)));
											__builder.AddAttribute(795, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
											{
												_peek.EndPress();
											}));
											__builder.AddAttribute(796, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
											{
												_peek.EndPress();
											}));
											__builder.AddContent(797, card.Name);
											if (card.IsNew)
											{
												__builder.AddMarkupContent(798, "<span class=\"lib__new\">New</span>");
											}
											__builder.CloseElement();
											continue;
										}
										__builder.OpenElement(799, "span");
										__builder.AddAttribute(800, "class", "lib__buy");
										__builder.OpenElement(801, "span");
										__builder.AddAttribute(802, "class", "lib__card " + AspectClass(card.Aspect) + " is-locked");
										__builder.AddAttribute(803, "title", card.Aspect + " — not owned yet");
										__builder.AddAttribute(804, "data-peek");
										__builder.AddAttribute(805, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, card.ImageUrl, card.Name, wide: false)));
										__builder.AddAttribute(806, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											_peek.Clear();
										}));
										__builder.AddAttribute(807, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(card.ImageUrl, card.Name, wide: false, e.PointerType)));
										__builder.AddAttribute(808, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
										{
											_peek.EndPress();
										}));
										__builder.AddAttribute(809, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
										{
											_peek.EndPress();
										}));
										__builder.AddContent(810, card.Name);
										__builder.CloseElement();
										__builder.AddMarkupContent(811, "\n                          ");
										__builder.OpenComponent<Button>(812);
										__builder.AddComponentParameter(813, "Size", "sm");
										__builder.AddComponentParameter(814, "Weight", "quiet");
										__builder.AddComponentParameter(815, "Disabled", RuntimeHelpers.TypeCheck(isBusy || !card.Buyable || state.RequisitionPoints < state.DirectBuyCost));
										__builder.AddComponentParameter(816, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => BuyDirect(card.Id))));
										__builder.AddAttribute(817, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
										{
											renderTreeBuilder.AddContent(818, state.DirectBuyCost);
											renderTreeBuilder.AddContent(819, " RP");
										}));
										__builder.CloseComponent();
										__builder.CloseElement();
									}
									__builder.CloseElement();
								}
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						__builder.CloseElement();
						List<EndeavorPoolDto> source = state.Pools.Where((EndeavorPoolDto p) => p.Open && p.Owned >= p.Total).ToList();
						List<EndeavorPoolDto> list3 = state.Pools.Where((EndeavorPoolDto p) => !p.Open).ToList();
						if (source.Any())
						{
							__builder.OpenElement(820, "p");
							__builder.AddAttribute(821, "class", "t-small t-ink-3");
							__builder.AddContent(822, "Complete: ");
							__builder.AddContent(823, string.Join(", ", source.Select((EndeavorPoolDto p) => p.Name)));
							__builder.AddContent(824, ".");
							__builder.CloseElement();
						}
						if (list3.Any())
						{
							__builder.OpenElement(825, "p");
							__builder.AddAttribute(826, "class", "t-small t-ink-3");
							__builder.AddContent(827, list3.Count);
							__builder.AddMarkupContent(828, " pools still closed.\n          ");
							__builder.OpenComponent<Button>(829);
							__builder.AddComponentParameter(830, "Weight", "quiet");
							__builder.AddComponentParameter(831, "Size", "sm");
							__builder.AddComponentParameter(832, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
							{
								closedPoolsOpen = !closedPoolsOpen;
							})));
							__builder.AddAttribute(833, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
							{
								renderTreeBuilder.AddContent(834, closedPoolsOpen ? "Hide" : "Show how to open them");
							}));
							__builder.CloseComponent();
							__builder.CloseElement();
							if (closedPoolsOpen)
							{
								__builder.OpenElement(835, "ul");
								__builder.AddAttribute(836, "class", "chal chal--flat");
								foreach (EndeavorPoolDto item8 in list3)
								{
									__builder.OpenElement(837, "li");
									__builder.OpenElement(838, "div");
									__builder.AddAttribute(839, "class", "chal__row");
									__builder.AddAttribute(840, "style", "cursor:default");
									__builder.AddMarkupContent(841, "<span class=\"chal__mark\"></span>\n                ");
									__builder.OpenElement(842, "span");
									__builder.AddAttribute(843, "class", "chal__body");
									__builder.OpenElement(844, "span");
									__builder.AddAttribute(845, "class", "chal__name");
									__builder.AddContent(846, item8.Name);
									__builder.AddContent(847, " ");
									__builder.OpenElement(848, "span");
									__builder.AddAttribute(849, "class", "t-tiny t-ink-3");
									__builder.AddContent(850, item8.Total);
									__builder.AddContent(851, " cards");
									__builder.CloseElement();
									__builder.CloseElement();
									__builder.AddMarkupContent(852, "\n                  ");
									__builder.OpenElement(853, "span");
									__builder.AddAttribute(854, "class", "t-tiny t-ink-3");
									__builder.AddContent(855, item8.HowToOpen);
									__builder.CloseElement();
									__builder.CloseElement();
									__builder.CloseElement();
									__builder.CloseElement();
								}
								__builder.CloseElement();
							}
						}
					}
					if (libraryOpen)
					{
						if (libraryLoading)
						{
							__builder.AddMarkupContent(856, "<p class=\"t-small t-ink-3\">Loading your library…</p>");
						}
						else if (library == null)
						{
							__builder.AddMarkupContent(857, "<p class=\"t-small t-danger\">Could not load the library.</p>");
						}
						else
						{
							__builder.OpenElement(858, "input");
							__builder.AddAttribute(859, "class", "field__input");
							__builder.AddAttribute(860, "type", "search");
							__builder.AddAttribute(861, "placeholder", "Filter by name or aspect");
							__builder.AddAttribute(862, "value", BindConverter.FormatValue(librarySearch));
							__builder.AddAttribute(863, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
							{
								librarySearch = __value;
							}, librarySearch));
							__builder.SetUpdatesAttributeName("value");
							__builder.CloseElement();
							foreach (IGrouping<string, EndeavorLibraryCardDto> libraryGroup in LibraryGroups)
							{
								__builder.OpenElement(864, "h3");
								__builder.AddAttribute(865, "class", "cyc__sub t-label");
								__builder.AddContent(866, libraryGroup.Key);
								__builder.AddContent(867, " ");
								__builder.OpenElement(868, "span");
								__builder.AddAttribute(869, "class", "t-ink-3");
								__builder.AddContent(870, libraryGroup.Count());
								__builder.CloseElement();
								__builder.CloseElement();
								__builder.AddMarkupContent(871, "\n            ");
								__builder.OpenElement(872, "div");
								__builder.AddAttribute(873, "class", "lib");
								foreach (EndeavorLibraryCardDto item9 in libraryGroup)
								{
									EndeavorLibraryCardDto card2 = item9;
									__builder.OpenElement(874, "span");
									__builder.AddAttribute(875, "class", "lib__card " + AspectClass(item9.Aspect) + " " + ((item9.Source == "bonus") ? "is-bonus" : "") + " " + (item9.IsNew ? "is-new" : ""));
									__builder.AddAttribute(876, "title", (item9.Source == "bonus") ? (item9.Aspect + " — looted early") : item9.Aspect);
									__builder.AddAttribute(877, "data-peek");
									__builder.AddAttribute(878, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, card2.ImageUrl, card2.Name, wide: false)));
									__builder.AddAttribute(879, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
									{
										_peek.Clear();
									}));
									__builder.AddAttribute(880, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(card2.ImageUrl, card2.Name, wide: false, e.PointerType)));
									__builder.AddAttribute(881, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
									{
										_peek.EndPress();
									}));
									__builder.AddAttribute(882, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
									{
										_peek.EndPress();
									}));
									__builder.AddContent(883, item9.Name);
									if (item9.IsNew)
									{
										__builder.AddMarkupContent(884, "<span class=\"lib__new\">New</span>");
									}
									__builder.CloseElement();
								}
								__builder.CloseElement();
							}
						}
					}
				}
				if (state.Milestones.Any())
				{
					__builder.AddContent(885, SectionHead("milestones", "Milestones", $"{state.Milestones.Count((EndeavorMilestoneDto m) => m.Achieved)} of {state.Milestones.Count}"));
					if (IsOpen("milestones"))
					{
						__builder.OpenElement(886, "ul");
						__builder.AddAttribute(887, "class", "chal chal--flat");
						foreach (EndeavorMilestoneDto milestone in state.Milestones)
						{
							__builder.OpenElement(888, "li");
							__builder.OpenElement(889, "div");
							__builder.AddAttribute(890, "class", "chal__row " + (milestone.Achieved ? "is-beaten" : ""));
							__builder.AddAttribute(891, "style", "cursor:default");
							__builder.OpenElement(892, "span");
							__builder.AddAttribute(893, "class", "chal__mark");
							__builder.AddAttribute(894, "aria-hidden", "true");
							if (milestone.Achieved)
							{
								__builder.OpenComponent<Glyph>(895);
								__builder.AddComponentParameter(896, "Name", "check");
								__builder.AddComponentParameter(897, "Size", RuntimeHelpers.TypeCheck(15));
								__builder.CloseComponent();
							}
							__builder.CloseElement();
							__builder.AddMarkupContent(898, "\n              ");
							__builder.OpenElement(899, "span");
							__builder.AddAttribute(900, "class", "chal__body");
							__builder.OpenElement(901, "span");
							__builder.AddAttribute(902, "class", "chal__name");
							__builder.AddContent(903, milestone.Title);
							__builder.CloseElement();
							__builder.AddMarkupContent(904, "\n                ");
							__builder.OpenElement(905, "span");
							__builder.AddAttribute(906, "class", "t-tiny t-ink-3");
							__builder.AddContent(907, milestone.Description);
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
				}
				if (state.ShopOffers.Count > 0 || !state.IsClassic)
				{
					__builder.AddContent(908, SectionHead("shop", "Helicarrier requisitions", $"{state.RequisitionPoints} RP available"));
					if (IsOpen("shop"))
					{
						__builder.OpenElement(909, "p");
						__builder.AddAttribute(910, "class", "t-small t-ink-3");
						if (state.IsClassic)
						{
							__builder.AddMarkupContent(911, "Requisition Points are earned every mission, win or lose. Spend them on single cards\n              from ");
							__builder.AddContent(912, state.ShopCycleName ?? "the next cycle");
							__builder.AddMarkupContent(913, "; stock rotates after each mission. The whole\n              cycle unlocks free for your campaign when you beat one of its villains.");
						}
						else
						{
							__builder.AddContent(914, "Requisition Points are earned every mission, win or lose.");
						}
						__builder.CloseElement();
						if (!state.IsClassic)
						{
							__builder.AddMarkupContent(915, "<h3 class=\"cyc__sub t-label\">Supply crate</h3>\n          ");
							__builder.OpenElement(916, "p");
							__builder.AddAttribute(917, "class", "t-small t-ink-3");
							__builder.AddContent(918, state.CrateSize);
							__builder.AddMarkupContent(919, " random cards you don't own from your open pools.\n");
							if (state.OpenPoolCardsLeft < state.CrateSize)
							{
								__builder.AddContent(920, "Your open pools have ");
								__builder.AddContent(921, state.OpenPoolCardsLeft);
								__builder.AddContent(922, " cards left, too few for a crate.");
							}
							__builder.CloseElement();
							__builder.AddMarkupContent(923, "\n          ");
							__builder.OpenElement(924, "p");
							__builder.AddAttribute(925, "class", "t-small");
							__builder.OpenComponent<Button>(926);
							__builder.AddComponentParameter(927, "Size", "sm");
							__builder.AddComponentParameter(928, "Disabled", RuntimeHelpers.TypeCheck(isBusy || state.OpenPoolCardsLeft < state.CrateSize || state.RequisitionPoints < state.CrateCost));
							__builder.AddComponentParameter(929, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)BuyCrate)));
							__builder.AddAttribute(930, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
							{
								renderTreeBuilder.AddContent(931, "Buy a crate for ");
								renderTreeBuilder.AddContent(932, state.CrateCost);
								renderTreeBuilder.AddContent(933, " RP");
							}));
							__builder.CloseComponent();
							__builder.CloseElement();
							if (crateCards.Count > 0)
							{
								__builder.AddMarkupContent(934, "<p class=\"t-small\">In your crate:</p>\n            ");
								__builder.OpenElement(935, "div");
								__builder.AddAttribute(936, "class", "lib");
								foreach (EndeavorCardDto crateCard in crateCards)
								{
									EndeavorCardDto card3 = crateCard;
									__builder.OpenElement(937, "span");
									__builder.AddAttribute(938, "class", "lib__card " + AspectClass(card3.Aspect) + " is-new");
									__builder.AddAttribute(939, "title", card3.Aspect);
									__builder.AddAttribute(940, "data-peek");
									__builder.AddAttribute(941, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, card3.ImageUrl, card3.Name, wide: false)));
									__builder.AddAttribute(942, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
									{
										_peek.Clear();
									}));
									__builder.AddAttribute(943, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(card3.ImageUrl, card3.Name, wide: false, e.PointerType)));
									__builder.AddAttribute(944, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
									{
										_peek.EndPress();
									}));
									__builder.AddAttribute(945, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
									{
										_peek.EndPress();
									}));
									__builder.AddContent(946, card3.Name);
									__builder.CloseElement();
								}
								__builder.CloseElement();
							}
							__builder.AddMarkupContent(947, "<h3 class=\"cyc__sub t-label\">Buy a specific card</h3>");
							List<EndeavorPoolDto> list4 = state.Pools.Where((EndeavorPoolDto p) => p.Open && p.Owned < p.Total).ToList();
							if (list4.Count == 0)
							{
								__builder.AddMarkupContent(948, "<p class=\"t-small t-ink-3\">You own every card in your open pools.</p>");
							}
							else
							{
								__builder.OpenElement(949, "p");
								__builder.AddAttribute(950, "class", "t-small t-ink-3");
								__builder.AddContent(951, "Any card in an open pool, ");
								__builder.AddContent(952, state.DirectBuyCost);
								__builder.AddContent(953, " RP each. Pick a pool:");
								__builder.CloseElement();
								__builder.AddMarkupContent(954, "\n            ");
								__builder.OpenElement(955, "div");
								__builder.AddAttribute(956, "class", "shop-pools");
								foreach (EndeavorPoolDto item10 in list4)
								{
									EndeavorPoolDto pl2 = item10;
									__builder.OpenComponent<Button>(957);
									__builder.AddComponentParameter(958, "Size", "sm");
									__builder.AddComponentParameter(959, "Weight", RuntimeHelpers.TypeCheck((shopPoolId == pl2.Id) ? "primary" : "quiet"));
									__builder.AddComponentParameter(960, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => PickShopPool(pl2.Id))));
									__builder.AddAttribute(961, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
									{
										renderTreeBuilder.AddContent(962, pl2.Name);
										renderTreeBuilder.AddContent(963, " (");
										renderTreeBuilder.AddContent(964, pl2.Total - pl2.Owned);
										renderTreeBuilder.AddMarkupContent(965, " left)\n                ");
									}));
									__builder.CloseComponent();
								}
								__builder.CloseElement();
								if (shopPoolId != null && list4.Any((EndeavorPoolDto p) => p.Id == shopPoolId))
								{
									if (library == null)
									{
										__builder.OpenElement(966, "p");
										__builder.AddAttribute(967, "class", "t-small t-ink-3");
										__builder.AddContent(968, libraryLoading ? "Loading cards…" : "Could not load the cards.");
										__builder.CloseElement();
									}
									else
									{
										__builder.OpenElement(969, "ul");
										__builder.AddAttribute(970, "class", "chal chal--flat");
										foreach (EndeavorLibraryCardDto item11 in from endeavorLibraryCardDto in library.Cards
											where endeavorLibraryCardDto.Pack == shopPoolId && !endeavorLibraryCardDto.Unlocked
											orderby endeavorLibraryCardDto.Aspect, endeavorLibraryCardDto.Name
											select endeavorLibraryCardDto)
										{
											EndeavorLibraryCardDto card4 = item11;
											__builder.OpenElement(971, "li");
											__builder.OpenElement(972, "div");
											__builder.AddAttribute(973, "class", "chal__row");
											__builder.AddAttribute(974, "style", "cursor:default");
											__builder.AddMarkupContent(975, "<span class=\"chal__mark\"></span>\n                      ");
											__builder.OpenElement(976, "span");
											__builder.AddAttribute(977, "class", "chal__body");
											__builder.OpenElement(978, "span");
											__builder.AddAttribute(979, "class", "chal__name");
											__builder.AddAttribute(980, "data-peek");
											__builder.AddAttribute(981, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, card4.ImageUrl, card4.Name, wide: false)));
											__builder.AddAttribute(982, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
											{
												_peek.Clear();
											}));
											__builder.AddAttribute(983, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(card4.ImageUrl, card4.Name, wide: false, e.PointerType)));
											__builder.AddAttribute(984, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
											{
												_peek.EndPress();
											}));
											__builder.AddAttribute(985, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
											{
												_peek.EndPress();
											}));
											__builder.AddContent(986, card4.Name);
											__builder.CloseElement();
											__builder.AddMarkupContent(987, "\n                        ");
											__builder.OpenElement(988, "span");
											__builder.AddAttribute(989, "class", "lib__asp " + AspectClass(card4.Aspect));
											__builder.AddContent(990, card4.Aspect);
											__builder.CloseElement();
											__builder.CloseElement();
											__builder.AddMarkupContent(991, "\n                      ");
											__builder.OpenComponent<Button>(992);
											__builder.AddComponentParameter(993, "Size", "sm");
											__builder.AddComponentParameter(994, "Disabled", RuntimeHelpers.TypeCheck(isBusy || !card4.Buyable || state.RequisitionPoints < state.DirectBuyCost));
											__builder.AddComponentParameter(995, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => BuyDirect(card4.Id))));
											__builder.AddAttribute(996, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
											{
												renderTreeBuilder.AddContent(997, state.DirectBuyCost);
												renderTreeBuilder.AddContent(998, " RP");
											}));
											__builder.CloseComponent();
											__builder.CloseElement();
											__builder.CloseElement();
										}
										__builder.CloseElement();
									}
								}
							}
							if (state.ShopOffers.Count > 0)
							{
								__builder.AddMarkupContent(999, "<h3 class=\"cyc__sub t-label\">Featured cards</h3>\n            ");
								__builder.OpenElement(1000, "p");
								__builder.AddAttribute(1001, "class", "t-small t-ink-3");
								__builder.AddMarkupContent(1002, "\n              From ");
								__builder.AddContent(1003, state.ShopCycleName ?? "your open pools");
								__builder.AddMarkupContent(1004, ", cheaper than buying a specific card.\n              The stock changes after each mission.\n            ");
								__builder.CloseElement();
							}
						}
						__builder.OpenElement(1005, "ul");
						__builder.AddAttribute(1006, "class", "chal chal--flat");
						foreach (EndeavorCardDto shopOffer in state.ShopOffers)
						{
							EndeavorCardDto o = shopOffer;
							__builder.OpenElement(1007, "li");
							__builder.OpenElement(1008, "div");
							__builder.AddAttribute(1009, "class", "chal__row");
							__builder.AddAttribute(1010, "style", "cursor:default");
							__builder.AddMarkupContent(1011, "<span class=\"chal__mark\"></span>\n              ");
							__builder.OpenElement(1012, "span");
							__builder.AddAttribute(1013, "class", "chal__body");
							__builder.OpenElement(1014, "span");
							__builder.AddAttribute(1015, "class", "chal__name");
							__builder.AddAttribute(1016, "data-peek");
							__builder.AddAttribute(1017, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, o.ImageUrl, o.Name, wide: false)));
							__builder.AddAttribute(1018, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								_peek.Clear();
							}));
							__builder.AddAttribute(1019, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(o.ImageUrl, o.Name, wide: false, e.PointerType)));
							__builder.AddAttribute(1020, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							__builder.AddAttribute(1021, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							__builder.AddContent(1022, o.Name);
							__builder.CloseElement();
							__builder.AddMarkupContent(1023, "\n                ");
							__builder.OpenElement(1024, "span");
							__builder.AddAttribute(1025, "class", "lib__asp " + AspectClass(o.Aspect));
							__builder.AddContent(1026, o.Aspect);
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.AddMarkupContent(1027, "\n              ");
							__builder.OpenComponent<Button>(1028);
							__builder.AddComponentParameter(1029, "Size", "sm");
							__builder.AddComponentParameter(1030, "Disabled", RuntimeHelpers.TypeCheck(isBusy || state.RequisitionPoints < state.ShopCardCost));
							__builder.AddComponentParameter(1031, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => BuyCard(o.Id))));
							__builder.AddAttribute(1032, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
							{
								renderTreeBuilder.AddContent(1033, state.ShopCardCost);
								renderTreeBuilder.AddContent(1034, " RP");
							}));
							__builder.CloseComponent();
							__builder.CloseElement();
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
				}
				__builder.AddMarkupContent(1035, "<h2 class=\"cyc__sub t-label t-label--lg\">Start over</h2>");
				if (!resetArmed)
				{
					__builder.OpenElement(1036, "p");
					__builder.AddAttribute(1037, "class", "t-small t-ink-3");
					__builder.AddMarkupContent(1038, "\n          Retire this campaign and begin a new one with a different starting hero.\n          ");
					__builder.OpenComponent<Button>(1039);
					__builder.AddComponentParameter(1040, "Weight", "quiet");
					__builder.AddComponentParameter(1041, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						resetArmed = true;
					})));
					__builder.AddAttribute(1042, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(1043, "Retire campaign");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(1044, "p");
					__builder.AddAttribute(1045, "class", "t-small");
					__builder.AddMarkupContent(1046, "\n          This deletes your campaign: ");
					__builder.AddContent(1047, state.LibraryCardCount);
					__builder.AddMarkupContent(1048, " unlocked cards, every hero\n          you have recruited, and your ");
					__builder.AddContent(1049, state.Wins);
					__builder.AddMarkupContent(1050, "–");
					__builder.AddContent(1051, state.Losses);
					__builder.AddMarkupContent(1052, " record in this mode.\n          Your account level, game history and replays are untouched. This cannot be undone.\n        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(1053, "\n        ");
					__builder.OpenElement(1054, "p");
					__builder.AddAttribute(1055, "class", "t-small");
					__builder.OpenComponent<Button>(1056);
					__builder.AddComponentParameter(1057, "Weight", "primary");
					__builder.AddComponentParameter(1058, "Disabled", RuntimeHelpers.TypeCheck(isBusy));
					__builder.AddComponentParameter(1059, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ResetCampaign)));
					__builder.AddAttribute(1060, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(1061, "Delete and start over");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(1062, "\n          ");
					__builder.OpenComponent<Button>(1063);
					__builder.AddComponentParameter(1064, "Weight", "quiet");
					__builder.AddComponentParameter(1065, "Disabled", RuntimeHelpers.TypeCheck(isBusy));
					__builder.AddComponentParameter(1066, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						resetArmed = false;
					})));
					__builder.AddAttribute(1067, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(1068, "Keep it");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				if (state.BonusCards.Any())
				{
					__builder.AddContent(1069, SectionHead("bonus", "Bonus cards", $"{state.BonusCards.Count}"));
					if (IsOpen("bonus"))
					{
						__builder.OpenElement(1070, "div");
						__builder.AddAttribute(1071, "class", "lib");
						foreach (EndeavorCardDto c2 in state.BonusCards)
						{
							__builder.OpenElement(1072, "span");
							__builder.AddAttribute(1073, "class", "lib__card " + AspectClass(c2.Aspect) + " is-bonus " + (c2.IsNew ? "is-new" : ""));
							__builder.AddAttribute(1074, "title", c2.Aspect);
							__builder.AddAttribute(1075, "data-peek");
							__builder.AddAttribute(1076, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, c2.ImageUrl, c2.Name, wide: false)));
							__builder.AddAttribute(1077, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								_peek.Clear();
							}));
							__builder.AddAttribute(1078, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(c2.ImageUrl, c2.Name, wide: false, e.PointerType)));
							__builder.AddAttribute(1079, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							__builder.AddAttribute(1080, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							__builder.AddContent(1081, c2.Name);
							if (c2.IsNew)
							{
								__builder.AddMarkupContent(1082, "<span class=\"lib__new\">New</span>");
							}
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
				}
				if (!string.IsNullOrEmpty(shopError))
				{
					__builder.OpenElement(1083, "p");
					__builder.AddAttribute(1084, "class", "t-small t-danger");
					__builder.AddContent(1085, shopError);
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(1086, "div");
			__builder.AddAttribute(1087, "class", "endv-page");
			__builder.OpenElement(1088, "div");
			__builder.AddAttribute(1089, "class", "endv-content");
			__builder.OpenElement(1090, "header");
			__builder.AddAttribute(1091, "class", "endv-header");
			__builder.OpenElement(1092, "button");
			__builder.AddAttribute(1093, "class", "endv-back");
			__builder.AddAttribute(1094, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				Navigation.NavigateTo("/");
			}));
			__builder.AddContent(1095, "← Challenges");
			__builder.CloseElement();
			__builder.AddMarkupContent(1096, "\n            ");
			__builder.AddMarkupContent(1097, "<span class=\"endv-brand\">MARVEL CHAMPIONS</span>\n            ");
			__builder.AddMarkupContent(1098, "<h1>Endeavor</h1>\n            ");
			__builder.AddMarkupContent(1099, "<p class=\"endv-subtitle\">An account-bound campaign: win missions to unlock villains, tougher scenarios, and new heroes. Inspired by the community Endeavor variant.</p>");
			__builder.CloseElement();
			if (!loaded)
			{
				__builder.AddMarkupContent(1100, "<div class=\"endv-loading\">Loading your campaign&hellip;</div>");
			}
			else if (!isAuthenticated)
			{
				__builder.AddMarkupContent(1101, "<section class=\"endv-panel endv-pitch\"><h2>Your progress, saved to your account</h2>\n                <p>\n                    Endeavor is the one mode that needs an account — your unlocked villains,\n                    difficulty bands, and recruited heroes persist between sessions.\n                    Everything else on the site stays open as always; Endeavor is a parallel\n                    way to climb.\n                </p>\n                <a class=\"endv-btn endv-btn-primary\" href=\"/login?ReturnUrl=/endeavor\">Sign in to start</a></section>");
			}
			else if (state == null)
			{
				__builder.OpenElement(1102, "div");
				__builder.AddAttribute(1103, "class", "endv-loading endv-error");
				__builder.AddContent(1104, loadError ?? "Could not load Endeavor state.");
				__builder.CloseElement();
			}
			else if (!state.HasProfile)
			{
				__builder.OpenElement(1105, "section");
				__builder.AddAttribute(1106, "class", "endv-panel");
				__builder.AddMarkupContent(1107, "<h2>Recruit your starting hero</h2>\n                ");
				__builder.AddMarkupContent(1108, "<p class=\"endv-muted\">\n                    You begin with three villains, the easiest mission pool, and one hero.\n                    Every win unlocks a new villain. Frontier wins raise your clearance level.\n                    Every third win recruits a new hero.\n                </p>\n                ");
				__builder.OpenElement(1109, "div");
				__builder.AddAttribute(1110, "class", "endv-starter-grid");
				IEnumerable<EndeavorHeroDto> enumerable3;
				if (state.StarterHeroOptions.Count <= 0)
				{
					enumerable3 = state.StarterHeroChoices.Select((string name) => new EndeavorHeroDto
					{
						Name = name
					});
				}
				else
				{
					IEnumerable<EndeavorHeroDto> starterHeroOptions = state.StarterHeroOptions;
					enumerable3 = starterHeroOptions;
				}
				foreach (EndeavorHeroDto hero6 in enumerable3)
				{
					__builder.OpenElement(1111, "button");
					__builder.AddAttribute(1112, "class", "endv-starter " + ((selectedStarter == hero6.Name) ? "selected" : ""));
					__builder.AddAttribute(1113, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						selectedStarter = hero6.Name;
					}));
					if (!string.IsNullOrEmpty(hero6.ImageUrl))
					{
						__builder.OpenElement(1114, "img");
						__builder.AddAttribute(1115, "class", "endv-starter-art");
						__builder.AddAttribute(1116, "src", hero6.ImageUrl);
						__builder.AddAttribute(1117, "alt", hero6.Name);
						__builder.AddAttribute(1118, "loading", "lazy");
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(1119, "span");
						__builder.AddAttribute(1120, "class", "endv-starter-initial");
						__builder.AddContent(1121, hero6.Name[0]);
						__builder.CloseElement();
					}
					__builder.OpenElement(1122, "span");
					__builder.AddAttribute(1123, "class", "endv-starter-name");
					__builder.AddContent(1124, hero6.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(1125, "\n                ");
				__builder.AddMarkupContent(1126, "<h3 class=\"endv-sub-head\">Placement</h3>\n                ");
				__builder.AddMarkupContent(1127, "<p class=\"endv-muted endv-small\" style=\"margin: 0 0 0.6rem;\">\n                    Where should your campaign start? Your call — the climb is the same either way.\n                </p>\n                ");
				__builder.OpenElement(1128, "div");
				__builder.AddAttribute(1129, "class", "endv-placement-row");
				__builder.OpenElement(1130, "button");
				__builder.AddAttribute(1131, "class", "endv-placement " + ((startingBand == 0) ? "selected" : ""));
				__builder.AddAttribute(1132, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					startingBand = 0;
				}));
				__builder.AddMarkupContent(1133, "<strong>Rookie</strong>\n                        ");
				__builder.AddMarkupContent(1134, "<span>Clearance 1 — new to the game or the app</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(1135, "\n                    ");
				__builder.OpenElement(1136, "button");
				__builder.AddAttribute(1137, "class", "endv-placement " + ((startingBand == 1) ? "selected" : ""));
				__builder.AddAttribute(1138, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					startingBand = 1;
				}));
				__builder.AddMarkupContent(1139, "<strong>Agent</strong>\n                        ");
				__builder.AddMarkupContent(1140, "<span>Clearance 2 — comfortable with the rules</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(1141, "\n                    ");
				__builder.OpenElement(1142, "button");
				__builder.AddAttribute(1143, "class", "endv-placement " + ((startingBand == 2) ? "selected" : ""));
				__builder.AddAttribute(1144, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					startingBand = 2;
				}));
				__builder.AddMarkupContent(1145, "<strong>Veteran</strong>\n                        ");
				__builder.AddMarkupContent(1146, "<span>Clearance 3 — bring on the hard pool</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1147, "\n                ");
				__builder.AddMarkupContent(1148, "<h3 class=\"endv-sub-head\">Custom heroes</h3>\n                ");
				__builder.AddMarkupContent(1149, "<p class=\"endv-muted endv-small\" style=\"margin: 0 0 0.6rem;\">\n                    Custom heroes are made by the community, not by FFG. Include them and you can recruit\n                    them in this campaign after the official heroes. Missions with a custom hero still count\n                    for your campaign, but they're left out of the community win rates and tier lists. This\n                    is set for the whole campaign.\n                </p>\n                ");
				__builder.OpenElement(1150, "div");
				__builder.AddAttribute(1151, "class", "endv-placement-row");
				__builder.OpenElement(1152, "button");
				__builder.AddAttribute(1153, "class", "endv-placement " + ((!allowCustomHeroes) ? "selected" : ""));
				__builder.AddAttribute(1154, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					allowCustomHeroes = false;
				}));
				__builder.AddMarkupContent(1155, "<strong>Official heroes only</strong>");
				__builder.CloseElement();
				__builder.AddMarkupContent(1156, "\n                    ");
				__builder.OpenElement(1157, "button");
				__builder.AddAttribute(1158, "class", "endv-placement " + (allowCustomHeroes ? "selected" : ""));
				__builder.AddAttribute(1159, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					allowCustomHeroes = true;
				}));
				__builder.AddMarkupContent(1160, "<strong>Include custom heroes</strong>");
				__builder.CloseElement();
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(actionError))
				{
					__builder.OpenElement(1161, "div");
					__builder.AddAttribute(1162, "class", "endv-inline-error");
					__builder.AddContent(1163, actionError);
					__builder.CloseElement();
				}
				__builder.OpenElement(1164, "button");
				__builder.AddAttribute(1165, "class", "endv-btn endv-btn-primary");
				__builder.AddAttribute(1166, "disabled", selectedStarter == null || isBusy);
				__builder.AddAttribute(1167, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)CreateProfile));
				__builder.AddContent(1168, isBusy ? "Starting..." : "Begin the campaign");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(1169, "section");
				__builder.AddAttribute(1170, "class", "endv-stats");
				__builder.OpenElement(1171, "div");
				__builder.AddAttribute(1172, "class", "endv-stat");
				__builder.AddMarkupContent(1173, "<span class=\"endv-stat-label\">Record</span>\n                    ");
				__builder.OpenElement(1174, "span");
				__builder.AddAttribute(1175, "class", "endv-stat-value");
				__builder.AddContent(1176, state.Wins);
				__builder.AddMarkupContent(1177, "<span class=\"endv-dim\">W</span> ");
				__builder.AddContent(1178, state.Losses);
				__builder.AddMarkupContent(1179, "<span class=\"endv-dim\">L</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1180, "\n                ");
				__builder.OpenElement(1181, "div");
				__builder.AddAttribute(1182, "class", "endv-stat");
				__builder.AddMarkupContent(1183, "<span class=\"endv-stat-label\">Clearance Level</span>\n                    ");
				__builder.OpenElement(1184, "span");
				__builder.AddAttribute(1185, "class", "endv-stat-value");
				__builder.AddContent(1186, state.MaxBand + 1);
				__builder.OpenElement(1187, "span");
				__builder.AddAttribute(1188, "class", "endv-dim");
				__builder.AddContent(1189, "/");
				__builder.AddContent(1190, 10);
				__builder.CloseElement();
				__builder.CloseElement();
				if (!state.AtMaxBand)
				{
					__builder.OpenElement(1191, "span");
					__builder.AddAttribute(1192, "class", "endv-stat-sub");
					__builder.AddContent(1193, state.WinsAtMaxBand);
					__builder.AddContent(1194, "/");
					__builder.AddContent(1195, state.WinsForNextBand);
					__builder.AddContent(1196, " frontier wins to level ");
					__builder.AddContent(1197, state.MaxBand + 2);
					__builder.AddContent(1198, (state.MaxBand + 1 == 5) ? " (Expert tiers)" : "");
					__builder.CloseElement();
				}
				else
				{
					__builder.AddMarkupContent(1199, "<span class=\"endv-stat-sub\">Maximum clearance reached</span>");
				}
				if (state.MaxBand >= 5)
				{
					__builder.AddMarkupContent(1200, "<span class=\"endv-stat-sub\">Expert tier — Expert-set missions unlocked</span>");
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(1201, "\n                ");
				__builder.OpenElement(1202, "div");
				__builder.AddAttribute(1203, "class", "endv-stat");
				__builder.AddMarkupContent(1204, "<span class=\"endv-stat-label\">Mission Pool</span>\n                    ");
				__builder.OpenElement(1205, "span");
				__builder.AddAttribute(1206, "class", "endv-stat-value");
				__builder.AddContent(1207, state.ScenarioPoolSize);
				__builder.OpenElement(1208, "span");
				__builder.AddAttribute(1209, "class", "endv-dim");
				__builder.AddContent(1210, "/");
				__builder.AddContent(1211, state.ScenarioPoolTotal);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1212, "\n                    ");
				__builder.AddMarkupContent(1213, "<span class=\"endv-stat-sub\">scenarios unlocked</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(1214, "\n                ");
				__builder.OpenElement(1215, "div");
				__builder.AddAttribute(1216, "class", "endv-stat");
				__builder.AddMarkupContent(1217, "<span class=\"endv-stat-label\">Card Library</span>\n                    ");
				__builder.OpenElement(1218, "span");
				__builder.AddAttribute(1219, "class", "endv-stat-value");
				__builder.AddContent(1220, state.LibraryCardCount);
				__builder.OpenElement(1221, "span");
				__builder.AddAttribute(1222, "class", "endv-dim");
				__builder.AddContent(1223, "/");
				__builder.AddContent(1224, state.LibraryCardTotal);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1225, "\n                    ");
				__builder.OpenElement(1226, "span");
				__builder.AddAttribute(1227, "class", "endv-stat-sub");
				__builder.AddContent(1228, "through ");
				__builder.AddContent(1229, state.MaxCycleName);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1230, "\n                ");
				__builder.OpenElement(1231, "div");
				__builder.AddAttribute(1232, "class", "endv-stat");
				__builder.AddMarkupContent(1233, "<span class=\"endv-stat-label\">Requisition</span>\n                    ");
				__builder.OpenElement(1234, "span");
				__builder.AddAttribute(1235, "class", "endv-stat-value");
				__builder.AddContent(1236, state.RequisitionPoints);
				__builder.AddMarkupContent(1237, "<span class=\"endv-dim\"> RP</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(1238, "\n                    ");
				__builder.AddMarkupContent(1239, "<span class=\"endv-stat-sub\">spend in the Helicarrier shop</span>");
				__builder.CloseElement();
				if (progression != null)
				{
					__builder.OpenElement(1240, "div");
					__builder.AddAttribute(1241, "class", "endv-stat");
					__builder.AddMarkupContent(1242, "<span class=\"endv-stat-label\">Agent Level</span>\n                        ");
					__builder.OpenElement(1243, "span");
					__builder.AddAttribute(1244, "class", "endv-stat-value");
					__builder.AddContent(1245, progression.Level);
					__builder.CloseElement();
					if (progression.XPForNextLevel > 0)
					{
						__builder.OpenElement(1246, "div");
						__builder.AddAttribute(1247, "class", "endv-xp-bar");
						__builder.AddAttribute(1248, "title", progression.CurrentXP + " / " + progression.XPForNextLevel + " XP");
						__builder.OpenElement(1249, "div");
						__builder.AddAttribute(1250, "class", "endv-xp-fill");
						__builder.AddAttribute(1251, "style", "width:" + Math.Min(100, progression.CurrentXP * 100 / Math.Max(1, progression.XPForNextLevel)) + "%");
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (state.AllowsCustomHeroes)
				{
					__builder.AddMarkupContent(1252, "<p class=\"endv-muted endv-small\">\n                    Custom heroes are on for this campaign. Missions with one are left out of the community\n                    win rates and tier lists.\n                </p>");
				}
				if (state.PendingRecruitments > 0 && state.RecruitChoices.Count > 0)
				{
					__builder.OpenElement(1253, "section");
					__builder.AddAttribute(1254, "class", "endv-panel endv-recruit");
					__builder.OpenElement(1255, "div");
					__builder.AddAttribute(1256, "class", "endv-panel-head");
					__builder.AddMarkupContent(1257, "<h2>&#11088; New Recruit Available</h2>");
					if (state.PendingRecruitments > 1)
					{
						__builder.OpenElement(1258, "span");
						__builder.AddAttribute(1259, "class", "endv-count");
						__builder.AddContent(1260, state.PendingRecruitments);
						__builder.AddContent(1261, " tokens");
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(1262, "\n                    ");
					__builder.AddMarkupContent(1263, "<p class=\"endv-muted\">Choose a hero to join your campaign:</p>\n                    ");
					__builder.OpenElement(1264, "div");
					__builder.AddAttribute(1265, "class", "endv-starter-grid");
					IEnumerable<EndeavorHeroDto> enumerable4;
					if (state.RecruitChoiceOptions.Count <= 0)
					{
						enumerable4 = state.RecruitChoices.Select((string name) => new EndeavorHeroDto
						{
							Name = name
						});
					}
					else
					{
						IEnumerable<EndeavorHeroDto> starterHeroOptions = state.RecruitChoiceOptions;
						enumerable4 = starterHeroOptions;
					}
					foreach (EndeavorHeroDto hero7 in enumerable4)
					{
						__builder.OpenElement(1266, "button");
						__builder.AddAttribute(1267, "class", "endv-starter");
						__builder.AddAttribute(1268, "disabled", isBusy);
						__builder.AddAttribute(1269, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Recruit(hero7.Name)));
						if (!string.IsNullOrEmpty(hero7.ImageUrl))
						{
							__builder.OpenElement(1270, "img");
							__builder.AddAttribute(1271, "class", "endv-starter-art");
							__builder.AddAttribute(1272, "src", hero7.ImageUrl);
							__builder.AddAttribute(1273, "alt", hero7.Name);
							__builder.AddAttribute(1274, "loading", "lazy");
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(1275, "span");
							__builder.AddAttribute(1276, "class", "endv-starter-initial");
							__builder.AddContent(1277, hero7.Name[0]);
							__builder.CloseElement();
						}
						__builder.OpenElement(1278, "span");
						__builder.AddAttribute(1279, "class", "endv-starter-name");
						__builder.AddContent(1280, hero7.Name);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (state.LastDrops.Count > 0 || state.LastMilestones.Count > 0)
				{
					__builder.OpenElement(1281, "section");
					__builder.AddAttribute(1282, "class", "endv-panel endv-drops");
					__builder.AddMarkupContent(1283, "<div class=\"endv-panel-head\"><h2>&#127873; Latest Mission Rewards</h2></div>");
					if (state.LastMilestones.Count > 0)
					{
						__builder.OpenElement(1284, "div");
						__builder.AddAttribute(1285, "class", "endv-tags");
						__builder.AddAttribute(1286, "style", "margin-bottom: " + ((state.LastDrops.Count > 0) ? "0.5rem" : "0"));
						foreach (string lastMilestone in state.LastMilestones)
						{
							__builder.OpenElement(1287, "span");
							__builder.AddAttribute(1288, "class", "endv-milestone-chip");
							__builder.AddMarkupContent(1289, "&#127942; ");
							__builder.AddContent(1290, lastMilestone);
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					if (state.LastDrops.Count > 0)
					{
						__builder.OpenElement(1291, "div");
						__builder.AddAttribute(1292, "class", "endv-tags");
						foreach (EndeavorCardDto card5 in state.LastDrops)
						{
							__builder.OpenElement(1293, "span");
							__builder.AddAttribute(1294, "class", "endv-card-chip a-" + card5.Aspect.ToLowerInvariant());
							__builder.AddAttribute(1295, "data-peek");
							__builder.AddAttribute(1296, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, card5.ImageUrl, card5.Name, wide: false)));
							__builder.AddAttribute(1297, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								_peek.Clear();
							}));
							__builder.AddAttribute(1298, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(card5.ImageUrl, card5.Name, wide: false, e.PointerType)));
							__builder.AddAttribute(1299, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							__builder.AddAttribute(1300, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							__builder.AddContent(1301, card5.Name);
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.AddMarkupContent(1302, "\n                        ");
						__builder.OpenElement(1303, "p");
						__builder.AddAttribute(1304, "class", "endv-muted endv-small");
						__builder.AddContent(1305, "Looted from ");
						__builder.AddContent(1306, state.ShopCycleName ?? state.NextCycleName ?? "a future cycle");
						__builder.AddMarkupContent(1307, " — usable in your decks now, ahead of the full cycle unlock.");
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.OpenElement(1308, "section");
				__builder.AddAttribute(1309, "class", "endv-panel");
				__builder.OpenElement(1310, "div");
				__builder.AddAttribute(1311, "class", "endv-panel-head");
				__builder.AddMarkupContent(1312, "<h2>Mission Briefing</h2>\n                    ");
				__builder.OpenElement(1313, "div");
				__builder.AddAttribute(1314, "style", "display:flex;flex-wrap:wrap;gap:0.5rem;align-items:center;");
				__builder.OpenElement(1315, "select");
				__builder.AddAttribute(1316, "class", "endv-input");
				__builder.AddAttribute(1317, "style", "width:auto;max-width:100%;");
				__builder.AddAttribute(1318, "aria-label", "Villain");
				__builder.AddAttribute(1319, "disabled", isBusy);
				__builder.AddAttribute(1320, "value", BindConverter.FormatValue(rollVillainId));
				__builder.AddAttribute(1321, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
				{
					rollVillainId = __value;
					return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)RollVillainChanged);
				}, rollVillainId), rollVillainId));
				__builder.SetUpdatesAttributeName("value");
				__builder.OpenElement(1322, "option");
				__builder.AddAttribute(1323, "value");
				__builder.AddContent(1324, "Any villain");
				__builder.CloseElement();
				foreach (EndeavorVillainDto item12 in UnlockedVillainsByRelease)
				{
					__builder.OpenElement(1325, "option");
					__builder.AddAttribute(1326, "value", item12.Id);
					__builder.AddContent(1327, item12.Name);
					__builder.AddContent(1328, (item12.PlayableScenarios == 0) ? " (none yet)" : "");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(1329, "\n                        ");
				__builder.OpenElement(1330, "button");
				__builder.AddAttribute(1331, "class", "endv-btn");
				__builder.AddAttribute(1332, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)RollScenario));
				__builder.AddAttribute(1333, "disabled", isBusy || RollVillainHasNone);
				__builder.AddContent(1334, (briefing == null) ? "Request missions" : "New briefing");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				if (RollVillainHasNone)
				{
					__builder.OpenElement(1335, "p");
					__builder.AddAttribute(1336, "class", "endv-muted endv-small");
					__builder.AddAttribute(1337, "style", "margin: 0 0 0.75rem;");
					__builder.AddContent(1338, "No missions for ");
					__builder.AddContent(1339, RollVillain.Name);
					__builder.AddContent(1340, " at your clearance yet.");
					__builder.CloseElement();
				}
				else if (!string.IsNullOrEmpty(rollNotice))
				{
					__builder.OpenElement(1341, "p");
					__builder.AddAttribute(1342, "class", "endv-muted endv-small");
					__builder.AddAttribute(1343, "style", "margin: 0 0 0.75rem;");
					__builder.AddContent(1344, rollNotice);
					__builder.CloseElement();
				}
				if (briefing != null && rolled == null)
				{
					__builder.OpenElement(1345, "p");
					__builder.AddAttribute(1346, "class", "endv-muted endv-small");
					__builder.AddAttribute(1347, "style", "margin: 0 0 0.75rem;");
					__builder.AddMarkupContent(1348, "\n                        Choose your mission.\n");
					if (briefing.Options.Any((EndeavorScenarioDto endeavorScenarioDto) => endeavorScenarioDto.IsFrontier))
					{
						__builder.AddMarkupContent(1349, " Frontier missions (&#9650;) count toward your next Clearance level.");
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(1350, "\n                    ");
					__builder.OpenElement(1351, "div");
					__builder.AddAttribute(1352, "class", "endv-briefing");
					foreach (EndeavorScenarioDto opt2 in briefing.Options)
					{
						__builder.OpenElement(1353, "button");
						__builder.AddAttribute(1354, "class", "endv-option");
						__builder.AddAttribute(1355, "disabled", isBusy);
						__builder.AddAttribute(1356, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SelectMission(opt2)));
						__builder.OpenElement(1357, "div");
						__builder.AddAttribute(1358, "class", "endv-mission-top");
						__builder.OpenElement(1359, "span");
						__builder.AddAttribute(1360, "class", "endv-mission-name");
						__builder.AddContent(1361, opt2.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(1362, "\n                                    ");
						__builder.OpenElement(1363, "span");
						__builder.AddAttribute(1364, "class", "endv-rating r" + RatingClass(opt2.Rating));
						__builder.AddAttribute(1365, "title", "Curated difficulty rating");
						__builder.AddContent(1366, RatingLabel(opt2.Rating));
						__builder.AddContent(1367, opt2.IsExpert ? " · EXPERT" : "");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(1368, "\n                                ");
						__builder.OpenElement(1369, "div");
						__builder.AddAttribute(1370, "class", "endv-mission-villain");
						__builder.AddContent(1371, "vs ");
						__builder.AddContent(1372, opt2.VillainName);
						__builder.CloseElement();
						__builder.AddMarkupContent(1373, "\n                                ");
						__builder.OpenElement(1374, "div");
						__builder.AddAttribute(1375, "class", "endv-mission-mods");
						foreach (string item13 in OrderedModules(opt2))
						{
							__builder.OpenElement(1376, "span");
							__builder.AddAttribute(1377, "class", "endv-mod " + (opt2.RequiredModuleNames.Contains(item13) ? "endv-mod-req" : ""));
							__builder.AddAttribute(1378, "title", opt2.RequiredModuleNames.Contains(item13) ? "Required encounter set" : "Optional modular set");
							__builder.AddContent(1379, item13);
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.AddMarkupContent(1380, "\n                                ");
						__builder.OpenElement(1381, "div");
						__builder.AddAttribute(1382, "class", "endv-option-rewards");
						if (opt2.IsFrontier)
						{
							__builder.AddMarkupContent(1383, "<span class=\"endv-frontier\">&#9650; Counts toward Clearance</span>");
						}
						__builder.OpenElement(1384, "span");
						__builder.AddAttribute(1385, "class", "endv-reward");
						__builder.AddContent(1386, "+");
						__builder.AddContent(1387, opt2.RpReward);
						__builder.AddContent(1388, " RP");
						__builder.CloseElement();
						__builder.AddMarkupContent(1389, "\n                                    ");
						__builder.OpenElement(1390, "span");
						__builder.AddAttribute(1391, "class", "endv-reward");
						__builder.AddAttribute(1392, "title", "Your best clear of this scenario on the challenge ladder");
						__builder.AddContent(1393, LadderNote(opt2));
						__builder.CloseElement();
						if (opt2.DropCount > 0)
						{
							__builder.OpenElement(1394, "span");
							__builder.AddAttribute(1395, "class", "endv-reward");
							__builder.AddContent(1396, opt2.DropCount);
							__builder.AddContent(1397, " card drop");
							__builder.AddContent(1398, (opt2.DropCount == 1) ? "" : "s");
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(actionError))
					{
						__builder.OpenElement(1399, "div");
						__builder.AddAttribute(1400, "class", "endv-inline-error");
						__builder.AddContent(1401, actionError);
						__builder.CloseElement();
					}
				}
				else if (rolled != null)
				{
					__builder.OpenElement(1402, "div");
					__builder.AddAttribute(1403, "class", "endv-mission");
					__builder.OpenElement(1404, "div");
					__builder.AddAttribute(1405, "class", "endv-mission-top");
					__builder.OpenElement(1406, "span");
					__builder.AddAttribute(1407, "class", "endv-mission-name");
					__builder.AddContent(1408, rolled.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(1409, "\n                            ");
					__builder.OpenElement(1410, "span");
					__builder.AddAttribute(1411, "class", "endv-rating r" + RatingClass(rolled.Rating));
					__builder.AddAttribute(1412, "title", "Curated difficulty rating");
					__builder.AddContent(1413, RatingLabel(rolled.Rating));
					__builder.AddContent(1414, rolled.IsExpert ? " · EXPERT" : "");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(1415, "\n                        ");
					__builder.OpenElement(1416, "div");
					__builder.AddAttribute(1417, "class", "endv-mission-villain");
					__builder.AddContent(1418, "vs ");
					__builder.AddContent(1419, rolled.VillainName);
					__builder.CloseElement();
					__builder.AddMarkupContent(1420, "\n                        ");
					__builder.OpenElement(1421, "div");
					__builder.AddAttribute(1422, "class", "endv-option-rewards");
					if (rolled.IsFrontier)
					{
						__builder.AddMarkupContent(1423, "<span class=\"endv-frontier\">&#9650; Counts toward Clearance</span>");
					}
					__builder.OpenElement(1424, "span");
					__builder.AddAttribute(1425, "class", "endv-reward");
					__builder.AddContent(1426, "+");
					__builder.AddContent(1427, rolled.RpReward);
					__builder.AddContent(1428, " RP on a win");
					__builder.CloseElement();
					if (rolled.DropCount > 0)
					{
						__builder.OpenElement(1429, "span");
						__builder.AddAttribute(1430, "class", "endv-reward");
						__builder.AddContent(1431, rolled.DropCount);
						__builder.AddContent(1432, " card drop");
						__builder.AddContent(1433, (rolled.DropCount == 1) ? "" : "s");
						__builder.CloseElement();
					}
					__builder.OpenElement(1434, "button");
					__builder.AddAttribute(1435, "class", "endv-chip-change");
					__builder.AddAttribute(1436, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)BackToBriefing));
					__builder.AddContent(1437, "Back to briefing");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(1438, "\n                        ");
					__builder.OpenElement(1439, "div");
					__builder.AddAttribute(1440, "class", "endv-mission-mods");
					foreach (string item14 in OrderedModules(rolled))
					{
						__builder.OpenElement(1441, "span");
						__builder.AddAttribute(1442, "class", "endv-mod " + (rolled.RequiredModuleNames.Contains(item14) ? "endv-mod-req" : ""));
						__builder.AddAttribute(1443, "title", rolled.RequiredModuleNames.Contains(item14) ? "Required encounter set" : "Optional modular set");
						__builder.AddContent(1444, item14);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(1445, "\n\n                        ");
					__builder.OpenElement(1446, "div");
					__builder.AddAttribute(1447, "class", "endv-difficulty-row");
					__builder.OpenElement(1448, "label");
					__builder.AddMarkupContent(1449, "\n                                Standard set\n                                ");
					__builder.OpenElement(1450, "select");
					__builder.AddAttribute(1451, "value", BindConverter.FormatValue(chosenStandardTier));
					__builder.AddAttribute(1452, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((int __value) =>
					{
						chosenStandardTier = __value;
						return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)TierChanged);
					}, chosenStandardTier), chosenStandardTier));
					__builder.SetUpdatesAttributeName("value");
					__builder.OpenElement(1453, "option");
					__builder.AddAttribute(1454, "value", "1");
					__builder.AddContent(1455, "I");
					__builder.CloseElement();
					__builder.AddMarkupContent(1456, "\n                                    ");
					__builder.OpenElement(1457, "option");
					__builder.AddAttribute(1458, "value", "2");
					__builder.AddContent(1459, "II — harder");
					__builder.CloseElement();
					__builder.AddMarkupContent(1460, "\n                                    ");
					__builder.OpenElement(1461, "option");
					__builder.AddAttribute(1462, "value", "3");
					__builder.AddContent(1463, "III");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(1464, "\n                            ");
					__builder.OpenElement(1465, "label");
					__builder.AddMarkupContent(1466, "\n                                Expert set\n                                ");
					__builder.OpenElement(1467, "select");
					__builder.AddAttribute(1468, "disabled", rolled.IsExpert);
					__builder.AddAttribute(1469, "value", BindConverter.FormatValue(chosenExpertTier));
					__builder.AddAttribute(1470, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((int __value) =>
					{
						chosenExpertTier = __value;
						return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)TierChanged);
					}, chosenExpertTier), chosenExpertTier));
					__builder.SetUpdatesAttributeName("value");
					if (!rolled.IsExpert)
					{
						__builder.OpenElement(1471, "option");
						__builder.AddAttribute(1472, "value", "0");
						__builder.AddContent(1473, "None");
						__builder.CloseElement();
					}
					__builder.OpenElement(1474, "option");
					__builder.AddAttribute(1475, "value", "1");
					__builder.AddContent(1476, "Expert I");
					__builder.CloseElement();
					__builder.AddMarkupContent(1477, "\n                                    ");
					__builder.OpenElement(1478, "option");
					__builder.AddAttribute(1479, "value", "2");
					__builder.AddContent(1480, "Expert II");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					if (StepUpRp > 0)
					{
						__builder.OpenElement(1481, "span");
						__builder.AddAttribute(1482, "class", "endv-reward");
						__builder.AddContent(1483, "+");
						__builder.AddContent(1484, StepUpRp);
						__builder.AddContent(1485, " RP for the sets chosen");
						__builder.CloseElement();
					}
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(rolled.Notes))
					{
						__builder.OpenElement(1486, "div");
						__builder.AddAttribute(1487, "class", "endv-mission-notes");
						__builder.AddContent(1488, rolled.Notes);
						__builder.CloseElement();
					}
					__builder.OpenElement(1489, "div");
					__builder.AddAttribute(1490, "class", "endv-deck-row");
					DeckValidationResponse? deckValidationResponse2 = deckValidation;
					if (deckValidationResponse2 != null && deckValidationResponse2.IsValid)
					{
						__builder.OpenElement(1491, "div");
						__builder.AddAttribute(1492, "class", "endv-deck-chip");
						__builder.OpenElement(1493, "span");
						__builder.AddAttribute(1494, "class", "endv-deck-hero");
						__builder.AddContent(1495, deckValidation.HeroName);
						__builder.CloseElement();
						__builder.AddMarkupContent(1496, "\n                                    ");
						__builder.OpenElement(1497, "span");
						__builder.AddAttribute(1498, "class", "endv-deck-name");
						__builder.AddContent(1499, deckValidation.DeckName);
						__builder.CloseElement();
						__builder.AddMarkupContent(1500, "\n                                    ");
						__builder.OpenElement(1501, "button");
						__builder.AddAttribute(1502, "class", "endv-chip-change");
						__builder.AddAttribute(1503, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ClearDeck));
						__builder.AddContent(1504, "Change");
						__builder.CloseElement();
						__builder.CloseElement();
						if (!HeroLooksUnlocked(deckValidation.HeroName))
						{
							__builder.OpenElement(1505, "div");
							__builder.AddAttribute(1506, "class", "endv-inline-warn");
							__builder.AddContent(1507, deckValidation.HeroName);
							__builder.AddMarkupContent(1508, " may not be recruited to your campaign yet — the launch will be checked.\n                                    ");
							__builder.CloseElement();
						}
					}
					else
					{
						__builder.OpenElement(1509, "input");
						__builder.AddAttribute(1510, "class", "endv-input");
						__builder.AddAttribute(1511, "placeholder", "MarvelCDB or MC4DB deck ID or URL");
						__builder.AddAttribute(1512, "onkeyup", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)HandleDeckKeyUp));
						__builder.AddAttribute(1513, "value", BindConverter.FormatValue(deckInput));
						__builder.AddAttribute(1514, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
						{
							deckInput = __value;
						}, deckInput));
						__builder.SetUpdatesAttributeName("value");
						__builder.CloseElement();
						__builder.AddMarkupContent(1515, "\n                                ");
						__builder.OpenElement(1516, "button");
						__builder.AddAttribute(1517, "class", "endv-btn");
						__builder.AddAttribute(1518, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ValidateDeck));
						__builder.AddAttribute(1519, "disabled", isBusy);
						__builder.AddContent(1520, "Import");
						__builder.CloseElement();
						__builder.AddMarkupContent(1521, "\n                                ");
						__builder.OpenComponent<BuiltDeckPicker>(1522);
						__builder.AddComponentParameter(1523, "Size", "sm");
						__builder.AddComponentParameter(1524, "Endeavor", RuntimeHelpers.TypeCheck(value: true));
						__builder.AddComponentParameter(1525, "Disabled", RuntimeHelpers.TypeCheck(isBusy));
						__builder.AddComponentParameter(1526, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)DeckPicked)));
						__builder.CloseComponent();
						__builder.AddMarkupContent(1527, "\n                                ");
						__builder.OpenElement(1528, "button");
						__builder.AddAttribute(1529, "class", "endv-btn");
						__builder.AddAttribute(1530, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)BuildDeckForMission));
						__builder.AddAttribute(1531, "disabled", isBusy);
						__builder.AddAttribute(1532, "title", "Open the deck builder; this mission stays waiting here");
						__builder.AddContent(1533, "Build a deck for this mission");
						__builder.CloseElement();
					}
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(actionError))
					{
						__builder.OpenElement(1534, "div");
						__builder.AddAttribute(1535, "class", "endv-inline-error");
						__builder.AddContent(1536, actionError);
						__builder.CloseElement();
					}
					__builder.OpenElement(1537, "button");
					__builder.AddAttribute(1538, "class", "endv-btn endv-btn-primary endv-launch");
					DeckValidationResponse? deckValidationResponse3 = deckValidation;
					__builder.AddAttribute(1539, "disabled", deckValidationResponse3 == null || !deckValidationResponse3.IsValid || isBusy);
					__builder.AddAttribute(1540, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LaunchMission));
					__builder.AddContent(1541, isBusy ? "Launching..." : "Launch mission");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(1542, "p");
					__builder.AddAttribute(1543, "class", "endv-muted");
					__builder.AddContent(1544, "Request a briefing of ");
					__builder.AddContent(1545, (state.ScenarioPoolSize < 3) ? state.ScenarioPoolSize : 3);
					__builder.AddMarkupContent(1546, " missions from your unlocked pool — ");
					__builder.AddContent(1547, state.ScenarioPoolSize);
					__builder.AddContent(1548, " option");
					__builder.AddContent(1549, (state.ScenarioPoolSize == 1) ? "" : "s");
					__builder.AddContent(1550, " across ");
					__builder.AddContent(1551, state.UnlockedVillains.Count);
					__builder.AddContent(1552, " villain");
					__builder.AddContent(1553, (state.UnlockedVillains.Count == 1) ? "" : "s");
					__builder.AddMarkupContent(1554, " — and pick one.");
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(actionError))
					{
						__builder.OpenElement(1555, "div");
						__builder.AddAttribute(1556, "class", "endv-inline-error");
						__builder.AddContent(1557, actionError);
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
				__builder.OpenElement(1558, "div");
				__builder.AddAttribute(1559, "class", "endv-rosters");
				__builder.OpenElement(1560, "section");
				__builder.AddAttribute(1561, "class", "endv-panel");
				__builder.OpenElement(1562, "div");
				__builder.AddAttribute(1563, "class", "endv-panel-head");
				__builder.AddMarkupContent(1564, "<h2>Villains</h2>\n                        ");
				__builder.OpenElement(1565, "span");
				__builder.AddAttribute(1566, "class", "endv-count");
				__builder.AddContent(1567, state.UnlockedVillains.Count);
				__builder.AddContent(1568, "/");
				__builder.AddContent(1569, state.TotalVillains);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1570, "\n                    ");
				__builder.OpenElement(1571, "div");
				__builder.AddAttribute(1572, "class", "endv-tags");
				foreach (EndeavorVillainDto unlockedVillain in state.UnlockedVillains)
				{
					if (unlockedVillain.PlayableScenarios > 0)
					{
						__builder.OpenElement(1573, "span");
						__builder.AddAttribute(1574, "class", "endv-tag");
						__builder.AddContent(1575, unlockedVillain.Name);
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(1576, "span");
						__builder.AddAttribute(1577, "class", "endv-tag endv-tag-deferred");
						__builder.AddAttribute(1578, "title", "Unlocked — missions open at Clearance " + (unlockedVillain.MinRating + 1));
						__builder.AddContent(1579, unlockedVillain.Name);
						__builder.AddContent(1580, " · Clearance ");
						__builder.AddContent(1581, unlockedVillain.MinRating + 1);
						__builder.CloseElement();
					}
				}
				if (state.NextVillain != null)
				{
					__builder.OpenElement(1582, "span");
					__builder.AddAttribute(1583, "class", "endv-tag endv-tag-locked");
					__builder.AddAttribute(1584, "title", (state.NextVillainMinRating > state.MaxBand) ? $"Unlocks on your next win; missions open at Clearance {state.NextVillainMinRating + 1}" : "Unlocks on your next win");
					__builder.AddMarkupContent(1585, "\n                                &#128274; ");
					__builder.AddContent(1586, state.NextVillain);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(1587, "\n                    ");
				__builder.AddMarkupContent(1588, "<p class=\"endv-muted endv-small\">Every win adds the next villain to your pool. Villains marked with a Clearance level are recruited but their missions open at that level.</p>");
				__builder.CloseElement();
				__builder.AddMarkupContent(1589, "\n\n                ");
				__builder.OpenElement(1590, "section");
				__builder.AddAttribute(1591, "class", "endv-panel");
				__builder.OpenElement(1592, "div");
				__builder.AddAttribute(1593, "class", "endv-panel-head");
				__builder.AddMarkupContent(1594, "<h2>Heroes</h2>\n                        ");
				__builder.OpenElement(1595, "span");
				__builder.AddAttribute(1596, "class", "endv-count");
				__builder.AddContent(1597, state.UnlockedHeroes.Count);
				__builder.AddContent(1598, " recruited");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1599, "\n                    ");
				__builder.OpenElement(1600, "div");
				__builder.AddAttribute(1601, "class", "endv-tags");
				foreach (string unlockedHero2 in state.UnlockedHeroes)
				{
					__builder.OpenElement(1602, "span");
					__builder.AddAttribute(1603, "class", "endv-tag " + ((unlockedHero2 == state.StarterHero) ? "endv-tag-starter" : ""));
					__builder.AddContent(1604, unlockedHero2);
					__builder.CloseElement();
				}
				if (state.NextHero != null)
				{
					__builder.OpenElement(1605, "span");
					__builder.AddAttribute(1606, "class", "endv-tag endv-tag-locked");
					__builder.AddAttribute(1607, "title", "Next recruit");
					__builder.AddMarkupContent(1608, "&#128274; ");
					__builder.AddContent(1609, state.NextHero);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (state.NextHero != null)
				{
					__builder.OpenElement(1610, "p");
					__builder.AddAttribute(1611, "class", "endv-muted endv-small");
					__builder.AddContent(1612, "Next recruitment token in ");
					__builder.AddContent(1613, state.WinsUntilNextHero);
					__builder.AddContent(1614, " win");
					__builder.AddContent(1615, (state.WinsUntilNextHero == 1) ? "" : "s");
					__builder.AddMarkupContent(1616, " — then you choose who joins.");
					__builder.CloseElement();
				}
				__builder.AddMarkupContent(1617, "<p class=\"endv-muted endv-small\">Heroes newer than the recruitment ladder are always allowed — new releases never lock you out.</p>");
				if (state.LadderHeroes.Count > 0)
				{
					__builder.AddMarkupContent(1618, "<h3 class=\"endv-sub-head\">Wildcard recruitment</h3>\n                        ");
					__builder.OpenElement(1619, "p");
					__builder.AddAttribute(1620, "class", "endv-muted endv-small");
					__builder.AddAttribute(1621, "style", "margin: 0 0 0.5rem;");
					__builder.AddMarkupContent(1622, "\n                            Don't want to wait for the ladder? Recruit any hero for ");
					__builder.AddContent(1623, state.WildcardRecruitCost);
					__builder.AddMarkupContent(1624, " RP.\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(1625, "\n                        ");
					__builder.OpenElement(1626, "div");
					__builder.AddAttribute(1627, "class", "endv-deck-row");
					__builder.AddAttribute(1628, "style", "margin-top: 0;");
					__builder.OpenElement(1629, "select");
					__builder.AddAttribute(1630, "class", "endv-input endv-precon-select");
					__builder.AddAttribute(1631, "value", BindConverter.FormatValue(wildcardPick));
					__builder.AddAttribute(1632, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
					{
						wildcardPick = __value;
					}, wildcardPick));
					__builder.SetUpdatesAttributeName("value");
					__builder.OpenElement(1633, "option");
					__builder.AddAttribute(1634, "value");
					__builder.AddContent(1635, "Choose a hero…");
					__builder.CloseElement();
					foreach (string ladderHero2 in state.LadderHeroes)
					{
						__builder.OpenElement(1636, "option");
						__builder.AddAttribute(1637, "value", ladderHero2);
						__builder.AddContent(1638, ladderHero2);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(1639, "\n                            ");
					__builder.OpenElement(1640, "button");
					__builder.AddAttribute(1641, "class", "endv-btn");
					__builder.AddAttribute(1642, "disabled", string.IsNullOrEmpty(wildcardPick) || isBusy || state.RequisitionPoints < state.WildcardRecruitCost);
					__builder.AddAttribute(1643, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)RecruitWildcard));
					__builder.AddMarkupContent(1644, "\n                                Recruit — ");
					__builder.AddContent(1645, state.WildcardRecruitCost);
					__builder.AddMarkupContent(1646, " RP\n                            ");
					__builder.CloseElement();
					__builder.CloseElement();
					if (state.RequisitionPoints < state.WildcardRecruitCost)
					{
						__builder.OpenElement(1647, "p");
						__builder.AddAttribute(1648, "class", "endv-muted endv-small");
						__builder.AddContent(1649, state.RequisitionPoints);
						__builder.AddContent(1650, "/");
						__builder.AddContent(1651, state.WildcardRecruitCost);
						__builder.AddContent(1652, " RP saved so far.");
						__builder.CloseElement();
					}
					if (!string.IsNullOrEmpty(wildcardError))
					{
						__builder.OpenElement(1653, "div");
						__builder.AddAttribute(1654, "class", "endv-inline-error");
						__builder.AddContent(1655, wildcardError);
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(1656, "section");
				__builder.AddAttribute(1657, "class", "endv-panel");
				__builder.OpenElement(1658, "div");
				__builder.AddAttribute(1659, "class", "endv-panel-head");
				__builder.AddMarkupContent(1660, "<h2>Card Library</h2>\n                    ");
				__builder.OpenElement(1661, "span");
				__builder.AddAttribute(1662, "class", "endv-count");
				__builder.AddContent(1663, state.LibraryCardCount);
				__builder.AddContent(1664, " of ");
				__builder.AddContent(1665, state.LibraryCardTotal);
				__builder.AddContent(1666, " cards");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1667, "\n                ");
				__builder.OpenElement(1668, "p");
				__builder.AddAttribute(1669, "class", "endv-muted");
				__builder.AddMarkupContent(1670, "\n                    All aspect and basic cards through ");
				__builder.OpenElement(1671, "strong");
				__builder.AddContent(1672, state.MaxCycleName);
				__builder.CloseElement();
				__builder.AddMarkupContent(1673, " are deck-legal.\n                    Your hero's signature cards are always allowed.\n");
				if (state.NextCycleName != null)
				{
					__builder.AddContent(1674, " Beat a villain from ");
					__builder.OpenElement(1675, "strong");
					__builder.AddContent(1676, state.NextCycleName);
					__builder.CloseElement();
					__builder.AddMarkupContent(1677, " to unlock its whole card pool — and every win loots individual cards from it early.");
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(1678, "\n                ");
				__builder.OpenElement(1679, "button");
				__builder.AddAttribute(1680, "type", "button");
				__builder.AddAttribute(1681, "class", "endv-link");
				__builder.AddAttribute(1682, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ToggleLibrary));
				__builder.AddContent(1683, libraryOpen ? "Hide" : "Show");
				__builder.AddContent(1684, " the ");
				__builder.AddContent(1685, state.LibraryCardCount);
				__builder.AddMarkupContent(1686, " cards you can build with\n                ");
				__builder.CloseElement();
				if (libraryOpen)
				{
					if (libraryLoading)
					{
						__builder.AddMarkupContent(1687, "<p class=\"endv-muted\">Loading your library…</p>");
					}
					else if (library == null)
					{
						__builder.AddMarkupContent(1688, "<p class=\"endv-muted\">Could not load the library.</p>");
					}
					else
					{
						__builder.OpenElement(1689, "input");
						__builder.AddAttribute(1690, "class", "endv-input");
						__builder.AddAttribute(1691, "type", "search");
						__builder.AddAttribute(1692, "placeholder", "Filter by name or aspect");
						__builder.AddAttribute(1693, "value", BindConverter.FormatValue(librarySearch));
						__builder.AddAttribute(1694, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
						{
							librarySearch = __value;
						}, librarySearch));
						__builder.SetUpdatesAttributeName("value");
						__builder.CloseElement();
						foreach (IGrouping<string, EndeavorLibraryCardDto> libraryGroup2 in LibraryGroups)
						{
							__builder.OpenElement(1695, "h3");
							__builder.AddAttribute(1696, "class", "endv-sub-head");
							__builder.AddContent(1697, libraryGroup2.Key);
							__builder.AddContent(1698, " ");
							__builder.OpenElement(1699, "span");
							__builder.AddAttribute(1700, "class", "endv-dim");
							__builder.AddContent(1701, "(");
							__builder.AddContent(1702, libraryGroup2.Count());
							__builder.AddContent(1703, ")");
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.AddMarkupContent(1704, "\n                            ");
							__builder.OpenElement(1705, "div");
							__builder.AddAttribute(1706, "class", "endv-tags");
							foreach (EndeavorLibraryCardDto item15 in libraryGroup2)
							{
								__builder.OpenElement(1707, "span");
								__builder.AddAttribute(1708, "class", "endv-card-chip a-" + item15.Aspect.ToLowerInvariant() + " " + ((item15.Source == "bonus") ? "is-bonus" : ""));
								__builder.AddAttribute(1709, "title", (item15.Source == "bonus") ? (item15.Aspect + " — looted early") : item15.Aspect);
								__builder.AddContent(1710, item15.Name);
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
					}
				}
				if (!resetArmed)
				{
					__builder.OpenElement(1711, "p");
					__builder.AddAttribute(1712, "class", "endv-muted");
					__builder.AddMarkupContent(1713, "\n                        Done with this campaign?\n                        ");
					__builder.OpenElement(1714, "button");
					__builder.AddAttribute(1715, "type", "button");
					__builder.AddAttribute(1716, "class", "endv-link");
					__builder.AddAttribute(1717, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						resetArmed = true;
					}));
					__builder.AddContent(1718, "Retire it and start over");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(1719, "p");
					__builder.AddAttribute(1720, "class", "endv-muted");
					__builder.AddMarkupContent(1721, "\n                        This deletes your campaign: ");
					__builder.AddContent(1722, state.LibraryCardCount);
					__builder.AddMarkupContent(1723, " unlocked cards, every hero you have\n                        recruited, and your ");
					__builder.AddContent(1724, state.Wins);
					__builder.AddMarkupContent(1725, "–");
					__builder.AddContent(1726, state.Losses);
					__builder.AddMarkupContent(1727, " record in this mode. Your account level,\n                        game history and replays are untouched. This cannot be undone.\n                    ");
					__builder.CloseElement();
					__builder.AddMarkupContent(1728, "\n                    ");
					__builder.OpenElement(1729, "p");
					__builder.OpenElement(1730, "button");
					__builder.AddAttribute(1731, "type", "button");
					__builder.AddAttribute(1732, "class", "endv-btn");
					__builder.AddAttribute(1733, "disabled", isBusy);
					__builder.AddAttribute(1734, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ResetCampaign));
					__builder.AddContent(1735, "Delete and start over");
					__builder.CloseElement();
					__builder.AddMarkupContent(1736, "\n                        ");
					__builder.OpenElement(1737, "button");
					__builder.AddAttribute(1738, "type", "button");
					__builder.AddAttribute(1739, "class", "endv-link");
					__builder.AddAttribute(1740, "disabled", isBusy);
					__builder.AddAttribute(1741, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						resetArmed = false;
					}));
					__builder.AddContent(1742, "Keep it");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (state.BonusCards.Count > 0)
				{
					__builder.OpenElement(1743, "h3");
					__builder.AddAttribute(1744, "class", "endv-sub-head");
					__builder.AddContent(1745, "Bonus cards (");
					__builder.AddContent(1746, state.BonusCards.Count);
					__builder.AddContent(1747, ")");
					__builder.CloseElement();
					__builder.AddMarkupContent(1748, "\n                    ");
					__builder.OpenElement(1749, "div");
					__builder.AddAttribute(1750, "class", "endv-tags");
					foreach (EndeavorCardDto bonusCard in state.BonusCards)
					{
						__builder.OpenElement(1751, "span");
						__builder.AddAttribute(1752, "class", "endv-card-chip a-" + bonusCard.Aspect.ToLowerInvariant());
						__builder.AddAttribute(1753, "title", bonusCard.Aspect);
						__builder.AddContent(1754, bonusCard.Name);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (state.Milestones.Count > 0)
				{
					__builder.OpenElement(1755, "section");
					__builder.AddAttribute(1756, "class", "endv-panel");
					__builder.OpenElement(1757, "div");
					__builder.AddAttribute(1758, "class", "endv-panel-head");
					__builder.AddMarkupContent(1759, "<h2>&#127942; Milestones</h2>\n                        ");
					__builder.OpenElement(1760, "span");
					__builder.AddAttribute(1761, "class", "endv-count");
					__builder.AddContent(1762, state.Milestones.Count((EndeavorMilestoneDto m) => m.Achieved));
					__builder.AddContent(1763, "/");
					__builder.AddContent(1764, state.Milestones.Count);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(1765, "\n                    ");
					__builder.OpenElement(1766, "div");
					__builder.AddAttribute(1767, "class", "endv-milestone-grid");
					foreach (EndeavorMilestoneDto milestone2 in state.Milestones)
					{
						__builder.OpenElement(1768, "div");
						__builder.AddAttribute(1769, "class", "endv-milestone " + (milestone2.Achieved ? "achieved" : ""));
						__builder.AddAttribute(1770, "title", milestone2.Description);
						__builder.OpenElement(1771, "span");
						__builder.AddAttribute(1772, "class", "endv-milestone-title");
						__builder.AddContent(1773, milestone2.Achieved ? "✓" : "○");
						__builder.AddContent(1774, " ");
						__builder.AddContent(1775, milestone2.Title);
						__builder.CloseElement();
						__builder.AddMarkupContent(1776, "\n                                ");
						__builder.OpenElement(1777, "span");
						__builder.AddAttribute(1778, "class", "endv-milestone-desc");
						__builder.AddContent(1779, milestone2.Description);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (state.ShopOffers.Count > 0)
				{
					__builder.OpenElement(1780, "section");
					__builder.AddAttribute(1781, "class", "endv-panel");
					__builder.OpenElement(1782, "div");
					__builder.AddAttribute(1783, "class", "endv-panel-head");
					__builder.AddMarkupContent(1784, "<h2>&#128736;&#65039; Helicarrier Requisitions</h2>\n                        ");
					__builder.OpenElement(1785, "span");
					__builder.AddAttribute(1786, "class", "endv-count");
					__builder.AddContent(1787, state.RequisitionPoints);
					__builder.AddContent(1788, " RP available");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(1789, "\n                    ");
					__builder.OpenElement(1790, "p");
					__builder.AddAttribute(1791, "class", "endv-muted endv-small");
					__builder.AddMarkupContent(1792, "\n                        Spend Requisition Points — earned every mission, win or lose — on specific cards\n                        from ");
					__builder.AddContent(1793, state.ShopCycleName ?? state.NextCycleName ?? "the next cycle");
					__builder.AddMarkupContent(1794, ". Stock rotates after each mission.\n                        ");
					__builder.AddMarkupContent(1795, "<strong>These are early access:</strong> the whole cycle unlocks free for your campaign\n                        when you defeat one of its villains — buy for power now, not to complete the set.\n                    ");
					__builder.CloseElement();
					__builder.AddMarkupContent(1796, "\n                    ");
					__builder.OpenElement(1797, "div");
					__builder.AddAttribute(1798, "class", "endv-shop-grid");
					foreach (EndeavorCardDto offer in state.ShopOffers)
					{
						__builder.OpenElement(1799, "div");
						__builder.AddAttribute(1800, "class", "endv-shop-item");
						__builder.OpenElement(1801, "span");
						__builder.AddAttribute(1802, "class", "endv-card-chip a-" + offer.Aspect.ToLowerInvariant());
						__builder.AddContent(1803, offer.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(1804, "\n                                ");
						__builder.OpenElement(1805, "button");
						__builder.AddAttribute(1806, "class", "endv-btn endv-shop-buy");
						__builder.AddAttribute(1807, "disabled", isBusy || state.RequisitionPoints < state.ShopCardCost);
						__builder.AddAttribute(1808, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => BuyCard(offer.Id)));
						__builder.AddContent(1809, state.ShopCardCost);
						__builder.AddMarkupContent(1810, " RP\n                                ");
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(shopError))
					{
						__builder.OpenElement(1811, "div");
						__builder.AddAttribute(1812, "class", "endv-inline-error");
						__builder.AddContent(1813, shopError);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(1814, "<style>\n    .endv-page { min-height: 100vh; background: #000; color: #fff; font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', 'Segoe UI', Roboto, sans-serif; -webkit-font-smoothing: antialiased; }\n    .endv-content { max-width: 900px; margin: 0 auto; padding: 2rem 1.25rem 4rem; }\n\n    .endv-header { text-align: center; margin-bottom: 1.75rem; position: relative; }\n    .endv-back { position: absolute; left: 0; top: 0.25rem; background: none; border: none; color: rgba(255,255,255,0.55); cursor: pointer; font-size: 0.9rem; padding: 0.25rem 0.5rem; }\n    .endv-back:hover { color: #fff; }\n    .endv-brand { display: block; font-size: 0.7rem; letter-spacing: 0.25em; color: rgba(255,255,255,0.45); margin-bottom: 0.4rem; }\n    .endv-header h1 { margin: 0; font-size: 2.4rem; letter-spacing: 0.06em; text-transform: uppercase; background: linear-gradient(180deg, #ffd97a, #c8871a); -webkit-background-clip: text; background-clip: text; color: transparent; }\n    .endv-subtitle { color: rgba(255,255,255,0.6); max-width: 560px; margin: 0.5rem auto 0; font-size: 0.95rem; line-height: 1.45; }\n\n    .endv-loading { text-align: center; color: rgba(255,255,255,0.55); padding: 3rem 0; }\n    .endv-error { color: #ff7a7a; }\n\n    .endv-panel { background: #1c1c1e; border: 1px solid rgba(255,255,255,0.1); border-radius: 16px; padding: 1.4rem 1.5rem; margin-bottom: 1.25rem; }\n    .endv-panel h2 { margin: 0 0 0.35rem; font-size: 1.15rem; }\n    .endv-panel-head { display: flex; align-items: center; justify-content: space-between; gap: 1rem; margin-bottom: 0.75rem; }\n    .endv-panel-head h2 { margin: 0; }\n    .endv-count { color: rgba(255,255,255,0.5); font-size: 0.85rem; }\n    .endv-muted { color: rgba(255,255,255,0.55); font-size: 0.92rem; line-height: 1.45; }\n    .endv-small { font-size: 0.8rem; margin: 0.5rem 0 0; }\n    .endv-dim { color: rgba(255,255,255,0.4); font-size: 0.8em; margin-left: 1px; }\n\n    .endv-pitch { text-align: center; padding: 2.25rem 1.5rem; }\n    .endv-pitch p { color: rgba(255,255,255,0.6); max-width: 520px; margin: 0.5rem auto 1.25rem; }\n\n    .endv-stats { display: grid; grid-template-columns: repeat(auto-fit, minmax(160px, 1fr)); gap: 0.75rem; margin-bottom: 1.25rem; }\n    .endv-stat { background: #1c1c1e; border: 1px solid rgba(255,255,255,0.1); border-radius: 14px; padding: 0.9rem 1rem; display: flex; flex-direction: column; gap: 0.2rem; }\n    .endv-stat-label { font-size: 0.7rem; letter-spacing: 0.12em; text-transform: uppercase; color: rgba(255,255,255,0.45); }\n    .endv-stat-value { font-size: 1.5rem; font-weight: 700; }\n    .endv-stat-sub { font-size: 0.75rem; color: rgba(255,255,255,0.5); }\n    .endv-xp-bar { height: 6px; border-radius: 3px; background: rgba(255,255,255,0.12); overflow: hidden; margin-top: 0.35rem; }\n    .endv-xp-fill { height: 100%; border-radius: 3px; background: linear-gradient(90deg, #4da3ff, #7cc0ff); }\n\n    .endv-btn { background: rgba(255,255,255,0.1); color: #fff; border: 1px solid rgba(255,255,255,0.16); border-radius: 10px; padding: 0.55rem 1.1rem; font-size: 0.92rem; cursor: pointer; transition: background 0.15s; }\n    .endv-btn:hover:not(:disabled) { background: rgba(255,255,255,0.18); }\n    .endv-btn:disabled { opacity: 0.45; cursor: default; }\n    .endv-btn-primary { background: linear-gradient(180deg, #e3a93c, #b97e14); border-color: rgba(255,255,255,0.2); color: #14100a; font-weight: 700; display: inline-block; text-decoration: none; }\n    .endv-btn-primary:hover:not(:disabled) { background: linear-gradient(180deg, #f0b84e, #cc8d1d); }\n\n    .endv-starter-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(140px, 1fr)); gap: 0.75rem; margin: 1.1rem 0 1.25rem; }\n    .endv-starter { background: #131315; border: 1px solid rgba(255,255,255,0.12); border-radius: 12px; padding: 1rem 0.75rem; color: #fff; cursor: pointer; display: flex; flex-direction: column; align-items: center; gap: 0.5rem; transition: border-color 0.15s, transform 0.15s; }\n    .endv-starter:hover { transform: translateY(-2px); }\n    .endv-starter.selected { border-color: #e3a93c; box-shadow: 0 0 0 1px #e3a93c; }\n    .endv-starter-initial { width: 44px; height: 44px; border-radius: 50%; background: rgba(255,255,255,0.1); display: flex; align-items: center; justify-content: center; font-size: 1.3rem; font-weight: 700; }\n    .endv-starter-art { width: 100%; max-width: 120px; aspect-ratio: 63 / 88; object-fit: cover; border-radius: 8px; }\n    .endv-starter-name { font-size: 0.9rem; text-align: center; }\n    .endv-precon-select { flex: 0 1 200px; min-width: 160px; }\n\n    .endv-placement-row { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: 0.6rem; margin: 0 0 1.1rem; }\n    .endv-placement { background: #131315; border: 1px solid rgba(255,255,255,0.12); border-radius: 12px; padding: 0.75rem 0.9rem; color: #fff; cursor: pointer; text-align: left; display: flex; flex-direction: column; gap: 0.25rem; font: inherit; transition: border-color 0.15s; }\n    .endv-placement span { color: rgba(255,255,255,0.55); font-size: 0.78rem; }\n    .endv-placement.selected { border-color: #e3a93c; box-shadow: 0 0 0 1px #e3a93c; }\n\n    .endv-mission { background: #131315; border: 1px solid rgba(255,255,255,0.1); border-radius: 12px; padding: 1.1rem 1.2rem; }\n    .endv-mission-top { display: flex; align-items: center; justify-content: space-between; gap: 0.75rem; flex-wrap: wrap; }\n    .endv-mission-name { font-size: 1.15rem; font-weight: 700; }\n    .endv-mission-villain { color: rgba(255,255,255,0.65); margin-top: 0.15rem; }\n    .endv-rating { font-size: 0.75rem; font-weight: 700; letter-spacing: 0.06em; padding: 0.25rem 0.6rem; border-radius: 999px; white-space: nowrap; }\n    .endv-rating.r0 { background: rgba(90,200,120,0.18); color: #7ddc9c; }\n    .endv-rating.r1 { background: rgba(77,163,255,0.18); color: #7cc0ff; }\n    .endv-rating.r2 { background: rgba(227,169,60,0.18); color: #f0c56a; }\n    .endv-rating.r3 { background: rgba(255,122,60,0.2); color: #ffa47a; }\n    .endv-rating.r4 { background: rgba(255,90,90,0.2); color: #ff8a8a; }\n    .endv-mission-mods { display: flex; flex-wrap: wrap; gap: 0.4rem; margin-top: 0.7rem; }\n    .endv-mod { background: rgba(255,255,255,0.08); border: 1px solid transparent; border-radius: 999px; padding: 0.2rem 0.65rem; font-size: 0.78rem; color: rgba(255,255,255,0.75); }\n    .endv-mod-req { background: rgba(227,169,60,0.14); border-color: rgba(227,169,60,0.35); color: #f0c56a; }\n    .endv-mission-notes { margin-top: 0.6rem; font-size: 0.82rem; color: rgba(255,255,255,0.45); font-style: italic; }\n\n    .endv-briefing { display: grid; grid-template-columns: repeat(auto-fit, minmax(230px, 1fr)); gap: 0.75rem; }\n    .endv-option { background: #131315; border: 1px solid rgba(255,255,255,0.12); border-radius: 12px; padding: 1rem 1.1rem; color: #fff; cursor: pointer; text-align: left; display: flex; flex-direction: column; gap: 0.35rem; transition: border-color 0.15s, transform 0.15s; font: inherit; }\n    .endv-option:hover:not(:disabled) { transform: translateY(-2px); border-color: #e3a93c; }\n    .endv-option:disabled { opacity: 0.6; cursor: default; }\n    .endv-option-rewards { display: flex; flex-wrap: wrap; gap: 0.4rem 0.75rem; margin-top: 0.5rem; align-items: center; }\n    .endv-frontier { color: #f0c56a; font-size: 0.78rem; font-weight: 700; }\n    .endv-reward { color: rgba(255,255,255,0.55); font-size: 0.78rem; }\n\n    .endv-difficulty-row { display: flex; flex-wrap: wrap; gap: 0.5rem 1rem; margin-top: 0.75rem; align-items: center; }\n    .endv-difficulty-row label { display: flex; align-items: center; gap: 0.4rem; color: rgba(255,255,255,0.55); font-size: 0.78rem; }\n    .endv-difficulty-row select { background: #0c0c0d; border: 1px solid rgba(255,255,255,0.16); border-radius: 8px; color: #fff; padding: 0.3rem 0.5rem; font-size: 0.82rem; }\n    .endv-difficulty-row select:focus { outline: none; border-color: #e3a93c; }\n    .endv-difficulty-row select:disabled { opacity: 0.55; cursor: not-allowed; }\n\n    .endv-deck-row { display: flex; gap: 0.6rem; margin-top: 1rem; flex-wrap: wrap; align-items: center; }\n    .endv-input { flex: 1; min-width: 220px; background: #0c0c0d; border: 1px solid rgba(255,255,255,0.16); border-radius: 10px; color: #fff; padding: 0.55rem 0.8rem; font-size: 0.92rem; }\n    .endv-input:focus { outline: none; border-color: #e3a93c; }\n    .endv-deck-chip { display: flex; align-items: center; gap: 0.6rem; background: rgba(255,255,255,0.07); border-radius: 10px; padding: 0.5rem 0.8rem; }\n    .endv-deck-hero { font-weight: 700; }\n    .endv-deck-name { color: rgba(255,255,255,0.55); font-size: 0.85rem; }\n    .endv-chip-change { background: none; border: none; color: #7cc0ff; cursor: pointer; font-size: 0.82rem; padding: 0; }\n    .endv-launch { margin-top: 1rem; width: 100%; padding: 0.7rem; font-size: 1rem; }\n\n    .endv-inline-error { margin-top: 0.75rem; color: #ff8a8a; font-size: 0.88rem; }\n    .endv-inline-warn { color: #f0c56a; font-size: 0.82rem; }\n\n    .endv-rosters { display: grid; grid-template-columns: 1fr 1fr; gap: 1.25rem; }\n    .endv-tags { display: flex; flex-wrap: wrap; gap: 0.4rem; }\n    .endv-tag { background: rgba(255,255,255,0.08); border-radius: 999px; padding: 0.25rem 0.7rem; font-size: 0.82rem; }\n    .endv-tag-starter { background: rgba(227,169,60,0.16); color: #f0c56a; }\n    .endv-tag-locked { background: none; border: 1px dashed rgba(255,255,255,0.25); color: rgba(255,255,255,0.45); }\n    .endv-tag-deferred { background: rgba(124,192,255,0.1); color: rgba(124,192,255,0.75); }\n\n    .endv-milestone-chip { background: rgba(227,169,60,0.16); color: #f0c56a; border-radius: 999px; padding: 0.25rem 0.7rem; font-size: 0.82rem; font-weight: 700; }\n    .endv-milestone-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(200px, 1fr)); gap: 0.5rem; }\n    .endv-milestone { border: 1px solid rgba(255,255,255,0.08); border-radius: 10px; padding: 0.55rem 0.75rem; display: flex; flex-direction: column; gap: 0.15rem; opacity: 0.55; }\n    .endv-milestone.achieved { opacity: 1; border-color: rgba(227,169,60,0.4); }\n    .endv-milestone-title { font-size: 0.88rem; font-weight: 700; }\n    .endv-milestone.achieved .endv-milestone-title { color: #f0c56a; }\n    .endv-milestone-desc { font-size: 0.75rem; color: rgba(255,255,255,0.5); }\n\n    .endv-drops { border-color: rgba(227,169,60,0.45); }\n    .endv-recruit { border-color: rgba(77,163,255,0.5); }\n    .endv-shop-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 0.6rem; margin-top: 0.75rem; }\n    .endv-shop-item { display: flex; align-items: center; justify-content: space-between; gap: 0.6rem; background: #131315; border: 1px solid rgba(255,255,255,0.1); border-radius: 10px; padding: 0.55rem 0.7rem; }\n    .endv-shop-buy { padding: 0.35rem 0.7rem; font-size: 0.8rem; white-space: nowrap; }\n    .endv-sub-head { font-size: 0.85rem; letter-spacing: 0.08em; text-transform: uppercase; color: rgba(255,255,255,0.5); margin: 0.9rem 0 0.5rem; }\n    .endv-card-chip { border-radius: 999px; padding: 0.25rem 0.7rem; font-size: 0.82rem; background: rgba(255,255,255,0.08); }\n    .endv-card-chip.a-aggression { background: rgba(255,90,90,0.16); color: #ff9d9d; }\n    .endv-card-chip.a-justice { background: rgba(240,214,90,0.14); color: #ecd77f; }\n    .endv-card-chip.a-leadership { background: rgba(77,163,255,0.16); color: #8ec6ff; }\n    .endv-card-chip.a-protection { background: rgba(90,200,120,0.16); color: #8adea8; }\n    .endv-card-chip.a-basic { background: rgba(255,255,255,0.1); color: rgba(255,255,255,0.75); }\n    /* Deadpool's Pool cards, in his own red-and-black. Without this they fell back to\n       an unstyled chip and read as a rendering fault rather than an aspect. */\n    .endv-card-chip.a-pool { background: rgba(190,60,70,0.20); color: #f2a0a8; }\n    /* Looted early rather than opened with its cycle - worth telling apart,\n       since those are the cards this campaign earned rather than aged into. */\n    .endv-card-chip.is-bonus { outline: 1px dashed currentColor; outline-offset: -1px; }\n    /* The library is long, so it opens on request. A text button rather than a\n       filled one: it reveals, it does not act. */\n    .endv-link {\n        background: none;\n        border: 0;\n        padding: 0;\n        margin-left: 0.6rem;\n        font: inherit;\n        font-size: 0.85rem;\n        color: rgba(255,255,255,0.7);\n        text-decoration: underline;\n        cursor: pointer;\n    }\n    .endv-link:hover { color: #fff; }\n\n    @media (max-width: 700px) {\n        .endv-rosters { grid-template-columns: 1fr; }\n        .endv-back { position: static; display: inline-block; margin-bottom: 0.5rem; }\n    }\n</style>");
		}
		__builder.OpenComponent<Sheet>(1815);
		__builder.AddComponentParameter(1816, "Open", RuntimeHelpers.TypeCheck(poolPreview != null));
		__builder.AddComponentParameter(1817, "Title", RuntimeHelpers.TypeCheck(poolPreview?.Name + "'s card pool"));
		__builder.AddComponentParameter(1818, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
		{
			poolPreview = null;
		})));
		__builder.AddAttribute(1819, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			EndeavorHeroDto ph = poolPreview;
			if (ph != null)
			{
				EndeavorPoolDto endeavorPoolDto = state?.Pools.FirstOrDefault((EndeavorPoolDto p) => p.Id == ph.Pack);
				if (library != null)
				{
					List<EndeavorLibraryCardDto> list5 = (from endeavorLibraryCardDto in library.Cards
						where endeavorLibraryCardDto.Pack == ph.Pack
						orderby endeavorLibraryCardDto.Aspect, endeavorLibraryCardDto.Name
						select endeavorLibraryCardDto).ToList();
					renderTreeBuilder.OpenElement(1823, "p");
					renderTreeBuilder.AddAttribute(1824, "class", "t-small t-ink-3");
					if (ph.Pack == "01")
					{
						renderTreeBuilder.AddContent(1825, ph.Name);
						renderTreeBuilder.AddContent(1826, " comes in the Core Set, whose cards every campaign owns.");
					}
					else if (endeavorPoolDto != null && endeavorPoolDto.Open)
					{
						renderTreeBuilder.AddContent(1827, endeavorPoolDto.Name);
						renderTreeBuilder.AddContent(1828, ": already open (");
						renderTreeBuilder.AddContent(1829, endeavorPoolDto.Owned);
						renderTreeBuilder.AddContent(1830, " of ");
						renderTreeBuilder.AddContent(1831, endeavorPoolDto.Total);
						renderTreeBuilder.AddContent(1832, " owned).");
					}
					else
					{
						renderTreeBuilder.AddContent(1833, "Recruiting ");
						renderTreeBuilder.AddContent(1834, ph.Name);
						renderTreeBuilder.AddContent(1835, " opens ");
						renderTreeBuilder.OpenElement(1836, "strong");
						renderTreeBuilder.AddContent(1837, endeavorPoolDto?.Name ?? list5.FirstOrDefault()?.PackName ?? "their pack");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddContent(1838, " as a pool: ");
						renderTreeBuilder.AddContent(1839, list5.Count);
						renderTreeBuilder.AddContent(1840, " aspect and basic cards to farm or buy.");
					}
					renderTreeBuilder.CloseElement();
					if (list5.Count == 0)
					{
						renderTreeBuilder.AddMarkupContent(1841, "<p class=\"t-small t-ink-3\">This hero's pack has no aspect or basic cards.</p>");
					}
					{
						foreach (IGrouping<string, EndeavorLibraryCardDto> item16 in from endeavorLibraryCardDto in list5
							group endeavorLibraryCardDto by (!string.IsNullOrEmpty(endeavorLibraryCardDto.Aspect)) ? endeavorLibraryCardDto.Aspect : "Basic")
						{
							renderTreeBuilder.OpenElement(1842, "h3");
							renderTreeBuilder.AddAttribute(1843, "class", "cyc__sub t-label");
							renderTreeBuilder.AddContent(1844, item16.Key);
							renderTreeBuilder.AddContent(1845, " ");
							renderTreeBuilder.OpenElement(1846, "span");
							renderTreeBuilder.AddAttribute(1847, "class", "t-ink-3");
							renderTreeBuilder.AddContent(1848, item16.Count());
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(1849, "\n        ");
							renderTreeBuilder.OpenElement(1850, "div");
							renderTreeBuilder.AddAttribute(1851, "class", "lib");
							foreach (EndeavorLibraryCardDto item17 in item16)
							{
								EndeavorLibraryCardDto card6 = item17;
								renderTreeBuilder.OpenElement(1852, "span");
								renderTreeBuilder.AddAttribute(1853, "class", "lib__card " + AspectClass(card6.Aspect) + " " + (card6.Unlocked ? "" : "is-locked"));
								renderTreeBuilder.AddAttribute(1854, "title", card6.Unlocked ? (card6.Aspect + " — owned") : (card6.Aspect + " — not owned yet"));
								renderTreeBuilder.AddAttribute(1855, "data-peek");
								renderTreeBuilder.AddAttribute(1856, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, card6.ImageUrl, card6.Name, wide: false)));
								renderTreeBuilder.AddAttribute(1857, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									_peek.Clear();
								}));
								renderTreeBuilder.AddAttribute(1858, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(card6.ImageUrl, card6.Name, wide: false, e.PointerType)));
								renderTreeBuilder.AddAttribute(1859, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
								{
									_peek.EndPress();
								}));
								renderTreeBuilder.AddAttribute(1860, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
								{
									_peek.EndPress();
								}));
								renderTreeBuilder.AddContent(1861, card6.Name);
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.CloseElement();
						}
						return;
					}
				}
				renderTreeBuilder.OpenElement(1820, "p");
				renderTreeBuilder.AddAttribute(1821, "class", "t-small t-ink-3");
				renderTreeBuilder.AddContent(1822, libraryLoading ? "Loading cards…" : "Could not load the cards.");
				renderTreeBuilder.CloseElement();
			}
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(1862, "\n");
		__builder.OpenComponent<Peek>(1863);
		__builder.AddComponentParameter(1864, "State", RuntimeHelpers.TypeCheck(_peek));
		__builder.CloseComponent();
	}

	private bool IsOpen(string key)
	{
		return sectionOpen.GetValueOrDefault(key);
	}

	private async Task ToggleSection(string key)
	{
		sectionOpen[key] = !IsOpen(key);
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "endeavor-sections", string.Join(',', sectionOpen.Select((KeyValuePair<string, bool> kv) => $"{kv.Key}:{(kv.Value ? 1 : 0)}")));
		}
		catch
		{
		}
	}

	private async Task LoadSectionsAsync()
	{
		try
		{
			string[] array = ((await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "endeavor-sections" })) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < array.Length; i++)
			{
				string[] array2 = array[i].Split(':');
				if (array2.Length == 2 && sectionOpen.ContainsKey(array2[0]))
				{
					sectionOpen[array2[0]] = array2[1] == "1";
				}
			}
		}
		catch
		{
		}
	}

	private RenderFragment SectionHead(string key, string title, string? meta = null)
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(1865, "h2");
			__builder2.AddAttribute(1866, "class", "cyc__sub endv-sec");
			__builder2.OpenElement(1867, "button");
			__builder2.AddAttribute(1868, "type", "button");
			__builder2.AddAttribute(1869, "class", "endv-sec__btn " + (IsOpen(key) ? "is-open" : ""));
			__builder2.AddAttribute(1870, "aria-expanded", IsOpen(key) ? "true" : "false");
			__builder2.AddAttribute(1871, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleSection(key)));
			__builder2.OpenComponent<Glyph>(1872);
			__builder2.AddComponentParameter(1873, "Name", "chevron-right");
			__builder2.AddComponentParameter(1874, "Size", RuntimeHelpers.TypeCheck(16));
			__builder2.AddComponentParameter(1875, "Class", "endv-sec__chev");
			__builder2.CloseComponent();
			__builder2.AddMarkupContent(1876, "\n            ");
			__builder2.OpenElement(1877, "span");
			__builder2.AddAttribute(1878, "class", "endv-sec__title");
			__builder2.AddContent(1879, title);
			__builder2.CloseElement();
			if (!string.IsNullOrEmpty(meta))
			{
				__builder2.OpenElement(1880, "span");
				__builder2.AddAttribute(1881, "class", "endv-sec__meta");
				__builder2.AddContent(1882, meta);
				__builder2.CloseElement();
			}
			__builder2.OpenElement(1883, "span");
			__builder2.AddAttribute(1884, "class", "endv-sec__hint");
			__builder2.AddContent(1885, IsOpen(key) ? "Hide" : "Show");
			__builder2.CloseElement();
			__builder2.CloseElement();
			__builder2.CloseElement();
		};
	}

	private void BuildDeckFor(string hero)
	{
		Navigation.NavigateTo("/decks/new?hero=" + Uri.EscapeDataString(hero) + "&endeavor=1");
	}

	private async Task BuildDeckForMission()
	{
		await SaveMissionAsync();
		Navigation.NavigateTo("/decks/new?endeavor=1&returnUrl=" + Uri.EscapeDataString("/endeavor"));
	}

	private string? ProfileKey()
	{
		EndeavorStateDto? endeavorStateDto = state;
		if (endeavorStateDto == null || !endeavorStateDto.HasProfile || string.IsNullOrEmpty(currentUserId))
		{
			return null;
		}
		return $"{currentUserId}|{state.StarterHero}|{state.Wins + state.Losses}";
	}

	private async Task SaveMissionAsync()
	{
		string text = ProfileKey();
		if (text == null || briefing == null)
		{
			await EndeavorMissionStorage.ClearAsync(JS);
			return;
		}
		await EndeavorMissionStorage.SaveAsync(JS, new EndeavorMissionStorage.SavedMission
		{
			ProfileKey = text,
			Briefing = briefing,
			Rolled = rolled,
			StandardTier = chosenStandardTier,
			ExpertTier = chosenExpertTier,
			DeckId = ((deckValidation?.IsValid ?? false) ? validatedDeckId : ((long?)null))
		});
	}

	private async Task RestoreMissionAsync()
	{
		string text = ProfileKey();
		if (text == null)
		{
			return;
		}
		EndeavorMissionStorage.SavedMission savedMission = await EndeavorMissionStorage.LoadAsync(JS, text);
		if (savedMission?.Briefing == null)
		{
			return;
		}
		briefing = savedMission.Briefing;
		EndeavorScenarioDto savedRolled = savedMission.Rolled;
		rolled = ((savedRolled == null) ? null : (briefing.Options.FirstOrDefault((EndeavorScenarioDto o) => o.VtChallengeId == savedRolled.VtChallengeId) ?? savedRolled));
		if (rolled == null)
		{
			return;
		}
		chosenStandardTier = savedMission.StandardTier;
		chosenExpertTier = (rolled.IsExpert ? Math.Max(1, savedMission.ExpertTier) : savedMission.ExpertTier);
		string value = ((!string.IsNullOrWhiteSpace(DeckQuery)) ? DeckQuery : savedMission.DeckId?.ToString());
		if (!string.IsNullOrWhiteSpace(value))
		{
			deckInput = value;
			await ValidateDeck();
			DeckValidationResponse? deckValidationResponse = deckValidation;
			if (deckValidationResponse == null || !deckValidationResponse.IsValid)
			{
				actionError = null;
				deckInput = "";
			}
		}
	}

	private async Task TierChanged()
	{
		await SaveMissionAsync();
		StateHasChanged();
	}

	private async Task ResetCampaign()
	{
		if (isBusy)
		{
			return;
		}
		isBusy = true;
		actionError = null;
		try
		{
			HttpResponseMessage response = await Http.PostAsJsonAsync("api/endeavor/reset", new ResetEndeavorRequest
			{
				Confirm = "RESET"
			});
			if (!response.IsSuccessStatusCode)
			{
				actionError = "Could not reset the campaign.";
				return;
			}
			resetArmed = false;
			library = null;
			briefing = null;
			rolled = null;
			await EndeavorMissionStorage.ClearAsync(JS);
			libraryOpen = false;
			state = await response.Content.ReadFromJsonAsync<EndeavorStateDto>();
		}
		catch (Exception ex)
		{
			actionError = "Could not reset the campaign: " + ex.Message;
		}
		finally
		{
			isBusy = false;
			StateHasChanged();
		}
	}

	private async Task ToggleLibrary()
	{
		libraryOpen = !libraryOpen;
		if (!libraryOpen || library != null || libraryLoading)
		{
			return;
		}
		libraryLoading = true;
		try
		{
			library = await Http.GetFromJsonAsync<EndeavorLibraryDto>("api/endeavor/library");
		}
		catch (Exception ex)
		{
			Console.WriteLine("Endeavor library failed to load: " + ex.Message);
		}
		finally
		{
			libraryLoading = false;
			StateHasChanged();
		}
	}

	private async Task SwitchRules()
	{
		if (isBusy)
		{
			return;
		}
		isBusy = true;
		actionError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsync("api/endeavor/switch-rules", null);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				actionError = await httpResponseMessage.Content.ReadAsStringAsync();
				return;
			}
			state = await httpResponseMessage.Content.ReadFromJsonAsync<EndeavorStateDto>();
			library = null;
			switchArmed = false;
			whatsNewDismissed = false;
		}
		catch (Exception ex)
		{
			actionError = "Could not switch rules: " + ex.Message;
		}
		finally
		{
			isBusy = false;
		}
	}

	private string? RecruitReason(string hero)
	{
		if (state == null)
		{
			return null;
		}
		int num = state.RecruitChoices.IndexOf(hero);
		if (num < 0 || num >= state.RecruitChoiceReasons.Count)
		{
			return null;
		}
		return state.RecruitChoiceReasons[num];
	}

	private async Task LoadWhatsNewAsync()
	{
		try
		{
			whatsNewDismissed = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "endeavor-whats-new-2026-11" }) == "1";
		}
		catch
		{
			whatsNewDismissed = false;
		}
	}

	private async Task DismissWhatsNew()
	{
		whatsNewDismissed = true;
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "endeavor-whats-new-2026-11", "1");
		}
		catch
		{
		}
	}

	private RenderFragment PoolPreviewButtons(IEnumerable<EndeavorHeroDto> heroes)
	{
		return (RenderTreeBuilder __builder) =>
		{
			List<EndeavorHeroDto> list = heroes.Where((EndeavorHeroDto h) => !string.IsNullOrEmpty(h.Pack)).ToList();
			if (list.Count != 0)
			{
				__builder.OpenElement(1886, "div");
				__builder.AddAttribute(1887, "class", "sift");
				__builder.AddAttribute(1888, "style", "margin:var(--s-2) 0 0;gap:var(--s-2);align-items:center");
				__builder.AddMarkupContent(1889, "<span class=\"t-tiny t-ink-3\">Card pools:</span>");
				foreach (EndeavorHeroDto item in list)
				{
					EndeavorHeroDto hero = item;
					__builder.OpenComponent<Button>(1890);
					__builder.AddComponentParameter(1891, "Size", "sm");
					__builder.AddComponentParameter(1892, "Weight", "quiet");
					__builder.AddComponentParameter(1893, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ShowPool(hero))));
					__builder.AddAttribute(1894, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(1895, hero.Name);
					}));
					__builder.CloseComponent();
				}
				__builder.CloseElement();
			}
		};
	}

	private async Task ShowPool(EndeavorHeroDto hero)
	{
		poolPreview = hero;
		if (library != null || libraryLoading)
		{
			return;
		}
		libraryLoading = true;
		StateHasChanged();
		try
		{
			library = await Http.GetFromJsonAsync<EndeavorLibraryDto>("api/endeavor/library");
		}
		catch (Exception ex)
		{
			Console.WriteLine("Endeavor library failed to load: " + ex.Message);
		}
		finally
		{
			libraryLoading = false;
			StateHasChanged();
		}
	}

	private async Task TogglePool(string poolId)
	{
		openPoolId = ((openPoolId == poolId) ? null : poolId);
		if (openPoolId == null || library != null || libraryLoading)
		{
			return;
		}
		libraryLoading = true;
		try
		{
			library = await Http.GetFromJsonAsync<EndeavorLibraryDto>("api/endeavor/library");
		}
		catch (Exception ex)
		{
			Console.WriteLine("Endeavor library failed to load: " + ex.Message);
		}
		finally
		{
			libraryLoading = false;
			StateHasChanged();
		}
	}

	private async Task SetSalvage(string? poolId)
	{
		if (isBusy)
		{
			return;
		}
		isBusy = true;
		shopError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/endeavor/salvage", new EndeavorSalvageRequest
			{
				Pool = poolId
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				shopError = await httpResponseMessage.Content.ReadAsStringAsync();
			}
			else
			{
				state = await httpResponseMessage.Content.ReadFromJsonAsync<EndeavorStateDto>();
			}
		}
		catch (Exception ex)
		{
			shopError = "Error: " + ex.Message;
		}
		finally
		{
			isBusy = false;
		}
	}

	private async Task PickShopPool(string poolId)
	{
		shopPoolId = ((shopPoolId == poolId) ? null : poolId);
		if (shopPoolId == null || library != null || libraryLoading)
		{
			return;
		}
		libraryLoading = true;
		try
		{
			library = await Http.GetFromJsonAsync<EndeavorLibraryDto>("api/endeavor/library");
		}
		catch (Exception ex)
		{
			Console.WriteLine("Endeavor library failed to load: " + ex.Message);
		}
		finally
		{
			libraryLoading = false;
			StateHasChanged();
		}
	}

	private async Task BuyCrate()
	{
		if (isBusy)
		{
			return;
		}
		isBusy = true;
		shopError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsync("api/endeavor/shop/crate", null);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				shopError = await httpResponseMessage.Content.ReadAsStringAsync();
				return;
			}
			state = await httpResponseMessage.Content.ReadFromJsonAsync<EndeavorStateDto>();
			crateCards = state?.CrateCards ?? new List<EndeavorCardDto>();
			if (library != null)
			{
				library = await Http.GetFromJsonAsync<EndeavorLibraryDto>("api/endeavor/library");
			}
		}
		catch (Exception ex)
		{
			shopError = "Error: " + ex.Message;
		}
		finally
		{
			isBusy = false;
		}
	}

	private async Task BuyDirect(string cardId)
	{
		if (isBusy)
		{
			return;
		}
		isBusy = true;
		shopError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/endeavor/shop/buy-direct", new EndeavorShopBuyRequest
			{
				CardId = cardId
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				shopError = await httpResponseMessage.Content.ReadAsStringAsync();
				return;
			}
			state = await httpResponseMessage.Content.ReadFromJsonAsync<EndeavorStateDto>();
			library = await Http.GetFromJsonAsync<EndeavorLibraryDto>("api/endeavor/library");
		}
		catch (Exception ex)
		{
			shopError = "Error: " + ex.Message;
		}
		finally
		{
			isBusy = false;
		}
	}

	private ChallengeProgress? LadderRow(EndeavorScenarioDto o)
	{
		if (!ladderProgress.TryGetValue("vt-" + o.VtChallengeId, out ChallengeProgress value))
		{
			return null;
		}
		return value;
	}

	private bool LadderCleared(EndeavorScenarioDto o)
	{
		ChallengeProgress challengeProgress = LadderRow(o);
		if (challengeProgress != null)
		{
			if (!challengeProgress.WonStandard)
			{
				return challengeProgress.WonExpert;
			}
			return true;
		}
		return false;
	}

	private string LadderNote(EndeavorScenarioDto o)
	{
		if (!LadderCleared(o))
		{
			return "Not cleared on the ladder";
		}
		return "✓ Ladder cleared · " + LadderRow(o).BestLabel();
	}

	protected override async Task OnInitializedAsync()
	{
		await Recents.LoadAsync();
		try
		{
			ladderProgress = await LadderProgress.GetAllProgressAsync();
		}
		catch
		{
			ladderProgress = new Dictionary<string, ChallengeProgress>();
		}
		AuthenticationState authenticationState = await AuthState.GetAuthenticationStateAsync();
		isAuthenticated = authenticationState.User?.Identity?.IsAuthenticated == true;
		currentUserId = authenticationState.User?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;
		if (isAuthenticated)
		{
			await LoadStateAsync();
			await LoadWhatsNewAsync();
			await LoadSectionsAsync();
			await RestoreMissionAsync();
			rollVillainId = (await EndeavorMissionStorage.LoadRollVillainAsync(JS)) ?? "";
			if (RollVillain == null)
			{
				rollVillainId = "";
			}
		}
		loaded = true;
	}

	private async Task LoadStateAsync()
	{
		_ = 1;
		try
		{
			state = await Http.GetFromJsonAsync<EndeavorStateDto>("api/endeavor/state");
			if (state?.HasProfile ?? false)
			{
				try
				{
					progression = await Http.GetFromJsonAsync<PlayerProgressionDto>("api/progression");
					return;
				}
				catch
				{
					return;
				}
			}
		}
		catch (Exception ex)
		{
			loadError = "Error: " + ex.Message;
		}
	}

	private async Task CreateProfile()
	{
		if (selectedStarter == null || isBusy)
		{
			return;
		}
		isBusy = true;
		actionError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/endeavor/create", new CreateEndeavorProfileRequest
			{
				StarterHero = selectedStarter,
				StartingBand = startingBand,
				SecondHero = selectedSecond,
				AllowCustomHeroes = allowCustomHeroes
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				actionError = await httpResponseMessage.Content.ReadAsStringAsync();
				return;
			}
			state = await httpResponseMessage.Content.ReadFromJsonAsync<EndeavorStateDto>();
			try
			{
				progression = await Http.GetFromJsonAsync<PlayerProgressionDto>("api/progression");
			}
			catch
			{
			}
		}
		catch (Exception ex)
		{
			actionError = "Error: " + ex.Message;
		}
		finally
		{
			isBusy = false;
		}
	}

	private async Task Recruit(string hero)
	{
		if (isBusy)
		{
			return;
		}
		isBusy = true;
		actionError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/endeavor/recruit", new EndeavorRecruitRequest
			{
				Hero = hero
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				actionError = await httpResponseMessage.Content.ReadAsStringAsync();
			}
			else
			{
				state = await httpResponseMessage.Content.ReadFromJsonAsync<EndeavorStateDto>();
			}
		}
		catch (Exception ex)
		{
			actionError = "Error: " + ex.Message;
		}
		finally
		{
			isBusy = false;
		}
	}

	private async Task RecruitWildcard()
	{
		if (isBusy || string.IsNullOrEmpty(wildcardPick))
		{
			return;
		}
		isBusy = true;
		wildcardError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/endeavor/recruit-wildcard", new EndeavorRecruitRequest
			{
				Hero = wildcardPick
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				wildcardError = await httpResponseMessage.Content.ReadAsStringAsync();
				return;
			}
			state = await httpResponseMessage.Content.ReadFromJsonAsync<EndeavorStateDto>();
			wildcardPick = "";
		}
		catch (Exception ex)
		{
			wildcardError = "Error: " + ex.Message;
		}
		finally
		{
			isBusy = false;
		}
	}

	private async Task BuyCard(string cardId)
	{
		if (isBusy)
		{
			return;
		}
		isBusy = true;
		shopError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/endeavor/shop/buy", new EndeavorShopBuyRequest
			{
				CardId = cardId
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				shopError = await httpResponseMessage.Content.ReadAsStringAsync();
			}
			else
			{
				state = await httpResponseMessage.Content.ReadFromJsonAsync<EndeavorStateDto>();
			}
		}
		catch (Exception ex)
		{
			shopError = "Error: " + ex.Message;
		}
		finally
		{
			isBusy = false;
		}
	}

	private async Task RollScenario()
	{
		if (isBusy)
		{
			return;
		}
		isBusy = true;
		actionError = null;
		try
		{
			rollNotice = null;
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/endeavor/roll", new EndeavorRollRequest
			{
				VillainId = RollVillain?.Id
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				actionError = await httpResponseMessage.Content.ReadAsStringAsync();
				return;
			}
			briefing = await httpResponseMessage.Content.ReadFromJsonAsync<EndeavorBriefingDto>();
			rolled = null;
			EndeavorBriefingDto endeavorBriefingDto = briefing;
			if (endeavorBriefingDto != null)
			{
				List<EndeavorScenarioDto> options = endeavorBriefingDto.Options;
				if (options != null && options.Count == 0)
				{
					briefing = null;
					Endeavor endeavor = this;
					EndeavorVillainDto rollVillain = RollVillain;
					endeavor.rollNotice = ((rollVillain != null) ? ("No missions for " + rollVillain.Name + " at your clearance yet.") : "No missions available right now.");
				}
			}
			await SaveMissionAsync();
		}
		catch (Exception ex)
		{
			actionError = "Error: " + ex.Message;
		}
		finally
		{
			isBusy = false;
		}
	}

	private static int ReleaseIndex(string id)
	{
		if (_villainReleaseIndex == null)
		{
			_villainReleaseIndex = OfficialCatalog.Villains.Select((SimpleVillain v, int i) => (Id: v.Id, i: i)).GroupBy(((string Id, int i) x) => x.Id, StringComparer.OrdinalIgnoreCase).ToDictionary((IGrouping<string, (string Id, int i)> g) => g.Key, (IGrouping<string, (string Id, int i)> g) => g.First().i, StringComparer.OrdinalIgnoreCase);
		}
		if (!_villainReleaseIndex.TryGetValue(id, out var value))
		{
			return int.MaxValue;
		}
		return value;
	}

	private async Task RollVillainChanged()
	{
		rollNotice = null;
		await EndeavorMissionStorage.SaveRollVillainAsync(JS, rollVillainId);
	}

	private async Task SelectMission(EndeavorScenarioDto option)
	{
		rolled = option;
		actionError = null;
		chosenStandardTier = 1;
		chosenExpertTier = (option.IsExpert ? 1 : 0);
		await SaveMissionAsync();
	}

	private async Task BackToBriefing()
	{
		rolled = null;
		actionError = null;
		await SaveMissionAsync();
	}

	private async Task HandleDeckKeyUp(KeyboardEventArgs e)
	{
		if (e.Key == "Enter")
		{
			await ValidateDeck();
		}
	}

	private async Task ClearDeck()
	{
		deckValidation = null;
		validatedDeckId = null;
		deckInput = "";
		await SaveMissionAsync();
	}

	private async Task UseRecentDeck(RecentDecksService.RecentDeck recent)
	{
		deckInput = recent.Id.ToString();
		await ValidateDeck();
	}

	private async Task DeckPicked(string reference)
	{
		deckInput = reference ?? "";
		if (!string.IsNullOrWhiteSpace(deckInput))
		{
			await ValidateDeck();
		}
	}

	private async Task ValidateDeck()
	{
		actionError = null;
		if (!MarvelCdbDeckInput.TryExtractDeckId(deckInput, out var deckId))
		{
			actionError = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).";
			return;
		}
		isBusy = true;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", new ValidateDeckRequest
			{
				DeckId = deckId,
				Endeavor = true
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				actionError = "Failed to validate deck";
				return;
			}
			DeckValidationResponse validation = await httpResponseMessage.Content.ReadFromJsonAsync<DeckValidationResponse>();
			if (validation == null || !validation.IsValid)
			{
				Endeavor endeavor = this;
				object obj = validation?.Error;
				if (obj == null)
				{
					obj = ((validation != null && validation.Errors.Count > 0) ? string.Join(" ", validation.Errors) : "Invalid deck");
				}
				endeavor.actionError = (string?)obj;
			}
			else
			{
				deckValidation = validation;
				validatedDeckId = deckId;
				await SaveMissionAsync();
				await Recents.RememberAsync(deckId, validation.HeroName, validation.Aspect, validation.Aspect2, validation.DeckName);
			}
		}
		catch (Exception ex)
		{
			actionError = "Error: " + ex.Message;
		}
		finally
		{
			isBusy = false;
		}
	}

	private bool HeroLooksUnlocked(string? heroName)
	{
		if (state == null || string.IsNullOrEmpty(heroName))
		{
			return true;
		}
		string norm = Norm(heroName);
		return state.UnlockedHeroes.Any((string h) => Norm(h) == norm);
		static string Norm(string s)
		{
			return new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
		}
	}

	private static IEnumerable<string> OrderedModules(EndeavorScenarioDto mission)
	{
		return mission.ModuleNames.OrderByDescending((string m) => mission.RequiredModuleNames.Contains(m));
	}

	private async Task LaunchMission()
	{
		if (rolled == null)
		{
			return;
		}
		DeckValidationResponse? deckValidationResponse = deckValidation;
		if (deckValidationResponse == null || !deckValidationResponse.IsValid || !validatedDeckId.HasValue || isBusy)
		{
			return;
		}
		isBusy = true;
		actionError = null;
		try
		{
			if (endeavorFriends > 0)
			{
				if (extraSeats.Count > 0)
				{
					actionError = "An Endeavor table seats one hero per person: remove the extra hand or the friend.";
					return;
				}
				string tableId = await TableLauncher.OpenAsync(GameApi, "Endeavor - " + rolled.VillainName, rolled.VillainId, new List<string>(), (chosenExpertTier > 0) ? "Expert" : "Standard", deckValidation.HeroName ?? "", deckValidation.Aspect, validatedDeckId, null, null, endeavorFriends, rolled.VtChallengeId, rolled.IsExpert, chosenStandardTier, chosenExpertTier);
				if (tableId == null)
				{
					actionError = "Could not open the table.";
					return;
				}
				await EndeavorMissionStorage.ClearAsync(JS);
				Navigation.NavigateTo("/game/" + tableId);
				return;
			}
			PlayPresetChallengeRequest request = new PlayPresetChallengeRequest
			{
				Name = "Endeavor - " + deckValidation.HeroName + " vs " + rolled.VillainName,
				HeroId = (deckValidation.HeroName ?? ""),
				VillainId = rolled.VillainId,
				ModuleIds = new List<string>(),
				Difficulty = ((chosenExpertTier > 0) ? "Expert" : "Standard"),
				DeckId = validatedDeckId,
				Aspect = deckValidation.Aspect,
				EndeavorVtChallengeId = rolled.VtChallengeId,
				EndeavorExpert = rolled.IsExpert,
				EndeavorStandardTier = chosenStandardTier,
				EndeavorExpertTier = chosenExpertTier,
				ExtraSeats = extraSeats
			};
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/play-preset", request);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				actionError = await httpResponseMessage.Content.ReadAsStringAsync();
				return;
			}
			PresetChallengeResponse result = await httpResponseMessage.Content.ReadFromJsonAsync<PresetChallengeResponse>();
			if (result == null || string.IsNullOrEmpty(result.GameSessionId))
			{
				actionError = "Failed to create game";
				return;
			}
			await LastGameSetupStorage.SaveAsync(JS, result.GameSessionId, request);
			await EndeavorMissionStorage.ClearAsync(JS);
			Navigation.NavigateTo("/game/" + result.GameSessionId);
		}
		catch (Exception ex)
		{
			actionError = "Error: " + ex.Message;
		}
		finally
		{
			isBusy = false;
		}
	}

	private static string RatingClass(int rating)
	{
		return Math.Clamp(rating, 0, 4).ToString();
	}

	private static string AspectClass(string? aspect)
	{
		return aspect?.ToLowerInvariant() switch
		{
			"aggression" => "asp-aggression",
			"justice" => "asp-justice",
			"leadership" => "asp-leadership",
			"protection" => "asp-protection",
			"pool" => "asp-pool",
			_ => "asp-basic",
		};
	}

	private static string RatingLabel(int rating)
	{
		if (rating > 0)
		{
			return rating switch
			{
				1 => "Agent (+1)",
				2 => "Veteran (+2)",
				3 => "Elite (+3)",
				_ => "Legendary (+4)",
			};
		}
		return $"Recruit ({rating})";
	}
}
