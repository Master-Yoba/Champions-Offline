using System.Collections.Generic;
using System.Net;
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

[Authorize]
[Route("/records")]
public class Records : ComponentBase
{
	private bool loading = true;

	private bool unauthorized;

	private List<HeroRecordDto>? heroRecords;

	private List<PersonalBestDto>? personalBests;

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
			renderTreeBuilder.AddMarkupContent(2, "Records · Marvel Champions");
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
			__builder.AddAttribute(9, "href", "/achievements");
			__builder.OpenComponent<Glyph>(10);
			__builder.AddComponentParameter(11, "Name", "chevron-right");
			__builder.AddComponentParameter(12, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.AddComponentParameter(13, "Class", "cyc__backicon");
			__builder.CloseComponent();
			__builder.AddContent(14, " Trophy case");
			__builder.CloseElement();
			__builder.AddMarkupContent(15, "\n\n    ");
			__builder.AddMarkupContent(16, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">What you have done best</div>\n        <h1 class=\"page__title\">Records</h1></div>\n      <a class=\"cyc__records t-label\" href=\"/profile/edit\">Edit profile</a></header>");
			if (loading)
			{
				__builder.AddMarkupContent(17, "<p class=\"t-prose t-ink-3\">Loading…</p>");
			}
			else if (unauthorized)
			{
				__builder.AddMarkupContent(18, "<p class=\"t-prose\">Records are kept against your account.</p>\n      ");
				__builder.OpenElement(19, "div");
				__builder.AddAttribute(20, "style", "margin-top:var(--s-4)");
				__builder.OpenComponent<Button>(21);
				__builder.AddComponentParameter(22, "Href", "/login");
				__builder.AddComponentParameter(23, "Weight", "primary");
				__builder.AddAttribute(24, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(25, "Sign in");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			else if (heroRecords == null || heroRecords.Count == 0)
			{
				__builder.AddMarkupContent(26, "<p class=\"t-prose t-ink-3\">Nothing recorded yet. Finish a scenario and it shows up here.</p>\n      ");
				__builder.OpenElement(27, "div");
				__builder.AddAttribute(28, "style", "margin-top:var(--s-4)");
				__builder.OpenComponent<Button>(29);
				__builder.AddComponentParameter(30, "Href", "/");
				__builder.AddComponentParameter(31, "Weight", "primary");
				__builder.AddAttribute(32, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(33, "Play a scenario");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(34, "<h2 class=\"cyc__sub t-label t-label--lg\">By hero</h2>\n      ");
				__builder.OpenElement(35, "div");
				__builder.AddAttribute(36, "class", "tbl-wrap");
				__builder.OpenElement(37, "table");
				__builder.AddAttribute(38, "class", "tbl");
				__builder.AddMarkupContent(39, "<thead><tr><th>Hero</th><th>Wins</th><th>Losses</th><th>Win rate</th><th>Fastest</th><th>Longest streak</th></tr></thead>\n          ");
				__builder.OpenElement(40, "tbody");
				foreach (HeroRecordDto heroRecord in heroRecords)
				{
					__builder.OpenElement(41, "tr");
					__builder.OpenElement(42, "td");
					__builder.AddContent(43, heroRecord.HeroName);
					__builder.CloseElement();
					__builder.AddMarkupContent(44, "\n                ");
					__builder.OpenElement(45, "td");
					__builder.AddAttribute(46, "class", "t-ok");
					__builder.AddContent(47, heroRecord.Wins);
					__builder.CloseElement();
					__builder.AddMarkupContent(48, "\n                ");
					__builder.OpenElement(49, "td");
					__builder.AddAttribute(50, "class", "t-danger");
					__builder.AddContent(51, heroRecord.Losses);
					__builder.CloseElement();
					__builder.AddMarkupContent(52, "\n                ");
					__builder.OpenElement(53, "td");
					__builder.AddContent(54, (heroRecord.WinRate * 100.0).ToString("0"));
					__builder.AddContent(55, "%");
					__builder.CloseElement();
					__builder.AddMarkupContent(56, "\n                ");
					__builder.OpenElement(57, "td");
					__builder.AddContent(58, heroRecord.FastestWinTurns.HasValue ? (heroRecord.FastestWinTurns + " turns") : "—");
					__builder.CloseElement();
					__builder.AddMarkupContent(59, "\n                ");
					__builder.OpenElement(60, "td");
					__builder.AddContent(61, heroRecord.LongestWinStreak);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				List<PersonalBestDto> list = personalBests;
				if (list != null && list.Count > 0)
				{
					__builder.AddMarkupContent(62, "<h2 class=\"cyc__sub t-label t-label--lg\">Personal bests</h2>\n        ");
					__builder.AddMarkupContent(63, "<p class=\"t-small t-ink-3\" style=\"margin-bottom:var(--s-3)\">\n          Fewest-turn wins, per hero, villain and difficulty.\n        </p>\n        ");
					__builder.OpenElement(64, "div");
					__builder.AddAttribute(65, "class", "tbl-wrap");
					__builder.OpenElement(66, "table");
					__builder.AddAttribute(67, "class", "tbl");
					__builder.AddMarkupContent(68, "<thead><tr><th>Hero</th><th>Villain</th><th>Difficulty</th><th>Heroes</th><th>Best</th><th>Wins</th></tr></thead>\n            ");
					__builder.OpenElement(69, "tbody");
					foreach (PersonalBestDto personalBest in personalBests)
					{
						__builder.OpenElement(70, "tr");
						__builder.OpenElement(71, "td");
						__builder.AddContent(72, personalBest.HeroName);
						__builder.CloseElement();
						__builder.AddMarkupContent(73, "\n                  ");
						__builder.OpenElement(74, "td");
						__builder.AddContent(75, personalBest.VillainName);
						__builder.CloseElement();
						__builder.AddMarkupContent(76, "\n                  ");
						__builder.OpenElement(77, "td");
						__builder.AddContent(78, personalBest.Difficulty);
						__builder.CloseElement();
						__builder.AddMarkupContent(79, "\n                  ");
						__builder.OpenElement(80, "td");
						__builder.AddContent(81, (personalBest.PlayerCount <= 1) ? "Solo" : $"{personalBest.PlayerCount} heroes");
						__builder.CloseElement();
						__builder.AddMarkupContent(82, "\n                  ");
						__builder.OpenElement(83, "td");
						__builder.OpenElement(84, "b");
						__builder.AddContent(85, personalBest.BestTurns);
						__builder.AddContent(86, " turns");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(87, "\n                  ");
						__builder.OpenElement(88, "td");
						__builder.AddContent(89, personalBest.TotalWinsForPair);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.CloseElement();
			return;
		}
		__builder.OpenElement(90, "div");
		__builder.AddAttribute(91, "class", "rec-page");
		__builder.AddMarkupContent(92, "<header class=\"rec-header\"><h1>Personal Records</h1>\n        <p>Your fewest-turn wins, longest streaks, and per-hero records.</p>\n        <div class=\"rec-header-links\"><a href=\"/profile/edit\" class=\"rec-header-link\">Edit profile →</a></div></header>");
		if (loading)
		{
			__builder.AddMarkupContent(93, "<div class=\"rec-empty\">Loading…</div>");
		}
		else if (unauthorized)
		{
			__builder.AddMarkupContent(94, "<div class=\"rec-empty\"><p>Sign in to track your records across sessions.</p>\n            <a class=\"rec-cta\" href=\"/Identity/Account/Login\">Sign in</a></div>");
		}
		else
		{
			List<HeroRecordDto>? list2 = heroRecords;
			if (list2 == null || list2.Count == 0)
			{
				__builder.AddMarkupContent(95, "<div class=\"rec-empty\"><p>No completed games yet. Play your first scenario to start tracking.</p>\n            <a class=\"rec-cta\" href=\"/test\">Play a scenario</a></div>");
			}
			else
			{
				__builder.OpenElement(96, "section");
				__builder.AddAttribute(97, "class", "rec-section");
				__builder.AddMarkupContent(98, "<h2>By Hero</h2>\n            ");
				__builder.OpenElement(99, "div");
				__builder.AddAttribute(100, "class", "rec-table");
				__builder.AddMarkupContent(101, "<div class=\"rec-row rec-head\"><span>Hero</span>\n                    <span>Wins</span>\n                    <span>Losses</span>\n                    <span>Win rate</span>\n                    <span>Fastest</span>\n                    <span>Longest streak</span></div>");
				foreach (HeroRecordDto heroRecord2 in heroRecords)
				{
					__builder.OpenElement(102, "div");
					__builder.AddAttribute(103, "class", "rec-row");
					__builder.OpenElement(104, "span");
					__builder.AddAttribute(105, "class", "rec-hero");
					__builder.AddContent(106, heroRecord2.HeroName);
					__builder.CloseElement();
					__builder.AddMarkupContent(107, "\n                        ");
					__builder.OpenElement(108, "span");
					__builder.AddContent(109, heroRecord2.Wins);
					__builder.CloseElement();
					__builder.AddMarkupContent(110, "\n                        ");
					__builder.OpenElement(111, "span");
					__builder.AddContent(112, heroRecord2.Losses);
					__builder.CloseElement();
					__builder.AddMarkupContent(113, "\n                        ");
					__builder.OpenElement(114, "span");
					__builder.AddContent(115, (heroRecord2.WinRate * 100.0).ToString("0"));
					__builder.AddContent(116, "%");
					__builder.CloseElement();
					__builder.AddMarkupContent(117, "\n                        ");
					__builder.OpenElement(118, "span");
					__builder.AddContent(119, heroRecord2.FastestWinTurns.HasValue ? (heroRecord2.FastestWinTurns + "T") : "—");
					__builder.CloseElement();
					__builder.AddMarkupContent(120, "\n                        ");
					__builder.OpenElement(121, "span");
					__builder.AddContent(122, heroRecord2.LongestWinStreak);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				if ((personalBests?.Count ?? 0) > 0)
				{
					__builder.OpenElement(123, "section");
					__builder.AddAttribute(124, "class", "rec-section");
					__builder.AddMarkupContent(125, "<h2>Personal Bests</h2>\n                ");
					__builder.AddMarkupContent(126, "<p class=\"rec-sub\">Fewest-turn wins, per (hero, villain, difficulty).</p>\n                ");
					__builder.OpenElement(127, "div");
					__builder.AddAttribute(128, "class", "rec-table");
					__builder.AddMarkupContent(129, "<div class=\"rec-row rec-head pb\"><span>Hero</span>\n                        <span>Villain</span>\n                        <span>Difficulty</span>\n                        <span>Best</span>\n                        <span>Wins</span></div>");
					foreach (PersonalBestDto personalBest2 in personalBests)
					{
						__builder.OpenElement(130, "div");
						__builder.AddAttribute(131, "class", "rec-row pb");
						__builder.OpenElement(132, "span");
						__builder.AddAttribute(133, "class", "rec-hero");
						__builder.AddContent(134, personalBest2.HeroName);
						__builder.CloseElement();
						__builder.AddMarkupContent(135, "\n                            ");
						__builder.OpenElement(136, "span");
						__builder.AddContent(137, personalBest2.VillainName);
						__builder.CloseElement();
						__builder.AddMarkupContent(138, "\n                            ");
						__builder.OpenElement(139, "span");
						__builder.AddContent(140, personalBest2.Difficulty);
						__builder.AddContent(141, (personalBest2.PlayerCount > 1) ? $" · {personalBest2.PlayerCount} heroes" : "");
						__builder.CloseElement();
						__builder.AddMarkupContent(142, "\n                            ");
						__builder.OpenElement(143, "span");
						__builder.AddAttribute(144, "class", "rec-pb");
						__builder.AddContent(145, personalBest2.BestTurns);
						__builder.AddContent(146, " turns");
						__builder.CloseElement();
						__builder.AddMarkupContent(147, "\n                            ");
						__builder.OpenElement(148, "span");
						__builder.AddContent(149, personalBest2.TotalWinsForPair);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
			}
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(150, "<style>\n    .rec-page { max-width: 1100px; margin: 0 auto; padding: 2rem 1.5rem 4rem; color: #f5f5f7; font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', sans-serif; }\n    .rec-header h1 { font-size: 2rem; font-weight: 700; letter-spacing: -0.01em; margin: 0 0 0.4rem; }\n    .rec-header p { color: #a1a1a6; margin: 0 0 0.75rem; }\n    .rec-header-links { margin-bottom: 2rem; }\n    .rec-header-link { color: #60a5fa; text-decoration: none; font-size: 0.9rem; font-weight: 600; }\n    .rec-header-link:hover { color: #93c5fd; }\n    .rec-empty { background: rgba(255,255,255,0.04); border: 1px dashed rgba(255,255,255,0.14); border-radius: 16px; padding: 3rem 1rem; text-align: center; color: #a1a1a6; }\n    .rec-cta { display: inline-block; margin-top: 1rem; padding: 0.6rem 1.2rem; background: #60a5fa; color: #0c2d5a; border-radius: 10px; font-weight: 700; text-decoration: none; }\n    .rec-section { margin-bottom: 2.5rem; }\n    .rec-section h2 { font-size: 1.25rem; font-weight: 700; margin: 0 0 0.4rem; }\n    .rec-sub { color: #86868b; margin: 0 0 1rem; font-size: 0.9rem; }\n    .rec-table { background: rgba(255,255,255,0.04); border: 1px solid rgba(255,255,255,0.08); border-radius: 14px; overflow: hidden; }\n    .rec-row { display: grid; grid-template-columns: 1.6fr 0.7fr 0.7fr 0.9fr 0.9fr 1.1fr; align-items: center; padding: 0.8rem 1rem; border-bottom: 1px solid rgba(255,255,255,0.06); font-size: 0.9rem; }\n    .rec-row.pb { grid-template-columns: 1.4fr 1.4fr 1fr 1fr 0.8fr; }\n    .rec-row:last-child { border-bottom: none; }\n    .rec-row.rec-head { background: rgba(255,255,255,0.04); font-size: 0.75rem; font-weight: 700; letter-spacing: 0.06em; color: #86868b; text-transform: uppercase; }\n    .rec-hero { font-weight: 600; color: #fff; }\n    .rec-pb { color: #60a5fa; font-weight: 600; }\n    @media (max-width: 720px) {\n        .rec-row, .rec-row.pb { grid-template-columns: 1fr 1fr; gap: 0.5rem; padding: 0.6rem 0.75rem; }\n        .rec-row.rec-head { display: none; }\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		_ = 2;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.GetAsync("api/records/heroes");
			if (httpResponseMessage.StatusCode == HttpStatusCode.Unauthorized)
			{
				unauthorized = true;
				return;
			}
			httpResponseMessage.EnsureSuccessStatusCode();
			heroRecords = (await httpResponseMessage.Content.ReadFromJsonAsync<List<HeroRecordDto>>()) ?? new List<HeroRecordDto>();
			personalBests = (await Http.GetFromJsonAsync<List<PersonalBestDto>>("api/records/personal-bests")) ?? new List<PersonalBestDto>();
		}
		catch
		{
			if (heroRecords == null)
			{
				heroRecords = new List<HeroRecordDto>();
			}
			if (personalBests == null)
			{
				personalBests = new List<PersonalBestDto>();
			}
		}
		finally
		{
			loading = false;
		}
	}
}
