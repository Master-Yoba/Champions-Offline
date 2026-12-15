using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.Home.V2;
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

[AllowAnonymous]
[Route("/achievements")]
[Route("/trophy")]
public class Achievements : ComponentBase
{
	private class ValidateDeckRequest
	{
		public long? DeckId { get; set; }
	}

	private class DeckValidationResponse
	{
		public bool IsValid { get; set; }

		public string? Error { get; set; }

		public string? HeroName { get; set; }

		public string? Aspect { get; set; }

		public string? Aspect2 { get; set; }

		public string? DeckName { get; set; }
	}

	private class PlayPresetChallengeRequest
	{
		public string Name { get; set; } = "";

		public string HeroId { get; set; } = "";

		public string VillainId { get; set; } = "";

		public List<string> ModuleIds { get; set; } = new List<string>();

		public string Difficulty { get; set; } = "Standard";

		public long? DeckId { get; set; }

		public string? Aspect { get; set; }

		public string? MainSchemeStage1 { get; set; }

		public string? MainSchemeStage2 { get; set; }

		public List<SeatSetup> ExtraSeats { get; set; } = new List<SeatSetup>();
	}

	private class PresetChallengeResponse
	{
		public string GameSessionId { get; set; } = "";
	}

	private class VillainGroup
	{
		public string Villain { get; set; } = "";

		public List<VTChallenge> Challenges { get; set; } = new List<VTChallenge>();

		public int BeatenCount { get; set; }

		public int TotalCount { get; set; }
	}

	private class RecentEntry
	{
		public string Date { get; set; } = "";

		public VTChallenge Challenge { get; set; }
	}

	private static readonly List<string> StandardOptions = new List<string> { "Standard I", "Standard II", "Standard III" };

	private static readonly List<string> ExpertOptions = new List<string> { "Expert I", "Expert II" };

	private bool isLoading = true;

	private List<VTChallenge> allChallenges = new List<VTChallenge>();

	private HashSet<string> beatenSet = new HashSet<string>();

	private List<VillainGroup> groupedByVillain = new List<VillainGroup>();

	private List<RecentEntry> recentBeaten = new List<RecentEntry>();

	private int beatenCount;

	private int totalCount;

	private string activeFilter = "all";

	private string tierClass = "none";

	private string tierLabel = "TIER";

	private string tierName = "Newcomer";

	private int nextTierTarget = 5;

	private VTChallenge? playingChallenge;

	private string playDeckIdInput = "";

	private string playStandard = "Standard I";

	private string playExpert = "";

	private string? playError;

	private bool isStartingPlay;

	private const string ExpandedVillainsKey = "trophy-expanded-villains";

	private HashSet<string> expandedVillains = new HashSet<string>();

	private List<SeatSetup> playExtraSeats = new List<SeatSetup>();

	private int playFriends;

	private string SupportSurface
	{
		get
		{
			if (!Ui.IsV2)
			{
				return "achievements-v1";
			}
			return "achievements-v2";
		}
	}

	[Inject]
	private SupportTracker Tracker { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private RecentDecksService Recents { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private CustomContentFilter Custom { get; set; }

	[Inject]
	private DailyChallengeService DailyService { get; set; }

	[Inject]
	private DifficultyPreferenceService DifficultyPrefs { get; set; }

	[Inject]
	private ChallengeProgressService ProgressService { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Trophy case · Marvel Champions");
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
			__builder.AddMarkupContent(18, "<div><div class=\"page__eyebrow\">Your collection</div>\n        <h1 class=\"page__title\">Trophy case</h1>\n        <p class=\"t-small t-ink-3\">Daily and weekly challenges beaten</p></div>");
			if (!isLoading)
			{
				__builder.OpenElement(19, "div");
				__builder.AddAttribute(20, "class", "cyc__score");
				__builder.OpenElement(21, "span");
				__builder.AddAttribute(22, "class", "t-num t-num--xl");
				__builder.AddContent(23, beatenCount);
				__builder.CloseElement();
				__builder.AddMarkupContent(24, "\n          ");
				__builder.OpenElement(25, "span");
				__builder.AddAttribute(26, "class", "t-label");
				__builder.AddContent(27, "beaten of ");
				__builder.AddContent(28, totalCount);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (isLoading)
			{
				__builder.AddMarkupContent(29, "<p class=\"t-prose t-ink-3\">Loading your collection…</p>");
			}
			else
			{
				__builder.OpenElement(30, "div");
				__builder.AddAttribute(31, "class", "cyc__bar");
				__builder.OpenElement(32, "i");
				__builder.AddAttribute(33, "style", $"width:{((totalCount > 0) ? (beatenCount * 100 / totalCount) : 0)}%");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(34, "div");
				__builder.AddAttribute(35, "class", "cyc__tier");
				__builder.OpenElement(36, "span");
				__builder.AddAttribute(37, "class", "cyc__tierbadge tier-" + tierClass);
				__builder.AddContent(38, tierLabel);
				__builder.CloseElement();
				__builder.AddMarkupContent(39, "\n        ");
				__builder.OpenElement(40, "span");
				__builder.AddAttribute(41, "class", "cyc__tiername");
				__builder.AddContent(42, tierName);
				__builder.CloseElement();
				__builder.AddMarkupContent(43, "\n        ");
				__builder.OpenElement(44, "span");
				__builder.AddAttribute(45, "class", "t-small t-ink-3");
				__builder.AddContent(46, (nextTierTarget > 0) ? $"{nextTierTarget - beatenCount} to next tier" : "Top tier reached");
				__builder.CloseElement();
				__builder.AddMarkupContent(47, "\n        ");
				__builder.AddMarkupContent(48, "<a class=\"cyc__records t-label\" href=\"/records\">Personal records</a>");
				__builder.CloseElement();
				if (recentBeaten.Count > 0)
				{
					__builder.AddMarkupContent(49, "<h2 class=\"cyc__sub t-label t-label--lg\">Recently beaten</h2>\n        ");
					__builder.OpenElement(50, "ul");
					__builder.AddAttribute(51, "class", "chal chal--flat");
					foreach (RecentEntry item3 in recentBeaten)
					{
						RecentEntry e = item3;
						__builder.OpenElement(52, "li");
						__builder.OpenElement(53, "button");
						__builder.AddAttribute(54, "type", "button");
						__builder.AddAttribute(55, "class", "chal__row is-beaten");
						__builder.AddAttribute(56, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PlayChallenge(e.Challenge)));
						__builder.OpenElement(57, "span");
						__builder.AddAttribute(58, "class", "chal__mark");
						__builder.AddAttribute(59, "aria-hidden", "true");
						__builder.OpenComponent<Glyph>(60);
						__builder.AddComponentParameter(61, "Name", "victory");
						__builder.AddComponentParameter(62, "Size", RuntimeHelpers.TypeCheck(15));
						__builder.CloseComponent();
						__builder.CloseElement();
						__builder.AddMarkupContent(63, "\n                ");
						__builder.OpenElement(64, "span");
						__builder.AddAttribute(65, "class", "chal__body");
						__builder.OpenElement(66, "span");
						__builder.AddAttribute(67, "class", "chal__name");
						__builder.AddContent(68, e.Challenge.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(69, "\n                  ");
						__builder.OpenElement(70, "span");
						__builder.AddAttribute(71, "class", "chal__meta t-tiny t-ink-3");
						__builder.AddContent(72, e.Challenge.Villain);
						__builder.AddContent(73, " · ");
						__builder.AddContent(74, e.Date);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(75, "\n                ");
						__builder.AddMarkupContent(76, "<span class=\"chal__go t-label\">Play again</span>");
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.OpenElement(77, "div");
				__builder.AddAttribute(78, "class", "cyc__filters");
				__builder.AddAttribute(79, "role", "tablist");
				__builder.AddAttribute(80, "aria-label", "Show");
				(string, string)[] array = new (string, string)[3]
				{
					("all", "All"),
					("unbeaten", "Not yet beaten"),
					("beaten", "Beaten")
				};
				for (int num = 0; num < array.Length; num++)
				{
					(string, string) tuple = array[num];
					string item = tuple.Item1;
					string item2 = tuple.Item2;
					string k = item;
					__builder.OpenElement(81, "button");
					__builder.AddAttribute(82, "type", "button");
					__builder.AddAttribute(83, "role", "tab");
					__builder.AddAttribute(84, "aria-selected", activeFilter == k);
					__builder.AddAttribute(85, "class", "cyc__filter " + ((activeFilter == k) ? "is-on" : ""));
					__builder.AddAttribute(86, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						activeFilter = k;
					}));
					__builder.AddContent(87, item2);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(88, "<h2 class=\"cyc__sub t-label t-label--lg\">By villain</h2>");
				if (!groupedByVillain.SelectMany((VillainGroup villainGroup) => FilterChallenges(villainGroup.Challenges)).Any())
				{
					__builder.OpenElement(89, "p");
					__builder.AddAttribute(90, "class", "t-prose t-ink-3");
					__builder.AddContent(91, (activeFilter == "beaten") ? "You haven't beaten any of these yet." : "You've beaten all of them.");
					__builder.CloseElement();
				}
				__builder.OpenElement(92, "div");
				__builder.AddAttribute(93, "class", "cyc__groups");
				foreach (VillainGroup item4 in groupedByVillain)
				{
					List<VTChallenge> list = FilterChallenges(item4.Challenges);
					if (list.Count == 0)
					{
						continue;
					}
					VillainGroup g = item4;
					bool flag = g.BeatenCount == g.TotalCount;
					__builder.OpenElement(94, "details");
					__builder.AddAttribute(95, "class", "vil");
					__builder.AddAttribute(96, "open", expandedVillains.Contains(g.Villain));
					__builder.OpenElement(97, "summary");
					__builder.AddAttribute(98, "class", "vil__sum");
					__builder.AddAttribute(99, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleVillain(g.Villain)));
					__builder.AddEventPreventDefaultAttribute(100, "onclick", value: true);
					__builder.OpenComponent<Glyph>(101);
					__builder.AddComponentParameter(102, "Name", "chevron-right");
					__builder.AddComponentParameter(103, "Size", RuntimeHelpers.TypeCheck(14));
					__builder.AddComponentParameter(104, "Class", "vil__caret");
					__builder.CloseComponent();
					__builder.AddMarkupContent(105, "\n              ");
					__builder.OpenElement(106, "span");
					__builder.AddAttribute(107, "class", "vil__name");
					__builder.AddContent(108, g.Villain);
					__builder.CloseElement();
					__builder.AddMarkupContent(109, "\n              ");
					__builder.OpenElement(110, "span");
					__builder.AddAttribute(111, "class", "vil__bar");
					__builder.OpenElement(112, "i");
					__builder.AddAttribute(113, "style", $"width:{((g.TotalCount > 0) ? (g.BeatenCount * 100 / g.TotalCount) : 0)}%");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(114, "\n              ");
					__builder.OpenElement(115, "span");
					__builder.AddAttribute(116, "class", "vil__count t-num " + (flag ? "is-complete" : ""));
					__builder.AddContent(117, g.BeatenCount);
					__builder.OpenElement(118, "span");
					__builder.AddAttribute(119, "class", "t-num__of");
					__builder.AddContent(120, "/");
					__builder.AddContent(121, g.TotalCount);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(122, "\n            ");
					__builder.OpenElement(123, "ul");
					__builder.AddAttribute(124, "class", "chal");
					foreach (VTChallenge item5 in list)
					{
						VTChallenge c = item5;
						bool flag2 = beatenSet.Contains(c.Id);
						__builder.OpenElement(125, "li");
						__builder.OpenElement(126, "button");
						__builder.AddAttribute(127, "type", "button");
						__builder.AddAttribute(128, "class", "chal__row " + (flag2 ? "is-beaten" : ""));
						__builder.AddAttribute(129, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PlayChallenge(c)));
						__builder.OpenElement(130, "span");
						__builder.AddAttribute(131, "class", "chal__mark");
						__builder.AddAttribute(132, "aria-hidden", "true");
						if (flag2)
						{
							__builder.OpenComponent<Glyph>(133);
							__builder.AddComponentParameter(134, "Name", "check");
							__builder.AddComponentParameter(135, "Size", RuntimeHelpers.TypeCheck(15));
							__builder.CloseComponent();
						}
						__builder.CloseElement();
						__builder.AddMarkupContent(136, "\n                    ");
						__builder.OpenElement(137, "span");
						__builder.AddAttribute(138, "class", "chal__body");
						__builder.OpenElement(139, "span");
						__builder.AddAttribute(140, "class", "chal__name");
						__builder.AddContent(141, c.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(142, "\n                      ");
						__builder.OpenElement(143, "span");
						__builder.AddAttribute(144, "class", "chal__meta t-tiny t-ink-3");
						__builder.AddContent(145, c.Villain);
						if (c.Modules.Any())
						{
							__builder.AddContent(146, " · ");
							__builder.AddContent(147, string.Join(", ", c.Modules));
						}
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(148, "\n                    ");
						__builder.AddMarkupContent(149, "<span class=\"chal__go t-label\">Play</span>");
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.OpenElement(150, "p");
				__builder.AddAttribute(151, "class", "cyc__support t-small t-ink-3");
				__builder.AddMarkupContent(152, "\n        Offline Edition is free and runs locally.\n        ");
				__builder.OpenElement(153, "a");
				__builder.AddAttribute(154, "href", "#");
				__builder.AddAttribute(155, "target", "_blank");
				__builder.AddAttribute(156, "rel", "noopener");
				__builder.AddAttribute(157, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)TrackSupportClick));
				__builder.AddContent(158, "Support development");
				__builder.CloseElement();
				__builder.AddMarkupContent(159, "\n        if it has been worth something to you.\n      ");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenComponent<Sheet>(160);
			__builder.AddComponentParameter(161, "Open", RuntimeHelpers.TypeCheck(playingChallenge != null));
			__builder.AddComponentParameter(162, "Title", RuntimeHelpers.TypeCheck(playingChallenge?.Name ?? ""));
			__builder.AddComponentParameter(163, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)CancelPlay)));
			__builder.AddAttribute(164, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				if (playingChallenge != null)
				{
					renderTreeBuilder.OpenElement(165, "p");
					renderTreeBuilder.AddAttribute(166, "class", "rotate__line");
					renderTreeBuilder.OpenElement(167, "span");
					renderTreeBuilder.AddAttribute(168, "class", "rotate__villain");
					renderTreeBuilder.AddContent(169, playingChallenge.Villain);
					renderTreeBuilder.CloseElement();
					if (playingChallenge.Modules.Any())
					{
						renderTreeBuilder.OpenElement(170, "span");
						renderTreeBuilder.AddAttribute(171, "class", "t-ink-3");
						renderTreeBuilder.AddContent(172, " with ");
						renderTreeBuilder.AddContent(173, string.Join(", ", playingChallenge.Modules));
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
					if (!string.IsNullOrWhiteSpace(playingChallenge.Notes))
					{
						renderTreeBuilder.OpenElement(174, "p");
						renderTreeBuilder.AddAttribute(175, "class", "t-small t-ink-2");
						renderTreeBuilder.AddAttribute(176, "style", "margin-top:var(--s-2)");
						renderTreeBuilder.AddContent(177, playingChallenge.Notes);
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.OpenComponent<StartLine>(178);
					renderTreeBuilder.AddComponentParameter(179, "Deck", RuntimeHelpers.TypeCheck(playDeckIdInput));
					renderTreeBuilder.AddComponentParameter(180, "DeckChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
					{
						playDeckIdInput = v;
					})));
					renderTreeBuilder.AddComponentParameter(181, "ExtraSeats", RuntimeHelpers.TypeCheck(playExtraSeats));
					renderTreeBuilder.AddComponentParameter(182, "ExtraSeatsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (List<SeatSetup> v) =>
					{
						playExtraSeats = v;
					})));
					renderTreeBuilder.AddComponentParameter(183, "Friends", RuntimeHelpers.TypeCheck(playFriends));
					renderTreeBuilder.AddComponentParameter(184, "FriendsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (int v) =>
					{
						playFriends = v;
					})));
					renderTreeBuilder.AddComponentParameter(185, "Standard", RuntimeHelpers.TypeCheck(playStandard));
					renderTreeBuilder.AddComponentParameter(186, "StandardChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
					{
						playStandard = v;
					})));
					renderTreeBuilder.AddComponentParameter(187, "Expert", RuntimeHelpers.TypeCheck(playExpert));
					renderTreeBuilder.AddComponentParameter(188, "ExpertChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
					{
						playExpert = v;
					})));
					renderTreeBuilder.AddComponentParameter(189, "StandardOptions", RuntimeHelpers.TypeCheck(StandardOptions));
					renderTreeBuilder.AddComponentParameter(190, "ExpertOptions", RuntimeHelpers.TypeCheck(ExpertOptions));
					renderTreeBuilder.AddComponentParameter(191, "Busy", RuntimeHelpers.TypeCheck(isStartingPlay));
					renderTreeBuilder.AddAttribute(192, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.OpenComponent<Button>(193);
						renderTreeBuilder2.AddComponentParameter(194, "Weight", "primary");
						renderTreeBuilder2.AddComponentParameter(195, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LaunchVtChallenge)));
						renderTreeBuilder2.AddComponentParameter(196, "Disabled", RuntimeHelpers.TypeCheck(isStartingPlay || string.IsNullOrWhiteSpace(playDeckIdInput)));
						renderTreeBuilder2.AddAttribute(197, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
						{
							renderTreeBuilder3.AddContent(198, isStartingPlay ? "Starting…" : "Play it");
						}));
						renderTreeBuilder2.CloseComponent();
						renderTreeBuilder2.AddMarkupContent(199, "\n      ");
						renderTreeBuilder2.OpenComponent<Button>(200);
						renderTreeBuilder2.AddComponentParameter(201, "Weight", "quiet");
						renderTreeBuilder2.AddComponentParameter(202, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)CancelPlay)));
						renderTreeBuilder2.AddComponentParameter(203, "Disabled", RuntimeHelpers.TypeCheck(isStartingPlay));
						renderTreeBuilder2.AddAttribute(204, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
						{
							renderTreeBuilder3.AddContent(205, "Cancel");
						}));
						renderTreeBuilder2.CloseComponent();
					}));
					renderTreeBuilder.CloseComponent();
					if (!string.IsNullOrEmpty(playError))
					{
						renderTreeBuilder.OpenElement(206, "p");
						renderTreeBuilder.AddAttribute(207, "class", "t-small t-danger");
						renderTreeBuilder.AddContent(208, playError);
						renderTreeBuilder.CloseElement();
					}
				}
			}));
			__builder.CloseComponent();
			return;
		}
		__builder.OpenElement(209, "div");
		__builder.AddAttribute(210, "class", "achievements-page");
		__builder.OpenElement(211, "nav");
		__builder.AddAttribute(212, "class", "top-nav");
		__builder.OpenElement(213, "button");
		__builder.AddAttribute(214, "class", "back-button");
		__builder.AddAttribute(215, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Navigation.NavigateTo("/test");
		}));
		__builder.AddMarkupContent(216, "<svg width=\"20\" height=\"20\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\"><path d=\"M19 12H5M12 19l-7-7 7-7\"></path></svg>\n            ");
		__builder.AddMarkupContent(217, "<span>Back</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(218, "\n        ");
		__builder.AddMarkupContent(219, "<span class=\"nav-title\">Achievements</span>\n        <div class=\"nav-spacer\"></div>");
		__builder.CloseElement();
		__builder.AddMarkupContent(220, "\n\n    ");
		__builder.OpenElement(221, "div");
		__builder.AddAttribute(222, "class", "page-content");
		__builder.AddMarkupContent(223, "<header class=\"page-header\"><div class=\"header-badge\">YOUR COLLECTION</div>\n            <h1>Trophy Case</h1>\n            <p class=\"header-subtitle\">Daily and weekly challenges beaten</p>\n            <div class=\"page-header-links\"><a href=\"/records\" class=\"page-header-link\">View personal records →</a></div></header>");
		if (isLoading)
		{
			__builder.AddMarkupContent(224, "<div class=\"loading\">Loading your collection…</div>");
		}
		else
		{
			__builder.OpenElement(225, "section");
			__builder.AddAttribute(226, "class", "stats-grid");
			__builder.OpenElement(227, "div");
			__builder.AddAttribute(228, "class", "stat-card");
			__builder.OpenElement(229, "div");
			__builder.AddAttribute(230, "class", "stat-num");
			__builder.AddContent(231, beatenCount);
			__builder.CloseElement();
			__builder.AddMarkupContent(232, "\n                    ");
			__builder.OpenElement(233, "div");
			__builder.AddAttribute(234, "class", "stat-label");
			__builder.AddContent(235, "of ");
			__builder.AddContent(236, totalCount);
			__builder.AddContent(237, " challenges");
			__builder.CloseElement();
			__builder.AddMarkupContent(238, "\n                    ");
			__builder.OpenElement(239, "div");
			__builder.AddAttribute(240, "class", "stat-bar");
			__builder.OpenElement(241, "div");
			__builder.AddAttribute(242, "class", "stat-bar-fill");
			__builder.AddAttribute(243, "style", "width: " + ((totalCount > 0) ? (beatenCount * 100 / totalCount) : 0) + "%");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(244, "\n                ");
			__builder.OpenElement(245, "div");
			__builder.AddAttribute(246, "class", "stat-card tier-" + tierClass);
			__builder.OpenElement(247, "div");
			__builder.AddAttribute(248, "class", "stat-tier-badge");
			__builder.AddContent(249, tierLabel);
			__builder.CloseElement();
			__builder.AddMarkupContent(250, "\n                    ");
			__builder.OpenElement(251, "div");
			__builder.AddAttribute(252, "class", "stat-tier-name");
			__builder.AddContent(253, tierName);
			__builder.CloseElement();
			__builder.AddMarkupContent(254, "\n                    ");
			__builder.OpenElement(255, "div");
			__builder.AddAttribute(256, "class", "stat-label");
			__builder.AddContent(257, (nextTierTarget > 0) ? $"{nextTierTarget - beatenCount} to next tier" : "Top tier reached");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(258, "div");
			__builder.AddAttribute(259, "class", "filter-tabs");
			__builder.OpenElement(260, "button");
			__builder.AddAttribute(261, "class", "filter-tab " + ((activeFilter == "all") ? "active" : ""));
			__builder.AddAttribute(262, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				activeFilter = "all";
			}));
			__builder.AddMarkupContent(263, "\n                    All ");
			__builder.OpenElement(264, "span");
			__builder.AddAttribute(265, "class", "filter-count");
			__builder.AddContent(266, totalCount);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(267, "\n                ");
			__builder.OpenElement(268, "button");
			__builder.AddAttribute(269, "class", "filter-tab " + ((activeFilter == "beaten") ? "active" : ""));
			__builder.AddAttribute(270, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				activeFilter = "beaten";
			}));
			__builder.AddMarkupContent(271, "\n                    Beaten ");
			__builder.OpenElement(272, "span");
			__builder.AddAttribute(273, "class", "filter-count");
			__builder.AddContent(274, beatenCount);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(275, "\n                ");
			__builder.OpenElement(276, "button");
			__builder.AddAttribute(277, "class", "filter-tab " + ((activeFilter == "unbeaten") ? "active" : ""));
			__builder.AddAttribute(278, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				activeFilter = "unbeaten";
			}));
			__builder.AddMarkupContent(279, "\n                    Remaining ");
			__builder.OpenElement(280, "span");
			__builder.AddAttribute(281, "class", "filter-count");
			__builder.AddContent(282, totalCount - beatenCount);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(283, "section");
			__builder.AddAttribute(284, "class", "villain-section");
			__builder.AddMarkupContent(285, "<h2 class=\"section-title\">By Villain</h2>\n                ");
			__builder.OpenElement(286, "div");
			__builder.AddAttribute(287, "class", "villain-grid");
			foreach (VillainGroup group in from villainGroup in groupedByVillain
				orderby villainGroup.BeatenCount descending, villainGroup.Villain
				select villainGroup)
			{
				List<VTChallenge> list2 = FilterChallenges(group.Challenges);
				if (list2.Count == 0)
				{
					continue;
				}
				__builder.OpenElement(288, "details");
				__builder.AddAttribute(289, "class", "villain-card");
				__builder.AddAttribute(290, "open", expandedVillains.Contains(group.Villain));
				__builder.OpenElement(291, "summary");
				__builder.AddAttribute(292, "class", "villain-summary");
				__builder.AddAttribute(293, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleVillain(group.Villain)));
				__builder.AddEventPreventDefaultAttribute(294, "onclick", value: true);
				__builder.OpenElement(295, "div");
				__builder.AddAttribute(296, "class", "villain-info");
				__builder.OpenElement(297, "span");
				__builder.AddAttribute(298, "class", "villain-name");
				__builder.AddContent(299, group.Villain);
				__builder.CloseElement();
				__builder.AddMarkupContent(300, "\n                                    ");
				__builder.OpenElement(301, "span");
				__builder.AddAttribute(302, "class", "villain-count " + ((group.BeatenCount == group.TotalCount) ? "complete" : ""));
				__builder.AddContent(303, group.BeatenCount);
				__builder.AddContent(304, " / ");
				__builder.AddContent(305, group.TotalCount);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(306, "\n                                ");
				__builder.OpenElement(307, "div");
				__builder.AddAttribute(308, "class", "villain-progress");
				__builder.OpenElement(309, "div");
				__builder.AddAttribute(310, "class", "villain-progress-fill");
				__builder.AddAttribute(311, "style", "width: " + ((group.TotalCount > 0) ? (group.BeatenCount * 100 / group.TotalCount) : 0) + "%");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(312, "\n                            ");
				__builder.OpenElement(313, "div");
				__builder.AddAttribute(314, "class", "challenge-list");
				foreach (VTChallenge ch in from vTChallenge in list2
					orderby vTChallenge.Difficulty, vTChallenge.Name
					select vTChallenge)
				{
					bool flag3 = beatenSet.Contains(ch.Id);
					__builder.OpenElement(315, "div");
					__builder.AddAttribute(316, "class", "challenge-row " + (flag3 ? "beaten" : ""));
					__builder.AddAttribute(317, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PlayChallenge(ch)));
					__builder.OpenElement(318, "div");
					__builder.AddAttribute(319, "class", "challenge-icon");
					__builder.AddContent(320, flag3 ? "✓" : "○");
					__builder.CloseElement();
					__builder.AddMarkupContent(321, "\n                                        ");
					__builder.OpenElement(322, "div");
					__builder.AddAttribute(323, "class", "challenge-info");
					__builder.OpenElement(324, "div");
					__builder.AddAttribute(325, "class", "challenge-name");
					__builder.AddContent(326, ch.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(327, "\n                                            ");
					__builder.OpenElement(328, "div");
					__builder.AddAttribute(329, "class", "challenge-meta");
					__builder.OpenElement(330, "span");
					__builder.AddAttribute(331, "class", "meta-tag difficulty");
					__builder.AddContent(332, FormatDifficulty(ch.Difficulty));
					__builder.CloseElement();
					__builder.AddMarkupContent(333, "\n                                                ");
					__builder.OpenElement(334, "span");
					__builder.AddAttribute(335, "class", "meta-modules");
					__builder.AddContent(336, string.Join(" + ", ch.Modules));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(337, "\n                                        ");
					__builder.AddMarkupContent(338, "<button class=\"challenge-play-btn\" title=\"Play this challenge\">&#9658;</button>");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			if (recentBeaten.Count > 0)
			{
				__builder.OpenElement(339, "section");
				__builder.AddAttribute(340, "class", "recent-section");
				__builder.AddMarkupContent(341, "<h2 class=\"section-title\">Recently Beaten</h2>\n                    ");
				__builder.OpenElement(342, "div");
				__builder.AddAttribute(343, "class", "recent-list");
				foreach (RecentEntry entry in recentBeaten)
				{
					__builder.OpenElement(344, "div");
					__builder.AddAttribute(345, "class", "recent-row");
					__builder.AddMarkupContent(346, "<span class=\"recent-icon\">&#127942;</span>\n                                ");
					__builder.OpenElement(347, "div");
					__builder.AddAttribute(348, "class", "recent-info");
					__builder.OpenElement(349, "div");
					__builder.AddAttribute(350, "class", "recent-name");
					__builder.AddContent(351, entry.Challenge.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(352, "\n                                    ");
					__builder.OpenElement(353, "div");
					__builder.AddAttribute(354, "class", "recent-sub");
					__builder.AddContent(355, entry.Challenge.Villain);
					__builder.AddContent(356, " · ");
					__builder.AddContent(357, entry.Date);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(358, "\n                                ");
					__builder.OpenElement(359, "button");
					__builder.AddAttribute(360, "class", "challenge-play-btn");
					__builder.AddAttribute(361, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PlayChallenge(entry.Challenge)));
					__builder.AddAttribute(362, "title", "Replay");
					__builder.AddContent(363, "↻");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(364, "section");
			__builder.AddAttribute(365, "class", "kofi-closer");
			__builder.OpenElement(366, "div");
			__builder.AddAttribute(367, "class", "kofi-closer-content");
			__builder.AddMarkupContent(368, "<span class=\"kofi-closer-icon\">&#9749;</span>\n                    ");
			__builder.AddMarkupContent(369, "<div class=\"kofi-closer-text\"><strong>Enjoying the collection?</strong>\n                        <p>Marvel Champions: Offline Edition.</p></div>\n                    ");
			__builder.OpenElement(370, "a");
			__builder.AddAttribute(371, "class", "kofi-closer-btn");
			__builder.AddAttribute(372, "href", "#");
			__builder.AddAttribute(373, "target", "_blank");
			__builder.AddAttribute(374, "rel", "noopener");
			__builder.AddAttribute(375, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)TrackSupportClick));
			__builder.AddContent(376, "Buy me a coffee");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (playingChallenge != null)
		{
			__builder.OpenElement(377, "div");
			__builder.AddAttribute(378, "class", "launch-modal-backdrop");
			__builder.AddAttribute(379, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelPlay));
			__builder.OpenElement(380, "div");
			__builder.AddAttribute(381, "class", "launch-modal");
			__builder.AddEventStopPropagationAttribute(382, "onclick", value: true);
			__builder.OpenElement(383, "button");
			__builder.AddAttribute(384, "class", "launch-modal-close");
			__builder.AddAttribute(385, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelPlay));
			__builder.AddAttribute(386, "aria-label", "Close");
			__builder.AddContent(387, "×");
			__builder.CloseElement();
			__builder.AddMarkupContent(388, "\n                ");
			__builder.OpenElement(389, "div");
			__builder.AddAttribute(390, "class", "launch-modal-header");
			__builder.AddMarkupContent(391, "<div class=\"launch-eyebrow\">Play this challenge</div>\n                    ");
			__builder.OpenElement(392, "h2");
			__builder.AddAttribute(393, "class", "launch-title");
			__builder.AddContent(394, playingChallenge.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(395, "\n                    ");
			__builder.OpenElement(396, "p");
			__builder.AddAttribute(397, "class", "launch-matchup");
			__builder.AddContent(398, playingChallenge.Villain);
			if (playingChallenge.Modules.Any())
			{
				__builder.AddMarkupContent(399, "<span> with </span>");
				for (int num2 = 0; num2 < playingChallenge.Modules.Count; num2++)
				{
					__builder.OpenElement(400, "span");
					__builder.AddAttribute(401, "class", "launch-module");
					__builder.AddContent(402, playingChallenge.Modules[num2]);
					__builder.CloseElement();
					__builder.AddContent(403, (num2 < playingChallenge.Modules.Count - 1) ? " + " : "");
				}
			}
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(playingChallenge.Notes))
			{
				__builder.OpenElement(404, "p");
				__builder.AddAttribute(405, "class", "launch-notes");
				__builder.AddContent(406, playingChallenge.Notes);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(407, "\n                ");
			__builder.OpenElement(408, "div");
			__builder.AddAttribute(409, "class", "launch-modal-body");
			__builder.OpenElement(410, "div");
			__builder.AddAttribute(411, "class", "launch-row");
			__builder.OpenElement(412, "input");
			__builder.AddAttribute(413, "type", "text");
			__builder.AddAttribute(414, "inputmode", "numeric");
			__builder.AddAttribute(415, "class", "launch-deck-input");
			__builder.AddAttribute(416, "placeholder", "MarvelCDB or MC4DB deck ID or URL");
			__builder.AddAttribute(417, "disabled", isStartingPlay);
			__builder.AddAttribute(418, "value", BindConverter.FormatValue(playDeckIdInput));
			__builder.AddAttribute(419, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				playDeckIdInput = __value;
			}, playDeckIdInput));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(420, "\n                        ");
			__builder.OpenElement(421, "label");
			__builder.AddAttribute(422, "class", "launch-diff-label");
			__builder.AddMarkupContent(423, "<span>Standard</span>\n                            ");
			__builder.OpenElement(424, "select");
			__builder.AddAttribute(425, "class", "launch-diff-select");
			__builder.AddAttribute(426, "disabled", isStartingPlay);
			__builder.AddAttribute(427, "value", BindConverter.FormatValue(playStandard));
			__builder.AddAttribute(428, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				playStandard = __value;
			}, playStandard));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(429, "option");
			__builder.AddAttribute(430, "value", "Standard I");
			__builder.AddContent(431, "I");
			__builder.CloseElement();
			__builder.AddMarkupContent(432, "\n                                ");
			__builder.OpenElement(433, "option");
			__builder.AddAttribute(434, "value", "Standard II");
			__builder.AddContent(435, "II");
			__builder.CloseElement();
			__builder.AddMarkupContent(436, "\n                                ");
			__builder.OpenElement(437, "option");
			__builder.AddAttribute(438, "value", "Standard III");
			__builder.AddContent(439, "III");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(440, "\n                        ");
			__builder.OpenElement(441, "label");
			__builder.AddAttribute(442, "class", "launch-diff-label");
			__builder.AddMarkupContent(443, "<span>Expert</span>\n                            ");
			__builder.OpenElement(444, "select");
			__builder.AddAttribute(445, "class", "launch-diff-select");
			__builder.AddAttribute(446, "disabled", isStartingPlay);
			__builder.AddAttribute(447, "value", BindConverter.FormatValue(playExpert));
			__builder.AddAttribute(448, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				playExpert = __value;
			}, playExpert));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(449, "option");
			__builder.AddAttribute(450, "value");
			__builder.AddContent(451, "None");
			__builder.CloseElement();
			__builder.AddMarkupContent(452, "\n                                ");
			__builder.OpenElement(453, "option");
			__builder.AddAttribute(454, "value", "Expert I");
			__builder.AddContent(455, "I");
			__builder.CloseElement();
			__builder.AddMarkupContent(456, "\n                                ");
			__builder.OpenElement(457, "option");
			__builder.AddAttribute(458, "value", "Expert II");
			__builder.AddContent(459, "II");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(playError))
			{
				__builder.OpenElement(460, "div");
				__builder.AddAttribute(461, "class", "launch-error");
				__builder.AddContent(462, playError);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(463, "\n                ");
			__builder.OpenElement(464, "div");
			__builder.AddAttribute(465, "class", "launch-modal-footer");
			__builder.OpenElement(466, "button");
			__builder.AddAttribute(467, "class", "btn-secondary");
			__builder.AddAttribute(468, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelPlay));
			__builder.AddAttribute(469, "disabled", isStartingPlay);
			__builder.AddContent(470, "Cancel");
			__builder.CloseElement();
			__builder.AddMarkupContent(471, "\n                    ");
			__builder.OpenElement(472, "button");
			__builder.AddAttribute(473, "class", "btn-primary");
			__builder.AddAttribute(474, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LaunchVtChallenge));
			__builder.AddAttribute(475, "disabled", isStartingPlay || string.IsNullOrWhiteSpace(playDeckIdInput));
			__builder.AddContent(476, isStartingPlay ? "Starting..." : "Start");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(477, "<style>\n    .achievements-page { min-height: 100vh; background: #000; color: #fff; font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', 'Segoe UI', Roboto, sans-serif; -webkit-font-smoothing: antialiased; }\n    .top-nav { position: sticky; top: 0; z-index: 100; display: flex; align-items: center; justify-content: space-between; padding: 1rem 1.5rem; background: rgba(0,0,0,0.8); backdrop-filter: saturate(180%) blur(20px); border-bottom: 1px solid rgba(255,255,255,0.08); }\n    .back-button { display: flex; align-items: center; gap: 0.5rem; background: transparent; border: none; color: #f5f5f7; font-size: 1rem; cursor: pointer; padding: 0.5rem; margin: -0.5rem; border-radius: 8px; }\n    .back-button:hover { background: rgba(255,255,255,0.08); }\n    .nav-title { font-size: 1rem; font-weight: 600; }\n    .nav-spacer { width: 80px; }\n    .page-content { max-width: 1100px; margin: 0 auto; padding: 2rem 1.5rem 4rem; }\n    .page-header { text-align: center; margin-bottom: 3rem; }\n    .header-badge { display: inline-block; font-size: 0.7rem; font-weight: 600; letter-spacing: 0.15em; color: #ffd60a; margin-bottom: 0.75rem; }\n    .page-header h1 { font-size: 3rem; font-weight: 700; letter-spacing: -0.02em; margin: 0 0 0.5rem; background: linear-gradient(180deg, #fff 0%, #a1a1a6 100%); -webkit-background-clip: text; -webkit-text-fill-color: transparent; background-clip: text; }\n    .header-subtitle { font-size: 1.05rem; color: #86868b; margin: 0; }\n    .page-header-links { margin-top: 1rem; }\n    .page-header-link { color: #60a5fa; text-decoration: none; font-size: 0.9rem; font-weight: 600; }\n    .page-header-link:hover { color: #93c5fd; }\n    .loading { text-align: center; color: #86868b; padding: 4rem 0; }\n\n    /* Stats grid */\n    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 1rem; margin-bottom: 2.5rem; }\n    .stat-card { background: rgba(255,255,255,0.03); border: 1px solid rgba(255,255,255,0.08); border-radius: 16px; padding: 1.5rem; }\n    .stat-num { font-size: 2.75rem; font-weight: 700; color: #fff; line-height: 1; }\n    .stat-suffix { font-size: 1.25rem; font-weight: 600; color: #86868b; margin-left: 0.15rem; }\n    .stat-label { font-size: 0.85rem; color: #86868b; margin-top: 0.5rem; }\n    .stat-sub { font-size: 0.75rem; color: #86868b; margin-top: 0.25rem; }\n    .stat-bar { height: 6px; background: rgba(255,255,255,0.08); border-radius: 100px; margin-top: 0.75rem; overflow: hidden; }\n    .stat-bar-fill { height: 100%; background: linear-gradient(90deg, #38bdf8, #818cf8); transition: width 0.6s; }\n    .stat-tier-badge { display: inline-block; font-size: 0.65rem; font-weight: 700; letter-spacing: 0.12em; padding: 0.3rem 0.75rem; border-radius: 100px; margin-bottom: 0.6rem; }\n    .stat-tier-name { font-size: 1.5rem; font-weight: 700; color: #fff; line-height: 1; }\n    .stat-card.tier-bronze .stat-tier-badge { background: rgba(205, 127, 50, 0.2); color: #cd7f32; }\n    .stat-card.tier-silver .stat-tier-badge { background: rgba(192, 192, 192, 0.2); color: #c0c0c0; }\n    .stat-card.tier-gold .stat-tier-badge { background: rgba(255, 215, 0, 0.2); color: #ffd700; }\n    .stat-card.tier-legendary .stat-tier-badge { background: rgba(244, 114, 182, 0.25); color: #f472b6; }\n    .stat-card.tier-none .stat-tier-badge { background: rgba(142, 142, 147, 0.2); color: #8e8e93; }\n\n    /* Filter tabs */\n    .filter-tabs { display: flex; gap: 0.5rem; margin-bottom: 2rem; flex-wrap: wrap; }\n    .filter-tab { padding: 0.6rem 1.1rem; background: rgba(255,255,255,0.04); border: 1px solid rgba(255,255,255,0.08); border-radius: 100px; color: #86868b; font-size: 0.9rem; font-weight: 500; cursor: pointer; transition: all 0.2s; display: inline-flex; align-items: center; gap: 0.5rem; }\n    .filter-tab:hover { background: rgba(255,255,255,0.08); color: #f5f5f7; }\n    .filter-tab.active { background: rgba(255, 214, 10, 0.15); border-color: rgba(255, 214, 10, 0.4); color: #ffd60a; }\n    .filter-count { font-size: 0.75rem; opacity: 0.7; padding: 0.1rem 0.4rem; background: rgba(255,255,255,0.06); border-radius: 100px; }\n\n    .section-title { font-size: 1.25rem; font-weight: 600; color: #f5f5f7; margin: 0 0 1rem; }\n\n    /* Cycle progress mini cards */\n    .cycle-progress-section { margin-bottom: 3rem; }\n    .cycle-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(180px, 1fr)); gap: 0.75rem; }\n    .cycle-card-mini { background: rgba(255,255,255,0.03); border: 1px solid rgba(255,255,255,0.08); border-radius: 12px; padding: 0.85rem 1rem; cursor: pointer; transition: border-color 0.2s, background 0.2s; }\n    .cycle-card-mini:hover { background: rgba(255,255,255,0.05); border-color: rgba(255,255,255,0.18); }\n    .cycle-card-mini.tier-bronze    { border-color: rgba(205, 127,  50, 0.35); }\n    .cycle-card-mini.tier-silver    { border-color: rgba(192, 192, 192, 0.35); }\n    .cycle-card-mini.tier-gold      { border-color: rgba(255, 215,   0, 0.35); }\n    .cycle-card-mini.tier-legendary { border-color: rgba(244, 114, 182, 0.45); }\n    .cycle-card-top { display: flex; justify-content: space-between; align-items: center; margin-bottom: 0.2rem; }\n    .cycle-card-mini .cycle-label { font-size: 0.65rem; font-weight: 600; letter-spacing: 0.12em; text-transform: uppercase; color: #86868b; }\n    .cycle-tier-pill { font-size: 0.55rem; font-weight: 700; letter-spacing: 0.08em; padding: 0.15rem 0.45rem; border-radius: 100px; text-transform: uppercase; }\n    .cycle-tier-pill.tier-bronze    { background: rgba(205, 127,  50, 0.18); color: #d18a3a; }\n    .cycle-tier-pill.tier-silver    { background: rgba(192, 192, 192, 0.18); color: #d0d0d0; }\n    .cycle-tier-pill.tier-gold      { background: rgba(255, 215,   0, 0.18); color: #ffd700; }\n    .cycle-tier-pill.tier-legendary { background: rgba(244, 114, 182, 0.22); color: #f472b6; }\n    .cycle-tier-pill.tier-none      { background: rgba(142, 142, 147, 0.15); color: #aeaeb2; }\n    .cycle-card-mini .cycle-name { font-size: 0.95rem; font-weight: 600; color: #f5f5f7; margin: 0.2rem 0 0.6rem; }\n    .cycle-bar { height: 4px; background: rgba(255,255,255,0.08); border-radius: 100px; overflow: hidden; margin-bottom: 0.4rem; }\n    .cycle-bar-fill { height: 100%; transition: width 0.4s; }\n    .cycle-card-bottom { display: flex; justify-content: space-between; align-items: baseline; gap: 0.5rem; }\n    .cycle-count { font-size: 0.75rem; color: #86868b; }\n    .cycle-next { font-size: 0.65rem; color: #86868b; }\n    .cycle-card-mini.cycle1 .cycle-bar-fill { background: linear-gradient(90deg, #3b82f6, #60a5fa); }\n    .cycle-card-mini.cycle2 .cycle-bar-fill { background: linear-gradient(90deg, #ef4444, #f87171); }\n    .cycle-card-mini.cycle3 .cycle-bar-fill { background: linear-gradient(90deg, #bf5af2, #da8fff); }\n    .cycle-card-mini.cycle4 .cycle-bar-fill { background: linear-gradient(90deg, #ff9f0a, #ffd60a); }\n    .cycle-card-mini.cycle5 .cycle-bar-fill { background: linear-gradient(90deg, #ff453a, #ff6961); }\n    .cycle-card-mini.cycle6 .cycle-bar-fill { background: linear-gradient(90deg, #facc15, #fde68a); }\n    .cycle-card-mini.cycle7 .cycle-bar-fill { background: linear-gradient(90deg, #22c55e, #4ade80); }\n    .cycle-card-mini.cycle8 .cycle-bar-fill { background: linear-gradient(90deg, #a855f7, #c084fc); }\n    .cycle-card-mini.cycle9 .cycle-bar-fill { background: linear-gradient(90deg, #38bdf8, #7dd3fc); }\n    .cycle-card-mini.cycle10 .cycle-bar-fill { background: linear-gradient(90deg, #f472b6, #fb7185); }\n\n    /* Villain section */\n    .villain-section { margin-bottom: 3rem; }\n    .villain-grid { display: flex; flex-direction: column; gap: 0.5rem; }\n    .villain-card { background: rgba(255,255,255,0.03); border: 1px solid rgba(255,255,255,0.08); border-radius: 12px; overflow: hidden; }\n    .villain-card[open] { background: rgba(255,255,255,0.05); }\n    .villain-summary { padding: 1rem 1.25rem; cursor: pointer; user-select: none; list-style: none; }\n    .villain-summary::-webkit-details-marker { display: none; }\n    .villain-info { display: flex; justify-content: space-between; align-items: center; margin-bottom: 0.5rem; }\n    .villain-name { font-size: 1rem; font-weight: 600; color: #f5f5f7; }\n    .villain-count { font-size: 0.85rem; color: #86868b; padding: 0.2rem 0.6rem; background: rgba(255,255,255,0.05); border-radius: 100px; }\n    .villain-count.complete { background: rgba(52, 199, 89, 0.15); color: #34c759; }\n    .villain-progress { height: 4px; background: rgba(255,255,255,0.08); border-radius: 100px; overflow: hidden; }\n    .villain-progress-fill { height: 100%; background: linear-gradient(90deg, #facc15, #fb923c); transition: width 0.4s; }\n\n    .challenge-list { padding: 0 1.25rem 1rem; display: flex; flex-direction: column; gap: 0.4rem; }\n    .challenge-row { display: flex; align-items: center; gap: 0.85rem; padding: 0.6rem 0.75rem; background: rgba(0,0,0,0.25); border: 1px solid transparent; border-radius: 8px; cursor: pointer; transition: all 0.15s; }\n    .challenge-row:hover { background: rgba(255,255,255,0.06); border-color: rgba(255,255,255,0.12); }\n    .challenge-row.beaten { background: rgba(52, 199, 89, 0.08); border-color: rgba(52, 199, 89, 0.18); }\n    .challenge-icon { width: 22px; height: 22px; display: flex; align-items: center; justify-content: center; border-radius: 50%; background: rgba(255,255,255,0.08); color: #86868b; font-size: 0.85rem; font-weight: 700; flex-shrink: 0; }\n    .challenge-row.beaten .challenge-icon { background: #34c759; color: #fff; }\n    .challenge-info { flex: 1; min-width: 0; }\n    .challenge-name { font-size: 0.95rem; font-weight: 600; color: #f5f5f7; }\n    .challenge-meta { font-size: 0.75rem; color: #86868b; margin-top: 0.15rem; display: flex; gap: 0.5rem; align-items: center; flex-wrap: wrap; }\n    .meta-tag { padding: 0.1rem 0.45rem; border-radius: 4px; font-weight: 500; }\n    .meta-tag.difficulty { background: rgba(255, 159, 10, 0.12); color: #ffb347; }\n    .meta-modules { color: #86868b; }\n    .challenge-play-btn { background: rgba(56, 189, 248, 0.15); border: 1px solid rgba(56, 189, 248, 0.25); color: #38bdf8; width: 32px; height: 32px; border-radius: 8px; cursor: pointer; font-size: 0.8rem; flex-shrink: 0; transition: all 0.15s; }\n    .challenge-play-btn:hover { background: rgba(56, 189, 248, 0.25); transform: scale(1.05); }\n\n    /* Recent */\n    .recent-section { margin-bottom: 3rem; }\n    .recent-list { display: flex; flex-direction: column; gap: 0.5rem; }\n    .recent-row { display: flex; align-items: center; gap: 0.85rem; padding: 0.85rem 1rem; background: rgba(255,255,255,0.03); border: 1px solid rgba(255,255,255,0.08); border-radius: 12px; }\n    .recent-icon { font-size: 1.5rem; }\n    .recent-info { flex: 1; min-width: 0; }\n    .recent-name { font-size: 0.95rem; font-weight: 600; color: #f5f5f7; }\n    .recent-sub { font-size: 0.8rem; color: #86868b; margin-top: 0.15rem; }\n\n    /* Ko-fi closer */\n    .kofi-closer { margin-top: 2.5rem; background: linear-gradient(135deg, rgba(255, 159, 10, 0.12), rgba(255, 198, 99, 0.06)); border: 1px solid rgba(255, 159, 10, 0.25); border-radius: 16px; padding: 1.5rem; }\n    .kofi-closer-content { display: flex; align-items: center; gap: 1.25rem; flex-wrap: wrap; }\n    .kofi-closer-icon { font-size: 2rem; }\n    .kofi-closer-text { flex: 1; min-width: 200px; }\n    .kofi-closer-text strong { display: block; color: #fff; font-size: 1rem; margin-bottom: 0.25rem; }\n    .kofi-closer-text p { margin: 0; color: #a1a1a6; font-size: 0.9rem; line-height: 1.5; }\n    .kofi-closer-btn { padding: 0.7rem 1.25rem; background: linear-gradient(135deg, #ff9f0a, #ffb347); color: #1a1a1a; font-weight: 600; text-decoration: none; border-radius: 10px; font-size: 0.95rem; transition: transform 0.15s; flex-shrink: 0; }\n    .kofi-closer-btn:hover { transform: translateY(-1px); }\n\n    /* Play-this-challenge launcher modal */\n    .launch-modal-backdrop { position: fixed; inset: 0; background: rgba(0,0,0,0.7); backdrop-filter: blur(8px); display: flex; align-items: center; justify-content: center; z-index: 1000; padding: 1rem; }\n    .launch-modal { position: relative; width: 100%; max-width: 540px; background: linear-gradient(180deg, #1c1c1e 0%, #0a0a0a 100%); border: 1px solid rgba(255,255,255,0.12); border-radius: 20px; padding: 1.75rem 1.75rem 1.25rem; max-height: 90vh; overflow-y: auto; }\n    .launch-modal-close { position: absolute; top: 1rem; right: 1rem; width: 32px; height: 32px; border: none; background: rgba(255,255,255,0.08); color: #fff; border-radius: 50%; cursor: pointer; font-size: 1.4rem; line-height: 1; }\n    .launch-modal-close:hover { background: rgba(255,255,255,0.15); }\n    .launch-modal-header { padding-right: 2rem; margin-bottom: 1rem; }\n    .launch-eyebrow { font-size: 0.7rem; font-weight: 600; letter-spacing: 0.15em; color: #38bdf8; margin-bottom: 0.4rem; text-transform: uppercase; }\n    .launch-title { font-size: 1.5rem; font-weight: 700; margin: 0 0 0.4rem; color: #fff; }\n    .launch-matchup { color: #d1d1d6; margin: 0 0 0.4rem; font-size: 0.95rem; }\n    .launch-module { color: #ffd60a; font-weight: 500; }\n    .launch-notes { color: #86868b; font-size: 0.85rem; margin: 0.4rem 0 0; line-height: 1.4; }\n    .launch-modal-body { margin: 1rem 0; }\n    .launch-row { display: flex; gap: 0.6rem; align-items: center; flex-wrap: wrap; }\n    .launch-deck-input, .launch-diff-select { padding: 0.7rem 0.9rem; background: rgba(255,255,255,0.06); border: 1px solid rgba(255,255,255,0.15); border-radius: 10px; color: #fff; font-size: 0.95rem; font-family: inherit; }\n    .launch-deck-input { flex: 1 1 180px; min-width: 0; }\n    .launch-diff-label { display: inline-flex; align-items: center; gap: 0.4rem; color: rgba(255,255,255,0.75); font-size: 0.85rem; font-weight: 500; }\n    .launch-diff-label .launch-diff-select { padding: 0.55rem 0.7rem; }\n    .launch-deck-input:focus, .launch-diff-select:focus { outline: none; border-color: rgba(56,189,248,0.5); background: rgba(255,255,255,0.1); }\n    .launch-diff-select option { background: #1f2937; color: #fff; }\n    .launch-error { margin-top: 0.6rem; padding: 0.6rem 0.85rem; background: rgba(239,68,68,0.12); border: 1px solid rgba(239,68,68,0.3); border-radius: 8px; color: #fca5a5; font-size: 0.9rem; }\n    .launch-modal-footer { display: flex; gap: 0.75rem; justify-content: flex-end; margin-top: 1rem; }\n    .btn-primary { padding: 0.75rem 1.5rem; background: linear-gradient(135deg, #38bdf8, #818cf8); border: none; border-radius: 10px; color: #fff; font-size: 0.95rem; font-weight: 600; cursor: pointer; }\n    .btn-primary:hover:not(:disabled) { transform: translateY(-1px); box-shadow: 0 6px 20px rgba(56,189,248,0.25); }\n    .btn-primary:disabled { opacity: 0.5; cursor: not-allowed; }\n    .btn-secondary { padding: 0.75rem 1.25rem; background: rgba(255,255,255,0.08); border: none; border-radius: 10px; color: #fff; font-size: 0.95rem; cursor: pointer; }\n    .btn-secondary:hover:not(:disabled) { background: rgba(255,255,255,0.12); }\n    .btn-secondary:disabled { opacity: 0.5; cursor: not-allowed; }\n\n    @media (max-width: 600px) {\n        .launch-row { flex-direction: column; align-items: stretch; }\n        .launch-deck-input, .launch-diff-select { width: 100%; }\n    }\n\n    @media (max-width: 600px) {\n        .page-content { padding: 1.5rem 1rem; }\n        .page-header h1 { font-size: 2rem; }\n        .stats-grid { grid-template-columns: 1fr 1fr; }\n        .stat-num { font-size: 2rem; }\n        .kofi-closer-content { flex-direction: column; align-items: flex-start; }\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			VTChallengePool pool = await DailyService.GetPoolAsync();
			await Custom.LoadAsync();
			allChallenges = pool.Challenges.Where((VTChallenge c) => !Custom.HidesChallenge(c)).ToList();
			totalCount = allChallenges.Count;
			Dictionary<string, ChallengeProgress> progress = await ProgressService.GetAllProgressAsync();
			beatenSet = await DailyService.GetBeatenVtChallengesAsync(progress);
			beatenCount = (Custom.ShowCustom ? beatenSet.Count : allChallenges.Count((VTChallenge c) => beatenSet.Contains(c.Id)));
			groupedByVillain = (from c in allChallenges
				group c by c.Villain into g
				select new VillainGroup
				{
					Villain = g.Key,
					Challenges = g.ToList(),
					BeatenCount = g.Count((VTChallenge c) => beatenSet.Contains(c.Id)),
					TotalCount = g.Count()
				}).ToList();
			Dictionary<string, string> source = await DailyService.GetDailyHistoryAsync();
			Dictionary<string, VTChallenge> lookup = allChallenges.ToDictionary((VTChallenge c) => c.Id);
			IEnumerable<RecentEntry> first = from kvp in source
				where progress.TryGetValue("daily-" + kvp.Key, out ChallengeProgress value) && value.WonStandard && lookup.ContainsKey(kvp.Value)
				select new RecentEntry
				{
					Date = kvp.Key,
					Challenge = lookup[kvp.Value]
				};
			IEnumerable<RecentEntry> second = progress.Where((KeyValuePair<string, ChallengeProgress> kvp) =>
			{
				if (kvp.Key.StartsWith("vt-") && (kvp.Value.WonStandard || kvp.Value.WonExpert) && kvp.Value.UpdatedAt.HasValue)
				{
					Dictionary<string, VTChallenge> dictionary = lookup;
					string key = kvp.Key;
					return dictionary.ContainsKey(key.Substring(3, key.Length - 3));
				}
				return false;
			}).Select((KeyValuePair<string, ChallengeProgress> kvp) =>
			{
				RecentEntry recentEntry = new RecentEntry
				{
					Date = kvp.Value.UpdatedAt.Value.ToLocalTime().ToString("yyyy-MM-dd")
				};
				Dictionary<string, VTChallenge> dictionary = lookup;
				string key = kvp.Key;
				recentEntry.Challenge = dictionary[key.Substring(3, key.Length - 3)];
				return recentEntry;
			});
			recentBeaten = (from r in first.Concat(second)
				orderby r.Date descending
				select r).DistinctBy((RecentEntry r) => r.Challenge.Id).Take(8).ToList();
			UpdateTier();
		}
		finally
		{
			isLoading = false;
		}
		await Tracker.TrackViewAsync(SupportSurface);
	}

	private Task TrackSupportClick()
	{
		return Tracker.TrackClickAsync(SupportSurface);
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (!firstRender)
		{
			return;
		}
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "trophy-expanded-villains" });
			if (!string.IsNullOrWhiteSpace(text))
			{
				List<string> list = JsonSerializer.Deserialize<List<string>>(text);
				if (list != null && list.Count > 0)
				{
					expandedVillains = new HashSet<string>(list);
					StateHasChanged();
				}
			}
		}
		catch
		{
		}
	}

	private async Task ToggleVillain(string villain)
	{
		if (!expandedVillains.Remove(villain))
		{
			expandedVillains.Add(villain);
		}
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "trophy-expanded-villains", JsonSerializer.Serialize(expandedVillains.ToList()));
		}
		catch
		{
		}
	}

	private void UpdateTier()
	{
		ChallengeTier t = ChallengeTierHelper.From(beatenCount, totalCount);
		tierClass = ChallengeTierHelper.CssClass(t);
		tierLabel = "TIER";
		tierName = ChallengeTierHelper.Name(t);
		int num = ChallengeTierHelper.ToNextTier(beatenCount, totalCount);
		nextTierTarget = ((num > 0) ? (beatenCount + num) : 0);
	}

	private List<VTChallenge> FilterChallenges(List<VTChallenge> list)
	{
		string text = activeFilter;
		if (!(text == "beaten"))
		{
			if (text == "unbeaten")
			{
				return list.Where((VTChallenge c) => !beatenSet.Contains(c.Id)).ToList();
			}
			return list;
		}
		return list.Where((VTChallenge c) => beatenSet.Contains(c.Id)).ToList();
	}

	private async Task PlayChallenge(VTChallenge ch)
	{
		playingChallenge = ch;
		playDeckIdInput = "";
		(string, string) tuple = await DifficultyPrefs.GetAsync();
		string item = tuple.Item1;
		string item2 = tuple.Item2;
		playStandard = item;
		playExpert = item2 ?? "";
		playError = null;
		isStartingPlay = false;
	}

	private void CancelPlay()
	{
		if (!isStartingPlay)
		{
			playingChallenge = null;
			playError = null;
		}
	}

	private async Task LaunchVtChallenge()
	{
		if (playingChallenge == null || isStartingPlay)
		{
			return;
		}
		if (!MarvelCdbDeckInput.TryExtractDeckId(playDeckIdInput, out var deckId))
		{
			playError = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).";
			return;
		}
		isStartingPlay = true;
		playError = null;
		StateHasChanged();
		try
		{
			ValidateDeckRequest value = new ValidateDeckRequest
			{
				DeckId = deckId
			};
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", value);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				playError = "Failed to validate deck";
				return;
			}
			DeckValidationResponse validation = await httpResponseMessage.Content.ReadFromJsonAsync<DeckValidationResponse>();
			if (validation == null || !validation.IsValid)
			{
				playError = validation?.Error ?? "Invalid deck";
				return;
			}
			try
			{
				await Recents.RememberAsync(deckId, validation.HeroName, validation.Aspect, validation.Aspect2, validation.DeckName);
			}
			catch
			{
			}
			List<string> list = new List<string>();
			List<string> list2 = list;
			string text = playStandard;
			string item;
			if (text == "Standard II")
			{
				item = "Standard II";
			}
			else
			{
				item = ((!(text == "Standard III")) ? "Standard" : "Standard III");
			}
			list2.Add(item);
			List<string> list3 = list;
			string baseDifficulty = "Standard";
			if (!string.IsNullOrEmpty(playExpert))
			{
				baseDifficulty = "Expert";
				list3.Add((playExpert == "Expert II") ? "Expert II" : "Expert");
			}
			if (playFriends > 0)
			{
				if (playExtraSeats.Count > 0)
				{
					playError = "An online table seats one hero per person for now: remove the extra hands or the friends.";
					return;
				}
				string ladderId = "vt-" + playingChallenge.Id;
				text = playStandard;
				int num = ((text == "Standard II") ? 2 : ((!(text == "Standard III")) ? 1 : 3));
				int ladderStandard = num;
				text = playExpert;
				num = ((text == "Expert I") ? 1 : ((text == "Expert II") ? 2 : 0));
				int ladderExpert = num;
				string tableId = await TableLauncher.OpenAsync(GameApi, "VT - " + playingChallenge.Villain, playingChallenge.VillainId, list3.Concat(playingChallenge.ModuleIds).ToList(), baseDifficulty, validation.HeroName ?? "", validation.Aspect, deckId, playingChallenge.MainSchemeStage1, playingChallenge.MainSchemeStage2, playFriends, null, endeavorExpert: false, 1, 0, null, ladderId, ladderStandard, ladderExpert);
				if (tableId == null)
				{
					playError = "Could not open the table.";
					return;
				}
				try
				{
					await ProgressService.StartChallengeAsync(ladderId, baseDifficulty, tableId, ladderStandard, ladderExpert);
				}
				catch
				{
				}
				Navigation.NavigateTo("/game/" + tableId);
				return;
			}
			PlayPresetChallengeRequest request = new PlayPresetChallengeRequest
			{
				Name = "VT - " + (validation.HeroName ?? "Hero") + " vs " + playingChallenge.Villain,
				HeroId = (validation.HeroName ?? ""),
				VillainId = playingChallenge.VillainId,
				ModuleIds = list3.Concat(playingChallenge.ModuleIds).ToList(),
				Difficulty = baseDifficulty,
				DeckId = deckId,
				Aspect = validation.Aspect,
				ExtraSeats = playExtraSeats,
				MainSchemeStage1 = playingChallenge.MainSchemeStage1,
				MainSchemeStage2 = playingChallenge.MainSchemeStage2
			};
			HttpResponseMessage httpResponseMessage2 = await Http.PostAsJsonAsync("api/challenge/play-preset", request);
			if (!httpResponseMessage2.IsSuccessStatusCode)
			{
				playError = "Failed to start: " + await httpResponseMessage2.Content.ReadAsStringAsync();
				return;
			}
			PresetChallengeResponse result = await httpResponseMessage2.Content.ReadFromJsonAsync<PresetChallengeResponse>();
			if (result == null || string.IsNullOrEmpty(result.GameSessionId))
			{
				playError = "Failed to create game";
				return;
			}
			text = playStandard;
			int num2 = ((text == "Standard II") ? 2 : ((!(text == "Standard III")) ? 1 : 3));
			int standardLevel = num2;
			text = playExpert;
			num2 = ((text == "Expert I") ? 1 : ((text == "Expert II") ? 2 : 0));
			int expertLevel = num2;
			await DifficultyPrefs.SaveAsync(playStandard, string.IsNullOrEmpty(playExpert) ? null : playExpert);
			try
			{
				await ProgressService.StartChallengeAsync("vt-" + playingChallenge.Id, baseDifficulty, result.GameSessionId, standardLevel, expertLevel);
			}
			catch
			{
			}
			await LastGameSetupStorage.SaveAsync(JS, result.GameSessionId, request, new LastGameSetupStorage.ChallengeContext
			{
				ChallengeId = "vt-" + playingChallenge.Id,
				Difficulty = baseDifficulty,
				StandardLevel = standardLevel,
				ExpertLevel = expertLevel
			});
			Navigation.NavigateTo("/game/" + result.GameSessionId);
		}
		catch (Exception ex)
		{
			playError = "Error: " + ex.Message;
		}
		finally
		{
			isStartingPlay = false;
			StateHasChanged();
		}
	}

	private string FormatDifficulty(int diff)
	{
		if (diff > 0)
		{
			return $"+{diff}";
		}
		if (diff < 0)
		{
			return diff.ToString();
		}
		return "Default";
	}
}
