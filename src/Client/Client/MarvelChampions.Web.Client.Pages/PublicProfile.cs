using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[Route("/u/{Slug}")]
[Route("/admin/profile/{UserId}")]
public class PublicProfile : ComponentBase
{
	private bool loading = true;

	private bool notFound;

	private PublicProfileDto? profile;

	[Parameter]
	public string Slug { get; set; } = "";

	[Parameter]
	public string? UserId { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, profile?.DisplayName ?? Slug);
			renderTreeBuilder.AddMarkupContent(3, " · Marvel Champions");
		}));
		__builder.CloseComponent();
		if (Ui.IsV2)
		{
			__builder.OpenElement(4, "div");
			__builder.AddAttribute(5, "class", "page");
			__builder.OpenElement(6, "div");
			__builder.AddAttribute(7, "class", "page__inner cyc");
			if (loading)
			{
				__builder.AddMarkupContent(8, "<p class=\"t-prose t-ink-3\">Loading…</p>");
			}
			else if (notFound || profile == null)
			{
				__builder.AddMarkupContent(9, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Player</div>\n          <h1 class=\"page__title\">Profile not found</h1>\n          <p class=\"t-small t-ink-3\">No one has that handle, or their profile is private.</p></div></header>\n      ");
				__builder.OpenElement(10, "div");
				__builder.AddAttribute(11, "style", "margin-top:var(--s-4)");
				__builder.OpenComponent<Button>(12);
				__builder.AddComponentParameter(13, "Href", "/");
				__builder.AddComponentParameter(14, "Weight", "primary");
				__builder.AddAttribute(15, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(16, "Play something");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(17, "header");
				__builder.AddAttribute(18, "class", "cyc__head");
				__builder.OpenElement(19, "div");
				if (profile.IsPrivate)
				{
					__builder.AddMarkupContent(20, "<p class=\"t-small t-ink-3\">Private profile. You can see it as an admin.</p>");
				}
				__builder.OpenElement(21, "div");
				__builder.AddAttribute(22, "class", "page__eyebrow");
				__builder.AddContent(23, string.IsNullOrEmpty(profile.Slug) ? "no handle" : ("@" + profile.Slug));
				__builder.AddContent(24, " · joined ");
				__builder.AddContent(25, profile.JoinedAt.ToString("MMMM yyyy"));
				__builder.CloseElement();
				__builder.AddMarkupContent(26, "\n          ");
				__builder.OpenElement(27, "h1");
				__builder.AddAttribute(28, "class", "page__title");
				__builder.AddContent(29, profile.DisplayName);
				__builder.CloseElement();
				__builder.AddMarkupContent(30, "\n          ");
				__builder.OpenComponent<NameplateTitle>(31);
				__builder.AddComponentParameter(32, "Title", RuntimeHelpers.TypeCheck(profile.Nameplate));
				__builder.CloseComponent();
				if (!string.IsNullOrWhiteSpace(profile.Bio))
				{
					__builder.OpenElement(33, "p");
					__builder.AddAttribute(34, "class", "page__sub");
					__builder.AddContent(35, profile.Bio);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(36, "\n        ");
				__builder.OpenElement(37, "div");
				__builder.AddAttribute(38, "class", "cyc__score");
				__builder.OpenElement(39, "span");
				__builder.AddAttribute(40, "class", "t-num t-num--xl");
				__builder.AddContent(41, (profile.WinRate * 100.0).ToString("0"));
				__builder.AddMarkupContent(42, "<span class=\"t-num__of\">%</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(43, "\n          ");
				__builder.OpenElement(44, "span");
				__builder.AddAttribute(45, "class", "t-label");
				__builder.AddMarkupContent(46, "won<br>");
				__builder.AddContent(47, profile.TotalWins);
				__builder.AddContent(48, " of ");
				__builder.AddContent(49, profile.TotalGames);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(50, "dl");
				__builder.AddAttribute(51, "class", "tally");
				__builder.OpenElement(52, "div");
				__builder.AddMarkupContent(53, "<dt>Games</dt>");
				__builder.OpenElement(54, "dd");
				__builder.AddAttribute(55, "class", "t-num");
				__builder.AddContent(56, profile.TotalGames);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(57, "\n        ");
				__builder.OpenElement(58, "div");
				__builder.AddMarkupContent(59, "<dt>Won</dt>");
				__builder.OpenElement(60, "dd");
				__builder.AddAttribute(61, "class", "t-num t-ok");
				__builder.AddContent(62, profile.TotalWins);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(63, "\n        ");
				__builder.OpenElement(64, "div");
				__builder.AddMarkupContent(65, "<dt>Win rate</dt>");
				__builder.OpenElement(66, "dd");
				__builder.AddAttribute(67, "class", "t-num");
				__builder.AddContent(68, (profile.WinRate * 100.0).ToString("0"));
				__builder.AddMarkupContent(69, "<span class=\"t-num__of\">%</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(70, "\n        ");
				__builder.OpenElement(71, "div");
				__builder.AddMarkupContent(72, "<dt>Current streak</dt>");
				__builder.OpenElement(73, "dd");
				__builder.AddAttribute(74, "class", "t-num");
				__builder.AddContent(75, profile.CurrentStreak);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				List<RecentGameDto> recentGames = profile.RecentGames;
				if (recentGames != null && recentGames.Any())
				{
					__builder.AddMarkupContent(76, "<h2 class=\"cyc__sub t-label t-label--lg\">Recent games</h2>\n        ");
					__builder.OpenElement(77, "ul");
					__builder.AddAttribute(78, "class", "games");
					foreach (RecentGameDto recentGame in profile.RecentGames)
					{
						bool flag = recentGame.Result == "Victory";
						__builder.OpenElement(79, "li");
						__builder.AddAttribute(80, "class", "game " + (flag ? "is-won" : "is-lost"));
						__builder.OpenElement(81, "div");
						__builder.AddAttribute(82, "class", "game__line");
						__builder.OpenElement(83, "span");
						__builder.AddAttribute(84, "class", "game__result t-label");
						__builder.AddContent(85, flag ? "Won" : "Lost");
						__builder.CloseElement();
						__builder.AddMarkupContent(86, "\n                ");
						__builder.OpenElement(87, "span");
						__builder.AddAttribute(88, "class", "game__matchup");
						__builder.OpenElement(89, "b");
						__builder.AddContent(90, recentGame.HeroName);
						__builder.CloseElement();
						__builder.AddMarkupContent(91, "<span class=\"game__vs\">vs</span>");
						__builder.OpenElement(92, "b");
						__builder.AddContent(93, recentGame.VillainName);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(94, "\n                ");
						__builder.OpenElement(95, "span");
						__builder.AddAttribute(96, "class", "game__when t-small t-ink-3");
						__builder.AddContent(97, recentGame.TotalTurns);
						__builder.AddContent(98, " turns · ");
						__builder.AddContent(99, recentGame.Difficulty);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				else
				{
					__builder.AddMarkupContent(100, "<p class=\"t-prose t-ink-3\">No games shared yet.</p>");
				}
				if (profile.HeroRecords.Count > 0)
				{
					__builder.AddMarkupContent(101, "<h2 class=\"cyc__sub t-label t-label--lg\">By hero</h2>\n        ");
					__builder.OpenElement(102, "div");
					__builder.AddAttribute(103, "class", "tbl-wrap");
					__builder.OpenElement(104, "table");
					__builder.AddAttribute(105, "class", "tbl");
					__builder.AddMarkupContent(106, "<thead><tr><th>Hero</th><th>Won</th><th>Lost</th><th>Win rate</th><th>Fastest</th><th>Streak</th></tr></thead>\n            ");
					__builder.OpenElement(107, "tbody");
					foreach (HeroRecordDto heroRecord in profile.HeroRecords)
					{
						__builder.OpenElement(108, "tr");
						__builder.OpenElement(109, "td");
						__builder.AddContent(110, heroRecord.HeroName);
						__builder.CloseElement();
						__builder.AddMarkupContent(111, "\n                  ");
						__builder.OpenElement(112, "td");
						__builder.AddAttribute(113, "class", "t-ok");
						__builder.AddContent(114, heroRecord.Wins);
						__builder.CloseElement();
						__builder.AddMarkupContent(115, "\n                  ");
						__builder.OpenElement(116, "td");
						__builder.AddAttribute(117, "class", "t-danger");
						__builder.AddContent(118, heroRecord.Losses);
						__builder.CloseElement();
						__builder.AddMarkupContent(119, "\n                  ");
						__builder.OpenElement(120, "td");
						__builder.AddContent(121, (heroRecord.WinRate * 100.0).ToString("0"));
						__builder.AddContent(122, "%");
						__builder.CloseElement();
						__builder.AddMarkupContent(123, "\n                  ");
						__builder.OpenElement(124, "td");
						__builder.AddContent(125, heroRecord.FastestWinTurns.HasValue ? (heroRecord.FastestWinTurns + " turns") : "—");
						__builder.CloseElement();
						__builder.AddMarkupContent(126, "\n                  ");
						__builder.OpenElement(127, "td");
						__builder.AddContent(128, heroRecord.LongestWinStreak);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenComponent<NameplateGrid>(129);
				__builder.AddComponentParameter(130, "Heading", "Hero mastery");
				__builder.AddComponentParameter(131, "Items", RuntimeHelpers.TypeCheck(profile.HeroTiers));
				__builder.CloseComponent();
				__builder.AddMarkupContent(132, "\n      ");
				__builder.OpenComponent<NameplateGrid>(133);
				__builder.AddComponentParameter(134, "Heading", "Villain conquests");
				__builder.AddComponentParameter(135, "Items", RuntimeHelpers.TypeCheck(profile.VillainTiers));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			return;
		}
		__builder.OpenElement(136, "div");
		__builder.AddAttribute(137, "class", "prof-page");
		if (loading)
		{
			__builder.AddMarkupContent(138, "<div class=\"prof-empty\">Loading…</div>");
		}
		else if (notFound)
		{
			__builder.AddMarkupContent(139, "<div class=\"prof-empty\"><h2>Profile not found</h2>\n            <p>This handle isn't claimed, or the profile is private.</p>\n            <a class=\"prof-cta\" href=\"/test\">Back to play</a></div>");
		}
		else if (profile != null)
		{
			__builder.OpenElement(140, "header");
			__builder.AddAttribute(141, "class", "prof-header");
			__builder.OpenElement(142, "div");
			__builder.AddAttribute(143, "class", "prof-avatar");
			__builder.AddContent(144, Initials(profile.DisplayName));
			__builder.CloseElement();
			__builder.AddMarkupContent(145, "\n            ");
			__builder.OpenElement(146, "div");
			__builder.OpenElement(147, "h1");
			__builder.AddContent(148, profile.DisplayName);
			__builder.CloseElement();
			__builder.AddMarkupContent(149, "\n                ");
			__builder.OpenComponent<NameplateTitle>(150);
			__builder.AddComponentParameter(151, "Title", RuntimeHelpers.TypeCheck(profile.Nameplate));
			__builder.CloseComponent();
			__builder.AddMarkupContent(152, "\n                ");
			__builder.OpenElement(153, "div");
			__builder.AddAttribute(154, "class", "prof-handle");
			__builder.AddContent(155, string.IsNullOrEmpty(profile.Slug) ? "no handle" : ("@" + profile.Slug));
			__builder.AddMarkupContent(156, " · joined ");
			__builder.AddContent(157, profile.JoinedAt.ToString("MMM yyyy"));
			__builder.AddContent(158, profile.IsPrivate ? " · private profile (admin view)" : "");
			__builder.CloseElement();
			if (!string.IsNullOrWhiteSpace(profile.Bio))
			{
				__builder.OpenElement(159, "p");
				__builder.AddAttribute(160, "class", "prof-bio");
				__builder.AddContent(161, profile.Bio);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(162, "section");
			__builder.AddAttribute(163, "class", "prof-stats");
			__builder.OpenElement(164, "div");
			__builder.AddAttribute(165, "class", "prof-stat");
			__builder.OpenElement(166, "div");
			__builder.AddAttribute(167, "class", "ps-v");
			__builder.AddContent(168, profile.TotalWins);
			__builder.CloseElement();
			__builder.AddMarkupContent(169, "\n                ");
			__builder.AddMarkupContent(170, "<div class=\"ps-l\">wins</div>");
			__builder.CloseElement();
			__builder.AddMarkupContent(171, "\n            ");
			__builder.OpenElement(172, "div");
			__builder.AddAttribute(173, "class", "prof-stat");
			__builder.OpenElement(174, "div");
			__builder.AddAttribute(175, "class", "ps-v");
			__builder.AddContent(176, (profile.WinRate * 100.0).ToString("0"));
			__builder.AddContent(177, "%");
			__builder.CloseElement();
			__builder.AddMarkupContent(178, "\n                ");
			__builder.AddMarkupContent(179, "<div class=\"ps-l\">win rate</div>");
			__builder.CloseElement();
			__builder.AddMarkupContent(180, "\n            ");
			__builder.OpenElement(181, "div");
			__builder.AddAttribute(182, "class", "prof-stat");
			__builder.OpenElement(183, "div");
			__builder.AddAttribute(184, "class", "ps-v");
			__builder.AddContent(185, profile.CurrentStreak);
			__builder.CloseElement();
			__builder.AddMarkupContent(186, "\n                ");
			__builder.AddMarkupContent(187, "<div class=\"ps-l\">current streak</div>");
			__builder.CloseElement();
			__builder.AddMarkupContent(188, "\n            ");
			__builder.OpenElement(189, "div");
			__builder.AddAttribute(190, "class", "prof-stat");
			__builder.OpenElement(191, "div");
			__builder.AddAttribute(192, "class", "ps-v");
			__builder.AddContent(193, profile.TotalGames);
			__builder.CloseElement();
			__builder.AddMarkupContent(194, "\n                ");
			__builder.AddMarkupContent(195, "<div class=\"ps-l\">games played</div>");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(196, "section");
			__builder.AddAttribute(197, "class", "prof-section");
			__builder.AddMarkupContent(198, "<h2>Recent games</h2>");
			if (profile.RecentGames.Count == 0)
			{
				__builder.AddMarkupContent(199, "<p class=\"prof-sub\">No games yet.</p>");
			}
			else
			{
				__builder.OpenElement(200, "ul");
				__builder.AddAttribute(201, "class", "prof-recent");
				foreach (RecentGameDto recentGame2 in profile.RecentGames)
				{
					__builder.OpenElement(202, "li");
					__builder.AddAttribute(203, "class", "prof-recent-row " + ((recentGame2.Result == "Victory") ? "win" : "loss"));
					__builder.OpenElement(204, "span");
					__builder.AddAttribute(205, "class", "prr-icon");
					__builder.AddContent(206, (recentGame2.Result == "Victory") ? "W" : "L");
					__builder.CloseElement();
					__builder.AddMarkupContent(207, "\n                            ");
					__builder.OpenElement(208, "span");
					__builder.AddAttribute(209, "class", "prr-pair");
					__builder.OpenElement(210, "strong");
					__builder.AddContent(211, recentGame2.HeroName);
					__builder.CloseElement();
					__builder.AddContent(212, " vs ");
					__builder.AddContent(213, recentGame2.VillainName);
					__builder.CloseElement();
					__builder.AddMarkupContent(214, "\n                            ");
					__builder.OpenElement(215, "span");
					__builder.AddAttribute(216, "class", "prr-meta");
					__builder.AddContent(217, recentGame2.TotalTurns);
					__builder.AddMarkupContent(218, " turns · ");
					__builder.AddContent(219, recentGame2.Difficulty);
					__builder.CloseElement();
					__builder.AddMarkupContent(220, "\n                            ");
					__builder.OpenElement(221, "span");
					__builder.AddAttribute(222, "class", "prr-time");
					__builder.AddContent(223, RelativeTime(recentGame2.CompletedAt));
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (profile.HeroRecords.Count > 0)
			{
				__builder.OpenElement(224, "section");
				__builder.AddAttribute(225, "class", "prof-section");
				__builder.AddMarkupContent(226, "<h2>By hero</h2>\n                ");
				__builder.OpenElement(227, "div");
				__builder.AddAttribute(228, "class", "prof-table");
				__builder.AddMarkupContent(229, "<div class=\"prof-row prof-head\"><span>Hero</span><span>W</span><span>L</span><span>Win%</span><span>Fastest</span><span>Streak</span></div>");
				foreach (HeroRecordDto heroRecord2 in profile.HeroRecords)
				{
					__builder.OpenElement(230, "div");
					__builder.AddAttribute(231, "class", "prof-row");
					__builder.OpenElement(232, "span");
					__builder.AddAttribute(233, "class", "prof-hero");
					__builder.AddContent(234, heroRecord2.HeroName);
					__builder.CloseElement();
					__builder.AddMarkupContent(235, "\n                            ");
					__builder.OpenElement(236, "span");
					__builder.AddContent(237, heroRecord2.Wins);
					__builder.CloseElement();
					__builder.AddMarkupContent(238, "\n                            ");
					__builder.OpenElement(239, "span");
					__builder.AddContent(240, heroRecord2.Losses);
					__builder.CloseElement();
					__builder.AddMarkupContent(241, "\n                            ");
					__builder.OpenElement(242, "span");
					__builder.AddContent(243, (heroRecord2.WinRate * 100.0).ToString("0"));
					__builder.AddContent(244, "%");
					__builder.CloseElement();
					__builder.AddMarkupContent(245, "\n                            ");
					__builder.OpenElement(246, "span");
					__builder.AddContent(247, heroRecord2.FastestWinTurns.HasValue ? (heroRecord2.FastestWinTurns + "T") : "—");
					__builder.CloseElement();
					__builder.AddMarkupContent(248, "\n                            ");
					__builder.OpenElement(249, "span");
					__builder.AddContent(250, heroRecord2.LongestWinStreak);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenComponent<NameplateGrid>(251);
			__builder.AddComponentParameter(252, "Heading", "Hero mastery");
			__builder.AddComponentParameter(253, "Items", RuntimeHelpers.TypeCheck(profile.HeroTiers));
			__builder.CloseComponent();
			__builder.AddMarkupContent(254, "\n        ");
			__builder.OpenComponent<NameplateGrid>(255);
			__builder.AddComponentParameter(256, "Heading", "Villain conquests");
			__builder.AddComponentParameter(257, "Items", RuntimeHelpers.TypeCheck(profile.VillainTiers));
			__builder.CloseComponent();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(258, "<style>\n    .prof-page { max-width: 980px; margin: 0 auto; padding: 2rem 1.5rem 4rem; color: #f5f5f7; font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', sans-serif; }\n    .prof-empty { background: rgba(255,255,255,0.04); border: 1px dashed rgba(255,255,255,0.14); border-radius: 16px; padding: 3rem 1rem; text-align: center; color: #a1a1a6; }\n    .prof-cta { display: inline-block; margin-top: 1rem; padding: 0.6rem 1.2rem; background: #60a5fa; color: #0c2d5a; border-radius: 10px; font-weight: 700; text-decoration: none; }\n\n    .prof-header { display: flex; gap: 1.25rem; align-items: flex-start; margin-bottom: 2rem; }\n    .prof-avatar { flex: 0 0 72px; width: 72px; height: 72px; border-radius: 50%; background: linear-gradient(135deg, #60a5fa, #a78bfa); display: flex; align-items: center; justify-content: center; font-size: 1.6rem; font-weight: 800; color: #0c2d5a; }\n    .prof-header h1 { margin: 0; font-size: 1.75rem; font-weight: 700; letter-spacing: -0.01em; }\n    .prof-handle { color: #86868b; font-size: 0.85rem; margin-top: 0.15rem; }\n    .prof-bio { color: #d1d1d6; margin: 0.75rem 0 0; line-height: 1.45; max-width: 60ch; }\n\n    .prof-stats { display: grid; grid-template-columns: repeat(4, 1fr); gap: 0.75rem; margin-bottom: 2.5rem; }\n    .prof-stat { background: rgba(255,255,255,0.04); border: 1px solid rgba(255,255,255,0.08); border-radius: 14px; padding: 1rem; text-align: center; }\n    .ps-v { font-size: 1.6rem; font-weight: 700; color: #fff; line-height: 1.1; }\n    .ps-l { font-size: 0.7rem; font-weight: 700; color: #86868b; text-transform: uppercase; letter-spacing: 0.08em; margin-top: 0.3rem; }\n\n    .prof-section { margin-bottom: 2rem; }\n    .prof-section h2 { font-size: 1.15rem; font-weight: 700; margin: 0 0 0.75rem; }\n    .prof-sub { color: #86868b; font-size: 0.9rem; margin: 0; }\n\n    .prof-recent { list-style: none; padding: 0; margin: 0; background: rgba(255,255,255,0.04); border: 1px solid rgba(255,255,255,0.08); border-radius: 14px; overflow: hidden; }\n    .prof-recent-row { display: grid; grid-template-columns: auto 1.6fr 1.2fr 0.8fr; gap: 0.75rem; align-items: center; padding: 0.7rem 1rem; border-bottom: 1px solid rgba(255,255,255,0.06); font-size: 0.9rem; }\n    .prof-recent-row:last-child { border-bottom: none; }\n    .prr-icon { width: 1.5rem; height: 1.5rem; display: inline-flex; align-items: center; justify-content: center; border-radius: 6px; font-weight: 800; font-size: 0.8rem; }\n    .prof-recent-row.win .prr-icon { background: rgba(52,211,153,0.2); color: #34d399; }\n    .prof-recent-row.loss .prr-icon { background: rgba(248,113,113,0.2); color: #f87171; }\n    .prr-meta, .prr-time { color: #86868b; font-size: 0.8rem; }\n    .prr-time { text-align: right; }\n\n    .prof-table { background: rgba(255,255,255,0.04); border: 1px solid rgba(255,255,255,0.08); border-radius: 14px; overflow: hidden; }\n    .prof-row { display: grid; grid-template-columns: 1.6fr 0.5fr 0.5fr 0.7fr 0.8fr 0.7fr; align-items: center; padding: 0.7rem 1rem; border-bottom: 1px solid rgba(255,255,255,0.06); font-size: 0.9rem; }\n    .prof-row.prof-head { background: rgba(255,255,255,0.04); font-size: 0.7rem; font-weight: 700; letter-spacing: 0.06em; color: #86868b; text-transform: uppercase; }\n    .prof-row:last-child { border-bottom: none; }\n    .prof-hero { font-weight: 600; color: #fff; }\n\n    @media (max-width: 720px) {\n        .prof-stats { grid-template-columns: repeat(2, 1fr); }\n        .prof-recent-row { grid-template-columns: auto 1fr; gap: 0.4rem; }\n        .prr-meta, .prr-time { font-size: 0.75rem; }\n        .prof-row { grid-template-columns: 1.6fr repeat(5, 1fr); font-size: 0.8rem; padding: 0.55rem 0.75rem; }\n    }\n</style>");
	}

	protected override async Task OnParametersSetAsync()
	{
		loading = true;
		notFound = false;
		profile = null;
		try
		{
			HttpResponseMessage httpResponseMessage = (string.IsNullOrEmpty(UserId) ? (await Http.GetAsync("api/profile/by-slug/" + Uri.EscapeDataString(Slug))) : (await Http.GetAsync("api/profile/by-user/" + Uri.EscapeDataString(UserId))));
			HttpResponseMessage httpResponseMessage2 = httpResponseMessage;
			if (httpResponseMessage2.StatusCode == HttpStatusCode.NotFound)
			{
				notFound = true;
				return;
			}
			httpResponseMessage2.EnsureSuccessStatusCode();
			profile = await httpResponseMessage2.Content.ReadFromJsonAsync<PublicProfileDto>();
		}
		catch
		{
			notFound = true;
		}
		finally
		{
			loading = false;
		}
	}

	private static string Initials(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return "?";
		}
		string[] array = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (array.Length == 1)
		{
			return array[0].Substring(0, Math.Min(2, array[0].Length)).ToUpperInvariant();
		}
		return $"{array[0][0]}{array[^1][0]}".ToUpperInvariant();
	}

	private static string RelativeTime(DateTime t)
	{
		TimeSpan timeSpan = DateTime.UtcNow - t;
		if (timeSpan.TotalMinutes < 1.0)
		{
			return "just now";
		}
		if (timeSpan.TotalMinutes < 60.0)
		{
			return $"{(int)timeSpan.TotalMinutes}m ago";
		}
		if (timeSpan.TotalHours < 24.0)
		{
			return $"{(int)timeSpan.TotalHours}h ago";
		}
		if (timeSpan.TotalDays < 30.0)
		{
			return $"{(int)timeSpan.TotalDays}d ago";
		}
		return t.ToString("MMM d, yyyy");
	}
}
