using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.Home.V2;
using MarvelChampions.Web.Client.Components.UI;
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
[Route("/play/{LinkCode}")]
public class Challenge : ComponentBase
{
	private ChallengeLinkDto? challenge;

	private bool isLoading = true;

	private bool isStarting;

	private List<SeatSetup> extraSeats = new List<SeatSetup>();

	private string? seatsBlocking;

	private List<ChallengeLeaderboardEntryDto>? leaderboard;

	private int lbPlayerCount = 1;

	private string errorMessage = "";

	[Parameter]
	public string LinkCode { get; set; } = "";

	private int MaxSeats => challenge?.AllowedPlayerCounts.DefaultIfEmpty(1).Max() ?? 1;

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
			renderTreeBuilder.AddContent(2, challenge?.Name ?? "Challenge");
			renderTreeBuilder.AddContent(3, " - Marvel Champions");
		}));
		__builder.CloseComponent();
		if (Ui.IsV2)
		{
			__builder.OpenElement(4, "div");
			__builder.AddAttribute(5, "class", "page");
			__builder.OpenElement(6, "div");
			__builder.AddAttribute(7, "class", "page__inner cyc");
			__builder.OpenElement(8, "a");
			__builder.AddAttribute(9, "class", "cyc__back t-label");
			__builder.AddAttribute(10, "href", "/");
			__builder.OpenComponent<Glyph>(11);
			__builder.AddComponentParameter(12, "Name", "chevron-right");
			__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.AddComponentParameter(14, "Class", "cyc__backicon");
			__builder.CloseComponent();
			__builder.AddContent(15, " Play");
			__builder.CloseElement();
			if (isLoading)
			{
				__builder.AddMarkupContent(16, "<p class=\"t-prose t-ink-3\">Loading the challenge…</p>");
			}
			else if (challenge == null)
			{
				__builder.OpenElement(17, "header");
				__builder.AddAttribute(18, "class", "cyc__head");
				__builder.OpenElement(19, "div");
				__builder.AddMarkupContent(20, "<div class=\"page__eyebrow\">Shared challenge</div>\n          ");
				__builder.AddMarkupContent(21, "<h1 class=\"page__title\">Not found</h1>\n          ");
				__builder.OpenElement(22, "p");
				__builder.AddAttribute(23, "class", "t-small t-ink-3");
				__builder.AddContent(24, errorMessage);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(25, "\n      ");
				__builder.OpenElement(26, "div");
				__builder.AddAttribute(27, "style", "margin-top:var(--s-4)");
				__builder.OpenComponent<Button>(28);
				__builder.AddComponentParameter(29, "Href", "/");
				__builder.AddComponentParameter(30, "Weight", "primary");
				__builder.AddAttribute(31, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(32, "Play something else");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(33, "header");
				__builder.AddAttribute(34, "class", "cyc__head");
				__builder.OpenElement(35, "div");
				__builder.AddMarkupContent(36, "<div class=\"page__eyebrow\">Someone shared this with you</div>\n          ");
				__builder.OpenElement(37, "h1");
				__builder.AddAttribute(38, "class", "page__title");
				__builder.AddContent(39, challenge.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(40, "\n          ");
				__builder.OpenElement(41, "p");
				__builder.AddAttribute(42, "class", "rotate__line");
				__builder.OpenElement(43, "span");
				__builder.AddAttribute(44, "class", "rotate__villain");
				__builder.AddContent(45, challenge.HeroName ?? "Hero");
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(challenge.Aspect))
				{
					__builder.OpenElement(46, "span");
					__builder.AddAttribute(47, "class", "t-ink-3");
					__builder.AddContent(48, challenge.Aspect);
					__builder.CloseElement();
				}
				__builder.AddMarkupContent(49, "<span class=\"game__vs\"> against </span>\n            ");
				__builder.OpenElement(50, "span");
				__builder.AddAttribute(51, "class", "rotate__villain");
				__builder.AddContent(52, challenge.VillainName);
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(challenge.Difficulty))
				{
					__builder.OpenElement(53, "span");
					__builder.AddAttribute(54, "class", "t-ink-3");
					__builder.AddContent(55, challenge.Difficulty);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(56, "dl");
				__builder.AddAttribute(57, "class", "tally");
				__builder.OpenElement(58, "div");
				__builder.AddMarkupContent(59, "<dt>Played</dt>");
				__builder.OpenElement(60, "dd");
				__builder.AddAttribute(61, "class", "t-num");
				__builder.AddContent(62, challenge.TimesPlayed);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(63, "\n        ");
				__builder.OpenElement(64, "div");
				__builder.AddMarkupContent(65, "<dt>Win rate</dt>\n          ");
				__builder.OpenElement(66, "dd");
				__builder.AddAttribute(67, "class", "t-num");
				__builder.AddContent(68, (challenge.TimesPlayed > 0) ? challenge.WinRate.ToString("F0") : "—");
				__builder.AddMarkupContent(69, "<span class=\"t-num__of\">%</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(70, "\n        ");
				__builder.OpenElement(71, "div");
				__builder.AddMarkupContent(72, "<dt>Won</dt>");
				__builder.OpenElement(73, "dd");
				__builder.AddAttribute(74, "class", "t-num t-ok");
				__builder.AddContent(75, challenge.Wins);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(76, "\n        ");
				__builder.OpenElement(77, "div");
				__builder.AddMarkupContent(78, "<dt>Lost</dt>");
				__builder.OpenElement(79, "dd");
				__builder.AddAttribute(80, "class", "t-num t-danger");
				__builder.AddContent(81, challenge.Losses);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(82, "section");
				__builder.AddAttribute(83, "class", "rnd");
				__builder.AddMarkupContent(84, "<div class=\"page__eyebrow\">Fixed for everyone who plays it</div>\n        ");
				__builder.OpenElement(85, "div");
				__builder.AddAttribute(86, "class", "rnd__meta");
				__builder.AddAttribute(87, "style", "margin-top:var(--s-3)");
				__builder.OpenElement(88, "span");
				__builder.AddMarkupContent(89, "<b>Hero</b> ");
				__builder.AddContent(90, challenge.HeroName ?? "—");
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(challenge.Aspect))
				{
					__builder.OpenElement(91, "span");
					__builder.AddMarkupContent(92, "<b>Aspect</b> ");
					__builder.AddContent(93, challenge.Aspect);
					__builder.CloseElement();
				}
				__builder.OpenElement(94, "span");
				__builder.AddMarkupContent(95, "<b>Villain</b> ");
				__builder.AddContent(96, challenge.VillainName);
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(challenge.Difficulty))
				{
					__builder.OpenElement(97, "span");
					__builder.AddMarkupContent(98, "<b>Difficulty</b> ");
					__builder.AddContent(99, challenge.Difficulty);
					__builder.CloseElement();
				}
				if (challenge.DeckId.HasValue)
				{
					__builder.OpenElement(100, "span");
					__builder.AddMarkupContent(101, "<b>Deck</b>\n              ");
					__builder.OpenElement(102, "a");
					__builder.AddAttribute(103, "href", DeckReference.WebUrl(challenge.DeckId.Value));
					__builder.AddAttribute(104, "target", DeckReference.IsLocal(challenge.DeckId.Value) ? "_self" : "_blank");
					__builder.AddAttribute(105, "rel", "noopener");
					__builder.AddContent(106, challenge.DeckName ?? DeckReference.FallbackName(challenge.DeckId.Value));
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (challenge.Modules.Any())
				{
					__builder.OpenElement(107, "span");
					__builder.AddMarkupContent(108, "<b>Modules</b> ");
					__builder.AddContent(109, string.Join(", ", challenge.Modules));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (MaxSeats > 1)
				{
					__builder.OpenElement(110, "p");
					__builder.AddAttribute(111, "class", "t-tiny t-ink-3");
					__builder.AddAttribute(112, "style", "margin-top:var(--s-3)");
					__builder.AddContent(113, "Played with ");
					__builder.AddContent(114, string.Join(" or ", challenge.AllowedPlayerCounts.OrderBy((int c) => c)));
					__builder.AddContent(115, " heroes; each table size has its own board.");
					__builder.CloseElement();
					__builder.AddMarkupContent(116, "\n          ");
					__builder.OpenComponent<SeatRows>(117);
					__builder.AddComponentParameter(118, "Seats", RuntimeHelpers.TypeCheck(extraSeats));
					__builder.AddComponentParameter(119, "SeatsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (List<SeatSetup> v) =>
					{
						extraSeats = v;
					})));
					__builder.AddComponentParameter(120, "MaxSeats", RuntimeHelpers.TypeCheck(MaxSeats));
					__builder.AddComponentParameter(121, "MinSeats", RuntimeHelpers.TypeCheck(challenge.AllowedPlayerCounts.DefaultIfEmpty(1).Min()));
					__builder.AddComponentParameter(122, "Busy", RuntimeHelpers.TypeCheck(isStarting));
					__builder.AddComponentParameter(123, "AllowFriends", RuntimeHelpers.TypeCheck(value: false));
					__builder.AddComponentParameter(124, "BlockingChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
					{
						seatsBlocking = v;
					})));
					__builder.CloseComponent();
				}
				__builder.OpenElement(125, "div");
				__builder.AddAttribute(126, "style", "margin-top:var(--s-4)");
				__builder.OpenComponent<Button>(127);
				__builder.AddComponentParameter(128, "Weight", "primary");
				__builder.AddComponentParameter(129, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)StartChallenge)));
				__builder.AddComponentParameter(130, "Disabled", RuntimeHelpers.TypeCheck(isStarting || seatsBlocking != null));
				__builder.AddAttribute(131, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(132, isStarting ? "Starting…" : "Play it");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(133, "section");
				__builder.AddAttribute(134, "class", "rnd");
				__builder.AddAttribute(135, "style", "margin-top:var(--s-5)");
				__builder.AddMarkupContent(136, "<div class=\"page__eyebrow\">Fastest wins</div>");
				if (challenge.AllowedPlayerCounts.Count > 1)
				{
					__builder.OpenElement(137, "div");
					__builder.AddAttribute(138, "style", "display:flex;gap:var(--s-2);margin-top:var(--s-3)");
					foreach (int item in challenge.AllowedPlayerCounts.OrderBy((int c) => c))
					{
						int count = item;
						__builder.OpenComponent<Button>(139);
						__builder.AddComponentParameter(140, "Size", "sm");
						__builder.AddComponentParameter(141, "Weight", RuntimeHelpers.TypeCheck((count == lbPlayerCount) ? "primary" : "quiet"));
						__builder.AddComponentParameter(142, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ShowBoardFor(count))));
						__builder.AddAttribute(143, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(144, (count == 1) ? "Solo" : $"{count} heroes");
						}));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
				}
				if (leaderboard == null)
				{
					__builder.AddMarkupContent(145, "<p class=\"t-small t-ink-3\" style=\"margin-top:var(--s-3)\">Loading…</p>");
				}
				else if (leaderboard.Count == 0)
				{
					__builder.AddMarkupContent(146, "<p class=\"t-small t-ink-3\" style=\"margin-top:var(--s-3)\">No wins yet. Be first.</p>");
				}
				else
				{
					__builder.OpenElement(147, "div");
					__builder.AddAttribute(148, "class", "tbl-wrap");
					__builder.AddAttribute(149, "style", "margin-top:var(--s-3)");
					__builder.OpenElement(150, "table");
					__builder.AddAttribute(151, "class", "tbl");
					__builder.AddMarkupContent(152, "<thead><tr><th>#</th><th>Player</th><th>Turns</th><th>When</th></tr></thead>\n              ");
					__builder.OpenElement(153, "tbody");
					foreach (var (challengeLeaderboardEntryDto, num) in leaderboard.Select((ChallengeLeaderboardEntryDto e, int i) => (e: e, i: i)))
					{
						__builder.OpenElement(154, "tr");
						__builder.OpenElement(155, "td");
						__builder.AddContent(156, num + 1);
						__builder.CloseElement();
						__builder.OpenElement(157, "td");
						__builder.AddContent(158, challengeLeaderboardEntryDto.PlayerName);
						__builder.AddContent(159, " ");
						__builder.OpenComponent<NameplateTitle>(160);
						__builder.AddComponentParameter(161, "Title", RuntimeHelpers.TypeCheck(challengeLeaderboardEntryDto.Title));
						__builder.CloseComponent();
						__builder.CloseElement();
						__builder.OpenElement(162, "td");
						__builder.OpenElement(163, "b");
						__builder.AddContent(164, challengeLeaderboardEntryDto.Turns);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.OpenElement(165, "td");
						__builder.AddAttribute(166, "class", "t-ink-3");
						__builder.AddContent(167, challengeLeaderboardEntryDto.CompletedAt.ToLocalTime().ToString("d MMM"));
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			return;
		}
		__builder.OpenElement(168, "div");
		__builder.AddAttribute(169, "class", "challenge-page");
		__builder.OpenElement(170, "nav");
		__builder.AddAttribute(171, "class", "challenge-nav");
		__builder.OpenElement(172, "button");
		__builder.AddAttribute(173, "class", "nav-back");
		__builder.AddAttribute(174, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Navigation.NavigateTo("/");
		}));
		__builder.AddMarkupContent(175, "<span class=\"back-arrow\">&larr;</span>\n            ");
		__builder.AddMarkupContent(176, "<span>Home</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(177, "\n        ");
		__builder.AddMarkupContent(178, "<div class=\"nav-brand\">MARVEL CHAMPIONS</div>\n        <div class=\"nav-spacer\"></div>");
		__builder.CloseElement();
		if (isLoading)
		{
			__builder.AddMarkupContent(179, "<div class=\"loading-container\"><div class=\"spinner\"></div>\n            <p>Loading challenge...</p></div>");
		}
		else if (challenge == null)
		{
			__builder.OpenElement(180, "div");
			__builder.AddAttribute(181, "class", "error-container");
			__builder.AddMarkupContent(182, "<div class=\"error-icon\">!</div>\n            ");
			__builder.AddMarkupContent(183, "<h2>Challenge Not Found</h2>\n            ");
			__builder.OpenElement(184, "p");
			__builder.AddContent(185, errorMessage);
			__builder.CloseElement();
			__builder.AddMarkupContent(186, "\n            ");
			__builder.OpenElement(187, "button");
			__builder.AddAttribute(188, "class", "btn-primary");
			__builder.AddAttribute(189, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				Navigation.NavigateTo("/");
			}));
			__builder.AddMarkupContent(190, "\n                Return Home\n            ");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(191, "div");
			__builder.AddAttribute(192, "class", "challenge-content");
			__builder.OpenElement(193, "div");
			__builder.AddAttribute(194, "class", "matchup-visual");
			__builder.OpenElement(195, "div");
			__builder.AddAttribute(196, "class", "matchup-hero");
			__builder.OpenElement(197, "div");
			__builder.AddAttribute(198, "class", "character-circle hero");
			__builder.OpenElement(199, "span");
			__builder.AddAttribute(200, "class", "character-initial");
			__builder.AddContent(201, challenge.HeroName?.FirstOrDefault());
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(202, "\n                    ");
			__builder.OpenElement(203, "div");
			__builder.AddAttribute(204, "class", "character-name");
			__builder.AddContent(205, challenge.HeroName ?? "Hero");
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(challenge.Aspect))
			{
				__builder.OpenElement(206, "span");
				__builder.AddAttribute(207, "class", "aspect-pill " + challenge.Aspect?.ToLower());
				__builder.AddContent(208, challenge.Aspect);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(209, "\n\n                ");
			__builder.AddMarkupContent(210, "<div class=\"versus-badge\"><span>VS</span></div>\n\n                ");
			__builder.OpenElement(211, "div");
			__builder.AddAttribute(212, "class", "matchup-villain");
			__builder.OpenElement(213, "div");
			__builder.AddAttribute(214, "class", "character-circle villain");
			__builder.OpenElement(215, "span");
			__builder.AddAttribute(216, "class", "character-initial");
			__builder.AddContent(217, challenge.VillainName?.FirstOrDefault());
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(218, "\n                    ");
			__builder.OpenElement(219, "div");
			__builder.AddAttribute(220, "class", "character-name");
			__builder.AddContent(221, challenge.VillainName);
			__builder.CloseElement();
			__builder.AddMarkupContent(222, "\n                    ");
			__builder.OpenElement(223, "span");
			__builder.AddAttribute(224, "class", "difficulty-pill " + challenge.Difficulty?.ToLower());
			__builder.AddContent(225, challenge.Difficulty);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(226, "\n\n            \n            ");
			__builder.OpenElement(227, "div");
			__builder.AddAttribute(228, "class", "challenge-card");
			__builder.OpenElement(229, "div");
			__builder.AddAttribute(230, "class", "challenge-header");
			__builder.OpenElement(231, "h1");
			__builder.AddContent(232, challenge.Name);
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(challenge.Description))
			{
				__builder.OpenElement(233, "p");
				__builder.AddAttribute(234, "class", "challenge-description");
				__builder.AddContent(235, challenge.Description);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(236, "\n\n                \n                ");
			__builder.OpenElement(237, "div");
			__builder.AddAttribute(238, "class", "community-stats");
			__builder.OpenElement(239, "div");
			__builder.AddAttribute(240, "class", "stat-block");
			__builder.OpenElement(241, "div");
			__builder.AddAttribute(242, "class", "stat-number");
			__builder.AddContent(243, challenge.TimesPlayed);
			__builder.CloseElement();
			__builder.AddMarkupContent(244, "\n                        ");
			__builder.AddMarkupContent(245, "<div class=\"stat-label\">Total Plays</div>");
			__builder.CloseElement();
			__builder.AddMarkupContent(246, "\n                    <div class=\"stat-divider\"></div>\n                    ");
			__builder.OpenElement(247, "div");
			__builder.AddAttribute(248, "class", "stat-block highlight");
			__builder.OpenElement(249, "div");
			__builder.AddAttribute(250, "class", "stat-number");
			__builder.AddContent(251, (challenge.TimesPlayed > 0) ? challenge.WinRate.ToString("F0") : "—");
			__builder.AddContent(252, "%");
			__builder.CloseElement();
			__builder.AddMarkupContent(253, "\n                        ");
			__builder.AddMarkupContent(254, "<div class=\"stat-label\">Win Rate</div>");
			__builder.CloseElement();
			__builder.AddMarkupContent(255, "\n                    <div class=\"stat-divider\"></div>\n                    ");
			__builder.OpenElement(256, "div");
			__builder.AddAttribute(257, "class", "stat-block wins");
			__builder.OpenElement(258, "div");
			__builder.AddAttribute(259, "class", "stat-number");
			__builder.AddContent(260, challenge.Wins);
			__builder.CloseElement();
			__builder.AddMarkupContent(261, "\n                        ");
			__builder.AddMarkupContent(262, "<div class=\"stat-label\">Victories</div>");
			__builder.CloseElement();
			__builder.AddMarkupContent(263, "\n                    <div class=\"stat-divider\"></div>\n                    ");
			__builder.OpenElement(264, "div");
			__builder.AddAttribute(265, "class", "stat-block losses");
			__builder.OpenElement(266, "div");
			__builder.AddAttribute(267, "class", "stat-number");
			__builder.AddContent(268, challenge.Losses);
			__builder.CloseElement();
			__builder.AddMarkupContent(269, "\n                        ");
			__builder.AddMarkupContent(270, "<div class=\"stat-label\">Defeats</div>");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(271, "\n\n                \n                ");
			__builder.OpenElement(272, "div");
			__builder.AddAttribute(273, "class", "config-section");
			__builder.AddMarkupContent(274, "<div class=\"config-header\"><span class=\"lock-icon\">&#128274;</span>\n                        <span>Locked Configuration</span></div>\n\n                    ");
			__builder.OpenElement(275, "div");
			__builder.AddAttribute(276, "class", "config-details");
			if (challenge.DeckId.HasValue)
			{
				__builder.OpenElement(277, "div");
				__builder.AddAttribute(278, "class", "config-row");
				__builder.AddMarkupContent(279, "<span class=\"config-label\">Deck</span>\n                                ");
				__builder.OpenElement(280, "span");
				__builder.AddAttribute(281, "class", "config-value");
				__builder.AddContent(282, challenge.DeckName ?? DeckReference.FallbackName(challenge.DeckId.Value));
				__builder.AddMarkupContent(283, "\n                                    ");
				__builder.OpenElement(284, "a");
				__builder.AddAttribute(285, "href", DeckReference.WebUrl(challenge.DeckId.Value));
				__builder.AddAttribute(286, "target", DeckReference.IsLocal(challenge.DeckId.Value) ? "_self" : "_blank");
				__builder.AddAttribute(287, "class", "deck-link");
				__builder.AddAttribute(288, "title", "View on " + DeckReference.SourceName(challenge.DeckId.Value));
				__builder.AddContent(289, "↗");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (challenge.Modules.Any())
			{
				__builder.OpenElement(290, "div");
				__builder.AddAttribute(291, "class", "config-row");
				__builder.AddMarkupContent(292, "<span class=\"config-label\">Modules</span>\n                                ");
				__builder.OpenElement(293, "div");
				__builder.AddAttribute(294, "class", "module-list");
				foreach (string module in challenge.Modules)
				{
					__builder.OpenElement(295, "span");
					__builder.AddAttribute(296, "class", "module-tag");
					__builder.AddContent(297, module);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(298, "\n\n                \n                ");
			__builder.OpenElement(299, "button");
			__builder.AddAttribute(300, "class", "play-button");
			__builder.AddAttribute(301, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)StartChallenge));
			__builder.AddAttribute(302, "disabled", isStarting);
			if (isStarting)
			{
				__builder.AddMarkupContent(303, "<span class=\"button-spinner\"></span>\n                        ");
				__builder.AddMarkupContent(304, "<span>Starting Game...</span>");
			}
			else
			{
				__builder.AddMarkupContent(305, "<span class=\"play-icon\">&#9654;</span>\n                        ");
				__builder.AddMarkupContent(306, "<span>Accept Challenge</span>");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(307, "\n\n                \n                ");
			__builder.OpenElement(308, "div");
			__builder.AddAttribute(309, "class", "challenge-meta");
			__builder.OpenElement(310, "span");
			__builder.AddContent(311, "Created by ");
			__builder.OpenElement(312, "strong");
			__builder.AddContent(313, challenge.CreatedByDisplayName);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(314, "\n                    ");
			__builder.AddMarkupContent(315, "<span class=\"meta-dot\">&#8226;</span>\n                    ");
			__builder.OpenElement(316, "span");
			__builder.AddContent(317, challenge.CreatedAt.ToString("MMMM d, yyyy"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(318, "\n\n                \n                ");
			__builder.OpenElement(319, "div");
			__builder.AddAttribute(320, "class", "share-section");
			__builder.OpenElement(321, "button");
			__builder.AddAttribute(322, "class", "share-button");
			__builder.AddAttribute(323, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)CopyShareLink));
			__builder.AddMarkupContent(324, "<span class=\"share-icon\">&#128279;</span>\n                        ");
			__builder.AddMarkupContent(325, "<span>Copy Challenge Link</span>");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(326, "<style>\n    .challenge-page {\n        min-height: 100vh;\n        background: linear-gradient(180deg, #0d0d1a 0%, #1a1a2e 50%, #0d0d1a 100%);\n        color: white;\n        display: flex;\n        flex-direction: column;\n    }\n\n    /* Navigation */\n    .challenge-nav {\n        display: flex;\n        align-items: center;\n        justify-content: space-between;\n        padding: 1rem 2rem;\n        background: rgba(0, 0, 0, 0.4);\n        border-bottom: 1px solid rgba(255, 255, 255, 0.1);\n    }\n\n    .nav-back {\n        display: flex;\n        align-items: center;\n        gap: 0.5rem;\n        background: transparent;\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        color: rgba(255, 255, 255, 0.8);\n        padding: 0.5rem 1rem;\n        border-radius: 6px;\n        cursor: pointer;\n        transition: all 0.2s;\n        font-size: 0.9rem;\n    }\n\n    .nav-back:hover {\n        background: rgba(255, 255, 255, 0.1);\n        border-color: rgba(255, 255, 255, 0.3);\n    }\n\n    .back-arrow {\n        font-size: 1.1rem;\n    }\n\n    .nav-brand {\n        font-weight: 700;\n        letter-spacing: 0.15em;\n        color: #ed1d24;\n        font-size: 0.9rem;\n    }\n\n    .nav-spacer {\n        width: 80px;\n    }\n\n    /* Loading & Error States */\n    .loading-container,\n    .error-container {\n        flex: 1;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        justify-content: center;\n        text-align: center;\n        padding: 2rem;\n    }\n\n    .spinner {\n        width: 48px;\n        height: 48px;\n        border: 3px solid rgba(255, 255, 255, 0.1);\n        border-top-color: #ed1d24;\n        border-radius: 50%;\n        animation: spin 1s linear infinite;\n        margin-bottom: 1rem;\n    }\n\n    .error-icon {\n        width: 64px;\n        height: 64px;\n        border-radius: 50%;\n        background: rgba(237, 29, 36, 0.2);\n        border: 2px solid #ed1d24;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 2rem;\n        font-weight: bold;\n        color: #ed1d24;\n        margin-bottom: 1.5rem;\n    }\n\n    .error-container h2 {\n        margin: 0 0 0.5rem;\n        color: #fff;\n    }\n\n    .error-container p {\n        color: rgba(255, 255, 255, 0.6);\n        margin-bottom: 1.5rem;\n    }\n\n    @keyframes spin {\n        to { transform: rotate(360deg); }\n    }\n\n    /* Main Content */\n    .challenge-content {\n        flex: 1;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        padding: 2rem;\n        max-width: 700px;\n        margin: 0 auto;\n        width: 100%;\n    }\n\n    /* Matchup Visual */\n    .matchup-visual {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        gap: 2rem;\n        margin-bottom: 2rem;\n        width: 100%;\n    }\n\n    .matchup-hero,\n    .matchup-villain {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 0.75rem;\n    }\n\n    .character-circle {\n        width: 80px;\n        height: 80px;\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 2rem;\n        font-weight: 700;\n        border: 3px solid;\n        transition: transform 0.3s, box-shadow 0.3s;\n    }\n\n    .character-circle.hero {\n        background: linear-gradient(135deg, #1e40af, #3b82f6);\n        border-color: #60a5fa;\n        box-shadow: 0 0 30px rgba(59, 130, 246, 0.3);\n    }\n\n    .character-circle.villain {\n        background: linear-gradient(135deg, #991b1b, #dc2626);\n        border-color: #f87171;\n        box-shadow: 0 0 30px rgba(220, 38, 38, 0.3);\n    }\n\n    .character-initial {\n        color: white;\n        text-shadow: 0 2px 4px rgba(0, 0, 0, 0.3);\n    }\n\n    .character-name {\n        font-size: 1.1rem;\n        font-weight: 600;\n        color: #fff;\n    }\n\n    .aspect-pill,\n    .difficulty-pill {\n        font-size: 0.75rem;\n        padding: 0.25rem 0.75rem;\n        border-radius: 12px;\n        font-weight: 500;\n        text-transform: uppercase;\n        letter-spacing: 0.05em;\n    }\n\n    .aspect-pill.aggression { background: rgba(239, 68, 68, 0.2); color: #f87171; border: 1px solid rgba(239, 68, 68, 0.3); }\n    .aspect-pill.justice { background: rgba(251, 191, 36, 0.2); color: #fbbf24; border: 1px solid rgba(251, 191, 36, 0.3); }\n    .aspect-pill.leadership { background: rgba(59, 130, 246, 0.2); color: #60a5fa; border: 1px solid rgba(59, 130, 246, 0.3); }\n    .aspect-pill.protection { background: rgba(34, 197, 94, 0.2); color: #4ade80; border: 1px solid rgba(34, 197, 94, 0.3); }\n\n    .difficulty-pill.standard { background: rgba(156, 163, 175, 0.2); color: #9ca3af; border: 1px solid rgba(156, 163, 175, 0.3); }\n    .difficulty-pill.expert { background: rgba(249, 115, 22, 0.2); color: #fb923c; border: 1px solid rgba(249, 115, 22, 0.3); }\n\n    .versus-badge {\n        width: 48px;\n        height: 48px;\n        background: linear-gradient(135deg, #fbbf24, #f59e0b);\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-weight: 800;\n        font-size: 0.9rem;\n        color: #1a1a2e;\n        box-shadow: 0 4px 20px rgba(251, 191, 36, 0.3);\n    }\n\n    /* Challenge Card */\n    .challenge-card {\n        background: rgba(255, 255, 255, 0.03);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 20px;\n        padding: 2rem;\n        width: 100%;\n    }\n\n    .challenge-header {\n        text-align: center;\n        margin-bottom: 1.5rem;\n    }\n\n    .challenge-header h1 {\n        margin: 0 0 0.5rem;\n        font-size: 1.75rem;\n        color: #fff;\n    }\n\n    .challenge-description {\n        color: rgba(255, 255, 255, 0.6);\n        margin: 0;\n        font-size: 0.95rem;\n    }\n\n    /* Community Stats */\n    .community-stats {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 12px;\n        padding: 1.25rem;\n        margin-bottom: 1.5rem;\n        gap: 0;\n    }\n\n    .stat-block {\n        flex: 1;\n        text-align: center;\n        padding: 0 1rem;\n    }\n\n    .stat-number {\n        font-size: 1.5rem;\n        font-weight: 700;\n        color: #fff;\n    }\n\n    .stat-block.highlight .stat-number { color: #fbbf24; }\n    .stat-block.wins .stat-number { color: #4ade80; }\n    .stat-block.losses .stat-number { color: #f87171; }\n\n    .stat-label {\n        font-size: 0.7rem;\n        color: rgba(255, 255, 255, 0.5);\n        text-transform: uppercase;\n        letter-spacing: 0.08em;\n        margin-top: 0.25rem;\n    }\n\n    .stat-divider {\n        width: 1px;\n        height: 40px;\n        background: rgba(255, 255, 255, 0.1);\n    }\n\n    /* Config Section */\n    .config-section {\n        border: 1px solid rgba(255, 255, 255, 0.08);\n        border-radius: 12px;\n        padding: 1rem;\n        margin-bottom: 1.5rem;\n        background: rgba(0, 0, 0, 0.2);\n    }\n\n    .config-header {\n        display: flex;\n        align-items: center;\n        gap: 0.5rem;\n        font-size: 0.75rem;\n        text-transform: uppercase;\n        letter-spacing: 0.1em;\n        color: rgba(255, 255, 255, 0.5);\n        margin-bottom: 0.75rem;\n    }\n\n    .lock-icon {\n        font-size: 0.9rem;\n    }\n\n    .config-details {\n        display: flex;\n        flex-direction: column;\n        gap: 0.75rem;\n    }\n\n    .config-row {\n        display: flex;\n        justify-content: space-between;\n        align-items: flex-start;\n        gap: 1rem;\n    }\n\n    .config-label {\n        color: rgba(255, 255, 255, 0.5);\n        font-size: 0.85rem;\n        flex-shrink: 0;\n    }\n\n    .config-value {\n        color: #fff;\n        font-size: 0.9rem;\n        text-align: right;\n        display: flex;\n        align-items: center;\n        gap: 0.5rem;\n    }\n\n    .deck-link {\n        color: #60a5fa;\n        text-decoration: none;\n        font-size: 0.9rem;\n        opacity: 0.8;\n    }\n\n    .deck-link:hover {\n        opacity: 1;\n    }\n\n    .module-list {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 0.5rem;\n        justify-content: flex-end;\n    }\n\n    .module-tag {\n        background: rgba(139, 92, 246, 0.2);\n        color: #a78bfa;\n        padding: 0.25rem 0.6rem;\n        border-radius: 6px;\n        font-size: 0.8rem;\n        border: 1px solid rgba(139, 92, 246, 0.3);\n    }\n\n    /* Play Button */\n    .play-button {\n        width: 100%;\n        background: linear-gradient(135deg, #dc2626, #b91c1c);\n        border: none;\n        border-radius: 12px;\n        color: white;\n        font-size: 1.1rem;\n        font-weight: 600;\n        padding: 1rem 2rem;\n        cursor: pointer;\n        transition: all 0.3s ease;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        gap: 0.75rem;\n        margin-bottom: 1.5rem;\n    }\n\n    .play-button:hover:not(:disabled) {\n        background: linear-gradient(135deg, #ef4444, #dc2626);\n        transform: translateY(-2px);\n        box-shadow: 0 8px 30px rgba(220, 38, 38, 0.4);\n    }\n\n    .play-button:disabled {\n        opacity: 0.6;\n        cursor: not-allowed;\n        transform: none;\n    }\n\n    .play-icon {\n        font-size: 0.9rem;\n    }\n\n    .button-spinner {\n        width: 20px;\n        height: 20px;\n        border: 2px solid rgba(255, 255, 255, 0.3);\n        border-top-color: white;\n        border-radius: 50%;\n        animation: spin 1s linear infinite;\n    }\n\n    /* Meta */\n    .challenge-meta {\n        text-align: center;\n        color: rgba(255, 255, 255, 0.4);\n        font-size: 0.85rem;\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        gap: 0.5rem;\n        flex-wrap: wrap;\n        margin-bottom: 1rem;\n    }\n\n    .challenge-meta strong {\n        color: rgba(255, 255, 255, 0.6);\n    }\n\n    .meta-dot {\n        opacity: 0.5;\n    }\n\n    /* Share Section */\n    .share-section {\n        text-align: center;\n        padding-top: 1rem;\n        border-top: 1px solid rgba(255, 255, 255, 0.08);\n    }\n\n    .share-button {\n        background: transparent;\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        color: rgba(255, 255, 255, 0.7);\n        padding: 0.6rem 1.25rem;\n        border-radius: 8px;\n        cursor: pointer;\n        font-size: 0.85rem;\n        display: inline-flex;\n        align-items: center;\n        gap: 0.5rem;\n        transition: all 0.2s;\n    }\n\n    .share-button:hover {\n        background: rgba(255, 255, 255, 0.05);\n        border-color: rgba(255, 255, 255, 0.3);\n        color: #fff;\n    }\n\n    .share-icon {\n        font-size: 1rem;\n    }\n\n    .btn-primary {\n        padding: 0.75rem 1.5rem;\n        background: linear-gradient(135deg, #dc2626, #b91c1c);\n        border: none;\n        border-radius: 8px;\n        color: white;\n        cursor: pointer;\n        font-weight: 500;\n        transition: all 0.2s ease;\n    }\n\n    .btn-primary:hover {\n        background: linear-gradient(135deg, #ef4444, #dc2626);\n    }\n\n    /* Responsive */\n    @media (max-width: 600px) {\n        .challenge-nav {\n            padding: 0.75rem 1rem;\n        }\n\n        .nav-brand {\n            font-size: 0.75rem;\n        }\n\n        .challenge-content {\n            padding: 1rem;\n        }\n\n        .matchup-visual {\n            gap: 1rem;\n        }\n\n        .character-circle {\n            width: 60px;\n            height: 60px;\n            font-size: 1.5rem;\n        }\n\n        .character-name {\n            font-size: 0.95rem;\n        }\n\n        .versus-badge {\n            width: 36px;\n            height: 36px;\n            font-size: 0.75rem;\n        }\n\n        .challenge-card {\n            padding: 1.25rem;\n        }\n\n        .community-stats {\n            flex-wrap: wrap;\n            gap: 0.5rem;\n        }\n\n        .stat-block {\n            flex: 0 0 calc(50% - 0.5rem);\n            padding: 0.5rem;\n        }\n\n        .stat-divider {\n            display: none;\n        }\n\n        .stat-number {\n            font-size: 1.25rem;\n        }\n    }\n</style>");
	}

	private async Task LoadLeaderboard()
	{
		if (challenge == null)
		{
			return;
		}
		try
		{
			leaderboard = (await Http.GetFromJsonAsync<List<ChallengeLeaderboardEntryDto>>($"api/challenge/{LinkCode}/leaderboard?playerCount={lbPlayerCount}")) ?? new List<ChallengeLeaderboardEntryDto>();
		}
		catch
		{
			leaderboard = new List<ChallengeLeaderboardEntryDto>();
		}
	}

	private async Task ShowBoardFor(int count)
	{
		if (count != lbPlayerCount)
		{
			lbPlayerCount = count;
			leaderboard = null;
			await LoadLeaderboard();
			StateHasChanged();
		}
	}

	protected override async Task OnInitializedAsync()
	{
		await LoadChallenge();
	}

	private async Task LoadChallenge()
	{
		_ = 2;
		try
		{
			isLoading = true;
			HttpResponseMessage httpResponseMessage = await Http.GetAsync("api/challenge/" + LinkCode);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				challenge = await httpResponseMessage.Content.ReadFromJsonAsync<ChallengeLinkDto>();
				await LoadLeaderboard();
			}
			else if (httpResponseMessage.StatusCode == HttpStatusCode.NotFound)
			{
				errorMessage = "This challenge link is invalid or has expired.";
			}
			else
			{
				errorMessage = "Failed to load challenge. Please try again.";
			}
		}
		catch (Exception ex)
		{
			errorMessage = "Error loading challenge: " + ex.Message;
		}
		finally
		{
			isLoading = false;
		}
	}

	private async Task StartChallenge()
	{
		if (challenge == null || isStarting)
		{
			return;
		}
		try
		{
			isStarting = true;
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/" + LinkCode + "/play", new PlayChallengeRequest
			{
				ExtraSeats = extraSeats
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				ChallengeGameResponse challengeGameResponse = await httpResponseMessage.Content.ReadFromJsonAsync<ChallengeGameResponse>();
				if (challengeGameResponse != null)
				{
					Navigation.NavigateTo("/game/" + challengeGameResponse.GameSessionId + "?attempt=" + challengeGameResponse.AttemptId);
				}
			}
			else
			{
				string text = await httpResponseMessage.Content.ReadAsStringAsync();
				ToastService.ShowError("Failed to start challenge: " + text);
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Error starting challenge: " + ex.Message);
		}
		finally
		{
			isStarting = false;
		}
	}

	private async Task CopyShareLink()
	{
		try
		{
			string text = Navigation.BaseUri.TrimEnd('/') + "/play/" + LinkCode;
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", text);
			ToastService.ShowSuccess("Challenge link copied to clipboard!");
		}
		catch
		{
			ToastService.ShowError("Failed to copy link");
		}
	}
}
