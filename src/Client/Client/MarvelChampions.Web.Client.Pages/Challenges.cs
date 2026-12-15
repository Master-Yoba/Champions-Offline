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
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[Authorize]
[Route("/challenges")]
public class Challenges : ComponentBase
{
	public class PublicChallengesResponse
	{
		public List<ChallengeLinkDto> Challenges { get; set; } = new List<ChallengeLinkDto>();

		public int TotalCount { get; set; }

		public int Page { get; set; }

		public int PageSize { get; set; }

		public int TotalPages { get; set; }
	}

	private string activeTab = "my";

	private List<ChallengeLinkDto>? challenges;

	private bool isLoading = true;

	private int currentPage = 1;

	private int totalPages = 1;

	private int pageSize = 12;

	private string difficultyFilter = "";

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "Challenges - Marvel Champions");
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
			__builder.AddMarkupContent(16, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Community</div>\n        <h1 class=\"page__title\">Challenges</h1>\n        <p class=\"page__sub\">Set matchups players have made and shared. Play one, pass the link on, and see how everyone fares.</p></div></header>\n\n    ");
			__builder.OpenElement(17, "div");
			__builder.AddAttribute(18, "class", "cyc__filters chl-tabs");
			__builder.AddAttribute(19, "role", "tablist");
			__builder.AddAttribute(20, "aria-label", "Which challenges");
			__builder.OpenElement(21, "button");
			__builder.AddAttribute(22, "type", "button");
			__builder.AddAttribute(23, "role", "tab");
			__builder.AddAttribute(24, "aria-selected", activeTab == "my");
			__builder.AddAttribute(25, "class", "cyc__filter " + ((activeTab == "my") ? "is-on" : ""));
			__builder.AddAttribute(26, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SwitchTab("my")));
			__builder.AddContent(27, "Yours");
			__builder.CloseElement();
			__builder.AddMarkupContent(28, "\n      ");
			__builder.OpenElement(29, "button");
			__builder.AddAttribute(30, "type", "button");
			__builder.AddAttribute(31, "role", "tab");
			__builder.AddAttribute(32, "aria-selected", activeTab == "all");
			__builder.AddAttribute(33, "class", "cyc__filter " + ((activeTab == "all") ? "is-on" : ""));
			__builder.AddAttribute(34, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SwitchTab("all")));
			__builder.AddContent(35, "Shared by everyone");
			__builder.CloseElement();
			__builder.CloseElement();
			if (activeTab == "all")
			{
				__builder.OpenElement(36, "div");
				__builder.AddAttribute(37, "class", "sift");
				__builder.OpenElement(38, "label");
				__builder.AddAttribute(39, "class", "field chl-filter");
				__builder.AddMarkupContent(40, "<span class=\"t-label\">Difficulty</span>\n          ");
				__builder.OpenElement(41, "select");
				__builder.AddAttribute(42, "class", "field__input");
				__builder.AddAttribute(43, "value", BindConverter.FormatValue(difficultyFilter));
				__builder.AddAttribute(44, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
				{
					difficultyFilter = __value;
					return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
				}, difficultyFilter), difficultyFilter));
				__builder.SetUpdatesAttributeName("value");
				__builder.OpenElement(45, "option");
				__builder.AddAttribute(46, "value");
				__builder.AddContent(47, "Any");
				__builder.CloseElement();
				__builder.AddMarkupContent(48, "\n            ");
				__builder.OpenElement(49, "option");
				__builder.AddAttribute(50, "value", "Standard");
				__builder.AddContent(51, "Standard");
				__builder.CloseElement();
				__builder.AddMarkupContent(52, "\n            ");
				__builder.OpenElement(53, "option");
				__builder.AddAttribute(54, "value", "Expert");
				__builder.AddContent(55, "Expert");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(difficultyFilter))
				{
					__builder.OpenComponent<Button>(56);
					__builder.AddComponentParameter(57, "Size", "sm");
					__builder.AddComponentParameter(58, "Weight", "quiet");
					__builder.AddComponentParameter(59, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ClearFilters)));
					__builder.AddAttribute(60, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(61, "Clear");
					}));
					__builder.CloseComponent();
				}
				__builder.CloseElement();
			}
			if (isLoading)
			{
				__builder.AddMarkupContent(62, "<p class=\"t-prose t-ink-3\">Loading challenges…</p>");
			}
			else if (challenges == null || !challenges.Any())
			{
				if (activeTab == "my")
				{
					__builder.AddMarkupContent(63, "<p class=\"t-prose t-ink-2\">You haven't made a challenge yet. Start a game and create a challenge from it to share with friends.</p>\n        ");
					__builder.OpenElement(64, "div");
					__builder.AddAttribute(65, "class", "chl-empty-act");
					__builder.OpenComponent<Button>(66);
					__builder.AddComponentParameter(67, "Weight", "primary");
					__builder.AddComponentParameter(68, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						Navigation.NavigateTo("/test");
					})));
					__builder.AddAttribute(69, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(70, "Start a game");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				else
				{
					__builder.AddMarkupContent(71, "<p class=\"t-prose t-ink-2\">No challenges match these filters.</p>");
					if (!string.IsNullOrEmpty(difficultyFilter))
					{
						__builder.OpenElement(72, "div");
						__builder.AddAttribute(73, "class", "chl-empty-act");
						__builder.OpenComponent<Button>(74);
						__builder.AddComponentParameter(75, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ClearFilters)));
						__builder.AddAttribute(76, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(77, "Clear filters");
						}));
						__builder.CloseComponent();
						__builder.CloseElement();
					}
				}
			}
			else
			{
				__builder.OpenElement(78, "ul");
				__builder.AddAttribute(79, "class", "chl-grid");
				foreach (ChallengeLinkDto challenge2 in challenges)
				{
					ChallengeLinkDto c = challenge2;
					__builder.OpenElement(80, "li");
					__builder.AddAttribute(81, "class", "chl " + AspectClass(c.Aspect));
					__builder.AddAttribute(82, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						ViewChallenge(c.LinkCode);
					}));
					__builder.OpenElement(83, "div");
					__builder.AddAttribute(84, "class", "chl__match");
					__builder.OpenElement(85, "div");
					__builder.AddAttribute(86, "class", "chl__side");
					__builder.AddMarkupContent(87, "<span class=\"t-label\">Hero</span>\n                ");
					__builder.OpenElement(88, "b");
					__builder.AddAttribute(89, "class", "chl__who");
					__builder.AddContent(90, c.HeroName ?? "Hero");
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(c.Aspect))
					{
						__builder.OpenElement(91, "span");
						__builder.AddAttribute(92, "class", "chl__tag chl__tag--aspect");
						__builder.AddContent(93, c.Aspect);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(94, "\n              ");
					__builder.AddMarkupContent(95, "<span class=\"chl__vs t-label\">vs</span>\n              ");
					__builder.OpenElement(96, "div");
					__builder.AddAttribute(97, "class", "chl__side chl__side--villain");
					__builder.AddMarkupContent(98, "<span class=\"t-label\">Villain</span>\n                ");
					__builder.OpenElement(99, "b");
					__builder.AddAttribute(100, "class", "chl__who");
					__builder.AddContent(101, c.VillainName);
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(c.Difficulty))
					{
						__builder.OpenElement(102, "span");
						__builder.AddAttribute(103, "class", "chl__tag " + (string.Equals(c.Difficulty, "Expert", StringComparison.OrdinalIgnoreCase) ? "is-expert" : ""));
						__builder.AddContent(104, c.Difficulty);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(105, "\n\n            ");
					__builder.OpenElement(106, "div");
					__builder.AddAttribute(107, "class", "chl__body");
					__builder.OpenElement(108, "h3");
					__builder.AddAttribute(109, "class", "chl__title");
					__builder.AddContent(110, c.Name);
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(c.Description))
					{
						__builder.OpenElement(111, "p");
						__builder.AddAttribute(112, "class", "t-small t-ink-2");
						__builder.AddContent(113, TruncateText(c.Description, 80));
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(114, "\n\n            ");
					__builder.OpenElement(115, "dl");
					__builder.AddAttribute(116, "class", "chl__stats");
					__builder.OpenElement(117, "div");
					__builder.AddMarkupContent(118, "<dt>Plays</dt>");
					__builder.OpenElement(119, "dd");
					__builder.AddAttribute(120, "class", "t-num");
					__builder.AddContent(121, c.TimesPlayed);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(122, "\n              ");
					__builder.OpenElement(123, "div");
					__builder.AddMarkupContent(124, "<dt>Win rate</dt>");
					__builder.OpenElement(125, "dd");
					__builder.AddAttribute(126, "class", "t-num");
					__builder.AddContent(127, (c.TimesPlayed > 0) ? (c.WinRate.ToString("F0") + "%") : "—");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(128, "\n              ");
					__builder.OpenElement(129, "div");
					__builder.AddMarkupContent(130, "<dt>Won</dt>");
					__builder.OpenElement(131, "dd");
					__builder.AddAttribute(132, "class", "t-num t-ok");
					__builder.AddContent(133, c.Wins);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(134, "\n              ");
					__builder.OpenElement(135, "div");
					__builder.AddMarkupContent(136, "<dt>Lost</dt>");
					__builder.OpenElement(137, "dd");
					__builder.AddAttribute(138, "class", "t-num t-danger");
					__builder.AddContent(139, c.Losses);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(140, "\n\n            ");
					__builder.OpenElement(141, "div");
					__builder.AddAttribute(142, "class", "chl__foot");
					__builder.OpenElement(143, "span");
					__builder.AddAttribute(144, "class", "t-small t-ink-3");
					__builder.AddContent(145, "by ");
					__builder.AddContent(146, c.CreatedByDisplayName);
					__builder.CloseElement();
					__builder.AddMarkupContent(147, "\n              ");
					__builder.OpenElement(148, "span");
					__builder.AddAttribute(149, "class", "chl__acts");
					__builder.AddEventStopPropagationAttribute(150, "onclick", value: true);
					__builder.OpenComponent<Button>(151);
					__builder.AddComponentParameter(152, "Size", "sm");
					__builder.AddComponentParameter(153, "Weight", "primary");
					__builder.AddComponentParameter(154, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						PlayChallenge(c.LinkCode);
					})));
					__builder.AddAttribute(155, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(156, "Play");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(157, "\n                ");
					__builder.OpenComponent<Button>(158);
					__builder.AddComponentParameter(159, "Size", "sm");
					__builder.AddComponentParameter(160, "Weight", "quiet");
					__builder.AddComponentParameter(161, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => CopyLink(c))));
					__builder.AddAttribute(162, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(163, "Share");
					}));
					__builder.CloseComponent();
					if (activeTab == "my")
					{
						__builder.OpenComponent<Button>(164);
						__builder.AddComponentParameter(165, "Size", "sm");
						__builder.AddComponentParameter(166, "Weight", "quiet");
						__builder.AddComponentParameter(167, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => DeleteChallenge(c))));
						__builder.AddAttribute(168, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(169, "Delete");
						}));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (activeTab == "all" && totalPages > 1)
				{
					__builder.OpenElement(170, "nav");
					__builder.AddAttribute(171, "class", "pager chl-pager");
					__builder.AddAttribute(172, "aria-label", "Pages");
					__builder.OpenComponent<Button>(173);
					__builder.AddComponentParameter(174, "Size", "sm");
					__builder.AddComponentParameter(175, "Disabled", RuntimeHelpers.TypeCheck(currentPage == 1));
					__builder.AddComponentParameter(176, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ChangePage(1))));
					__builder.AddAttribute(177, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(178, "First");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(179, "\n          ");
					__builder.OpenComponent<Button>(180);
					__builder.AddComponentParameter(181, "Size", "sm");
					__builder.AddComponentParameter(182, "Disabled", RuntimeHelpers.TypeCheck(currentPage == 1));
					__builder.AddComponentParameter(183, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ChangePage(currentPage - 1))));
					__builder.AddAttribute(184, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(185, "Previous");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(186, "\n          ");
					__builder.OpenElement(187, "span");
					__builder.AddAttribute(188, "class", "t-small t-ink-3");
					__builder.AddContent(189, "Page ");
					__builder.AddContent(190, currentPage);
					__builder.AddContent(191, " of ");
					__builder.AddContent(192, totalPages);
					__builder.CloseElement();
					__builder.AddMarkupContent(193, "\n          ");
					__builder.OpenComponent<Button>(194);
					__builder.AddComponentParameter(195, "Size", "sm");
					__builder.AddComponentParameter(196, "Disabled", RuntimeHelpers.TypeCheck(currentPage == totalPages));
					__builder.AddComponentParameter(197, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ChangePage(currentPage + 1))));
					__builder.AddAttribute(198, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(199, "Next");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(200, "\n          ");
					__builder.OpenComponent<Button>(201);
					__builder.AddComponentParameter(202, "Size", "sm");
					__builder.AddComponentParameter(203, "Disabled", RuntimeHelpers.TypeCheck(currentPage == totalPages));
					__builder.AddComponentParameter(204, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ChangePage(totalPages))));
					__builder.AddAttribute(205, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(206, "Last");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.CloseElement();
			return;
		}
		__builder.OpenElement(207, "div");
		__builder.AddAttribute(208, "class", "challenges-page");
		__builder.OpenElement(209, "nav");
		__builder.AddAttribute(210, "class", "challenges-nav");
		__builder.OpenElement(211, "button");
		__builder.AddAttribute(212, "class", "nav-back");
		__builder.AddAttribute(213, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Navigation.NavigateTo("/test");
		}));
		__builder.AddMarkupContent(214, "<span class=\"back-arrow\">&larr;</span>\n            ");
		__builder.AddMarkupContent(215, "<span>Hub</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(216, "\n        ");
		__builder.AddMarkupContent(217, "<div class=\"nav-brand\">MARVEL CHAMPIONS</div>\n        <div class=\"nav-spacer\"></div>");
		__builder.CloseElement();
		__builder.AddMarkupContent(218, "\n\n    ");
		__builder.OpenElement(219, "div");
		__builder.AddAttribute(220, "class", "challenges-content");
		__builder.AddMarkupContent(221, "<header class=\"page-header\"><h1>Challenges</h1>\n            <p class=\"subtitle\">Browse and play community challenges</p></header>\n\n        \n        ");
		__builder.OpenElement(222, "div");
		__builder.AddAttribute(223, "class", "tab-container");
		__builder.OpenElement(224, "button");
		__builder.AddAttribute(225, "class", "tab-button " + ((activeTab == "my") ? "active" : ""));
		__builder.AddAttribute(226, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SwitchTab("my")));
		__builder.AddMarkupContent(227, "\n                My Challenges\n            ");
		__builder.CloseElement();
		__builder.AddMarkupContent(228, "\n            ");
		__builder.OpenElement(229, "button");
		__builder.AddAttribute(230, "class", "tab-button " + ((activeTab == "all") ? "active" : ""));
		__builder.AddAttribute(231, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SwitchTab("all")));
		__builder.AddMarkupContent(232, "\n                All Challenges\n            ");
		__builder.CloseElement();
		__builder.CloseElement();
		if (activeTab == "all")
		{
			__builder.OpenElement(233, "section");
			__builder.AddAttribute(234, "class", "filters-section");
			__builder.OpenElement(235, "div");
			__builder.AddAttribute(236, "class", "filters-row");
			__builder.OpenElement(237, "div");
			__builder.AddAttribute(238, "class", "filter-group");
			__builder.AddMarkupContent(239, "<label>Difficulty</label>\n                        ");
			__builder.OpenElement(240, "select");
			__builder.AddAttribute(241, "value", BindConverter.FormatValue(difficultyFilter));
			__builder.AddAttribute(242, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
			{
				difficultyFilter = __value;
				return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
			}, difficultyFilter), difficultyFilter));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(243, "option");
			__builder.AddAttribute(244, "value");
			__builder.AddContent(245, "All");
			__builder.CloseElement();
			__builder.AddMarkupContent(246, "\n                            ");
			__builder.OpenElement(247, "option");
			__builder.AddAttribute(248, "value", "Standard");
			__builder.AddContent(249, "Standard");
			__builder.CloseElement();
			__builder.AddMarkupContent(250, "\n                            ");
			__builder.OpenElement(251, "option");
			__builder.AddAttribute(252, "value", "Expert");
			__builder.AddContent(253, "Expert");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(difficultyFilter))
			{
				__builder.OpenElement(254, "button");
				__builder.AddAttribute(255, "class", "clear-filters-btn");
				__builder.AddAttribute(256, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ClearFilters));
				__builder.AddContent(257, "Clear");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(258, "section");
		__builder.AddAttribute(259, "class", "challenges-section");
		if (isLoading)
		{
			__builder.AddMarkupContent(260, "<div class=\"loading-container\"><div class=\"spinner\"></div>\n                    <p>Loading challenges...</p></div>");
		}
		else if (challenges == null || !challenges.Any())
		{
			__builder.OpenElement(261, "div");
			__builder.AddAttribute(262, "class", "empty-state");
			if (activeTab == "my")
			{
				__builder.AddMarkupContent(263, "<div class=\"empty-icon\">&#127919;</div>\n                        ");
				__builder.AddMarkupContent(264, "<h2>No Challenges Yet</h2>\n                        ");
				__builder.AddMarkupContent(265, "<p>You haven't created any challenges yet. Start a game and create a challenge to share with friends!</p>\n                        ");
				__builder.OpenElement(266, "button");
				__builder.AddAttribute(267, "class", "btn-primary");
				__builder.AddAttribute(268, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Navigation.NavigateTo("/test");
				}));
				__builder.AddMarkupContent(269, "\n                            Create a Game\n                        ");
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(270, "<div class=\"empty-icon\">&#128269;</div>\n                        ");
				__builder.AddMarkupContent(271, "<h2>No Challenges Found</h2>\n                        ");
				__builder.AddMarkupContent(272, "<p>No challenges found matching your filters.</p>");
				if (!string.IsNullOrEmpty(difficultyFilter))
				{
					__builder.OpenElement(273, "button");
					__builder.AddAttribute(274, "class", "btn-secondary");
					__builder.AddAttribute(275, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ClearFilters));
					__builder.AddContent(276, "Clear Filters");
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(277, "div");
			__builder.AddAttribute(278, "class", "challenges-grid");
			foreach (ChallengeLinkDto challenge in challenges)
			{
				__builder.OpenElement(279, "div");
				__builder.AddAttribute(280, "class", "challenge-card");
				__builder.AddAttribute(281, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ViewChallenge(challenge.LinkCode);
				}));
				__builder.OpenElement(282, "div");
				__builder.AddAttribute(283, "class", "matchup-visual");
				__builder.OpenElement(284, "div");
				__builder.AddAttribute(285, "class", "matchup-hero");
				__builder.OpenElement(286, "div");
				__builder.AddAttribute(287, "class", "character-circle hero");
				__builder.OpenElement(288, "span");
				__builder.AddAttribute(289, "class", "character-initial");
				__builder.AddContent(290, challenge.HeroName?.FirstOrDefault());
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(291, "\n                                    ");
				__builder.OpenElement(292, "span");
				__builder.AddAttribute(293, "class", "character-name");
				__builder.AddContent(294, challenge.HeroName ?? "Hero");
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(challenge.Aspect))
				{
					__builder.OpenElement(295, "span");
					__builder.AddAttribute(296, "class", "aspect-pill " + challenge.Aspect?.ToLower());
					__builder.AddContent(297, challenge.Aspect);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(298, "\n\n                                ");
				__builder.AddMarkupContent(299, "<div class=\"versus-badge\">VS</div>\n\n                                ");
				__builder.OpenElement(300, "div");
				__builder.AddAttribute(301, "class", "matchup-villain");
				__builder.OpenElement(302, "div");
				__builder.AddAttribute(303, "class", "character-circle villain");
				__builder.OpenElement(304, "span");
				__builder.AddAttribute(305, "class", "character-initial");
				__builder.AddContent(306, challenge.VillainName?.FirstOrDefault());
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(307, "\n                                    ");
				__builder.OpenElement(308, "span");
				__builder.AddAttribute(309, "class", "character-name");
				__builder.AddContent(310, challenge.VillainName);
				__builder.CloseElement();
				__builder.AddMarkupContent(311, "\n                                    ");
				__builder.OpenElement(312, "span");
				__builder.AddAttribute(313, "class", "difficulty-pill " + challenge.Difficulty?.ToLower());
				__builder.AddContent(314, challenge.Difficulty);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(315, "\n\n                            \n                            ");
				__builder.OpenElement(316, "div");
				__builder.AddAttribute(317, "class", "challenge-info");
				__builder.OpenElement(318, "h3");
				__builder.AddAttribute(319, "class", "challenge-name");
				__builder.AddContent(320, challenge.Name);
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(challenge.Description))
				{
					__builder.OpenElement(321, "p");
					__builder.AddAttribute(322, "class", "challenge-description");
					__builder.AddContent(323, TruncateText(challenge.Description, 80));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(324, "\n\n                            \n                            ");
				__builder.OpenElement(325, "div");
				__builder.AddAttribute(326, "class", "challenge-stats");
				__builder.OpenElement(327, "div");
				__builder.AddAttribute(328, "class", "stat");
				__builder.OpenElement(329, "span");
				__builder.AddAttribute(330, "class", "stat-value");
				__builder.AddContent(331, challenge.TimesPlayed);
				__builder.CloseElement();
				__builder.AddMarkupContent(332, "\n                                    ");
				__builder.AddMarkupContent(333, "<span class=\"stat-label\">Plays</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(334, "\n                                ");
				__builder.OpenElement(335, "div");
				__builder.AddAttribute(336, "class", "stat highlight");
				__builder.OpenElement(337, "span");
				__builder.AddAttribute(338, "class", "stat-value");
				__builder.AddContent(339, (challenge.TimesPlayed > 0) ? challenge.WinRate.ToString("F0") : "—");
				__builder.AddContent(340, "%");
				__builder.CloseElement();
				__builder.AddMarkupContent(341, "\n                                    ");
				__builder.AddMarkupContent(342, "<span class=\"stat-label\">Win Rate</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(343, "\n                                ");
				__builder.OpenElement(344, "div");
				__builder.AddAttribute(345, "class", "stat wins");
				__builder.OpenElement(346, "span");
				__builder.AddAttribute(347, "class", "stat-value");
				__builder.AddContent(348, challenge.Wins);
				__builder.CloseElement();
				__builder.AddMarkupContent(349, "\n                                    ");
				__builder.AddMarkupContent(350, "<span class=\"stat-label\">Wins</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(351, "\n                                ");
				__builder.OpenElement(352, "div");
				__builder.AddAttribute(353, "class", "stat losses");
				__builder.OpenElement(354, "span");
				__builder.AddAttribute(355, "class", "stat-value");
				__builder.AddContent(356, challenge.Losses);
				__builder.CloseElement();
				__builder.AddMarkupContent(357, "\n                                    ");
				__builder.AddMarkupContent(358, "<span class=\"stat-label\">Losses</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(359, "\n\n                            \n                            ");
				__builder.OpenElement(360, "div");
				__builder.AddAttribute(361, "class", "challenge-meta");
				__builder.OpenElement(362, "span");
				__builder.AddContent(363, "by ");
				__builder.AddContent(364, challenge.CreatedByDisplayName);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(365, "\n\n                            \n                            ");
				__builder.OpenElement(366, "div");
				__builder.AddAttribute(367, "class", "challenge-actions");
				__builder.AddEventStopPropagationAttribute(368, "onclick", value: true);
				__builder.OpenElement(369, "button");
				__builder.AddAttribute(370, "class", "action-btn play");
				__builder.AddAttribute(371, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					PlayChallenge(challenge.LinkCode);
				}));
				__builder.AddMarkupContent(372, "\n                                    Play\n                                ");
				__builder.CloseElement();
				__builder.AddMarkupContent(373, "\n                                ");
				__builder.OpenElement(374, "button");
				__builder.AddAttribute(375, "class", "action-btn share");
				__builder.AddAttribute(376, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => CopyLink(challenge)));
				__builder.AddMarkupContent(377, "\n                                    Share\n                                ");
				__builder.CloseElement();
				if (activeTab == "my")
				{
					__builder.OpenElement(378, "button");
					__builder.AddAttribute(379, "class", "action-btn delete");
					__builder.AddAttribute(380, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => DeleteChallenge(challenge)));
					__builder.AddMarkupContent(381, "\n                                        Delete\n                                    ");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (activeTab == "all" && totalPages > 1)
			{
				__builder.OpenElement(382, "div");
				__builder.AddAttribute(383, "class", "pagination");
				__builder.OpenElement(384, "button");
				__builder.AddAttribute(385, "class", "page-btn");
				__builder.AddAttribute(386, "disabled", currentPage == 1);
				__builder.AddAttribute(387, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ChangePage(1)));
				__builder.AddMarkupContent(388, "\n                            First\n                        ");
				__builder.CloseElement();
				__builder.AddMarkupContent(389, "\n                        ");
				__builder.OpenElement(390, "button");
				__builder.AddAttribute(391, "class", "page-btn");
				__builder.AddAttribute(392, "disabled", currentPage == 1);
				__builder.AddAttribute(393, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ChangePage(currentPage - 1)));
				__builder.AddMarkupContent(394, "\n                            Prev\n                        ");
				__builder.CloseElement();
				__builder.AddMarkupContent(395, "\n                        ");
				__builder.OpenElement(396, "span");
				__builder.AddAttribute(397, "class", "page-info");
				__builder.AddContent(398, "Page ");
				__builder.AddContent(399, currentPage);
				__builder.AddContent(400, " of ");
				__builder.AddContent(401, totalPages);
				__builder.CloseElement();
				__builder.AddMarkupContent(402, "\n                        ");
				__builder.OpenElement(403, "button");
				__builder.AddAttribute(404, "class", "page-btn");
				__builder.AddAttribute(405, "disabled", currentPage == totalPages);
				__builder.AddAttribute(406, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ChangePage(currentPage + 1)));
				__builder.AddMarkupContent(407, "\n                            Next\n                        ");
				__builder.CloseElement();
				__builder.AddMarkupContent(408, "\n                        ");
				__builder.OpenElement(409, "button");
				__builder.AddAttribute(410, "class", "page-btn");
				__builder.AddAttribute(411, "disabled", currentPage == totalPages);
				__builder.AddAttribute(412, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ChangePage(totalPages)));
				__builder.AddMarkupContent(413, "\n                            Last\n                        ");
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(414, "<style>\n    .challenges-page {\n        min-height: 100vh;\n        background: linear-gradient(180deg, #0d0d1a 0%, #1a1a2e 50%, #0d0d1a 100%);\n        color: white;\n        display: flex;\n        flex-direction: column;\n    }\n\n    /* Navigation */\n    .challenges-nav {\n        display: flex;\n        align-items: center;\n        justify-content: space-between;\n        padding: 1rem 2rem;\n        background: rgba(0, 0, 0, 0.4);\n        border-bottom: 1px solid rgba(255, 255, 255, 0.1);\n    }\n\n    .nav-back {\n        display: flex;\n        align-items: center;\n        gap: 0.5rem;\n        background: transparent;\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        color: rgba(255, 255, 255, 0.8);\n        padding: 0.5rem 1rem;\n        border-radius: 6px;\n        cursor: pointer;\n        transition: all 0.2s;\n        font-size: 0.9rem;\n    }\n\n    .nav-back:hover {\n        background: rgba(255, 255, 255, 0.1);\n        border-color: rgba(255, 255, 255, 0.3);\n    }\n\n    .back-arrow {\n        font-size: 1.1rem;\n    }\n\n    .nav-brand {\n        font-weight: 700;\n        letter-spacing: 0.15em;\n        color: #ed1d24;\n        font-size: 0.9rem;\n    }\n\n    .nav-spacer {\n        width: 80px;\n    }\n\n    /* Content */\n    .challenges-content {\n        flex: 1;\n        padding: 2rem;\n        max-width: 1200px;\n        margin: 0 auto;\n        width: 100%;\n    }\n\n    /* Header */\n    .page-header {\n        text-align: center;\n        margin-bottom: 2rem;\n    }\n\n    .page-header h1 {\n        font-size: 2rem;\n        margin: 0 0 0.5rem;\n        color: #fff;\n    }\n\n    .page-header .subtitle {\n        color: rgba(255, 255, 255, 0.6);\n        margin: 0;\n    }\n\n    /* Tabs */\n    .tab-container {\n        display: flex;\n        justify-content: center;\n        gap: 0.5rem;\n        margin-bottom: 1.5rem;\n    }\n\n    .tab-button {\n        background: transparent;\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        color: rgba(255, 255, 255, 0.6);\n        padding: 0.75rem 1.5rem;\n        border-radius: 8px;\n        cursor: pointer;\n        font-size: 0.95rem;\n        transition: all 0.2s;\n    }\n\n    .tab-button:hover {\n        background: rgba(255, 255, 255, 0.05);\n        border-color: rgba(255, 255, 255, 0.3);\n    }\n\n    .tab-button.active {\n        background: rgba(237, 29, 36, 0.2);\n        border-color: #ed1d24;\n        color: #fff;\n    }\n\n    /* Filters */\n    .filters-section {\n        margin-bottom: 1.5rem;\n    }\n\n    .filters-row {\n        display: flex;\n        justify-content: center;\n        align-items: flex-end;\n        gap: 1rem;\n        flex-wrap: wrap;\n    }\n\n    .filter-group {\n        display: flex;\n        flex-direction: column;\n        gap: 0.25rem;\n    }\n\n    .filter-group label {\n        font-size: 0.75rem;\n        color: rgba(255, 255, 255, 0.5);\n        text-transform: uppercase;\n        letter-spacing: 0.05em;\n    }\n\n    .filter-group select {\n        background: rgba(0, 0, 0, 0.3);\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        color: #fff;\n        padding: 0.5rem 1rem;\n        border-radius: 6px;\n        font-size: 0.9rem;\n        min-width: 140px;\n    }\n\n    .filter-group select:focus {\n        outline: none;\n        border-color: #ed1d24;\n    }\n\n    .clear-filters-btn {\n        background: transparent;\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        color: rgba(255, 255, 255, 0.6);\n        padding: 0.5rem 1rem;\n        border-radius: 6px;\n        cursor: pointer;\n        font-size: 0.85rem;\n        transition: all 0.2s;\n    }\n\n    .clear-filters-btn:hover {\n        background: rgba(255, 255, 255, 0.1);\n        color: #fff;\n    }\n\n    /* Loading & Empty States */\n    .loading-container,\n    .empty-state {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        justify-content: center;\n        text-align: center;\n        padding: 4rem 2rem;\n    }\n\n    .spinner {\n        width: 48px;\n        height: 48px;\n        border: 3px solid rgba(255, 255, 255, 0.1);\n        border-top-color: #ed1d24;\n        border-radius: 50%;\n        animation: spin 1s linear infinite;\n        margin-bottom: 1rem;\n    }\n\n    @keyframes spin {\n        to { transform: rotate(360deg); }\n    }\n\n    .empty-icon {\n        font-size: 4rem;\n        margin-bottom: 1rem;\n        opacity: 0.5;\n    }\n\n    .empty-state h2 {\n        margin: 0 0 0.5rem;\n        color: #fff;\n    }\n\n    .empty-state p {\n        color: rgba(255, 255, 255, 0.6);\n        margin-bottom: 1.5rem;\n        max-width: 400px;\n    }\n\n    /* Challenges Grid */\n    .challenges-grid {\n        display: grid;\n        grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));\n        gap: 1.5rem;\n    }\n\n    /* Challenge Card */\n    .challenge-card {\n        background: rgba(255, 255, 255, 0.03);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 16px;\n        padding: 1.25rem;\n        cursor: pointer;\n        transition: all 0.3s ease;\n    }\n\n    .challenge-card:hover {\n        background: rgba(255, 255, 255, 0.05);\n        border-color: rgba(255, 255, 255, 0.2);\n        transform: translateY(-2px);\n    }\n\n    /* Matchup Visual */\n    .matchup-visual {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        gap: 1rem;\n        margin-bottom: 1rem;\n    }\n\n    .matchup-hero,\n    .matchup-villain {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 0.4rem;\n    }\n\n    .character-circle {\n        width: 50px;\n        height: 50px;\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 1.25rem;\n        font-weight: 700;\n        border: 2px solid;\n    }\n\n    .character-circle.hero {\n        background: linear-gradient(135deg, #1e40af, #3b82f6);\n        border-color: #60a5fa;\n    }\n\n    .character-circle.villain {\n        background: linear-gradient(135deg, #991b1b, #dc2626);\n        border-color: #f87171;\n    }\n\n    .character-initial {\n        color: white;\n    }\n\n    .character-name {\n        font-size: 0.8rem;\n        font-weight: 600;\n        color: #fff;\n        max-width: 80px;\n        text-align: center;\n        white-space: nowrap;\n        overflow: hidden;\n        text-overflow: ellipsis;\n    }\n\n    .aspect-pill,\n    .difficulty-pill {\n        font-size: 0.6rem;\n        padding: 0.15rem 0.5rem;\n        border-radius: 10px;\n        font-weight: 500;\n        text-transform: uppercase;\n        letter-spacing: 0.03em;\n    }\n\n    .aspect-pill.aggression { background: rgba(239, 68, 68, 0.2); color: #f87171; border: 1px solid rgba(239, 68, 68, 0.3); }\n    .aspect-pill.justice { background: rgba(251, 191, 36, 0.2); color: #fbbf24; border: 1px solid rgba(251, 191, 36, 0.3); }\n    .aspect-pill.leadership { background: rgba(59, 130, 246, 0.2); color: #60a5fa; border: 1px solid rgba(59, 130, 246, 0.3); }\n    .aspect-pill.protection { background: rgba(34, 197, 94, 0.2); color: #4ade80; border: 1px solid rgba(34, 197, 94, 0.3); }\n\n    .difficulty-pill.standard { background: rgba(156, 163, 175, 0.2); color: #9ca3af; border: 1px solid rgba(156, 163, 175, 0.3); }\n    .difficulty-pill.expert { background: rgba(249, 115, 22, 0.2); color: #fb923c; border: 1px solid rgba(249, 115, 22, 0.3); }\n\n    .versus-badge {\n        width: 32px;\n        height: 32px;\n        background: linear-gradient(135deg, #fbbf24, #f59e0b);\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-weight: 800;\n        font-size: 0.65rem;\n        color: #1a1a2e;\n        flex-shrink: 0;\n    }\n\n    /* Challenge Info */\n    .challenge-info {\n        text-align: center;\n        margin-bottom: 1rem;\n    }\n\n    .challenge-name {\n        margin: 0 0 0.25rem;\n        font-size: 1rem;\n        color: #fff;\n        white-space: nowrap;\n        overflow: hidden;\n        text-overflow: ellipsis;\n    }\n\n    .challenge-description {\n        margin: 0;\n        font-size: 0.8rem;\n        color: rgba(255, 255, 255, 0.5);\n        line-height: 1.4;\n    }\n\n    /* Challenge Stats */\n    .challenge-stats {\n        display: flex;\n        justify-content: space-around;\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 8px;\n        padding: 0.75rem 0.5rem;\n        margin-bottom: 0.75rem;\n    }\n\n    .stat {\n        text-align: center;\n    }\n\n    .stat-value {\n        font-size: 1rem;\n        font-weight: 700;\n        color: #fff;\n        display: block;\n    }\n\n    .stat.highlight .stat-value { color: #fbbf24; }\n    .stat.wins .stat-value { color: #4ade80; }\n    .stat.losses .stat-value { color: #f87171; }\n\n    .stat-label {\n        font-size: 0.6rem;\n        color: rgba(255, 255, 255, 0.5);\n        text-transform: uppercase;\n        letter-spacing: 0.05em;\n    }\n\n    /* Challenge Meta */\n    .challenge-meta {\n        text-align: center;\n        font-size: 0.75rem;\n        color: rgba(255, 255, 255, 0.4);\n        margin-bottom: 0.75rem;\n    }\n\n    /* Actions */\n    .challenge-actions {\n        display: flex;\n        gap: 0.5rem;\n        justify-content: center;\n    }\n\n    .action-btn {\n        flex: 1;\n        padding: 0.5rem 0.75rem;\n        border-radius: 6px;\n        font-size: 0.8rem;\n        font-weight: 500;\n        cursor: pointer;\n        transition: all 0.2s;\n        border: none;\n    }\n\n    .action-btn.play {\n        background: linear-gradient(135deg, #dc2626, #b91c1c);\n        color: white;\n    }\n\n    .action-btn.play:hover {\n        background: linear-gradient(135deg, #ef4444, #dc2626);\n    }\n\n    .action-btn.share {\n        background: transparent;\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        color: rgba(255, 255, 255, 0.8);\n    }\n\n    .action-btn.share:hover {\n        background: rgba(255, 255, 255, 0.1);\n        border-color: rgba(255, 255, 255, 0.3);\n    }\n\n    .action-btn.delete {\n        background: transparent;\n        border: 1px solid rgba(239, 68, 68, 0.3);\n        color: #f87171;\n    }\n\n    .action-btn.delete:hover {\n        background: rgba(239, 68, 68, 0.1);\n        border-color: rgba(239, 68, 68, 0.5);\n    }\n\n    /* Pagination */\n    .pagination {\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        gap: 0.5rem;\n        margin-top: 2rem;\n        flex-wrap: wrap;\n    }\n\n    .page-btn {\n        background: transparent;\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        color: rgba(255, 255, 255, 0.8);\n        padding: 0.5rem 1rem;\n        border-radius: 6px;\n        cursor: pointer;\n        font-size: 0.85rem;\n        transition: all 0.2s;\n    }\n\n    .page-btn:hover:not(:disabled) {\n        background: rgba(255, 255, 255, 0.1);\n        border-color: rgba(255, 255, 255, 0.3);\n    }\n\n    .page-btn:disabled {\n        opacity: 0.4;\n        cursor: not-allowed;\n    }\n\n    .page-info {\n        color: rgba(255, 255, 255, 0.6);\n        font-size: 0.85rem;\n        padding: 0 0.5rem;\n    }\n\n    /* Buttons */\n    .btn-primary {\n        padding: 0.75rem 1.5rem;\n        background: linear-gradient(135deg, #dc2626, #b91c1c);\n        border: none;\n        border-radius: 8px;\n        color: white;\n        cursor: pointer;\n        font-weight: 500;\n        transition: all 0.2s ease;\n    }\n\n    .btn-primary:hover {\n        background: linear-gradient(135deg, #ef4444, #dc2626);\n    }\n\n    .btn-secondary {\n        padding: 0.75rem 1.5rem;\n        background: transparent;\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        border-radius: 8px;\n        color: rgba(255, 255, 255, 0.8);\n        cursor: pointer;\n        font-weight: 500;\n        transition: all 0.2s ease;\n    }\n\n    .btn-secondary:hover {\n        background: rgba(255, 255, 255, 0.1);\n    }\n\n    /* Responsive */\n    @media (max-width: 768px) {\n        .challenges-nav {\n            padding: 0.75rem 1rem;\n        }\n\n        .nav-brand {\n            font-size: 0.75rem;\n        }\n\n        .challenges-content {\n            padding: 1rem;\n        }\n\n        .challenges-grid {\n            grid-template-columns: 1fr;\n        }\n\n        .tab-container {\n            flex-direction: column;\n        }\n\n        .tab-button {\n            width: 100%;\n        }\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		await LoadChallenges();
	}

	private async Task SwitchTab(string tab)
	{
		if (!(activeTab == tab))
		{
			activeTab = tab;
			currentPage = 1;
			difficultyFilter = "";
			await LoadChallenges();
		}
	}

	private async Task LoadChallenges()
	{
		isLoading = true;
		StateHasChanged();
		try
		{
			if (activeTab == "my")
			{
				challenges = await Http.GetFromJsonAsync<List<ChallengeLinkDto>>("api/challenge/my");
				return;
			}
			List<string> list = new List<string>
			{
				$"page={currentPage}",
				$"pageSize={pageSize}"
			};
			if (!string.IsNullOrEmpty(difficultyFilter))
			{
				list.Add("difficultyFilter=" + Uri.EscapeDataString(difficultyFilter));
			}
			string text = string.Join("&", list);
			PublicChallengesResponse publicChallengesResponse = await Http.GetFromJsonAsync<PublicChallengesResponse>("api/challenge/public?" + text);
			if (publicChallengesResponse != null)
			{
				challenges = publicChallengesResponse.Challenges;
				totalPages = publicChallengesResponse.TotalPages;
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error loading challenges: " + ex.Message);
			ToastService.ShowError("Failed to load challenges");
			challenges = new List<ChallengeLinkDto>();
		}
		finally
		{
			isLoading = false;
			StateHasChanged();
		}
	}

	private async Task ApplyFilters()
	{
		currentPage = 1;
		await LoadChallenges();
	}

	private async Task ClearFilters()
	{
		difficultyFilter = "";
		currentPage = 1;
		await LoadChallenges();
	}

	private async Task ChangePage(int page)
	{
		currentPage = page;
		await LoadChallenges();
	}

	private void ViewChallenge(string linkCode)
	{
		Navigation.NavigateTo("/play/" + linkCode);
	}

	private void PlayChallenge(string linkCode)
	{
		Navigation.NavigateTo("/play/" + linkCode);
	}

	private async Task CopyLink(ChallengeLinkDto challenge)
	{
		try
		{
			string text = Navigation.BaseUri.TrimEnd('/') + "/play/" + challenge.LinkCode;
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", text);
			ToastService.ShowSuccess("Challenge link copied!");
		}
		catch
		{
			ToastService.ShowError("Failed to copy link");
		}
	}

	private async Task DeleteChallenge(ChallengeLinkDto challenge)
	{
		_ = 1;
		try
		{
			if ((await Http.DeleteAsync("api/challenge/" + challenge.Id)).IsSuccessStatusCode)
			{
				ToastService.ShowSuccess("Challenge deleted");
				await LoadChallenges();
			}
			else
			{
				ToastService.ShowError("Failed to delete challenge");
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Error: " + ex.Message);
		}
	}

	private static string AspectClass(string? aspect)
	{
		return aspect?.Trim().ToLowerInvariant() switch
		{
			"aggression" => "is-aggression",
			"justice" => "is-justice",
			"leadership" => "is-leadership",
			"protection" => "is-protection",
			"basic" => "is-basic",
			_ => "",
		};
	}

	private static string TruncateText(string text, int maxLength)
	{
		if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
		{
			return text;
		}
		return text.Substring(0, maxLength - 3) + "...";
	}
}
