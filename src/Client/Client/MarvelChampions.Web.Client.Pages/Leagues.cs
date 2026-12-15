using System;
using System.Collections.Generic;
using System.Linq;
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
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/leagues")]
[Route("/league")]
public class Leagues : ComponentBase
{
	private sealed class RecentDeckLookup
	{
		public string? HeroName { get; set; }

		public string? Aspect { get; set; }

		public string? Aspect2 { get; set; }

		public string? DeckName { get; set; }
	}

	private bool loading = true;

	private bool isAuthenticated;

	private LeagueSeasonDto? season;

	private LeagueRoundDto? currentRound;

	private List<LeagueRunDto>? myRuns;

	private List<LeaderboardEntryDto>? roundLeaderboard;

	private List<SeasonLeaderboardEntryDto>? seasonLeaderboard;

	private bool showPlayDialog;

	private string deckIdText = "";

	private string? playError;

	private bool isStarting;

	private List<SeatSetup> extraSeats = new List<SeatSetup>();

	private string? seatsBlocking;

	private int lbPlayerCount = 1;

	private RenderFragment SeasonRules => (RenderTreeBuilder __builder2) =>
	{
		__builder2.AddMarkupContent(646, "<ul><li>Each round sets the villain, difficulty and modules, and sometimes limits the heroes or aspects or adds a round modifier. Start a game from <b>Play this round</b> and your result is scored when it ends, win or lose.</li>\n        <li>You keep up to three runs per round. After that, a new run replaces your lowest one, but only if it scores higher.</li>\n        <li>The round leaderboard ranks your best run. The season leaderboard adds up your best run from every round you played. Rounds stay playable after they close.</li>\n        <li>Solo and multi-handed tables are ranked on separate boards, because the villain scales with the number of heroes.</li>\n        <li>A run scores up to 510 points:\n            <b>Win</b> 100 for a victory.\n            <b>Villain</b> 100 for a victory, otherwise the share of its health you removed, plus 5 per villain stage cleared.\n            <b>Scheme</b> 100, minus about 3 per threat left on the main scheme and 25 per main-scheme stage it advanced.\n            <b>Turns</b> 100 for a one-turn game, down to 0 at 20 turns.\n            <b>Hero HP</b> the share of your heroes' health left at the end.\n            <b>XP</b> 10 for finishing the game.</li></ul>");
	};

	private int MaxSeatsForRound => currentRound?.AllowedPlayerCounts.DefaultIfEmpty(1).Max() ?? 1;

	private bool CanStart => ParsedDeckId.HasValue;

	private long? ParsedDeckId
	{
		get
		{
			if (!MarvelCdbDeckInput.TryExtractDeckId(deckIdText, out var deckId) || deckId <= 0)
			{
				return null;
			}
			return deckId;
		}
	}

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private RecentDecksService Recents { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddContent(2, "League - Marvel Champions");
		}));
		__builder.CloseComponent();
		bool flag;
		int num3;
		int num4;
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
			if (loading)
			{
				__builder.AddMarkupContent(15, "<p class=\"t-prose t-ink-3\">Loading the season…</p>");
			}
			else
			{
				if (season != null)
				{
					__builder.OpenElement(17, "header");
					__builder.AddAttribute(18, "class", "cyc__head");
					__builder.OpenElement(19, "div");
					__builder.AddMarkupContent(20, "<div class=\"page__eyebrow\">Competitive season</div>\n          ");
					__builder.OpenElement(21, "h1");
					__builder.AddAttribute(22, "class", "page__title");
					__builder.AddContent(23, season.Name);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.OpenElement(24, "details");
					__builder.AddAttribute(25, "class", "chap__setup");
					__builder.AddMarkupContent(26, "<summary class=\"t-label\">How the season works</summary>\n        ");
					__builder.OpenElement(27, "div");
					__builder.AddAttribute(28, "class", "t-small t-ink-2");
					__builder.AddContent(29, SeasonRules);
					__builder.CloseElement();
					__builder.CloseElement();
					if (currentRound != null)
					{
						DateTime nowUtc = DateTime.UtcNow;
						List<LeagueRoundDto> list = season.Rounds.OrderBy((LeagueRoundDto leagueRoundDto) => leagueRoundDto.Number).ToList();
						int num = list.FindIndex((LeagueRoundDto leagueRoundDto) => leagueRoundDto.StartDate > nowUtc);
						int num2 = list.FindIndex((LeagueRoundDto leagueRoundDto) => leagueRoundDto.Id == currentRound.Id);
						flag = currentRound.EndDate < nowUtc;
						if (nowUtc >= currentRound.StartDate)
						{
							num3 = ((nowUtc <= currentRound.EndDate) ? 1 : 0);
							if (num3 != 0)
							{
								goto IL_02f5;
							}
						}
						else
						{
							num3 = 0;
						}
						if (flag)
						{
							goto IL_02f5;
						}
						num4 = ((num2 == num) ? 1 : 0);
						goto IL_02f6;
					}
					goto IL_0fd4;
				}
				__builder.AddMarkupContent(16, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Competitive season</div>\n          <h1 class=\"page__title\">No active season</h1>\n          <p class=\"t-small t-ink-3\">Rounds and the leaderboard appear here when a season opens.</p></div></header>");
			}
			goto IL_1674;
		}
		__builder.OpenElement(286, "div");
		__builder.AddAttribute(287, "class", "leagues-page");
		__builder.OpenElement(288, "nav");
		__builder.AddAttribute(289, "class", "top-nav");
		__builder.OpenElement(290, "button");
		__builder.AddAttribute(291, "class", "back-button");
		__builder.AddAttribute(292, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Navigation.NavigateTo("/test");
		}));
		__builder.AddMarkupContent(293, "<svg width=\"20\" height=\"20\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\"><path d=\"M19 12H5M12 19l-7-7 7-7\"></path></svg>\n            ");
		__builder.AddMarkupContent(294, "<span>Back</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(295, "\n        ");
		__builder.AddMarkupContent(296, "<span class=\"nav-title\">League</span>\n        <div class=\"nav-spacer\"></div>");
		__builder.CloseElement();
		__builder.AddMarkupContent(297, "\n\n    ");
		__builder.OpenElement(298, "div");
		__builder.AddAttribute(299, "class", "page-content");
		bool flag2;
		int num7;
		int num8;
		if (loading)
		{
			__builder.AddMarkupContent(300, "<div class=\"loading\">Loading season…</div>");
		}
		else
		{
			if (season != null)
			{
				__builder.OpenElement(302, "header");
				__builder.AddAttribute(303, "class", "season-header");
				__builder.AddMarkupContent(304, "<div class=\"season-badge\">SEASON</div>\n                ");
				__builder.OpenElement(305, "h1");
				__builder.AddContent(306, season.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(307, "\n                ");
				__builder.OpenElement(308, "p");
				__builder.AddAttribute(309, "class", "season-desc");
				__builder.AddContent(310, season.Description);
				__builder.CloseElement();
				__builder.AddMarkupContent(311, "\n                ");
				__builder.OpenElement(312, "p");
				__builder.AddAttribute(313, "class", "season-dates");
				__builder.AddContent(314, season.StartDate.ToShortDateString());
				__builder.AddMarkupContent(315, " — ");
				__builder.AddContent(316, season.EndDate.ToShortDateString());
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(317, "details");
				__builder.AddAttribute(318, "class", "season-rules");
				__builder.AddMarkupContent(319, "<summary>How the season works</summary>\n                ");
				__builder.AddContent(320, SeasonRules);
				__builder.CloseElement();
				if (currentRound != null)
				{
					DateTime nowUtcBanner = DateTime.UtcNow;
					List<LeagueRoundDto> list2 = season.Rounds.OrderBy((LeagueRoundDto leagueRoundDto) => leagueRoundDto.Number).ToList();
					int num5 = list2.FindIndex((LeagueRoundDto leagueRoundDto) => leagueRoundDto.StartDate > nowUtcBanner);
					int num6 = list2.FindIndex((LeagueRoundDto leagueRoundDto) => leagueRoundDto.Id == currentRound.Id);
					flag2 = currentRound.EndDate < nowUtcBanner;
					if (nowUtcBanner >= currentRound.StartDate)
					{
						num7 = ((nowUtcBanner <= currentRound.EndDate) ? 1 : 0);
						if (num7 != 0)
						{
							goto IL_1b13;
						}
					}
					else
					{
						num7 = 0;
					}
					if (flag2)
					{
						goto IL_1b13;
					}
					num8 = ((num6 == num5) ? 1 : 0);
					goto IL_1b14;
				}
				goto IL_2bfe;
			}
			__builder.AddMarkupContent(301, "<div class=\"empty\"><h1>No active season</h1>\n                <p>Check back soon for the next league season.</p></div>");
		}
		goto IL_3466;
		IL_1b14:
		bool flag3 = (byte)num8 != 0;
		bool flag4 = num7 == 0 && !flag2 && !flag3;
		string text = (string.IsNullOrWhiteSpace(currentRound.Title) ? $"Round {currentRound.Number}" : currentRound.Title);
		__builder.OpenElement(321, "section");
		__builder.AddAttribute(322, "class", "current-round");
		__builder.OpenElement(323, "div");
		__builder.AddAttribute(324, "class", "round-banner " + (flag3 ? "veiled-soft" : "") + " " + (flag4 ? "veiled" : ""));
		if (num7 != 0)
		{
			__builder.OpenElement(325, "div");
			__builder.AddAttribute(326, "class", "round-eyebrow");
			__builder.AddMarkupContent(327, "Current Round · ");
			__builder.AddContent(328, currentRound.StartDate.ToShortDateString());
			__builder.AddMarkupContent(329, " – ");
			__builder.AddContent(330, currentRound.EndDate.ToShortDateString());
			__builder.CloseElement();
		}
		else if (flag2)
		{
			__builder.OpenElement(331, "div");
			__builder.AddAttribute(332, "class", "round-eyebrow");
			__builder.AddMarkupContent(333, "Closed Round · ");
			__builder.AddContent(334, currentRound.StartDate.ToShortDateString());
			__builder.AddMarkupContent(335, " – ");
			__builder.AddContent(336, currentRound.EndDate.ToShortDateString());
			__builder.CloseElement();
		}
		else if (flag3)
		{
			__builder.OpenElement(337, "div");
			__builder.AddAttribute(338, "class", "round-eyebrow");
			__builder.AddMarkupContent(339, "Up Next · opens ");
			__builder.AddContent(340, currentRound.StartDate.ToShortDateString());
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(341, "div");
			__builder.AddAttribute(342, "class", "round-eyebrow");
			__builder.AddMarkupContent(343, "Locked · opens ");
			__builder.AddContent(344, currentRound.StartDate.ToShortDateString());
			__builder.CloseElement();
		}
		__builder.OpenElement(345, "h2");
		__builder.AddContent(346, flag4 ? $"Round {currentRound.Number}" : text);
		__builder.CloseElement();
		if (flag4)
		{
			__builder.AddMarkupContent(347, "<p class=\"veiled-msg\">Details for this round unlock when the previous round closes.</p>");
		}
		else if (flag3)
		{
			__builder.AddMarkupContent(348, "<p class=\"veiled-msg\">\n                                Villain, modules, and restrictions are revealed when this round opens.\n                                Play the active round in the meantime.\n                            </p>");
		}
		else
		{
			__builder.OpenElement(349, "div");
			__builder.AddAttribute(350, "class", "round-meta");
			__builder.OpenElement(351, "span");
			__builder.AddAttribute(352, "class", "meta-pill");
			__builder.AddMarkupContent(353, "<strong>Villain:</strong> ");
			__builder.AddContent(354, VillainOf(currentRound));
			__builder.CloseElement();
			__builder.AddMarkupContent(355, "\n                                ");
			__builder.OpenElement(356, "span");
			__builder.AddAttribute(357, "class", "meta-pill");
			__builder.AddMarkupContent(358, "<strong>Difficulty:</strong> ");
			__builder.AddContent(359, currentRound.Difficulty);
			__builder.CloseElement();
			if (currentRound.EligibleAspects.Any())
			{
				__builder.OpenElement(360, "span");
				__builder.AddAttribute(361, "class", "meta-pill");
				__builder.AddMarkupContent(362, "<strong>Aspect:</strong> ");
				__builder.AddContent(363, string.Join(" / ", AspectsOf(currentRound)));
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(364, "<span class=\"meta-pill\"><strong>Aspect:</strong> any</span>");
			}
			__builder.CloseElement();
			if (currentRound.ModuleIds.Any())
			{
				__builder.OpenElement(365, "div");
				__builder.AddAttribute(366, "class", "modules-row");
				foreach (string item in ModulesOf(currentRound))
				{
					__builder.OpenElement(367, "span");
					__builder.AddAttribute(368, "class", "module-pill");
					__builder.AddContent(369, item);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (currentRound.EligibleHeroIds.Any())
			{
				__builder.OpenElement(370, "div");
				__builder.AddAttribute(371, "class", "heroes-row");
				__builder.AddMarkupContent(372, "<strong>Eligible heroes:</strong>");
				foreach (string item2 in HeroesOf(currentRound))
				{
					__builder.OpenElement(373, "span");
					__builder.AddAttribute(374, "class", "hero-pill");
					__builder.AddContent(375, item2);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(376, "<div class=\"heroes-row\"><strong>Heroes:</strong> any</div>");
			}
			if (!string.IsNullOrEmpty(currentRound.ModifierDisplay))
			{
				__builder.OpenElement(377, "div");
				__builder.AddAttribute(378, "class", "modifier-callout");
				__builder.AddMarkupContent(379, "<span class=\"modifier-label\">Round Modifier</span>\n                                    ");
				__builder.OpenElement(380, "p");
				__builder.AddContent(381, currentRound.ModifierDisplay);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (isAuthenticated)
			{
				__builder.OpenElement(382, "button");
				__builder.AddAttribute(383, "type", "button");
				__builder.AddAttribute(384, "class", "play-btn");
				__builder.AddAttribute(385, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)GoPlayRound));
				__builder.AddEventStopPropagationAttribute(386, "onclick", value: true);
				__builder.AddMarkupContent(387, "Play This Round →");
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(388, "<p class=\"signin-cta\">Sign in to play league rounds and appear on the leaderboard. <a href=\"/login\">Sign in</a></p>");
			}
		}
		__builder.CloseElement();
		if (!flag3 && !flag4)
		{
			List<LeagueRunDto>? list3 = myRuns;
			if (list3 != null && list3.Count > 0)
			{
				__builder.OpenElement(389, "div");
				__builder.AddAttribute(390, "class", "my-runs");
				__builder.AddMarkupContent(391, "<h3>Your Runs</h3>\n                            ");
				__builder.OpenElement(392, "table");
				__builder.AddAttribute(393, "class", "runs-table");
				__builder.AddMarkupContent(394, "<thead><tr><th>#</th><th>Hero</th><th>Result</th><th>Turns</th><th>Score</th></tr></thead>\n                                ");
				__builder.OpenElement(395, "tbody");
				foreach (LeagueRunDto item3 in myRuns.OrderBy((LeagueRunDto leagueRunDto2) => leagueRunDto2.RunNumber))
				{
					__builder.OpenElement(396, "tr");
					__builder.OpenElement(397, "td");
					__builder.AddContent(398, item3.RunNumber);
					__builder.CloseElement();
					__builder.AddMarkupContent(399, "\n                                            ");
					__builder.OpenElement(400, "td");
					__builder.AddContent(401, HeroAspect(item3.HeroName, item3.HeroId, item3.AspectName, item3.Aspect));
					__builder.CloseElement();
					__builder.AddMarkupContent(402, "\n                                            ");
					__builder.OpenElement(403, "td");
					__builder.AddAttribute(404, "class", item3.Won ? "won" : "lost");
					__builder.AddContent(405, item3.Won ? "Win" : "Loss");
					__builder.CloseElement();
					__builder.AddMarkupContent(406, "\n                                            ");
					__builder.OpenElement(407, "td");
					__builder.AddContent(408, item3.Turns);
					__builder.CloseElement();
					__builder.AddMarkupContent(409, "\n                                            ");
					__builder.OpenElement(410, "td");
					__builder.OpenElement(411, "strong");
					__builder.AddContent(412, item3.TotalScore.ToString("0.0"));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(413, "\n                                        ");
					__builder.OpenElement(414, "tr");
					__builder.AddAttribute(415, "class", "breakdown-row");
					__builder.AddMarkupContent(416, "<td></td>\n                                            ");
					__builder.OpenElement(417, "td");
					__builder.AddAttribute(418, "colspan", "4");
					__builder.AddAttribute(419, "class", "breakdown-cells");
					__builder.OpenElement(420, "span");
					__builder.AddAttribute(421, "class", "bd");
					__builder.AddMarkupContent(422, "<span class=\"bd-l\">Win</span> ");
					__builder.AddContent(423, item3.WinScore.ToString("0"));
					__builder.CloseElement();
					__builder.AddMarkupContent(424, "\n                                                ");
					__builder.OpenElement(425, "span");
					__builder.AddAttribute(426, "class", "bd");
					__builder.AddMarkupContent(427, "<span class=\"bd-l\">Villain</span> ");
					__builder.AddContent(428, item3.VillainScore.ToString("0"));
					__builder.CloseElement();
					__builder.AddMarkupContent(429, "\n                                                ");
					__builder.OpenElement(430, "span");
					__builder.AddAttribute(431, "class", "bd");
					__builder.AddMarkupContent(432, "<span class=\"bd-l\">Scheme</span> ");
					__builder.AddContent(433, item3.SchemeScore.ToString("0"));
					__builder.CloseElement();
					__builder.AddMarkupContent(434, "\n                                                ");
					__builder.OpenElement(435, "span");
					__builder.AddAttribute(436, "class", "bd");
					__builder.AddMarkupContent(437, "<span class=\"bd-l\">Turns</span> ");
					__builder.AddContent(438, item3.TurnScore.ToString("0"));
					__builder.CloseElement();
					__builder.AddMarkupContent(439, "\n                                                ");
					__builder.OpenElement(440, "span");
					__builder.AddAttribute(441, "class", "bd");
					__builder.AddMarkupContent(442, "<span class=\"bd-l\">Hero HP</span> ");
					__builder.AddContent(443, item3.HeroScore.ToString("0"));
					__builder.CloseElement();
					__builder.AddMarkupContent(444, "\n                                                ");
					__builder.OpenElement(445, "span");
					__builder.AddAttribute(446, "class", "bd");
					__builder.AddMarkupContent(447, "<span class=\"bd-l\">XP</span> ");
					__builder.AddContent(448, item3.XpScore.ToString("0"));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				int num9 = 3 - myRuns.Count;
				if (num9 > 0)
				{
					__builder.OpenElement(449, "p");
					__builder.AddAttribute(450, "class", "runs-hint");
					__builder.AddContent(451, num9);
					__builder.AddContent(452, " run");
					__builder.AddContent(453, (num9 == 1) ? "" : "s");
					__builder.AddContent(454, " remaining (best of 3 counts).");
					__builder.CloseElement();
				}
				else
				{
					__builder.AddMarkupContent(455, "<p class=\"runs-hint\">3 runs submitted. Additional runs replace your lowest if higher-scoring.</p>");
				}
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		if (!flag3 && !flag4)
		{
			__builder.OpenElement(456, "section");
			__builder.AddAttribute(457, "class", "leaderboard");
			__builder.OpenElement(458, "h2");
			__builder.AddContent(459, "Round ");
			__builder.AddContent(460, currentRound.Number);
			__builder.AddContent(461, " Leaderboard");
			__builder.CloseElement();
			if (roundLeaderboard == null)
			{
				__builder.AddMarkupContent(462, "<p class=\"muted\">Loading…</p>");
			}
			else if (!roundLeaderboard.Any())
			{
				__builder.AddMarkupContent(463, "<p class=\"muted\">No runs yet. Be first.</p>");
			}
			else
			{
				__builder.OpenElement(464, "table");
				__builder.AddAttribute(465, "class", "leaderboard-table");
				__builder.AddMarkupContent(466, "<thead><tr><th>#</th><th>Player</th><th>Hero</th><th>Result</th><th>Turns</th><th>Score</th></tr></thead>\n                                ");
				__builder.OpenElement(467, "tbody");
				int num10 = 1;
				foreach (LeaderboardEntryDto item4 in roundLeaderboard)
				{
					__builder.OpenElement(468, "tr");
					__builder.OpenElement(469, "td");
					__builder.AddContent(470, num10);
					__builder.CloseElement();
					__builder.AddMarkupContent(471, "\n                                            ");
					__builder.OpenElement(472, "td");
					__builder.AddContent(473, item4.DisplayName);
					__builder.AddContent(474, " ");
					__builder.OpenComponent<NameplateTitle>(475);
					__builder.AddComponentParameter(476, "Title", RuntimeHelpers.TypeCheck(item4.Title));
					__builder.CloseComponent();
					__builder.CloseElement();
					__builder.AddMarkupContent(477, "\n                                            ");
					__builder.OpenElement(478, "td");
					__builder.AddContent(479, HeroAspect(item4.HeroName, item4.HeroId, item4.AspectName, item4.Aspect));
					__builder.CloseElement();
					__builder.AddMarkupContent(480, "\n                                            ");
					__builder.OpenElement(481, "td");
					__builder.AddAttribute(482, "class", item4.Won ? "won" : "lost");
					__builder.AddContent(483, item4.Won ? "Win" : "Loss");
					__builder.CloseElement();
					__builder.AddMarkupContent(484, "\n                                            ");
					__builder.OpenElement(485, "td");
					__builder.AddContent(486, item4.Turns);
					__builder.CloseElement();
					__builder.AddMarkupContent(487, "\n                                            ");
					__builder.OpenElement(488, "td");
					__builder.OpenElement(489, "strong");
					__builder.AddContent(490, item4.BestScore.ToString("0.0"));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					num10++;
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		goto IL_2bfe;
		IL_0fd4:
		__builder.AddMarkupContent(161, "<h2 class=\"cyc__sub t-label t-label--lg\">All rounds</h2>\n      ");
		__builder.OpenElement(162, "div");
		__builder.AddAttribute(163, "class", "rounds");
		foreach (LeagueRoundDto item5 in season.Rounds.OrderBy((LeagueRoundDto leagueRoundDto) => leagueRoundDto.Number))
		{
			LeagueRoundDto round = item5;
			DateTime now2 = DateTime.UtcNow;
			List<LeagueRoundDto> list4 = season.Rounds.OrderBy((LeagueRoundDto x) => x.Number).ToList();
			int num11 = list4.FindIndex((LeagueRoundDto x) => x.StartDate > now2);
			int num12 = list4.FindIndex((LeagueRoundDto x) => x.Id == round.Id);
			bool flag5 = round.EndDate < now2;
			bool flag6 = now2 >= round.StartDate && now2 <= round.EndDate;
			bool flag7 = !flag6 && !flag5 && num12 == num11;
			bool flag8 = !flag6 && !flag5 && !flag7;
			bool flag9 = !flag8;
			__builder.OpenElement(164, "button");
			__builder.AddAttribute(165, "type", "button");
			__builder.AddAttribute(166, "class", "rcard " + (flag6 ? "is-live" : "") + " " + (flag5 ? "is-closed" : "") + " " + (flag8 ? "is-veiled" : ""));
			__builder.AddAttribute(167, "disabled", !flag9);
			__builder.AddAttribute(168, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SelectRound(round)));
			__builder.OpenElement(169, "span");
			__builder.AddAttribute(170, "class", "page__eyebrow");
			__builder.AddContent(171, "Round ");
			__builder.AddContent(172, round.Number);
			__builder.CloseElement();
			__builder.AddMarkupContent(173, "\n            ");
			__builder.OpenElement(174, "span");
			__builder.AddAttribute(175, "class", "rcard__name");
			RenderTreeBuilder renderTreeBuilder = __builder;
			string? textContent;
			if (flag8)
			{
				textContent = "?????";
			}
			else
			{
				textContent = (string.IsNullOrWhiteSpace(round.Title) ? VillainOf(round) : round.Title);
			}
			renderTreeBuilder.AddContent(176, textContent);
			__builder.CloseElement();
			__builder.AddMarkupContent(177, "\n            ");
			__builder.OpenElement(178, "span");
			__builder.AddAttribute(179, "class", "t-tiny t-ink-3");
			__builder.AddContent(180, round.StartDate.ToShortDateString());
			__builder.AddContent(181, " – ");
			__builder.AddContent(182, round.EndDate.ToShortDateString());
			__builder.CloseElement();
			__builder.AddMarkupContent(183, "\n            ");
			__builder.OpenElement(184, "span");
			__builder.AddAttribute(185, "class", "rcard__tag t-label");
			RenderTreeBuilder renderTreeBuilder2 = __builder;
			string textContent2;
			if (flag8)
			{
				textContent2 = "Locked";
			}
			else if (flag6)
			{
				textContent2 = "Active";
			}
			else
			{
				textContent2 = (flag5 ? "Closed, still playable" : "Up next");
			}
			renderTreeBuilder2.AddContent(186, textContent2);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		List<SeasonLeaderboardEntryDto> list5 = seasonLeaderboard;
		if (list5 != null && list5.Count > 0)
		{
			__builder.AddMarkupContent(187, "<h2 class=\"cyc__sub t-label t-label--lg\">Season leaderboard</h2>\n        ");
			__builder.OpenElement(188, "div");
			__builder.AddAttribute(189, "class", "tbl-wrap");
			__builder.OpenElement(190, "table");
			__builder.AddAttribute(191, "class", "tbl");
			__builder.AddMarkupContent(192, "<thead><tr><th>#</th><th>Player</th><th>Rounds</th><th>Wins</th><th>Total score</th></tr></thead>\n            ");
			__builder.OpenElement(193, "tbody");
			foreach (var (seasonLeaderboardEntryDto, num13) in seasonLeaderboard.Select((SeasonLeaderboardEntryDto e, int i) => (e: e, i: i)))
			{
				__builder.OpenElement(194, "tr");
				__builder.OpenElement(195, "td");
				__builder.AddContent(196, num13 + 1);
				__builder.CloseElement();
				__builder.OpenElement(197, "td");
				__builder.AddContent(198, seasonLeaderboardEntryDto.DisplayName);
				__builder.AddContent(199, " ");
				__builder.OpenComponent<NameplateTitle>(200);
				__builder.AddComponentParameter(201, "Title", RuntimeHelpers.TypeCheck(seasonLeaderboardEntryDto.Title));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.OpenElement(202, "td");
				__builder.AddContent(203, seasonLeaderboardEntryDto.RoundsPlayed);
				__builder.CloseElement();
				__builder.AddMarkupContent(204, "\n                  ");
				__builder.OpenElement(205, "td");
				__builder.AddContent(206, seasonLeaderboardEntryDto.Wins);
				__builder.CloseElement();
				__builder.OpenElement(207, "td");
				__builder.OpenElement(208, "b");
				__builder.AddContent(209, seasonLeaderboardEntryDto.TotalScore.ToString("0.0"));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		goto IL_1674;
		IL_1b13:
		num8 = 0;
		goto IL_1b14;
		IL_02f6:
		bool flag10 = (byte)num4 != 0;
		bool flag11 = num3 == 0 && !flag && !flag10;
		string text2 = (string.IsNullOrWhiteSpace(currentRound.Title) ? $"Round {currentRound.Number}" : currentRound.Title);
		__builder.OpenElement(30, "section");
		__builder.AddAttribute(31, "class", "rnd " + (flag11 ? "is-veiled" : ""));
		__builder.OpenElement(32, "div");
		__builder.AddAttribute(33, "class", "page__eyebrow");
		__builder.AddContent(34, "Round ");
		__builder.AddContent(35, currentRound.Number);
		__builder.CloseElement();
		__builder.AddMarkupContent(36, "\n          ");
		__builder.OpenElement(37, "h2");
		__builder.AddAttribute(38, "class", "rnd__title");
		__builder.AddContent(39, flag11 ? $"Round {currentRound.Number}" : text2);
		__builder.CloseElement();
		if (flag11)
		{
			__builder.AddMarkupContent(40, "<p class=\"t-prose t-ink-3\">Unlocks when the previous round closes.</p>");
		}
		else
		{
			__builder.OpenElement(41, "div");
			__builder.AddAttribute(42, "class", "rnd__meta");
			__builder.OpenElement(43, "span");
			__builder.AddMarkupContent(44, "<b>Villain</b> ");
			__builder.AddContent(45, VillainOf(currentRound));
			__builder.CloseElement();
			__builder.AddMarkupContent(46, "\n              ");
			__builder.OpenElement(47, "span");
			__builder.AddMarkupContent(48, "<b>Difficulty</b> ");
			__builder.AddContent(49, currentRound.Difficulty);
			__builder.CloseElement();
			__builder.AddMarkupContent(50, "\n              ");
			__builder.OpenElement(51, "span");
			__builder.AddMarkupContent(52, "<b>Aspect</b> ");
			__builder.AddContent(53, currentRound.EligibleAspects.Any() ? string.Join(" / ", AspectsOf(currentRound)) : "any");
			__builder.CloseElement();
			__builder.AddMarkupContent(54, "\n              ");
			__builder.OpenElement(55, "span");
			__builder.AddMarkupContent(56, "<b>Heroes</b> ");
			__builder.AddContent(57, currentRound.EligibleHeroIds.Any() ? string.Join(", ", HeroesOf(currentRound)) : "any");
			__builder.CloseElement();
			if (currentRound.ModuleIds.Any())
			{
				__builder.OpenElement(58, "span");
				__builder.AddMarkupContent(59, "<b>Modules</b> ");
				__builder.AddContent(60, string.Join(", ", ModulesOf(currentRound)));
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(currentRound.ModifierDisplay))
			{
				__builder.OpenElement(61, "div");
				__builder.AddAttribute(62, "class", "rnd__mod");
				__builder.AddMarkupContent(63, "<span class=\"t-label\">Round modifier</span>\n                ");
				__builder.OpenElement(64, "p");
				__builder.AddContent(65, currentRound.ModifierDisplay);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (isAuthenticated)
			{
				if (!flag10)
				{
					__builder.OpenElement(66, "div");
					__builder.AddAttribute(67, "style", "margin-top:var(--s-4)");
					__builder.OpenComponent<Button>(68);
					__builder.AddComponentParameter(69, "Weight", "primary");
					__builder.AddComponentParameter(70, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)GoPlayRound)));
					__builder.AddAttribute(71, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						renderTreeBuilder3.AddContent(72, "Play this round");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
			}
			else
			{
				__builder.AddMarkupContent(73, "<p class=\"t-small t-ink-2\" style=\"margin-top:var(--s-4)\"><a href=\"/login\">Sign in</a> to play league rounds and appear on the leaderboard.\n              </p>");
			}
		}
		__builder.CloseElement();
		if (!flag10 && !flag11)
		{
			List<LeagueRunDto>? list6 = myRuns;
			if (list6 != null && list6.Count > 0)
			{
				__builder.AddMarkupContent(74, "<h2 class=\"cyc__sub t-label t-label--lg\">Your runs</h2>\n          ");
				__builder.OpenElement(75, "div");
				__builder.AddAttribute(76, "class", "tbl-wrap");
				__builder.OpenElement(77, "table");
				__builder.AddAttribute(78, "class", "tbl");
				__builder.AddMarkupContent(79, "<thead><tr><th>#</th><th>Hero</th><th>Result</th><th>Turns</th><th>Score</th></tr></thead>\n              ");
				__builder.OpenElement(80, "tbody");
				foreach (LeagueRunDto item6 in myRuns.OrderBy((LeagueRunDto leagueRunDto2) => leagueRunDto2.RunNumber))
				{
					__builder.OpenElement(81, "tr");
					__builder.OpenElement(82, "td");
					__builder.AddContent(83, item6.RunNumber);
					__builder.CloseElement();
					__builder.AddMarkupContent(84, "\n                    ");
					__builder.OpenElement(85, "td");
					__builder.AddContent(86, HeroAspect(item6.HeroName, item6.HeroId, item6.AspectName, item6.Aspect));
					__builder.CloseElement();
					__builder.AddMarkupContent(87, "\n                    ");
					__builder.OpenElement(88, "td");
					__builder.AddAttribute(89, "class", item6.Won ? "t-ok" : "t-danger");
					__builder.AddContent(90, item6.Won ? "Win" : "Loss");
					__builder.CloseElement();
					__builder.AddMarkupContent(91, "\n                    ");
					__builder.OpenElement(92, "td");
					__builder.AddContent(93, item6.Turns);
					__builder.CloseElement();
					__builder.AddMarkupContent(94, "\n                    ");
					__builder.OpenElement(95, "td");
					__builder.OpenElement(96, "b");
					__builder.AddContent(97, item6.TotalScore.ToString("0.0"));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(98, "\n                  ");
					__builder.OpenElement(99, "tr");
					__builder.AddAttribute(100, "class", "tbl__break");
					__builder.AddMarkupContent(101, "<td></td>\n                    ");
					__builder.OpenElement(102, "td");
					__builder.AddAttribute(103, "colspan", "4");
					__builder.AddAttribute(104, "class", "t-tiny t-ink-3");
					__builder.AddMarkupContent(105, "\n                      Win ");
					__builder.AddContent(106, item6.WinScore.ToString("0"));
					__builder.AddContent(107, " · Villain ");
					__builder.AddContent(108, item6.VillainScore.ToString("0"));
					__builder.AddMarkupContent(109, " &middot;\n                      Scheme ");
					__builder.AddContent(110, item6.SchemeScore.ToString("0"));
					__builder.AddContent(111, " · Turns ");
					__builder.AddContent(112, item6.TurnScore.ToString("0"));
					__builder.AddMarkupContent(113, " &middot;\n                      Hero HP ");
					__builder.AddContent(114, item6.HeroScore.ToString("0"));
					__builder.AddContent(115, " · XP ");
					__builder.AddContent(116, item6.XpScore.ToString("0"));
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		__builder.OpenElement(117, "h2");
		__builder.AddAttribute(118, "class", "cyc__sub t-label t-label--lg");
		__builder.AddContent(119, "Round ");
		__builder.AddContent(120, currentRound.Number);
		__builder.AddContent(121, " leaderboard");
		__builder.CloseElement();
		if (currentRound.AllowedPlayerCounts.Count > 1)
		{
			__builder.OpenElement(122, "div");
			__builder.AddAttribute(123, "style", "display:flex;gap:var(--s-2);margin-bottom:var(--s-3)");
			foreach (int item7 in currentRound.AllowedPlayerCounts.OrderBy((int c) => c))
			{
				int count = item7;
				__builder.OpenComponent<Button>(124);
				__builder.AddComponentParameter(125, "Size", "sm");
				__builder.AddComponentParameter(126, "Weight", RuntimeHelpers.TypeCheck((count == lbPlayerCount) ? "primary" : "quiet"));
				__builder.AddComponentParameter(127, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ShowBoardFor(count))));
				__builder.AddAttribute(128, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(129, (count == 1) ? "Solo" : $"{count} heroes");
				}));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
		}
		if (roundLeaderboard == null)
		{
			__builder.AddMarkupContent(130, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (roundLeaderboard.Count == 0)
		{
			__builder.AddMarkupContent(131, "<p class=\"t-prose t-ink-3\">No runs yet. Be first.</p>");
		}
		else
		{
			__builder.OpenElement(132, "div");
			__builder.AddAttribute(133, "class", "tbl-wrap");
			__builder.OpenElement(134, "table");
			__builder.AddAttribute(135, "class", "tbl");
			__builder.AddMarkupContent(136, "<thead><tr><th>#</th><th>Player</th><th>Hero</th><th>Result</th><th>Turns</th><th>Score</th></tr></thead>\n              ");
			__builder.OpenElement(137, "tbody");
			foreach (var (leaderboardEntryDto, num14) in roundLeaderboard.Select((LeaderboardEntryDto e, int i) => (e: e, i: i)))
			{
				__builder.OpenElement(138, "tr");
				__builder.OpenElement(139, "td");
				__builder.AddContent(140, num14 + 1);
				__builder.CloseElement();
				__builder.AddMarkupContent(141, "\n                    ");
				__builder.OpenElement(142, "td");
				__builder.AddContent(143, leaderboardEntryDto.DisplayName);
				__builder.AddContent(144, " ");
				__builder.OpenComponent<NameplateTitle>(145);
				__builder.AddComponentParameter(146, "Title", RuntimeHelpers.TypeCheck(leaderboardEntryDto.Title));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.AddMarkupContent(147, "\n                    ");
				__builder.OpenElement(148, "td");
				__builder.AddContent(149, HeroAspect(leaderboardEntryDto.HeroName, leaderboardEntryDto.HeroId, leaderboardEntryDto.AspectName, leaderboardEntryDto.Aspect));
				__builder.CloseElement();
				__builder.AddMarkupContent(150, "\n                    ");
				__builder.OpenElement(151, "td");
				__builder.AddAttribute(152, "class", leaderboardEntryDto.Won ? "t-ok" : "t-danger");
				__builder.AddContent(153, leaderboardEntryDto.Won ? "Win" : "Loss");
				__builder.CloseElement();
				__builder.AddMarkupContent(154, "\n                    ");
				__builder.OpenElement(155, "td");
				__builder.AddContent(156, leaderboardEntryDto.Turns);
				__builder.CloseElement();
				__builder.AddMarkupContent(157, "\n                    ");
				__builder.OpenElement(158, "td");
				__builder.OpenElement(159, "b");
				__builder.AddContent(160, leaderboardEntryDto.BestScore.ToString("0.0"));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		goto IL_0fd4;
		IL_02f5:
		num4 = 0;
		goto IL_02f6;
		IL_1674:
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.OpenComponent<Sheet>(210);
		__builder.AddComponentParameter(211, "Open", RuntimeHelpers.TypeCheck(showPlayDialog));
		__builder.AddComponentParameter(212, "Title", RuntimeHelpers.TypeCheck((currentRound == null) ? "" : $"Round {currentRound.Number}"));
		__builder.AddComponentParameter(213, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)ClosePlayDialog)));
		__builder.AddAttribute(214, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			if (currentRound != null)
			{
				renderTreeBuilder3.OpenElement(215, "p");
				renderTreeBuilder3.AddAttribute(216, "class", "rotate__line");
				renderTreeBuilder3.OpenElement(217, "span");
				renderTreeBuilder3.AddAttribute(218, "class", "rotate__villain");
				renderTreeBuilder3.AddContent(219, VillainOf(currentRound));
				renderTreeBuilder3.CloseElement();
				renderTreeBuilder3.AddMarkupContent(220, "\n      ");
				renderTreeBuilder3.OpenElement(221, "span");
				renderTreeBuilder3.AddAttribute(222, "class", "t-ink-3");
				renderTreeBuilder3.AddContent(223, " · ");
				renderTreeBuilder3.AddContent(224, currentRound.Difficulty);
				renderTreeBuilder3.CloseElement();
				renderTreeBuilder3.CloseElement();
				if (currentRound.EligibleHeroIds.Any() || currentRound.EligibleAspects.Any())
				{
					renderTreeBuilder3.OpenElement(225, "p");
					renderTreeBuilder3.AddAttribute(226, "class", "t-small t-ink-2");
					renderTreeBuilder3.AddAttribute(227, "style", "margin-top:var(--s-2)");
					if (currentRound.EligibleHeroIds.Any())
					{
						renderTreeBuilder3.AddContent(228, "Heroes: ");
						renderTreeBuilder3.AddContent(229, string.Join(", ", HeroesOf(currentRound)));
						renderTreeBuilder3.AddContent(230, ". ");
					}
					if (currentRound.EligibleAspects.Any())
					{
						renderTreeBuilder3.AddContent(231, "Aspects: ");
						renderTreeBuilder3.AddContent(232, string.Join(" / ", AspectsOf(currentRound)));
						renderTreeBuilder3.AddContent(233, ".");
					}
					renderTreeBuilder3.CloseElement();
				}
				if (!string.IsNullOrEmpty(currentRound.ModifierDisplay))
				{
					renderTreeBuilder3.OpenElement(234, "p");
					renderTreeBuilder3.AddAttribute(235, "class", "t-small t-ink-2");
					renderTreeBuilder3.AddAttribute(236, "style", "margin-top:var(--s-2)");
					renderTreeBuilder3.AddMarkupContent(237, "<b>Modifier:</b> ");
					renderTreeBuilder3.AddContent(238, currentRound.ModifierDisplay);
					renderTreeBuilder3.CloseElement();
				}
				List<LeagueRunDto>? list9 = myRuns;
				if (list9 != null && list9.Count >= 3)
				{
					renderTreeBuilder3.AddMarkupContent(239, "<p class=\"t-small t-danger\" style=\"margin-top:var(--s-2)\">\n        You already have three runs this round. A new one replaces your weakest.\n      </p>");
				}
				renderTreeBuilder3.OpenElement(240, "label");
				renderTreeBuilder3.AddAttribute(241, "class", "field");
				renderTreeBuilder3.AddAttribute(242, "style", "margin-top:var(--s-4)");
				renderTreeBuilder3.AddMarkupContent(243, "<span class=\"t-label\">MarvelCDB deck</span>\n      ");
				renderTreeBuilder3.OpenElement(244, "input");
				renderTreeBuilder3.AddAttribute(245, "class", "field__input");
				renderTreeBuilder3.AddAttribute(246, "type", "text");
				renderTreeBuilder3.AddAttribute(247, "placeholder", "Deck ID or marvelcdb.com link");
				renderTreeBuilder3.AddAttribute(248, "value", BindConverter.FormatValue(deckIdText));
				renderTreeBuilder3.AddAttribute(249, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					deckIdText = __value;
				}, deckIdText));
				renderTreeBuilder3.SetUpdatesAttributeName("value");
				renderTreeBuilder3.CloseElement();
				renderTreeBuilder3.CloseElement();
				renderTreeBuilder3.AddMarkupContent(250, "\n    ");
				renderTreeBuilder3.OpenComponent<RecentDeckRow>(251);
				renderTreeBuilder3.AddComponentParameter(252, "Disabled", RuntimeHelpers.TypeCheck(isStarting));
				renderTreeBuilder3.AddComponentParameter(253, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string id) =>
				{
					deckIdText = id;
				})));
				renderTreeBuilder3.CloseComponent();
				if (MaxSeatsForRound > 1)
				{
					renderTreeBuilder3.OpenElement(254, "p");
					renderTreeBuilder3.AddAttribute(255, "class", "t-tiny t-ink-3");
					renderTreeBuilder3.AddAttribute(256, "style", "margin-top:var(--s-2)");
					renderTreeBuilder3.AddContent(257, "This round can be played with ");
					renderTreeBuilder3.AddContent(258, string.Join(" or ", currentRound.AllowedPlayerCounts.OrderBy((int c) => c)));
					renderTreeBuilder3.AddContent(259, " heroes; each table size has its own board.");
					renderTreeBuilder3.CloseElement();
					renderTreeBuilder3.AddMarkupContent(260, "\n      ");
					renderTreeBuilder3.OpenComponent<SeatRows>(261);
					renderTreeBuilder3.AddComponentParameter(262, "Seats", RuntimeHelpers.TypeCheck(extraSeats));
					renderTreeBuilder3.AddComponentParameter(263, "SeatsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (List<SeatSetup> v) =>
					{
						extraSeats = v;
					})));
					renderTreeBuilder3.AddComponentParameter(264, "MaxSeats", RuntimeHelpers.TypeCheck(MaxSeatsForRound));
					renderTreeBuilder3.AddComponentParameter(265, "MinSeats", RuntimeHelpers.TypeCheck(currentRound.AllowedPlayerCounts.DefaultIfEmpty(1).Min()));
					renderTreeBuilder3.AddComponentParameter(266, "Busy", RuntimeHelpers.TypeCheck(isStarting));
					renderTreeBuilder3.AddComponentParameter(267, "AllowFriends", RuntimeHelpers.TypeCheck(value: false));
					renderTreeBuilder3.AddComponentParameter(268, "BlockingChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
					{
						seatsBlocking = v;
					})));
					renderTreeBuilder3.CloseComponent();
				}
				renderTreeBuilder3.OpenElement(269, "div");
				renderTreeBuilder3.AddAttribute(270, "style", "margin-top:var(--s-4);display:flex;gap:var(--s-2)");
				renderTreeBuilder3.OpenComponent<Button>(271);
				renderTreeBuilder3.AddComponentParameter(272, "Weight", "primary");
				renderTreeBuilder3.AddComponentParameter(273, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)StartGame)));
				renderTreeBuilder3.AddComponentParameter(274, "Disabled", RuntimeHelpers.TypeCheck(!CanStart || isStarting || seatsBlocking != null));
				renderTreeBuilder3.AddAttribute(275, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder4) =>
				{
					renderTreeBuilder4.AddContent(276, isStarting ? "Starting…" : "Start the round");
				}));
				renderTreeBuilder3.CloseComponent();
				renderTreeBuilder3.AddMarkupContent(277, "\n      ");
				renderTreeBuilder3.OpenComponent<Button>(278);
				renderTreeBuilder3.AddComponentParameter(279, "Weight", "quiet");
				renderTreeBuilder3.AddComponentParameter(280, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)ClosePlayDialog)));
				renderTreeBuilder3.AddAttribute(281, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder4) =>
				{
					renderTreeBuilder4.AddContent(282, "Cancel");
				}));
				renderTreeBuilder3.CloseComponent();
				renderTreeBuilder3.CloseElement();
				if (!string.IsNullOrEmpty(playError))
				{
					renderTreeBuilder3.OpenElement(283, "p");
					renderTreeBuilder3.AddAttribute(284, "class", "t-small t-danger");
					renderTreeBuilder3.AddContent(285, playError);
					renderTreeBuilder3.CloseElement();
				}
			}
		}));
		__builder.CloseComponent();
		return;
		IL_2bfe:
		__builder.OpenElement(491, "section");
		__builder.AddAttribute(492, "class", "all-rounds");
		__builder.AddMarkupContent(493, "<h2>All Rounds</h2>\n                ");
		__builder.AddMarkupContent(494, "<p class=\"rounds-note\">\n                    Past rounds stay playable forever — you can chase a personal best on any closed round,\n                    even if it no longer counts toward the leaderboard. Frozen leaderboards stay readable too.\n                    Future rounds are revealed one at a time.\n                </p>\n                ");
		__builder.OpenElement(495, "div");
		__builder.AddAttribute(496, "class", "rounds-grid");
		DateTime nowUtc2 = DateTime.UtcNow;
		List<LeagueRoundDto> list7 = season.Rounds.OrderBy((LeagueRoundDto leagueRoundDto) => leagueRoundDto.Number).ToList();
		int num15 = list7.FindIndex((LeagueRoundDto leagueRoundDto) => leagueRoundDto.StartDate > nowUtc2);
		for (int num16 = 0; num16 < list7.Count; num16++)
		{
			LeagueRoundDto r = list7[num16];
			bool flag12 = currentRound?.Id == r.Id;
			bool flag13 = r.EndDate < nowUtc2;
			bool flag14 = r.StartDate > nowUtc2;
			bool flag15 = flag14 && num16 == num15;
			bool flag16 = flag14 && !flag15;
			bool flag17 = !flag16;
			string textContent3 = (string.IsNullOrWhiteSpace(r.Title) ? $"Round {r.Number}" : r.Title);
			__builder.OpenElement(497, "div");
			__builder.AddAttribute(498, "class", "round-card " + (flag12 ? "current" : "") + " " + (flag13 ? "closed" : "") + " " + (flag16 ? "veiled" : ""));
			__builder.AddAttribute(499, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, flag17 ? ((Action)(() =>
			{
				SelectRound(r);
			})) : ((Action)(() =>
			{
			}))));
			__builder.OpenElement(500, "div");
			__builder.AddAttribute(501, "class", "round-card-num");
			__builder.AddContent(502, "Round ");
			__builder.AddContent(503, r.Number);
			__builder.CloseElement();
			if (flag16)
			{
				__builder.AddMarkupContent(504, "<div class=\"round-card-villain veiled-text\">?????</div>\n                                ");
				__builder.OpenElement(505, "div");
				__builder.AddAttribute(506, "class", "round-card-dates");
				__builder.AddContent(507, r.StartDate.ToShortDateString());
				__builder.AddMarkupContent(508, " — ");
				__builder.AddContent(509, r.EndDate.ToShortDateString());
				__builder.CloseElement();
				__builder.AddMarkupContent(510, "\n                                ");
				__builder.AddMarkupContent(511, "<div class=\"round-card-tag tag-veiled\">Locked</div>");
			}
			else if (flag15)
			{
				__builder.OpenElement(512, "div");
				__builder.AddAttribute(513, "class", "round-card-villain");
				__builder.AddContent(514, textContent3);
				__builder.CloseElement();
				__builder.AddMarkupContent(515, "\n                                ");
				__builder.OpenElement(516, "div");
				__builder.AddAttribute(517, "class", "round-card-dates");
				__builder.AddContent(518, r.StartDate.ToShortDateString());
				__builder.AddMarkupContent(519, " — ");
				__builder.AddContent(520, r.EndDate.ToShortDateString());
				__builder.CloseElement();
				__builder.AddMarkupContent(521, "\n                                ");
				__builder.AddMarkupContent(522, "<div class=\"round-card-tag tag-upcoming\">Up next</div>");
			}
			else
			{
				__builder.OpenElement(523, "div");
				__builder.AddAttribute(524, "class", "round-card-villain");
				__builder.AddContent(525, VillainOf(r));
				__builder.CloseElement();
				__builder.AddMarkupContent(526, "\n                                ");
				__builder.OpenElement(527, "div");
				__builder.AddAttribute(528, "class", "round-card-dates");
				__builder.AddContent(529, r.StartDate.ToShortDateString());
				__builder.AddMarkupContent(530, " — ");
				__builder.AddContent(531, r.EndDate.ToShortDateString());
				__builder.CloseElement();
				if (flag12)
				{
					__builder.AddMarkupContent(532, "<div class=\"round-card-tag tag-active\">Active</div>");
				}
				else if (flag13)
				{
					__builder.AddMarkupContent(533, "<div class=\"round-card-tag tag-closed\">Closed · still playable</div>");
				}
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		if (seasonLeaderboard != null && seasonLeaderboard.Any())
		{
			__builder.OpenElement(534, "section");
			__builder.AddAttribute(535, "class", "season-leaderboard");
			__builder.AddMarkupContent(536, "<h2>Season Leaderboard</h2>\n                    ");
			__builder.OpenElement(537, "table");
			__builder.AddAttribute(538, "class", "leaderboard-table");
			__builder.AddMarkupContent(539, "<thead><tr><th>#</th><th>Player</th><th>Rounds</th><th>Wins</th><th>Total Score</th></tr></thead>\n                        ");
			__builder.OpenElement(540, "tbody");
			int num17 = 1;
			foreach (SeasonLeaderboardEntryDto item8 in seasonLeaderboard)
			{
				__builder.OpenElement(541, "tr");
				__builder.OpenElement(542, "td");
				__builder.AddContent(543, num17);
				__builder.CloseElement();
				__builder.AddMarkupContent(544, "\n                                    ");
				__builder.OpenElement(545, "td");
				__builder.AddContent(546, item8.DisplayName);
				__builder.AddContent(547, " ");
				__builder.OpenComponent<NameplateTitle>(548);
				__builder.AddComponentParameter(549, "Title", RuntimeHelpers.TypeCheck(item8.Title));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.AddMarkupContent(550, "\n                                    ");
				__builder.OpenElement(551, "td");
				__builder.AddContent(552, item8.RoundsPlayed);
				__builder.AddContent(553, " / ");
				__builder.AddContent(554, season.Rounds.Count);
				__builder.CloseElement();
				__builder.AddMarkupContent(555, "\n                                    ");
				__builder.OpenElement(556, "td");
				__builder.AddContent(557, item8.Wins);
				__builder.CloseElement();
				__builder.AddMarkupContent(558, "\n                                    ");
				__builder.OpenElement(559, "td");
				__builder.OpenElement(560, "strong");
				__builder.AddContent(561, item8.TotalScore.ToString("0.0"));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				num17++;
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		goto IL_3466;
		IL_3466:
		__builder.CloseElement();
		__builder.CloseElement();
		if (showPlayDialog && currentRound != null)
		{
			__builder.OpenElement(562, "div");
			__builder.AddAttribute(563, "class", "lg-modal-backdrop");
			__builder.OpenElement(564, "div");
			__builder.AddAttribute(565, "class", "lg-modal");
			__builder.OpenElement(566, "button");
			__builder.AddAttribute(567, "type", "button");
			__builder.AddAttribute(568, "class", "lg-modal-close");
			__builder.AddAttribute(569, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ClosePlayDialog));
			__builder.AddAttribute(570, "title", "Close");
			__builder.AddMarkupContent(571, "×");
			__builder.CloseElement();
			__builder.AddMarkupContent(572, "\n            ");
			__builder.OpenElement(573, "h2");
			__builder.AddContent(574, "Round ");
			__builder.AddContent(575, currentRound.Number);
			__builder.AddMarkupContent(576, " — Play");
			__builder.CloseElement();
			__builder.AddMarkupContent(577, "\n            ");
			__builder.OpenElement(578, "p");
			__builder.AddAttribute(579, "class", "lg-modal-subtitle");
			__builder.AddContent(580, "vs ");
			__builder.AddContent(581, VillainOf(currentRound));
			__builder.AddMarkupContent(582, " · ");
			__builder.AddContent(583, currentRound.Difficulty);
			__builder.CloseElement();
			__builder.AddMarkupContent(584, "\n\n            ");
			__builder.AddMarkupContent(585, "<label class=\"form-label\">Deck ID or URL (required)</label>\n            ");
			__builder.OpenElement(586, "input");
			__builder.AddAttribute(587, "type", "text");
			__builder.AddAttribute(588, "class", "form-input");
			__builder.AddAttribute(589, "placeholder", "e.g. 12345 or a deck URL");
			__builder.AddAttribute(590, "value", BindConverter.FormatValue(deckIdText));
			__builder.AddAttribute(591, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				deckIdText = __value;
			}, deckIdText));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(592, "\n            ");
			__builder.OpenElement(593, "div");
			__builder.AddAttribute(594, "class", "deck-eligibility");
			__builder.AddMarkupContent(595, "<strong>Your deck must be:</strong>\n                ");
			__builder.OpenElement(596, "ul");
			__builder.OpenElement(597, "li");
			__builder.AddMarkupContent(598, "\n                        Hero:\n");
			if (currentRound.EligibleHeroIds.Any())
			{
				__builder.OpenElement(599, "span");
				__builder.OpenElement(600, "strong");
				__builder.AddContent(601, string.Join(", ", HeroesOf(currentRound)));
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(602, "<span><strong>any hero</strong></span>");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(603, "\n                    ");
			__builder.OpenElement(604, "li");
			__builder.AddMarkupContent(605, "\n                        Aspect:\n");
			if (currentRound.EligibleAspects.Any())
			{
				__builder.OpenElement(606, "span");
				__builder.OpenElement(607, "strong");
				__builder.AddContent(608, string.Join(" or ", AspectsOf(currentRound)));
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(609, "<span><strong>any aspect</strong></span>");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(610, "\n                    ");
			__builder.AddMarkupContent(611, "<li>Paste a MarvelCDB deck ID or URL (e.g. <code>marvelcdb.com/decklist/view/<strong>12345</strong>/...</code>) or an MC4DB deck URL (<code>mc4db.merlindumesnil.net/deck/view/<strong>2603</strong></code>) — the hero and aspect are read from the deck.</li>");
			__builder.CloseElement();
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(currentRound.ModifierDisplay))
			{
				__builder.OpenElement(612, "div");
				__builder.AddAttribute(613, "class", "modifier-reminder");
				__builder.AddMarkupContent(614, "<strong>Round modifier:</strong> ");
				__builder.AddContent(615, currentRound.ModifierDisplay);
				__builder.CloseElement();
			}
			List<LeagueRunDto>? list8 = myRuns;
			if (list8 != null && list8.Count >= 3)
			{
				LeagueRunDto leagueRunDto = myRuns.OrderBy((LeagueRunDto leagueRunDto2) => leagueRunDto2.TotalScore).First();
				__builder.OpenElement(616, "div");
				__builder.AddAttribute(617, "class", "replace-warning");
				__builder.AddMarkupContent(618, "<strong>Heads-up: this is your 4th run.</strong>\n                    Your worst submitted run scored ");
				__builder.OpenElement(619, "strong");
				__builder.AddContent(620, leagueRunDto.TotalScore.ToString("0.0"));
				__builder.CloseElement();
				__builder.AddMarkupContent(621, "\n                    (Run #");
				__builder.AddContent(622, leagueRunDto.RunNumber);
				__builder.AddContent(623, ", ");
				__builder.AddContent(624, HeroAspect(leagueRunDto.HeroName, leagueRunDto.HeroId, leagueRunDto.AspectName, leagueRunDto.Aspect));
				__builder.AddContent(625, ", ");
				__builder.AddContent(626, leagueRunDto.Won ? "win" : "loss");
				__builder.AddMarkupContent(627, ").\n                    Only runs that beat that score are kept. Lower scores are discarded after the game.\n                ");
				__builder.CloseElement();
			}
			if (!string.IsNullOrEmpty(playError))
			{
				__builder.OpenElement(628, "p");
				__builder.AddAttribute(629, "class", "error");
				__builder.AddContent(630, playError);
				__builder.CloseElement();
			}
			__builder.OpenElement(631, "div");
			__builder.AddAttribute(632, "class", "lg-modal-actions");
			__builder.OpenElement(633, "button");
			__builder.AddAttribute(634, "type", "button");
			__builder.AddAttribute(635, "class", "btn-secondary");
			__builder.AddAttribute(636, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ClosePlayDialog));
			__builder.AddContent(637, "Cancel");
			__builder.CloseElement();
			__builder.AddMarkupContent(638, "\n                ");
			__builder.OpenElement(639, "button");
			__builder.AddAttribute(640, "type", "button");
			__builder.AddAttribute(641, "class", "btn-primary");
			__builder.AddAttribute(642, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)StartGame));
			__builder.AddAttribute(643, "disabled", !CanStart || isStarting);
			__builder.AddContent(644, isStarting ? "Starting…" : "Start Game");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(645, "<style>\n    .leagues-page { min-height: 100vh; background: #000; color: #fff; font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', sans-serif; }\n    .top-nav { position: sticky; top: 0; z-index: 100; display: flex; align-items: center; justify-content: space-between; padding: 1rem 1.5rem; background: rgba(0,0,0,0.8); backdrop-filter: saturate(180%) blur(20px); border-bottom: 1px solid rgba(255,255,255,0.08); }\n    .back-button { display: flex; align-items: center; gap: 0.5rem; background: transparent; border: none; color: #fbbf24; font-size: 1rem; cursor: pointer; padding: 0.5rem; }\n    .back-button:hover { background: rgba(251,191,36,0.1); border-radius: 8px; }\n    .nav-title { font-size: 1rem; font-weight: 600; color: #f5f5f7; }\n    .nav-spacer { width: 80px; }\n    .page-content { max-width: 1100px; margin: 0 auto; padding: 2rem 1.5rem 4rem; }\n    .loading, .empty { text-align: center; padding: 4rem 0; color: #86868b; }\n    .empty h1 { color: #fff; margin-bottom: 0.5rem; }\n\n    .season-header { text-align: center; margin-bottom: 2.5rem; }\n    .season-badge { display: inline-block; font-size: 0.7rem; font-weight: 700; letter-spacing: 0.15em; color: #fbbf24; margin-bottom: 0.75rem; }\n    .season-header h1 { font-size: 2.75rem; font-weight: 700; margin: 0 0 0.5rem; background: linear-gradient(180deg, #fff 0%, #a1a1a6 100%); -webkit-background-clip: text; -webkit-text-fill-color: transparent; background-clip: text; }\n    .season-desc { color: #a1a1a6; font-size: 1.05rem; margin: 0 0 0.4rem; }\n    .season-dates { color: #86868b; font-size: 0.85rem; margin: 0; }\n\n    .current-round { margin-bottom: 3rem; }\n    .round-banner { background: linear-gradient(180deg, rgba(251,191,36,0.10), rgba(251,191,36,0.02)); border: 1px solid rgba(251,191,36,0.3); border-radius: 16px; padding: 1.75rem; margin-bottom: 1.5rem; }\n    .round-eyebrow { font-size: 0.7rem; font-weight: 600; letter-spacing: 0.12em; color: #fbbf24; text-transform: uppercase; }\n    .round-banner h2 { font-size: 1.75rem; margin: 0.4rem 0 1rem; color: #fff; }\n    .round-meta { display: flex; flex-wrap: wrap; gap: 0.5rem; margin-bottom: 1rem; }\n    .meta-pill { background: rgba(255,255,255,0.06); border: 1px solid rgba(255,255,255,0.1); padding: 0.4rem 0.75rem; border-radius: 100px; font-size: 0.85rem; color: #f5f5f7; }\n    .meta-pill strong { color: #fbbf24; font-weight: 600; }\n    .modules-row { display: flex; flex-wrap: wrap; gap: 0.4rem; margin-bottom: 0.75rem; }\n    .module-pill { background: rgba(168,85,247,0.15); color: #c084fc; padding: 0.3rem 0.7rem; border-radius: 100px; font-size: 0.8rem; }\n    .heroes-row { color: #a1a1a6; font-size: 0.9rem; margin-bottom: 1rem; }\n    .heroes-row strong { color: #f5f5f7; margin-right: 0.5rem; }\n    .hero-pill { display: inline-block; background: rgba(96,165,250,0.15); color: #60a5fa; padding: 0.25rem 0.6rem; border-radius: 100px; font-size: 0.8rem; margin: 0.15rem 0.2rem 0.15rem 0; }\n    .modifier-callout { background: rgba(244,114,182,0.10); border: 1px solid rgba(244,114,182,0.3); border-radius: 12px; padding: 1rem; margin-bottom: 1rem; }\n    .modifier-label { font-size: 0.7rem; font-weight: 700; letter-spacing: 0.12em; color: #f472b6; text-transform: uppercase; }\n    .modifier-callout p { margin: 0.3rem 0 0; color: #f5f5f7; font-size: 0.95rem; line-height: 1.5; }\n    .play-btn { background: #fbbf24; color: #1a1a1a; border: none; padding: 1rem 2rem; border-radius: 12px; font-size: 1.05rem; font-weight: 700; cursor: pointer; transition: background 0.2s; }\n    .play-btn:hover { background: #fcd34d; }\n    .signin-cta { color: #86868b; font-size: 0.9rem; }\n    .signin-cta a { color: #fbbf24; text-decoration: none; font-weight: 600; }\n\n    .my-runs { background: rgba(255,255,255,0.03); border: 1px solid rgba(255,255,255,0.08); border-radius: 12px; padding: 1.25rem; }\n    .my-runs h3 { margin: 0 0 0.75rem; color: #fff; font-size: 1.1rem; }\n    .runs-table, .leaderboard-table { width: 100%; border-collapse: collapse; }\n    .runs-table th, .runs-table td, .leaderboard-table th, .leaderboard-table td { padding: 0.55rem 0.5rem; text-align: left; font-size: 0.85rem; border-bottom: 1px solid rgba(255,255,255,0.06); }\n    .runs-table th, .leaderboard-table th { color: #86868b; font-weight: 600; font-size: 0.75rem; text-transform: uppercase; letter-spacing: 0.05em; }\n    .won { color: #34d399; font-weight: 600; }\n    .lost { color: #f87171; }\n    .runs-hint { font-size: 0.8rem; color: #86868b; margin-top: 0.6rem; }\n    .season-rules { margin: 0 0 1.5rem; color: #a1a1a6; font-size: 0.9rem; }\n    .season-rules summary { cursor: pointer; color: #86868b; }\n    .season-rules summary:hover { color: #fff; }\n    .season-rules ul { margin: 0.6rem 0 0; padding-left: 1.2em; max-width: 70ch; }\n    .season-rules li { margin-bottom: 0.4rem; }\n    .breakdown-row td { padding-top: 0.1rem; padding-bottom: 0.55rem; border-bottom: 1px solid rgba(255,255,255,0.06); }\n    .breakdown-cells { color: #86868b; font-size: 0.72rem; }\n    .breakdown-cells .bd { display: inline-block; margin-right: 0.85rem; }\n    .breakdown-cells .bd-l { color: #6b6b78; text-transform: uppercase; letter-spacing: 0.05em; margin-right: 0.25rem; font-weight: 600; font-size: 0.65rem; }\n\n    .leaderboard { margin-bottom: 3rem; }\n    .leaderboard h2, .all-rounds h2, .season-leaderboard h2 { font-size: 1.3rem; color: #f5f5f7; margin: 0 0 1rem; padding-bottom: 0.6rem; border-bottom: 1px solid rgba(255,255,255,0.08); }\n    .muted { color: #86868b; font-size: 0.9rem; }\n\n    .all-rounds { margin-bottom: 3rem; }\n    .rounds-note { color: #86868b; font-size: 0.85rem; margin: -0.5rem 0 1rem; line-height: 1.5; max-width: 70ch; }\n    .rounds-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(180px, 1fr)); gap: 0.75rem; }\n    .round-card { background: rgba(255,255,255,0.03); border: 1px solid rgba(255,255,255,0.08); border-radius: 12px; padding: 1rem; cursor: pointer; transition: all 0.2s; }\n    .round-card:hover { background: rgba(255,255,255,0.05); border-color: rgba(251,191,36,0.3); }\n    .round-card.current { border-color: rgba(251,191,36,0.5); background: rgba(251,191,36,0.05); }\n    .round-card.closed { opacity: 0.85; }\n    .round-card-num { font-size: 0.7rem; font-weight: 700; color: #86868b; letter-spacing: 0.12em; text-transform: uppercase; }\n    .round-card-villain { font-size: 1rem; font-weight: 600; color: #fff; margin: 0.3rem 0 0.4rem; }\n    .round-card-dates { font-size: 0.7rem; color: #86868b; }\n    .round-card-tag { display: inline-block; margin-top: 0.5rem; font-size: 0.65rem; font-weight: 700; padding: 0.15rem 0.5rem; border-radius: 100px; }\n    .round-card-tag.tag-active { color: #fbbf24; border: 1px solid rgba(251,191,36,0.4); }\n    .round-card-tag.tag-closed { color: #86868b; border: 1px solid rgba(255,255,255,0.15); }\n    .round-card-tag.tag-upcoming { color: #60a5fa; border: 1px solid rgba(96,165,250,0.35); }\n    .round-card-tag.tag-veiled { color: #6b6b78; border: 1px solid rgba(255,255,255,0.08); }\n    .round-card.veiled { cursor: not-allowed; opacity: 0.55; }\n    .round-card.veiled:hover { background: rgba(255,255,255,0.03); border-color: rgba(255,255,255,0.08); }\n    .round-card .veiled-text { color: #6b6b78; letter-spacing: 0.15em; font-weight: 700; }\n\n    .round-banner.veiled-soft { background: linear-gradient(180deg, rgba(96,165,250,0.08), rgba(96,165,250,0.02)); border-color: rgba(96,165,250,0.3); }\n    .round-banner.veiled-soft .round-eyebrow { color: #60a5fa; }\n    .round-banner.veiled { background: rgba(255,255,255,0.02); border-color: rgba(255,255,255,0.08); opacity: 0.85; }\n    .round-banner.veiled .round-eyebrow { color: #6b6b78; }\n    .veiled-msg { color: #a1a1a6; font-size: 0.95rem; line-height: 1.55; margin: 0.5rem 0 0; max-width: 60ch; }\n\n    .lg-modal-backdrop { position: fixed; top: 0; right: 0; bottom: 0; left: 0; background: rgba(0,0,0,0.7); backdrop-filter: blur(8px); display: flex; align-items: center; justify-content: center; z-index: 1000; padding: 1rem; }\n    .lg-modal { background: #1c1c1e; border: 1px solid rgba(255,255,255,0.1); border-radius: 16px; padding: 1.75rem; max-width: 480px; width: 100%; position: relative; }\n    .lg-modal-close { position: absolute; top: 0.75rem; right: 0.75rem; width: 32px; height: 32px; border-radius: 50%; border: none; background: rgba(255,255,255,0.08); color: #fff; font-size: 1.25rem; cursor: pointer; display: flex; align-items: center; justify-content: center; line-height: 1; padding: 0; }\n    .lg-modal-close:hover { background: rgba(255,255,255,0.18); }\n    .lg-modal h2 { margin: 0; color: #fff; font-size: 1.5rem; }\n    .lg-modal-subtitle { color: #86868b; margin: 0.3rem 0 1.25rem; }\n    .form-label { display: block; font-size: 0.75rem; font-weight: 600; color: #86868b; text-transform: uppercase; letter-spacing: 0.05em; margin: 0.75rem 0 0.4rem; }\n    .form-select, .form-input { width: 100%; padding: 0.65rem 0.85rem; background: rgba(255,255,255,0.05); border: 1px solid rgba(255,255,255,0.15); border-radius: 8px; color: #fff; font-size: 0.95rem; box-sizing: border-box; }\n    .form-select:focus, .form-input:focus { outline: none; border-color: #fbbf24; }\n    .modifier-reminder { background: rgba(244,114,182,0.10); border: 1px solid rgba(244,114,182,0.25); border-radius: 8px; padding: 0.7rem 0.85rem; margin-top: 0.85rem; font-size: 0.85rem; color: #f5f5f7; }\n    .modifier-reminder strong { color: #f472b6; }\n    .deck-eligibility { margin-top: 0.65rem; padding: 0.7rem 0.9rem; background: rgba(96,165,250,0.08); border: 1px solid rgba(96,165,250,0.25); border-radius: 8px; font-size: 0.82rem; color: #c1c1c6; line-height: 1.55; }\n    .deck-eligibility strong { color: #93c5fd; }\n    .deck-eligibility ul { margin: 0.4rem 0 0; padding-left: 1.2rem; }\n    .deck-eligibility li { margin-bottom: 0.2rem; }\n    .deck-eligibility code { background: rgba(0,0,0,0.3); padding: 0.05rem 0.3rem; border-radius: 4px; font-family: ui-monospace, monospace; font-size: 0.75rem; color: #d1d1d6; }\n    .replace-warning { background: rgba(251,146,60,0.10); border: 1px solid rgba(251,146,60,0.4); border-radius: 8px; padding: 0.75rem 0.9rem; margin-top: 0.85rem; font-size: 0.85rem; color: #f5f5f7; line-height: 1.5; }\n    .replace-warning strong { color: #fb923c; }\n    .error { color: #f87171; margin: 0.75rem 0 0; font-size: 0.85rem; }\n    .lg-modal-actions { display: flex; gap: 0.5rem; margin-top: 1.5rem; justify-content: flex-end; }\n    .btn-secondary { padding: 0.7rem 1.25rem; background: rgba(255,255,255,0.08); border: none; border-radius: 8px; color: #fff; cursor: pointer; font-weight: 600; }\n    .btn-secondary:hover { background: rgba(255,255,255,0.15); }\n    .btn-primary { padding: 0.7rem 1.5rem; background: #fbbf24; border: none; border-radius: 8px; color: #1a1a1a; cursor: pointer; font-weight: 700; }\n    .btn-primary:hover:not(:disabled) { background: #fcd34d; }\n    .btn-primary:disabled { opacity: 0.5; cursor: not-allowed; }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		_ = 3;
		try
		{
			isAuthenticated = (await AuthState.GetAuthenticationStateAsync()).User?.Identity?.IsAuthenticated == true;
			season = await Http.GetFromJsonAsync<LeagueSeasonDto>("api/league/active");
			if (season != null)
			{
				currentRound = PickCurrentRound(season);
				if (currentRound != null)
				{
					await LoadRoundData(currentRound.Id);
					seasonLeaderboard = await Http.GetFromJsonAsync<List<SeasonLeaderboardEntryDto>>($"api/league/seasons/{season.Id}/leaderboard");
				}
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Failed to load league: " + ex.Message);
		}
		finally
		{
			loading = false;
		}
	}

	private static string VillainOf(LeagueRoundDto r)
	{
		if (!string.IsNullOrWhiteSpace(r.VillainName))
		{
			return r.VillainName;
		}
		return r.VillainId;
	}

	private static List<string> HeroesOf(LeagueRoundDto r)
	{
		if (r.EligibleHeroNames.Count != r.EligibleHeroIds.Count)
		{
			return r.EligibleHeroIds;
		}
		return r.EligibleHeroNames;
	}

	private static List<string> AspectsOf(LeagueRoundDto r)
	{
		if (r.EligibleAspectNames.Count != r.EligibleAspects.Count)
		{
			return r.EligibleAspects;
		}
		return r.EligibleAspectNames;
	}

	private static List<string> ModulesOf(LeagueRoundDto r)
	{
		if (r.ModuleNames.Count != r.ModuleIds.Count)
		{
			return r.ModuleIds;
		}
		return r.ModuleNames;
	}

	private static string HeroAspect(string heroName, string heroId, string aspectName, string aspect)
	{
		return (string.IsNullOrWhiteSpace(heroName) ? heroId : heroName) + " / " + (string.IsNullOrWhiteSpace(aspectName) ? aspect : aspectName);
	}

	private static LeagueRoundDto? PickCurrentRound(LeagueSeasonDto s)
	{
		DateTime now = DateTime.UtcNow;
		return s.Rounds.OrderBy((LeagueRoundDto r) => r.Number).FirstOrDefault((LeagueRoundDto r) => now >= r.StartDate && now <= r.EndDate) ?? s.Rounds.OrderBy((LeagueRoundDto r) => r.Number).FirstOrDefault((LeagueRoundDto r) => now < r.StartDate) ?? s.Rounds.OrderByDescending((LeagueRoundDto r) => r.Number).FirstOrDefault();
	}

	private async Task LoadRoundData(Guid roundId)
	{
		if (currentRound != null && !currentRound.AllowedPlayerCounts.Contains(lbPlayerCount))
		{
			lbPlayerCount = 1;
		}
		roundLeaderboard = await Http.GetFromJsonAsync<List<LeaderboardEntryDto>>($"api/league/rounds/{roundId}/leaderboard?playerCount={lbPlayerCount}");
		if (isAuthenticated)
		{
			try
			{
				myRuns = await Http.GetFromJsonAsync<List<LeagueRunDto>>($"api/league/rounds/{roundId}/my-runs");
			}
			catch
			{
				myRuns = new List<LeagueRunDto>();
			}
		}
	}

	private async Task SelectRound(LeagueRoundDto r)
	{
		currentRound = r;
		await LoadRoundData(r.Id);
		StateHasChanged();
	}

	private async Task ShowBoardFor(int count)
	{
		if (currentRound != null && count != lbPlayerCount)
		{
			lbPlayerCount = count;
			roundLeaderboard = null;
			await LoadRoundData(currentRound.Id);
			StateHasChanged();
		}
	}

	private void GoPlayRound()
	{
		if (currentRound != null)
		{
			deckIdText = "";
			extraSeats = new List<SeatSetup>();
			playError = null;
			showPlayDialog = true;
			StateHasChanged();
		}
	}

	private void ClosePlayDialog()
	{
		showPlayDialog = false;
	}

	private async Task RememberDeckAsync(long deckId)
	{
		_ = 2;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", new
			{
				DeckId = deckId
			});
			RecentDeckLookup recentDeckLookup = ((!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<RecentDeckLookup>()));
			RecentDeckLookup recentDeckLookup2 = recentDeckLookup;
			await Recents.RememberAsync(deckId, recentDeckLookup2?.HeroName, recentDeckLookup2?.Aspect, recentDeckLookup2?.Aspect2, recentDeckLookup2?.DeckName);
		}
		catch
		{
		}
	}

	private async Task StartGame()
	{
		if (currentRound == null || !CanStart)
		{
			return;
		}
		try
		{
			isStarting = true;
			playError = null;
			StartLeagueRoundGameRequest value = new StartLeagueRoundGameRequest
			{
				RoundId = currentRound.Id,
				HeroId = "",
				Aspect = "",
				DeckId = ParsedDeckId,
				ExtraSeats = extraSeats
			};
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/league/rounds/play", value);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				playError = await httpResponseMessage.Content.ReadAsStringAsync();
				return;
			}
			StartLeagueRoundGameResponse result = await httpResponseMessage.Content.ReadFromJsonAsync<StartLeagueRoundGameResponse>();
			if (result == null || !string.IsNullOrEmpty(result.Error))
			{
				playError = result?.Error ?? "Failed to start game.";
				return;
			}
			await RememberDeckAsync(ParsedDeckId.Value);
			Navigation.NavigateTo("/game/" + result.GameSessionId);
		}
		catch (Exception ex)
		{
			playError = ex.Message;
		}
		finally
		{
			isStarting = false;
		}
	}
}
