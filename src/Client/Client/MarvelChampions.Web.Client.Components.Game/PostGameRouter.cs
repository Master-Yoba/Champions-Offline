using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.Game.V2;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game;

public class PostGameRouter : ComponentBase
{
	private class DeckSwapValidation
	{
		public bool IsValid { get; set; }

		public string? Error { get; set; }

		public string? HeroName { get; set; }

		public string? Aspect { get; set; }

		public string? Aspect2 { get; set; }

		public string? DeckName { get; set; }
	}

	private class PlayAgainResponse
	{
		public string GameSessionId { get; set; } = "";

		public string? GameId { get; set; }

		public string? Id { get; set; }
	}

	private record RecommendedAction(string Title, string Subtitle, Action Action);

	private string? resolvedDifficulty;

	private bool _showStats;

	private bool _wallSeenSent;

	private bool loadingContext = true;

	private PostGameContextDto? context;

	private bool showDonationCard;

	private string donationHeading = "Marvel Champions: Offline Edition";

	private RecommendedAction? recommendedAction;

	private EndeavorGameRewardsDto? endeavorRewards;

	private string? replayRequestJson;

	private string replayEndpoint = "api/challenge/play-preset";

	private bool canPlayAgain;

	private bool startingReplay;

	private PlayPresetChallengeRequest? replaySetup;

	private bool canShareChallenge;

	private bool showDeckSwap;

	private string deckSwapInput = "";

	private string? deckSwapError;

	private bool sharingChallenge;

	private string? challengeLinkCode;

	private const string LocalStorageKeyDismissed = "mc.donateCard.dismissedAt";

	private const string LocalStorageKeySessionWins = "mc.donateCard.sessionWins";

	private const int DonateCardEveryNWins = 5;

	private const int DonateDismissDays = 30;

	private bool exportingLog;

	[Parameter]
	public string GameSessionId { get; set; } = "";

	[Parameter]
	public bool IsVictory { get; set; }

	[Parameter]
	public string HeroName { get; set; } = "";

	[Parameter]
	public string VillainName { get; set; } = "";

	[Parameter]
	public string Difficulty { get; set; } = "";

	private string SetsLine
	{
		get
		{
			if (context == null)
			{
				return "";
			}
			List<string> list = new List<string>(context.DifficultySets);
			if (context.ModularSets.Count > 0)
			{
				list.Add(((context.ModularSets.Count == 1) ? "Modular: " : "Modulars: ") + string.Join(", ", context.ModularSets));
			}
			return string.Join(" · ", list);
		}
	}

	private string EffectiveDifficulty
	{
		get
		{
			if (!string.IsNullOrEmpty(Difficulty))
			{
				return Difficulty;
			}
			return resolvedDifficulty ?? "";
		}
	}

	[Parameter]
	public int Turns { get; set; }

	[Parameter]
	public int HeroHealthRemaining { get; set; }

	[Parameter]
	public int MaxHeroHealth { get; set; }

	[Parameter]
	public int VillainHealthPercent { get; set; }

	[Parameter]
	public bool HasDetailedStats { get; set; }

	[Parameter]
	public GameStatsDto? Stats { get; set; }

	private int TeamDamage
	{
		get
		{
			if (Stats != null)
			{
				if (Stats.Players.Count <= 0)
				{
					return Stats.DamageDealt;
				}
				return Stats.Players.Sum((PlayerGameStatsDto p) => p.DamageToVillains + p.DamageToMinions);
			}
			return 0;
		}
	}

	private int TeamThreat
	{
		get
		{
			if (Stats != null)
			{
				if (Stats.Players.Count <= 0)
				{
					return Stats.ThreatRemoved;
				}
				return Stats.Players.Sum((PlayerGameStatsDto p) => p.ThreatFromMainSchemes + p.ThreatFromSideSchemes);
			}
			return 0;
		}
	}

	private string? DurationText
	{
		get
		{
			TimeSpan timeSpan = Stats?.GameDuration ?? TimeSpan.Zero;
			if (timeSpan <= TimeSpan.Zero)
			{
				return null;
			}
			if (timeSpan.TotalHours >= 1.0)
			{
				return $"{(int)timeSpan.TotalHours}h {timeSpan.Minutes:00}m";
			}
			if (!(timeSpan.TotalMinutes >= 1.0))
			{
				return "<1m";
			}
			return $"{(int)timeSpan.TotalMinutes}m";
		}
	}

	[Parameter]
	public EventCallback OnViewDetailedStats { get; set; }

	[Parameter]
	public string? ResultMessage { get; set; }

	[Parameter]
	public List<GameLogEntryDto>? RecentLog { get; set; }

	[Parameter]
	public VillainLedgerDto? Ledger { get; set; }

	private List<string> EndingLines
	{
		get
		{
			List<GameLogEntryDto> recentLog = RecentLog;
			if (recentLog == null || recentLog.Count <= 0)
			{
				return new List<string>();
			}
			List<string> source = (from e in RecentLog
				where !string.IsNullOrWhiteSpace(e.Message) && !e.Message.StartsWith("[")
				select e.Message).ToList().TakeLast(14).ToList();
			List<string> list = source.Where(Explains).TakeLast(8).ToList();
			if (list.Count <= 0)
			{
				return source.TakeLast(6).ToList();
			}
			return list;
			static bool Explains(string m)
			{
				if (!m.Contains("threat", StringComparison.OrdinalIgnoreCase) && !m.Contains("schem", StringComparison.OrdinalIgnoreCase) && !m.Contains("defeat", StringComparison.OrdinalIgnoreCase) && !m.Contains("completed", StringComparison.OrdinalIgnoreCase))
				{
					return m.Contains("damage", StringComparison.OrdinalIgnoreCase);
				}
				return true;
			}
		}
	}

	[Parameter]
	public EventCallback OnPeekBoard { get; set; }

	[Parameter]
	public AltArtGameResultDto? AltArt { get; set; }

	[Parameter]
	public NameplateGameResultDto? Nameplates { get; set; }

	private List<NameplateTitleDto> NewTitles => Nameplates?.Earned.GroupBy((NameplateTitleDto t) => t.Kind + "|" + t.Source).Select((IGrouping<string, NameplateTitleDto> g) => g.OrderByDescending((NameplateTitleDto t) => t.Tier).First()).ToList() ?? new List<NameplateTitleDto>();

	private bool IsEndeavorGame
	{
		get
		{
			EndeavorGameRewardsDto? endeavorGameRewardsDto = endeavorRewards;
			if (endeavorGameRewardsDto == null || !endeavorGameRewardsDto.Applied)
			{
				return !string.IsNullOrEmpty(replaySetup?.EndeavorVtChallengeId);
			}
			return true;
		}
	}

	private bool IsPlaytestReplay => replayEndpoint == "api/game/playtest";

	private bool IsTableReplay => replayEndpoint == "api/game";

	private bool IsPresetShaped
	{
		get
		{
			string text = replayEndpoint;
			if (text == "api/challenge/play-preset" || text == "api/game/playtest")
			{
				return true;
			}
			return false;
		}
	}

	private string DonateSurface
	{
		get
		{
			if (!Ui.IsV2)
			{
				return "postgame-v1";
			}
			return "postgame-v2";
		}
	}

	private RenderFragment DeckSwapPanel => (RenderTreeBuilder __builder) =>
	{
		bool flag = !string.IsNullOrEmpty(replaySetup?.EndeavorVtChallengeId);
		__builder.OpenElement(596, "div");
		__builder.AddAttribute(597, "class", "over__deckswap");
		__builder.AddMarkupContent(598, "<div class=\"t-label\">Same scenario, another deck</div>\n            ");
		__builder.OpenElement(599, "div");
		__builder.AddAttribute(600, "class", "over__deckswap-row");
		__builder.OpenElement(601, "input");
		__builder.AddAttribute(602, "class", "field__input");
		__builder.AddAttribute(603, "placeholder", "MarvelCDB or MC4DB deck ID or link");
		__builder.AddAttribute(604, "value", deckSwapInput);
		__builder.AddAttribute(605, "oninput", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
		{
			deckSwapInput = e.Value?.ToString() ?? string.Empty;
		}));
		__builder.AddAttribute(606, "onkeyup", EventCallback.Factory.Create(this, (KeyboardEventArgs e) => (!(e.Key == "Enter")) ? Task.CompletedTask : PlayWithDeck(deckSwapInput)));
		__builder.AddAttribute(607, "disabled", startingReplay);
		__builder.AddAttribute(608, "aria-label", "Deck ID or link");
		__builder.CloseElement();
		__builder.AddMarkupContent(609, "\n                ");
		__builder.OpenComponent<Button>(610);
		__builder.AddComponentParameter(611, "Size", "sm");
		__builder.AddComponentParameter(612, "Weight", "primary");
		__builder.AddComponentParameter(613, "Disabled", RuntimeHelpers.TypeCheck(startingReplay || string.IsNullOrWhiteSpace(deckSwapInput)));
		__builder.AddComponentParameter(614, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => PlayWithDeck(deckSwapInput))));
		__builder.AddAttribute(615, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(616, startingReplay ? "Starting…" : "Play");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(617, "\n            ");
		__builder.OpenElement(618, "div");
		__builder.AddAttribute(619, "class", "over__deckswap-row");
		if (!flag)
		{
			__builder.OpenComponent<PreconPicker>(620);
			__builder.AddComponentParameter(621, "Size", "sm");
			__builder.AddComponentParameter(622, "Disabled", RuntimeHelpers.TypeCheck(startingReplay));
			__builder.AddComponentParameter(623, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)PlayWithDeck)));
			__builder.CloseComponent();
		}
		__builder.OpenComponent<BuiltDeckPicker>(624);
		__builder.AddComponentParameter(625, "Size", "sm");
		__builder.AddComponentParameter(626, "Endeavor", RuntimeHelpers.TypeCheck(flag));
		__builder.AddComponentParameter(627, "Disabled", RuntimeHelpers.TypeCheck(startingReplay));
		__builder.AddComponentParameter(628, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)PlayWithDeck)));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(629, "\n            ");
		__builder.OpenComponent<RecentDeckRow>(630);
		__builder.AddComponentParameter(631, "Disabled", RuntimeHelpers.TypeCheck(startingReplay));
		__builder.AddComponentParameter(632, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string id) =>
		{
			deckSwapInput = id;
		})));
		__builder.CloseComponent();
		if (deckSwapError != null)
		{
			__builder.OpenElement(633, "div");
			__builder.AddAttribute(634, "class", "t-small t-danger");
			__builder.AddContent(635, deckSwapError);
			__builder.CloseElement();
		}
		__builder.CloseElement();
	};

	[Inject]
	private SupportTracker Tracker { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private ChallengeProgressService ChallengeProgressService { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private RecentDecksService Recents { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Ui.IsV2)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "over");
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "class", "over__panel " + (IsVictory ? "is-won" : "is-lost"));
			__builder.OpenElement(4, "header");
			__builder.AddAttribute(5, "class", "over__head");
			__builder.OpenElement(6, "div");
			__builder.AddAttribute(7, "class", "page__eyebrow");
			__builder.AddContent(8, IsVictory ? "Victory" : "Defeated");
			__builder.CloseElement();
			__builder.AddMarkupContent(9, "\n      ");
			__builder.OpenElement(10, "h1");
			__builder.AddAttribute(11, "class", "over__title");
			__builder.AddContent(12, IsVictory ? "You did it." : "Not this time.");
			__builder.CloseElement();
			__builder.AddMarkupContent(13, "\n      ");
			__builder.OpenElement(14, "p");
			__builder.AddAttribute(15, "class", "t-small t-ink-2");
			__builder.AddContent(16, HeroName);
			__builder.AddContent(17, " vs ");
			__builder.AddContent(18, VillainName);
			__builder.AddContent(19, string.IsNullOrEmpty(EffectiveDifficulty) ? "" : (" · " + EffectiveDifficulty));
			__builder.CloseElement();
			string setsLine = SetsLine;
			if (setsLine != null && setsLine.Length > 0)
			{
				__builder.OpenElement(20, "p");
				__builder.AddAttribute(21, "class", "over__sets t-small t-ink-3");
				__builder.AddContent(22, setsLine);
				__builder.CloseElement();
			}
			if (!_showStats && !string.IsNullOrWhiteSpace(ResultMessage))
			{
				__builder.OpenElement(23, "p");
				__builder.AddAttribute(24, "class", "over__why");
				__builder.AddContent(25, ResultMessage);
				__builder.CloseElement();
			}
			if (!_showStats)
			{
				List<string> endingLines = EndingLines;
				if (endingLines != null && endingLines.Count > 0)
				{
					__builder.OpenElement(26, "ul");
					__builder.AddAttribute(27, "class", "over__log");
					foreach (string endingLine in EndingLines)
					{
						__builder.OpenElement(28, "li");
						__builder.AddAttribute(29, "class", "t-small t-ink-3");
						__builder.AddContent(30, endingLine);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			if (HasDetailedStats && Stats != null)
			{
				__builder.OpenElement(31, "div");
				__builder.AddAttribute(32, "class", "cyc__filters over__tabs");
				__builder.AddAttribute(33, "role", "tablist");
				__builder.AddAttribute(34, "aria-label", "Show");
				__builder.OpenElement(35, "button");
				__builder.AddAttribute(36, "type", "button");
				__builder.AddAttribute(37, "role", "tab");
				__builder.AddAttribute(38, "aria-selected", _showStats ? "false" : "true");
				__builder.AddAttribute(39, "class", "cyc__filter " + (_showStats ? "" : "is-on"));
				__builder.AddAttribute(40, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					_showStats = false;
				}));
				__builder.AddContent(41, "Result");
				__builder.CloseElement();
				__builder.AddMarkupContent(42, "\n        ");
				__builder.OpenElement(43, "button");
				__builder.AddAttribute(44, "type", "button");
				__builder.AddAttribute(45, "role", "tab");
				__builder.AddAttribute(46, "aria-selected", _showStats ? "true" : "false");
				__builder.AddAttribute(47, "class", "cyc__filter " + (_showStats ? "is-on" : ""));
				__builder.AddAttribute(48, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					_showStats = true;
				}));
				__builder.AddContent(49, "Stats");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (_showStats && Stats != null)
			{
				__builder.OpenElement(50, "section");
				__builder.AddAttribute(51, "class", "over__stats");
				__builder.OpenElement(52, "dl");
				__builder.AddAttribute(53, "class", "tally over__tally");
				__builder.OpenElement(54, "div");
				__builder.AddMarkupContent(55, "<dt>Result</dt>");
				__builder.OpenElement(56, "dd");
				__builder.AddContent(57, IsVictory ? "Won" : "Lost");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(58, "\n          ");
				__builder.OpenElement(59, "div");
				__builder.AddMarkupContent(60, "<dt>Turns</dt>");
				__builder.OpenElement(61, "dd");
				__builder.AddAttribute(62, "class", "t-num");
				__builder.AddContent(63, Turns);
				__builder.CloseElement();
				__builder.CloseElement();
				if (DurationText != null)
				{
					__builder.OpenElement(64, "div");
					__builder.AddMarkupContent(65, "<dt>Time</dt>");
					__builder.OpenElement(66, "dd");
					__builder.AddAttribute(67, "class", "t-num");
					__builder.AddContent(68, DurationText);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(69, "div");
				__builder.AddMarkupContent(70, "<dt>Damage dealt</dt>");
				__builder.OpenElement(71, "dd");
				__builder.AddAttribute(72, "class", "t-num");
				__builder.AddContent(73, TeamDamage);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(74, "\n          ");
				__builder.OpenElement(75, "div");
				__builder.AddMarkupContent(76, "<dt>Threat removed</dt>");
				__builder.OpenElement(77, "dd");
				__builder.AddAttribute(78, "class", "t-num");
				__builder.AddContent(79, TeamThreat);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				if (Stats.Players.Count > 0)
				{
					__builder.OpenElement(80, "div");
					__builder.AddAttribute(81, "class", "facts over__heroes");
					foreach (PlayerGameStatsDto player in Stats.Players)
					{
						__builder.OpenElement(82, "section");
						__builder.AddAttribute(83, "class", "facts__group");
						__builder.OpenElement(84, "h3");
						__builder.AddAttribute(85, "class", "t-h3");
						__builder.OpenComponent<HeroRing>(86);
						__builder.AddComponentParameter(87, "Tier", RuntimeHelpers.TypeCheck(player.HeroRingTier));
						__builder.AddComponentParameter(88, "Hero", RuntimeHelpers.TypeCheck(player.HeroName));
						__builder.CloseComponent();
						__builder.AddContent(89, " ");
						__builder.AddContent(90, string.IsNullOrEmpty(player.DisplayName) ? player.HeroName : player.DisplayName);
						__builder.CloseElement();
						if (!string.IsNullOrEmpty(player.PlayerName) || player.PlayerTitle != null)
						{
							__builder.OpenElement(91, "p");
							__builder.AddAttribute(92, "class", "t-small t-ink-2 over__herosub");
							__builder.AddContent(93, player.PlayerName);
							__builder.AddContent(94, " ");
							__builder.OpenComponent<NameplateTitle>(95);
							__builder.AddComponentParameter(96, "Title", RuntimeHelpers.TypeCheck(player.PlayerTitle));
							__builder.CloseComponent();
							__builder.CloseElement();
						}
						__builder.OpenElement(97, "p");
						__builder.AddAttribute(98, "class", "t-tiny t-ink-3 over__herosub");
						__builder.AddContent(99, (player.AspectNames.Count > 0) ? string.Join(" / ", player.AspectNames) : player.AspectName);
						__builder.AddContent(100, (player.MaxHeroHealth > 0) ? $" · {player.FinalHeroHealth}/{player.MaxHeroHealth} HP left" : "");
						__builder.CloseElement();
						__builder.AddMarkupContent(101, "\n                ");
						__builder.OpenElement(102, "dl");
						__builder.OpenElement(103, "div");
						__builder.AddMarkupContent(104, "<dt>Damage to villain</dt>");
						__builder.OpenElement(105, "dd");
						__builder.AddContent(106, player.DamageToVillains);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(107, "\n                  ");
						__builder.OpenElement(108, "div");
						__builder.AddMarkupContent(109, "<dt>Damage to minions</dt>");
						__builder.OpenElement(110, "dd");
						__builder.AddContent(111, player.DamageToMinions);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(112, "\n                  ");
						__builder.OpenElement(113, "div");
						__builder.AddMarkupContent(114, "<dt>Threat from main scheme</dt>");
						__builder.OpenElement(115, "dd");
						__builder.AddContent(116, player.ThreatFromMainSchemes);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(117, "\n                  ");
						__builder.OpenElement(118, "div");
						__builder.AddMarkupContent(119, "<dt>Threat from side schemes</dt>");
						__builder.OpenElement(120, "dd");
						__builder.AddContent(121, player.ThreatFromSideSchemes);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(122, "\n                  ");
						__builder.OpenElement(123, "div");
						__builder.AddMarkupContent(124, "<dt>Damage prevented</dt>");
						__builder.OpenElement(125, "dd");
						__builder.AddContent(126, player.DamagePrevented);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(127, "\n                  ");
						__builder.OpenElement(128, "div");
						__builder.AddMarkupContent(129, "<dt>Attacks defended</dt>");
						__builder.OpenElement(130, "dd");
						__builder.AddContent(131, player.AttacksDefended);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(132, "\n                  ");
						__builder.OpenElement(133, "div");
						__builder.AddMarkupContent(134, "<dt>Cards played</dt>");
						__builder.OpenElement(135, "dd");
						__builder.AddContent(136, player.CardsPlayed);
						__builder.CloseElement();
						__builder.CloseElement();
						if (Stats.Players.Count > 1)
						{
							__builder.OpenElement(137, "div");
							__builder.AddMarkupContent(138, "<dt>Share of team damage</dt>");
							__builder.OpenElement(139, "dd");
							__builder.AddContent(140, Share(player.DamageToVillains + player.DamageToMinions, TeamDamage));
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.AddMarkupContent(141, "\n                    ");
							__builder.OpenElement(142, "div");
							__builder.AddMarkupContent(143, "<dt>Share of team threat</dt>");
							__builder.OpenElement(144, "dd");
							__builder.AddContent(145, Share(player.ThreatFromMainSchemes + player.ThreatFromSideSchemes, TeamThreat));
							__builder.CloseElement();
							__builder.CloseElement();
						}
						__builder.CloseElement();
						if (player.MostPlayedCards.Count > 0)
						{
							__builder.AddMarkupContent(146, "<div class=\"page__eyebrow over__statsub\">Most played</div>\n                  ");
							__builder.OpenElement(147, "ul");
							__builder.AddAttribute(148, "class", "over__played");
							foreach (MostUsedCardDto mostPlayedCard in player.MostPlayedCards)
							{
								__builder.OpenElement(149, "li");
								__builder.AddAttribute(150, "class", "t-small");
								__builder.OpenElement(151, "span");
								__builder.AddContent(152, mostPlayedCard.CardName);
								__builder.CloseElement();
								__builder.OpenElement(153, "span");
								__builder.AddAttribute(154, "class", "t-num");
								__builder.AddMarkupContent(155, "×");
								__builder.AddContent(156, mostPlayedCard.Count);
								__builder.CloseElement();
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.AddMarkupContent(157, "<p class=\"t-tiny t-ink-3 over__statnote\">\n          Credited to the player whose card did it. Damage prevented is enemy attack damage\n          aimed at your hero or allies that never landed: DEF, tough and prevention effects.\n        </p>");
				__builder.CloseElement();
			}
			else
			{
				if (!IsVictory)
				{
					VillainLedgerDto ledger = Ledger;
					if (ledger != null)
					{
						List<VillainLedgerEntryDto> entries = ledger.Entries;
						if (entries != null && entries.Count > 0)
						{
							__builder.OpenElement(158, "section");
							__builder.AddAttribute(159, "class", "over__ledger");
							__builder.AddMarkupContent(160, "<div class=\"page__eyebrow\">How it ended</div>\n        ");
							__builder.OpenComponent<VillainLedger>(161);
							__builder.AddComponentParameter(162, "Ledger", RuntimeHelpers.TypeCheck(Ledger));
							__builder.CloseComponent();
							__builder.CloseElement();
						}
					}
				}
				__builder.OpenElement(163, "dl");
				__builder.AddAttribute(164, "class", "tally over__tally");
				__builder.OpenElement(165, "div");
				__builder.AddMarkupContent(166, "<dt>Turns</dt>\n        ");
				__builder.OpenElement(167, "dd");
				__builder.AddAttribute(168, "class", "t-num");
				__builder.AddContent(169, Turns);
				PostGameContextDto? postGameContextDto = context;
				if (postGameContextDto != null && postGameContextDto.IsNewPersonalBest && IsVictory)
				{
					__builder.AddMarkupContent(170, "<span class=\"over__pb t-label\">best</span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
				if (MaxHeroHealth > 0 && MaxHeroHealth != int.MaxValue)
				{
					__builder.OpenElement(171, "div");
					__builder.AddMarkupContent(172, "<dt>Hero HP left</dt>");
					__builder.OpenElement(173, "dd");
					__builder.AddAttribute(174, "class", "t-num");
					__builder.AddContent(175, HeroHealthRemaining);
					__builder.OpenElement(176, "span");
					__builder.AddAttribute(177, "class", "t-num__of");
					__builder.AddContent(178, "/");
					__builder.AddContent(179, MaxHeroHealth);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(180, "div");
				__builder.AddMarkupContent(181, "<dt>Villain HP left</dt>");
				__builder.OpenElement(182, "dd");
				__builder.AddAttribute(183, "class", "t-num");
				__builder.AddContent(184, VillainHealthPercent);
				__builder.AddMarkupContent(185, "<span class=\"t-num__of\">%</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				if (context == null)
				{
					if (loadingContext)
					{
						__builder.AddMarkupContent(186, "<p class=\"t-small t-ink-3\">Loading your progress…</p>");
					}
				}
				else
				{
					__builder.OpenElement(187, "div");
					__builder.AddAttribute(188, "class", "over__pills");
					if (context.IsFirstWinVsVillain && IsVictory)
					{
						__builder.OpenElement(189, "span");
						__builder.AddAttribute(190, "class", "pill");
						__builder.AddContent(191, "First win against ");
						__builder.OpenElement(192, "b");
						__builder.AddContent(193, VillainName);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					if (context.IsNewPersonalBest && IsVictory && context.PriorBestTurns.HasValue)
					{
						__builder.OpenElement(194, "span");
						__builder.AddAttribute(195, "class", "pill");
						__builder.AddContent(196, "New best: ");
						__builder.OpenElement(197, "b");
						__builder.AddContent(198, context.PriorBestTurns);
						__builder.AddMarkupContent(199, " → ");
						__builder.AddContent(200, Turns);
						__builder.CloseElement();
						__builder.AddContent(201, " turns");
						__builder.CloseElement();
					}
					if (context.HeroWinCount > 0)
					{
						__builder.OpenElement(202, "span");
						__builder.AddAttribute(203, "class", "pill");
						__builder.OpenElement(204, "b");
						__builder.AddContent(205, OrdinalSuffix(context.HeroWinCount));
						__builder.CloseElement();
						__builder.AddContent(206, " win with ");
						__builder.AddContent(207, string.IsNullOrEmpty(context.HeroName) ? HeroName : context.HeroName);
						__builder.CloseElement();
					}
					if (context.CurrentWinStreak > 1)
					{
						__builder.OpenElement(208, "span");
						__builder.AddAttribute(209, "class", "pill");
						__builder.OpenElement(210, "b");
						__builder.AddContent(211, context.CurrentWinStreak);
						__builder.CloseElement();
						__builder.AddContent(212, "-game win streak");
						__builder.CloseElement();
					}
					if (context.WinsThisWeek > 0)
					{
						__builder.OpenElement(213, "span");
						__builder.AddAttribute(214, "class", "pill");
						__builder.OpenElement(215, "b");
						__builder.AddContent(216, context.WinsThisWeek);
						__builder.CloseElement();
						__builder.AddContent(217, " win");
						__builder.AddContent(218, (context.WinsThisWeek == 1) ? "" : "s");
						__builder.AddContent(219, " this week");
						__builder.CloseElement();
					}
					if (context.LeagueRun != null)
					{
						__builder.OpenElement(220, "span");
						__builder.AddAttribute(221, "class", "pill");
						__builder.AddMarkupContent(222, "\n            League R");
						__builder.AddContent(223, context.LeagueRun.RoundNumber);
						__builder.AddContent(224, ": run ");
						__builder.AddContent(225, context.LeagueRun.RunsSubmitted);
						__builder.AddMarkupContent(226, "/3\n");
						if (context.LeagueRun.CurrentRoundRank.HasValue)
						{
							__builder.AddMarkupContent(227, " · rank #");
							__builder.AddContent(228, context.LeagueRun.CurrentRoundRank);
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				NameplateGameResultDto nameplates = Nameplates;
				if (nameplates != null)
				{
					List<NameplateTitleDto> earned = nameplates.Earned;
					if (earned != null && earned.Count > 0)
					{
						__builder.OpenElement(229, "section");
						__builder.AddAttribute(230, "class", "over__wall");
						__builder.OpenElement(231, "div");
						__builder.AddAttribute(232, "class", "page__eyebrow");
						__builder.AddContent(233, "New ");
						__builder.AddContent(234, (NewTitles.Count == 1) ? "title" : "titles");
						__builder.CloseElement();
						__builder.AddMarkupContent(235, "\n        ");
						__builder.OpenElement(236, "ul");
						__builder.AddAttribute(237, "class", "over__hints");
						foreach (NameplateTitleDto newTitle in NewTitles)
						{
							__builder.OpenElement(238, "li");
							__builder.AddAttribute(239, "class", "t-small");
							__builder.OpenElement(240, "span");
							__builder.AddAttribute(241, "class", "np-title np-tier--" + NameplateTiers.Css(newTitle.Tier));
							__builder.AddContent(242, newTitle.Title);
							__builder.CloseElement();
							__builder.AddMarkupContent(243, "\n              ");
							__builder.OpenElement(244, "span");
							__builder.AddAttribute(245, "class", "t-ink-3");
							__builder.AddMarkupContent(246, " · ");
							__builder.AddContent(247, NameplateTiers.Name(newTitle.Tier));
							__builder.AddContent(248, " ");
							__builder.AddContent(249, NameplateTiers.Against(newTitle.Kind, newTitle.Source));
							__builder.CloseElement();
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.AddMarkupContent(250, "\n        ");
						__builder.AddMarkupContent(251, "<a class=\"t-small\" href=\"/nameplates\">Choose the title you wear</a>");
						__builder.CloseElement();
					}
				}
				if (AltArt != null && (AltArt.Unlocked.Count > 0 || AltArt.Hints.Count > 0))
				{
					__builder.OpenElement(252, "section");
					__builder.AddAttribute(253, "class", "over__wall");
					if (AltArt.Unlocked.Count > 0)
					{
						__builder.AddMarkupContent(254, "<div class=\"page__eyebrow\">New on your wall</div>\n          ");
						__builder.OpenElement(255, "div");
						__builder.AddAttribute(256, "class", "over__wallgrid");
						foreach (AltArtSquareDto item in AltArt.Unlocked)
						{
							__builder.OpenElement(257, "a");
							__builder.AddAttribute(258, "class", "over__walltile");
							__builder.AddAttribute(259, "href", "/wall");
							__builder.AddAttribute(260, "title", item.Condition);
							if (!string.IsNullOrEmpty(item.AltArtUrl ?? item.BaseArtUrl))
							{
								__builder.OpenElement(261, "img");
								__builder.AddAttribute(262, "src", item.AltArtUrl ?? item.BaseArtUrl);
								__builder.AddAttribute(263, "alt");
								__builder.CloseElement();
							}
							__builder.OpenElement(264, "span");
							__builder.AddAttribute(265, "class", "over__wallname");
							__builder.AddContent(266, item.Name);
							__builder.CloseElement();
							__builder.AddMarkupContent(267, "\n                ");
							__builder.AddMarkupContent(268, "<span class=\"t-tiny t-ink-3\">Alternate art, switched on</span>");
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					List<AltArtHintDto> list = AltArt.Hints.Where((AltArtHintDto h) => !h.AlreadyUnlocked).Take(2).ToList();
					if (list.Count > 0)
					{
						__builder.AddMarkupContent(269, "<div class=\"page__eyebrow\">Nearest squares</div>\n          ");
						__builder.OpenElement(270, "ul");
						__builder.AddAttribute(271, "class", "over__hints");
						foreach (AltArtHintDto item2 in list)
						{
							__builder.OpenElement(272, "li");
							__builder.AddAttribute(273, "class", "t-small");
							__builder.OpenElement(274, "a");
							__builder.AddAttribute(275, "href", "/wall");
							__builder.AddContent(276, item2.Text);
							__builder.CloseElement();
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				EndeavorGameRewardsDto endeavorGameRewardsDto = endeavorRewards;
				if (endeavorGameRewardsDto != null && endeavorGameRewardsDto.Applied)
				{
					__builder.OpenElement(277, "section");
					__builder.AddAttribute(278, "class", "over__wall");
					if (endeavorGameRewardsDto.Cards.Count > 0)
					{
						__builder.OpenElement(279, "div");
						__builder.AddAttribute(280, "class", "page__eyebrow");
						__builder.AddContent(281, (endeavorGameRewardsDto.Cards.Count == 1) ? "New card" : "New cards");
						__builder.AddContent(282, " for your Endeavor library");
						__builder.CloseElement();
						__builder.AddMarkupContent(283, "\n          ");
						__builder.OpenElement(284, "div");
						__builder.AddAttribute(285, "class", "over__wallgrid");
						foreach (EndeavorCardDto card in endeavorGameRewardsDto.Cards)
						{
							__builder.OpenElement(286, "a");
							__builder.AddAttribute(287, "class", "over__walltile");
							__builder.AddAttribute(288, "href", "/endeavor");
							__builder.AddAttribute(289, "title", card.Aspect);
							if (!string.IsNullOrEmpty(card.ImageUrl))
							{
								__builder.OpenElement(290, "img");
								__builder.AddAttribute(291, "src", card.ImageUrl);
								__builder.AddAttribute(292, "alt");
								__builder.AddAttribute(293, "loading", "lazy");
								__builder.CloseElement();
							}
							__builder.OpenElement(294, "span");
							__builder.AddAttribute(295, "class", "over__wallname");
							__builder.AddContent(296, card.Name);
							__builder.CloseElement();
							__builder.AddMarkupContent(297, "\n                ");
							__builder.OpenElement(298, "span");
							__builder.AddAttribute(299, "class", "t-tiny t-ink-3");
							__builder.AddContent(300, card.Aspect);
							__builder.CloseElement();
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					if (endeavorGameRewardsDto.Milestones.Count > 0 || endeavorGameRewardsDto.PoolsOpened.Count > 0 || endeavorGameRewardsDto.PendingRecruitments > 0)
					{
						__builder.OpenElement(301, "ul");
						__builder.AddAttribute(302, "class", "over__hints");
						foreach (string milestone in endeavorGameRewardsDto.Milestones)
						{
							__builder.OpenElement(303, "li");
							__builder.AddAttribute(304, "class", "t-small");
							__builder.AddContent(305, "Milestone reached: ");
							__builder.OpenElement(306, "b");
							__builder.AddContent(307, milestone);
							__builder.CloseElement();
							__builder.CloseElement();
						}
						foreach (string item3 in endeavorGameRewardsDto.PoolsOpened)
						{
							__builder.OpenElement(308, "li");
							__builder.AddAttribute(309, "class", "t-small");
							__builder.AddContent(310, "Card pool opened: ");
							__builder.OpenElement(311, "b");
							__builder.AddContent(312, item3);
							__builder.CloseElement();
							__builder.CloseElement();
						}
						if (endeavorGameRewardsDto.PendingRecruitments > 0)
						{
							__builder.AddMarkupContent(313, "<li class=\"t-small\">A recruitment is waiting for you in Endeavor.</li>");
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if ((object)recommendedAction != null)
				{
					__builder.OpenElement(314, "button");
					__builder.AddAttribute(315, "type", "button");
					__builder.AddAttribute(316, "class", "over__next");
					__builder.AddAttribute(317, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, recommendedAction.Action));
					__builder.OpenElement(318, "span");
					__builder.AddMarkupContent(319, "<span class=\"page__eyebrow\">Next up</span>\n          ");
					__builder.OpenElement(320, "span");
					__builder.AddAttribute(321, "class", "over__nextname");
					__builder.AddContent(322, recommendedAction.Title);
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(recommendedAction.Subtitle))
					{
						__builder.OpenElement(323, "span");
						__builder.AddAttribute(324, "class", "t-small t-ink-3");
						__builder.AddContent(325, recommendedAction.Subtitle);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(326, "\n        ");
					__builder.OpenComponent<Glyph>(327);
					__builder.AddComponentParameter(328, "Name", "chevron-right");
					__builder.AddComponentParameter(329, "Size", RuntimeHelpers.TypeCheck(18));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
			}
			__builder.OpenComponent<OpenTableNotice>(330);
			__builder.AddComponentParameter(331, "Placement", "result");
			__builder.CloseComponent();
			__builder.AddMarkupContent(332, "\n\n    ");
			__builder.OpenElement(333, "div");
			__builder.AddAttribute(334, "class", "over__acts");
			if (canPlayAgain)
			{
				__builder.OpenComponent<Button>(335);
				__builder.AddComponentParameter(336, "Weight", "primary");
				__builder.AddComponentParameter(337, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)PlayAgain)));
				__builder.AddComponentParameter(338, "Disabled", RuntimeHelpers.TypeCheck(startingReplay));
				__builder.AddAttribute(339, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					RenderTreeBuilder renderTreeBuilder2 = renderTreeBuilder3;
					string textContent2 = (startingReplay ? "Starting…" : (IsTableReplay ? "Host a new table" : "Play again"));
					renderTreeBuilder2.AddContent(340, textContent2);
				}));
				__builder.CloseComponent();
			}
			if (canPlayAgain && replaySetup != null)
			{
				__builder.OpenComponent<Button>(341);
				__builder.AddComponentParameter(342, "Weight", "quiet");
				__builder.AddComponentParameter(343, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					showDeckSwap = !showDeckSwap;
				})));
				__builder.AddComponentParameter(344, "Disabled", RuntimeHelpers.TypeCheck(startingReplay));
				__builder.AddAttribute(345, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(346, "Try another deck");
				}));
				__builder.CloseComponent();
			}
			__builder.OpenComponent<Button>(347);
			__builder.AddComponentParameter(348, "Weight", "quiet");
			__builder.AddComponentParameter(349, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ShareResult)));
			__builder.AddAttribute(350, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(351, "Share");
			}));
			__builder.CloseComponent();
			if (canShareChallenge)
			{
				__builder.OpenComponent<Button>(352);
				__builder.AddComponentParameter(353, "Weight", "quiet");
				__builder.AddComponentParameter(354, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ShareAsChallenge)));
				__builder.AddComponentParameter(355, "Disabled", RuntimeHelpers.TypeCheck(sharingChallenge));
				__builder.AddAttribute(356, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(357, sharingChallenge ? "Making a link…" : "Share as a challenge");
				}));
				__builder.CloseComponent();
			}
			__builder.OpenComponent<Button>(358);
			__builder.AddComponentParameter(359, "Weight", "quiet");
			__builder.AddComponentParameter(360, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ExportGameLog)));
			__builder.AddComponentParameter(361, "Disabled", RuntimeHelpers.TypeCheck(exportingLog));
			__builder.AddAttribute(362, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(363, exportingLog ? "Exporting…" : "Export log");
			}));
			__builder.CloseComponent();
			if (OnPeekBoard.HasDelegate)
			{
				__builder.OpenComponent<Button>(364);
				__builder.AddComponentParameter(365, "Weight", "quiet");
				__builder.AddComponentParameter(366, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnPeekBoard)));
				__builder.AddAttribute(367, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(368, "Look at the board");
				}));
				__builder.CloseComponent();
			}
			if (IsEndeavorGame)
			{
				__builder.OpenComponent<Button>(369);
				__builder.AddComponentParameter(370, "Weight", "quiet");
				__builder.AddComponentParameter(371, "Href", "/endeavor");
				__builder.AddAttribute(372, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(373, "Endeavor");
				}));
				__builder.CloseComponent();
			}
			__builder.OpenComponent<Button>(374);
			__builder.AddComponentParameter(375, "Weight", "quiet");
			__builder.AddComponentParameter(376, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)GoHome)));
			__builder.AddAttribute(377, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(378, "Home");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
			if (showDeckSwap)
			{
				__builder.AddContent(379, DeckSwapPanel);
			}
			if (showDonationCard)
			{
				__builder.OpenElement(380, "div");
				__builder.AddAttribute(381, "class", "over__support t-body t-ink-2");
				__builder.OpenElement(382, "span");
				__builder.AddContent(383, donationHeading);
				__builder.AddContent(384, "");
				__builder.CloseElement();
				__builder.AddMarkupContent(385, "\n        ");
				__builder.OpenElement(386, "a");
				__builder.AddAttribute(387, "class", "btn btn--sm");
				__builder.AddAttribute(388, "href", "#");
				__builder.AddAttribute(389, "target", "_blank");
				__builder.AddAttribute(390, "rel", "noopener");
				__builder.AddAttribute(391, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)OnDonationClick));
				__builder.AddContent(392, "Support development");
				__builder.CloseElement();
				__builder.AddMarkupContent(393, "\n        ");
				__builder.OpenElement(394, "button");
				__builder.AddAttribute(395, "type", "button");
				__builder.AddAttribute(396, "class", "over__dismiss");
				__builder.AddAttribute(397, "title", "Dismiss for 30 days");
				__builder.AddAttribute(398, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)DismissDonationCardExplicitly));
				__builder.AddContent(399, "Not now");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			return;
		}
		__builder.OpenElement(400, "div");
		__builder.AddAttribute(401, "class", "pgr-overlay");
		__builder.OpenElement(402, "div");
		__builder.AddAttribute(403, "class", "pgr-modal " + (IsVictory ? "victory" : "defeat"));
		__builder.OpenElement(404, "div");
		__builder.AddAttribute(405, "class", "pgr-result");
		__builder.OpenElement(406, "div");
		__builder.AddAttribute(407, "class", "pgr-eyebrow");
		__builder.AddContent(408, IsVictory ? "VICTORY" : "DEFEATED");
		__builder.CloseElement();
		__builder.AddMarkupContent(409, "\n            ");
		__builder.OpenElement(410, "h1");
		__builder.AddContent(411, IsVictory ? "You did it." : "Not this time.");
		__builder.CloseElement();
		__builder.AddMarkupContent(412, "\n            ");
		__builder.OpenElement(413, "p");
		__builder.AddAttribute(414, "class", "pgr-subtitle");
		__builder.AddContent(415, HeroName);
		__builder.AddContent(416, " vs ");
		__builder.AddContent(417, VillainName);
		if (!string.IsNullOrEmpty(EffectiveDifficulty))
		{
			__builder.OpenElement(418, "span");
			__builder.AddAttribute(419, "class", "pgr-diff");
			__builder.AddMarkupContent(420, "· ");
			__builder.AddContent(421, EffectiveDifficulty);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		string setsLine2 = SetsLine;
		if (setsLine2 != null && setsLine2.Length > 0)
		{
			__builder.OpenElement(422, "p");
			__builder.AddAttribute(423, "class", "pgr-sets");
			__builder.AddContent(424, setsLine2);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(425, "\n\n        ");
		__builder.OpenElement(426, "div");
		__builder.AddAttribute(427, "class", "pgr-stats");
		__builder.OpenElement(428, "div");
		PostGameContextDto? postGameContextDto2 = context;
		__builder.AddAttribute(429, "class", "pgr-stat " + ((postGameContextDto2 != null && postGameContextDto2.IsNewPersonalBest && IsVictory) ? "highlight" : ""));
		__builder.OpenElement(430, "span");
		__builder.AddAttribute(431, "class", "v");
		__builder.AddContent(432, Turns);
		__builder.CloseElement();
		__builder.AddMarkupContent(433, "\n                ");
		__builder.OpenElement(434, "span");
		__builder.AddAttribute(435, "class", "l");
		__builder.AddMarkupContent(436, "\n                    turns\n");
		PostGameContextDto? postGameContextDto3 = context;
		if (postGameContextDto3 != null && postGameContextDto3.IsNewPersonalBest && IsVictory)
		{
			__builder.AddMarkupContent(437, "<span class=\"pgr-stat-badge\">PB!</span>");
		}
		__builder.CloseElement();
		__builder.CloseElement();
		if (IsVictory)
		{
			__builder.OpenElement(438, "div");
			__builder.AddAttribute(439, "class", "pgr-stat");
			__builder.OpenElement(440, "span");
			__builder.AddAttribute(441, "class", "v");
			if (MaxHeroHealth == int.MaxValue)
			{
				__builder.AddContent(442, "∞");
			}
			else
			{
				__builder.AddContent(443, HeroHealthRemaining);
				__builder.OpenElement(444, "span");
				__builder.AddAttribute(445, "class", "l-small");
				__builder.AddContent(446, "/");
				__builder.AddContent(447, MaxHeroHealth);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(448, "\n                    ");
			__builder.AddMarkupContent(449, "<span class=\"l\">HP left</span>");
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(450, "div");
			__builder.AddAttribute(451, "class", "pgr-stat");
			__builder.OpenElement(452, "span");
			__builder.AddAttribute(453, "class", "v");
			__builder.AddContent(454, VillainHealthPercent);
			__builder.AddContent(455, "%");
			__builder.CloseElement();
			__builder.AddMarkupContent(456, "\n                    ");
			__builder.AddMarkupContent(457, "<span class=\"l\">villain HP left</span>");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (loadingContext)
		{
			__builder.AddMarkupContent(458, "<div class=\"pgr-context loading\">Loading your progress…</div>");
		}
		else
		{
			__builder.OpenElement(459, "div");
			__builder.AddAttribute(460, "class", "pgr-context");
			PostGameContextDto? postGameContextDto4 = context;
			if (postGameContextDto4 != null && postGameContextDto4.IsFirstWinVsVillain && IsVictory)
			{
				__builder.OpenElement(461, "div");
				__builder.AddAttribute(462, "class", "pgr-context-pill firstwin");
				__builder.AddMarkupContent(463, "<span class=\"pcp-icon\">&#127775;</span>\n                        ");
				__builder.OpenElement(464, "span");
				__builder.AddContent(465, "First win vs ");
				__builder.OpenElement(466, "strong");
				__builder.AddContent(467, VillainName);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			PostGameContextDto? postGameContextDto5 = context;
			if (postGameContextDto5 != null && postGameContextDto5.IsNewPersonalBest)
			{
				PostGameContextDto? postGameContextDto6 = context;
				if (postGameContextDto6 != null && postGameContextDto6.PriorBestTurns.HasValue && IsVictory)
				{
					__builder.OpenElement(468, "div");
					__builder.AddAttribute(469, "class", "pgr-context-pill pb");
					__builder.AddMarkupContent(470, "<span class=\"pcp-icon\">&#9889;</span>\n                        ");
					__builder.OpenElement(471, "span");
					__builder.AddContent(472, "New PB: ");
					__builder.OpenElement(473, "strong");
					__builder.AddContent(474, context.PriorBestTurns);
					__builder.AddMarkupContent(475, " → ");
					__builder.AddContent(476, Turns);
					__builder.CloseElement();
					__builder.AddContent(477, " turns");
					__builder.CloseElement();
					__builder.CloseElement();
				}
			}
			PostGameContextDto? postGameContextDto7 = context;
			if (postGameContextDto7 != null && postGameContextDto7.HeroWinCount >= 5 && IsVictory)
			{
				__builder.OpenElement(478, "div");
				__builder.AddAttribute(479, "class", "pgr-context-pill hero");
				__builder.AddMarkupContent(480, "<span class=\"pcp-icon\">&#127968;</span>\n                        ");
				__builder.OpenElement(481, "span");
				__builder.OpenElement(482, "strong");
				__builder.AddContent(483, OrdinalSuffix(context.HeroWinCount));
				__builder.CloseElement();
				__builder.AddContent(484, " win with ");
				__builder.AddContent(485, string.IsNullOrEmpty(context.HeroName) ? HeroName : context.HeroName);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			PostGameContextDto? postGameContextDto8 = context;
			if (postGameContextDto8 != null && postGameContextDto8.CurrentWinStreak >= 3 && IsVictory)
			{
				__builder.OpenElement(486, "div");
				__builder.AddAttribute(487, "class", "pgr-context-pill streak");
				__builder.AddMarkupContent(488, "<span class=\"pcp-icon\">&#128293;</span>\n                        ");
				__builder.OpenElement(489, "span");
				__builder.OpenElement(490, "strong");
				__builder.AddContent(491, context.CurrentWinStreak);
				__builder.CloseElement();
				__builder.AddContent(492, "-game win streak");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			PostGameContextDto? postGameContextDto9 = context;
			if (postGameContextDto9 != null && postGameContextDto9.WinsThisWeek > 0)
			{
				__builder.OpenElement(493, "div");
				__builder.AddAttribute(494, "class", "pgr-context-pill wins");
				__builder.AddMarkupContent(495, "<span class=\"pcp-icon\">&#127942;</span>\n                        ");
				__builder.OpenElement(496, "span");
				__builder.OpenElement(497, "strong");
				__builder.AddContent(498, context.WinsThisWeek);
				__builder.CloseElement();
				__builder.AddContent(499, " win");
				__builder.AddContent(500, (context.WinsThisWeek == 1) ? "" : "s");
				__builder.AddContent(501, " this week");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (context?.LeagueRun != null)
			{
				__builder.OpenElement(502, "div");
				__builder.AddAttribute(503, "class", "pgr-context-pill league");
				__builder.AddMarkupContent(504, "<span class=\"pcp-icon\">&#128737;</span>\n                        ");
				__builder.OpenElement(505, "span");
				__builder.AddMarkupContent(506, "\n                            League R");
				__builder.AddContent(507, context.LeagueRun.RoundNumber);
				__builder.AddContent(508, ": run ");
				__builder.AddContent(509, context.LeagueRun.RunsSubmitted);
				__builder.AddMarkupContent(510, "/3\n");
				if (context.LeagueRun.CurrentRoundRank.HasValue)
				{
					__builder.OpenElement(511, "span");
					__builder.AddMarkupContent(512, " · rank #");
					__builder.AddContent(513, context.LeagueRun.CurrentRoundRank);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (recommendedAction != null)
			{
				__builder.OpenElement(514, "div");
				__builder.AddAttribute(515, "class", "pgr-next");
				__builder.AddMarkupContent(516, "<div class=\"pgr-next-eyebrow\">Next up</div>\n                    ");
				__builder.OpenElement(517, "button");
				__builder.AddAttribute(518, "class", "pgr-next-btn");
				__builder.AddAttribute(519, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, recommendedAction.Action));
				__builder.OpenElement(520, "div");
				__builder.AddAttribute(521, "class", "pgr-next-text");
				__builder.OpenElement(522, "strong");
				__builder.AddContent(523, recommendedAction.Title);
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(recommendedAction.Subtitle))
				{
					__builder.OpenElement(524, "span");
					__builder.AddAttribute(525, "class", "pgr-next-sub");
					__builder.AddContent(526, recommendedAction.Subtitle);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(527, "\n                        ");
				__builder.AddMarkupContent(528, "<span class=\"pgr-next-arrow\">→</span>");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (showDonationCard)
			{
				__builder.OpenElement(529, "div");
				__builder.AddAttribute(530, "class", "pgr-donate");
				__builder.OpenElement(531, "button");
				__builder.AddAttribute(532, "class", "pgr-donate-close");
				__builder.AddAttribute(533, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)DismissDonationCardExplicitly));
				__builder.AddAttribute(534, "title", "Dismiss for 30 days");
				__builder.AddMarkupContent(535, "×");
				__builder.CloseElement();
				__builder.AddMarkupContent(536, "\n                    ");
				__builder.AddMarkupContent(537, "<span class=\"pgr-donate-icon\">&#9749;</span>\n                    ");
				__builder.OpenElement(538, "div");
				__builder.AddAttribute(539, "class", "pgr-donate-text");
				__builder.OpenElement(540, "strong");
				__builder.AddContent(541, donationHeading);
				__builder.CloseElement();
				__builder.AddMarkupContent(542, "\n                        ");
				__builder.AddMarkupContent(543, "<p>If this app has become part of your Marvel Champions routine, support continued development.</p>");
				__builder.CloseElement();
				__builder.AddMarkupContent(544, "\n                    ");
				__builder.OpenElement(545, "a");
				__builder.AddAttribute(546, "class", "pgr-donate-btn");
				__builder.AddAttribute(547, "href", "#");
				__builder.AddAttribute(548, "target", "_blank");
				__builder.AddAttribute(549, "rel", "noopener");
				__builder.AddAttribute(550, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)OnDonationClick));
				__builder.AddMarkupContent(551, "\n                        Buy a coffee\n                    ");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (canPlayAgain)
			{
				__builder.OpenElement(552, "button");
				__builder.AddAttribute(553, "class", "pgr-play-again");
				__builder.AddAttribute(554, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PlayAgain));
				__builder.AddAttribute(555, "disabled", startingReplay);
				__builder.AddMarkupContent(556, "<span class=\"ppa-icon\">&#8634;</span>\n                    ");
				__builder.OpenElement(557, "span");
				RenderTreeBuilder renderTreeBuilder = __builder;
				string textContent;
				if (startingReplay)
				{
					textContent = "Starting…";
				}
				else if (IsTableReplay)
				{
					textContent = "Host a new table";
				}
				else
				{
					textContent = (IsVictory ? "Play Again" : "Try Again");
				}
				renderTreeBuilder.AddContent(558, textContent);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (canPlayAgain && replaySetup != null)
			{
				__builder.OpenElement(559, "button");
				__builder.AddAttribute(560, "class", "pgr-btn-secondary");
				__builder.AddAttribute(561, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					showDeckSwap = !showDeckSwap;
				}));
				__builder.AddAttribute(562, "disabled", startingReplay);
				__builder.AddContent(563, "Try another deck");
				__builder.CloseElement();
				if (showDeckSwap)
				{
					__builder.AddContent(564, DeckSwapPanel);
				}
			}
			__builder.OpenElement(565, "div");
			__builder.AddAttribute(566, "class", "pgr-actions");
			__builder.OpenElement(567, "button");
			__builder.AddAttribute(568, "class", "pgr-btn-secondary");
			__builder.AddAttribute(569, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ShareResult));
			__builder.AddMarkupContent(570, "<span class=\"pbs-icon\">&#128279;</span> Share\n                ");
			__builder.CloseElement();
			if (canShareChallenge)
			{
				__builder.OpenElement(571, "button");
				__builder.AddAttribute(572, "class", "pgr-btn-secondary");
				__builder.AddAttribute(573, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ShareAsChallenge));
				__builder.AddAttribute(574, "disabled", sharingChallenge);
				__builder.AddMarkupContent(575, "<span class=\"pbs-icon\">&#127942;</span> ");
				__builder.AddContent(576, sharingChallenge ? "Making a link…" : "Share as a challenge");
				__builder.CloseElement();
			}
			__builder.OpenElement(577, "button");
			__builder.AddAttribute(578, "class", "pgr-btn-secondary");
			__builder.AddAttribute(579, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ExportGameLog));
			__builder.AddAttribute(580, "disabled", exportingLog);
			__builder.AddMarkupContent(581, "<span class=\"pbs-icon\">&#128196;</span> ");
			__builder.AddContent(582, exportingLog ? "Exporting…" : "Export log");
			__builder.CloseElement();
			if (HasDetailedStats)
			{
				__builder.OpenElement(583, "button");
				__builder.AddAttribute(584, "class", "pgr-btn-secondary");
				__builder.AddAttribute(585, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ViewDetailedStats));
				__builder.AddContent(586, "Detailed stats");
				__builder.CloseElement();
			}
			if (IsEndeavorGame)
			{
				__builder.OpenElement(587, "button");
				__builder.AddAttribute(588, "class", "pgr-btn-secondary");
				__builder.AddAttribute(589, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Navigation.NavigateTo("/endeavor");
				}));
				__builder.AddContent(590, "Endeavor");
				__builder.CloseElement();
			}
			__builder.OpenElement(591, "button");
			__builder.AddAttribute(592, "class", "pgr-btn-secondary");
			__builder.AddAttribute(593, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)GoHome));
			__builder.AddContent(594, "Home");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(595, "<style>\n    .pgr-overlay { position: fixed; top: 0; right: 0; bottom: 0; left: 0; background: rgba(0,0,0,0.85); backdrop-filter: blur(10px); display: flex; align-items: center; justify-content: center; z-index: 10000; padding: 1rem; font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', sans-serif; }\n    .pgr-modal { background: #1c1c1e; border: 1px solid rgba(255,255,255,0.08); border-radius: 20px; padding: 2rem; max-width: 540px; width: 100%; max-height: 92vh; overflow-y: auto; color: #fff; box-shadow: 0 25px 80px rgba(0,0,0,0.6); }\n    .pgr-modal.victory { border-color: rgba(52, 211, 153, 0.35); }\n    .pgr-modal.defeat { border-color: rgba(248, 113, 113, 0.35); }\n\n    .pgr-result { text-align: center; margin-bottom: 1.5rem; }\n    .pgr-sets { margin: 0.35rem 0 0; font-size: 0.8rem; color: #86868b; }\n    .pgr-eyebrow { font-size: 0.75rem; font-weight: 800; letter-spacing: 0.18em; margin-bottom: 0.5rem; }\n    .pgr-modal.victory .pgr-eyebrow { color: #34d399; }\n    .pgr-modal.defeat .pgr-eyebrow { color: var(--color-danger); }\n    .pgr-result h1 { font-size: 2.25rem; font-weight: 700; margin: 0 0 0.4rem; letter-spacing: -0.02em; }\n    .pgr-subtitle { font-size: 1rem; color: #a1a1a6; margin: 0; }\n    .pgr-diff { color: #ffd60a; font-weight: 600; }\n\n    .pgr-stats { display: flex; justify-content: center; gap: 2.5rem; margin-bottom: 1.5rem; padding: 1rem 0; border-top: 1px solid rgba(255,255,255,0.06); border-bottom: 1px solid rgba(255,255,255,0.06); }\n    .pgr-stat { display: flex; flex-direction: column; align-items: center; gap: 0.2rem; }\n    .pgr-stat .v { font-size: 1.75rem; font-weight: 700; color: #fff; line-height: 1; }\n    .pgr-stat .l-small { font-size: 0.85rem; color: #86868b; font-weight: 500; }\n    .pgr-stat .l { font-size: 0.7rem; font-weight: 600; color: #86868b; text-transform: uppercase; letter-spacing: 0.08em; margin-top: 0.3rem; }\n\n    .pgr-context { display: flex; flex-wrap: wrap; gap: 0.5rem; justify-content: center; margin-bottom: 1.25rem; min-height: 1.75rem; }\n    .pgr-context.loading { color: #86868b; font-size: 0.85rem; padding: 0.5rem 0; }\n    .pgr-context-pill { display: inline-flex; align-items: center; gap: 0.45rem; padding: 0.4rem 0.85rem; background: rgba(255,255,255,0.06); border: 1px solid rgba(255,255,255,0.1); border-radius: 100px; font-size: 0.85rem; color: #f5f5f7; }\n    .pgr-context-pill.wins { background: rgba(52,211,153,0.12); border-color: rgba(52,211,153,0.4); }\n    .pgr-context-pill.league { background: rgba(251,191,36,0.12); border-color: rgba(251,191,36,0.4); }\n    .pgr-context-pill.firstwin { background: rgba(167,139,250,0.16); border-color: rgba(167,139,250,0.5); color: #ddd6fe; }\n    .pgr-context-pill.pb { background: rgba(96,165,250,0.16); border-color: rgba(96,165,250,0.55); color: #dbeafe; }\n    .pgr-context-pill.hero { background: rgba(248,113,113,0.10); border-color: rgba(248,113,113,0.4); }\n    .pgr-context-pill.streak { background: rgba(251,146,60,0.14); border-color: rgba(251,146,60,0.5); }\n    .pgr-stat.highlight { background: linear-gradient(180deg, rgba(96,165,250,0.16), rgba(96,165,250,0.04)); border-radius: 12px; padding: 0.5rem 1rem; margin: -0.5rem 0; }\n    .pgr-stat-badge { display: inline-block; margin-left: 0.35rem; padding: 0.1rem 0.4rem; background: #60a5fa; color: #0c2d5a; border-radius: 6px; font-size: 0.6rem; font-weight: 800; letter-spacing: 0.05em; vertical-align: 1px; }\n    .pgr-context-pill strong { color: #fff; }\n    .pcp-icon { font-size: 0.95rem; }\n\n    .pgr-next { margin-bottom: 1.25rem; }\n    .pgr-next-eyebrow { font-size: 0.65rem; font-weight: 700; letter-spacing: 0.15em; color: #86868b; text-transform: uppercase; margin-bottom: 0.4rem; padding-left: 0.25rem; }\n    .pgr-next-btn { width: 100%; display: flex; align-items: center; justify-content: space-between; gap: 1rem; padding: 1rem 1.25rem; background: linear-gradient(180deg, rgba(96,165,250,0.18), rgba(96,165,250,0.08)); border: 1px solid rgba(96,165,250,0.4); border-radius: 14px; color: #fff; cursor: pointer; transition: background 0.2s, border-color 0.2s; text-align: left; }\n    .pgr-next-btn:hover { background: linear-gradient(180deg, rgba(96,165,250,0.26), rgba(96,165,250,0.12)); border-color: rgba(96,165,250,0.6); }\n    .pgr-next-text { display: flex; flex-direction: column; gap: 0.15rem; }\n    .pgr-next-text strong { font-size: 1rem; font-weight: 600; }\n    .pgr-next-sub { font-size: 0.8rem; color: #c1c1c6; }\n    .pgr-next-arrow { font-size: 1.25rem; color: #60a5fa; }\n\n    .pgr-donate { position: relative; display: flex; align-items: center; gap: 1rem; padding: 1rem 1.25rem; background: linear-gradient(135deg, rgba(255,159,10,0.12), rgba(255,198,99,0.06)); border: 1px solid rgba(255,159,10,0.3); border-radius: 14px; margin-bottom: 1rem; }\n    .pgr-donate-close { position: absolute; top: 0.4rem; right: 0.5rem; background: transparent; border: none; color: #86868b; font-size: 1.1rem; cursor: pointer; line-height: 1; padding: 0.25rem; }\n    .pgr-donate-close:hover { color: #fff; }\n    .pgr-donate-icon { font-size: 1.75rem; flex-shrink: 0; }\n    .pgr-donate-text { flex: 1; min-width: 0; }\n    .pgr-donate-text strong { display: block; color: #fff; font-size: 0.95rem; margin-bottom: 0.15rem; }\n    .pgr-donate-text p { margin: 0; font-size: 0.8rem; color: #c1c1c6; line-height: 1.45; }\n    .pgr-donate-btn { display: inline-block; padding: 0.55rem 1rem; background: #ff9f0a; color: var(--surface-base); font-weight: 700; font-size: 0.85rem; border-radius: 8px; text-decoration: none; flex-shrink: 0; }\n    .pgr-donate-btn:hover { background: #ffb340; color: var(--surface-base); }\n\n    .pgr-play-again { width: 100%; display: inline-flex; align-items: center; justify-content: center; gap: 0.5rem; padding: 0.9rem 1rem; margin-bottom: 0.6rem; background: linear-gradient(180deg, rgba(52,211,153,0.22), rgba(52,211,153,0.08)); border: 1px solid rgba(52,211,153,0.5); border-radius: 12px; color: #fff; font-size: 1rem; font-weight: 700; cursor: pointer; transition: background 0.2s, border-color 0.2s; }\n    .pgr-play-again:hover:not(:disabled) { background: linear-gradient(180deg, rgba(52,211,153,0.3), rgba(52,211,153,0.14)); border-color: rgba(52,211,153,0.7); }\n    .pgr-play-again:disabled { opacity: 0.6; cursor: default; }\n    .pgr-modal.defeat .pgr-play-again { background: linear-gradient(180deg, rgba(96,165,250,0.2), rgba(96,165,250,0.08)); border-color: rgba(96,165,250,0.5); }\n    .pgr-modal.defeat .pgr-play-again:hover:not(:disabled) { background: linear-gradient(180deg, rgba(96,165,250,0.28), rgba(96,165,250,0.12)); border-color: rgba(96,165,250,0.7); }\n    .ppa-icon { font-size: 1.05rem; }\n\n    .pgr-actions { display: flex; gap: 0.5rem; flex-wrap: wrap; }\n    .pgr-btn-secondary { flex: 1; min-width: 100px; padding: 0.75rem 1rem; background: rgba(255,255,255,0.07); border: 1px solid rgba(255,255,255,0.1); border-radius: 10px; color: #f5f5f7; font-size: 0.9rem; font-weight: 600; cursor: pointer; display: inline-flex; align-items: center; justify-content: center; gap: 0.4rem; }\n    .pgr-btn-secondary:hover { background: rgba(255,255,255,0.12); }\n    .pbs-icon { font-size: 0.85rem; }\n\n    @media (max-width: 540px) {\n        .pgr-modal { padding: 1.5rem; }\n        .pgr-result h1 { font-size: 1.75rem; }\n        .pgr-stats { gap: 1.5rem; }\n        .pgr-donate { flex-direction: column; text-align: center; }\n        .pgr-actions { flex-direction: column; }\n    }\n</style>");
	}

	private static string Share(int part, int whole)
	{
		if (whole <= 0)
		{
			return "–";
		}
		return $"{Math.Round(100.0 * (double)part / (double)whole)}%";
	}

	protected override async Task OnParametersSetAsync()
	{
		if (_wallSeenSent)
		{
			return;
		}
		AltArtGameResultDto altArt = AltArt;
		if (altArt == null)
		{
			return;
		}
		List<AltArtSquareDto> unlocked = altArt.Unlocked;
		if (unlocked == null || unlocked.Count <= 0)
		{
			return;
		}
		_wallSeenSent = true;
		try
		{
			await Http.PostAsJsonAsync("api/altart/seen", AltArt.Unlocked.Select((AltArtSquareDto u) => u.Id).ToList());
		}
		catch
		{
		}
	}

	private async Task LoadEndeavorRewardsAsync()
	{
		int tries = (string.IsNullOrEmpty(replaySetup?.EndeavorVtChallengeId) ? 3 : 8);
		for (int attempt = 0; attempt < tries; attempt++)
		{
			if (attempt > 0)
			{
				await Task.Delay(1500);
			}
			EndeavorGameRewardsDto endeavorGameRewardsDto;
			try
			{
				endeavorGameRewardsDto = await Http.GetFromJsonAsync<EndeavorGameRewardsDto>("api/endeavor/game/" + GameSessionId);
			}
			catch
			{
				break;
			}
			if (endeavorGameRewardsDto == null || !endeavorGameRewardsDto.HasProfile)
			{
				break;
			}
			if (endeavorGameRewardsDto.Applied)
			{
				endeavorRewards = endeavorGameRewardsDto;
				recommendedAction = EndeavorAction(endeavorGameRewardsDto);
				await InvokeAsync((Action)StateHasChanged);
				break;
			}
		}
	}

	private RecommendedAction EndeavorAction(EndeavorGameRewardsDto got)
	{
		string subtitle;
		if (got.PendingRecruitments > 0)
		{
			subtitle = "Choose your recruit, then roll the next mission";
		}
		else
		{
			subtitle = ((got.Cards.Count > 0) ? "Put your new cards in a deck, or roll the next mission" : "Roll the next mission");
		}
		return new RecommendedAction("Back to Endeavor", subtitle, () =>
		{
			Navigation.NavigateTo("/endeavor");
		});
	}

	protected override async Task OnInitializedAsync()
	{
		_ = 5;
		try
		{
			for (int attempt = 0; attempt < 4; attempt++)
			{
				if (context != null)
				{
					break;
				}
				if (attempt > 0)
				{
					await Task.Delay(2000);
				}
				try
				{
					context = await Http.GetFromJsonAsync<PostGameContextDto>("api/post-game/" + GameSessionId);
				}
				catch
				{
				}
			}
			replayRequestJson = await LastGameSetupStorage.GetRequestJsonForSessionAsync(JS, GameSessionId);
			replayEndpoint = await LastGameSetupStorage.GetEndpointAsync(JS);
			canPlayAgain = replayRequestJson != null;
			if (replayRequestJson != null && IsPresetShaped)
			{
				try
				{
					replaySetup = JsonSerializer.Deserialize<PlayPresetChallengeRequest>(replayRequestJson);
				}
				catch
				{
					replaySetup = null;
				}
				canShareChallenge = replaySetup != null && !string.IsNullOrEmpty(replaySetup.HeroId) && !string.IsNullOrEmpty(replaySetup.VillainId) && string.IsNullOrEmpty(replaySetup.EndeavorVtChallengeId) && string.IsNullOrEmpty(replaySetup.MainSchemeStage1) && replaySetup.ModuleIds.Count <= 10;
			}
			if (string.IsNullOrEmpty(Difficulty) && replayRequestJson != null)
			{
				try
				{
					using JsonDocument jsonDocument = JsonDocument.Parse(replayRequestJson);
					if ((jsonDocument.RootElement.TryGetProperty("ModuleIds", out var value) || jsonDocument.RootElement.TryGetProperty("Modules", out value)) && value.ValueKind == JsonValueKind.Array)
					{
						List<string> source = (from x in value.EnumerateArray()
							select x.GetString() ?? "").ToList();
						resolvedDifficulty = source.FirstOrDefault((string x) => x.StartsWith("Expert")) ?? source.FirstOrDefault((string x) => x.StartsWith("Standard"));
						if (resolvedDifficulty == "Expert")
						{
							resolvedDifficulty = "Expert I";
						}
					}
				}
				catch
				{
				}
			}
			recommendedAction = await BuildRecommendedActionAsync();
			if (!string.IsNullOrEmpty(replaySetup?.EndeavorVtChallengeId))
			{
				recommendedAction = EndeavorAction(new EndeavorGameRewardsDto());
			}
			LoadEndeavorRewardsAsync();
			await EvaluateDonationCardAsync();
		}
		finally
		{
			loadingContext = false;
			StateHasChanged();
		}
	}

	private async Task<RecommendedAction> BuildRecommendedActionAsync()
	{
		int? num = context?.CampaignRunId;
		if (num.HasValue)
		{
			int campaignRunId = num.GetValueOrDefault();
			return new RecommendedAction("Back to the campaign", context.CampaignTitle ?? "See what this chapter changed", () =>
			{
				Navigation.NavigateTo($"/campaigns/run/{campaignRunId}");
			});
		}
		if (context?.LeagueRun != null)
		{
			if (context.LeagueRun.RunsRemaining > 0)
			{
				return new RecommendedAction("Play another league run", $"{context.LeagueRun.RunsRemaining} of 3 remaining · best counts", () =>
				{
					Navigation.NavigateTo("/leagues");
				});
			}
			return new RecommendedAction($"View Round {context.LeagueRun.RoundNumber} leaderboard", "All 3 runs submitted", () =>
			{
				Navigation.NavigateTo("/leagues");
			});
		}
		if (IsVictory)
		{
			PostGameContextDto? postGameContextDto = context;
			if (postGameContextDto != null && postGameContextDto.WinsThisWeek >= 2)
			{
				int value = 24 - DateTime.UtcNow.Hour;
				return new RecommendedAction($"Tomorrow's daily challenge drops in ~{value}h", $"You've won {context.WinsThisWeek} times this week", () =>
				{
					Navigation.NavigateTo("/test");
				});
			}
		}
		if (!IsVictory)
		{
			return new RecommendedAction("Try a different scenario", "Different villain or aspect: see what fits", () =>
			{
				Navigation.NavigateTo("/test");
			});
		}
		return new RecommendedAction("Browse cycle challenges", "Curated villain matchups across 10 cycles", () =>
		{
			Navigation.NavigateTo("/cycle/1");
		});
	}

	private async Task EvaluateDonationCardAsync()
	{
		if (!IsVictory)
		{
			return;
		}
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc.donateCard.dismissedAt" });
			if (!string.IsNullOrEmpty(text) && DateTime.TryParse(text, out var result) && result > DateTime.UtcNow.AddDays(-30.0))
			{
				return;
			}
			int.TryParse(await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc.donateCard.sessionWins" }), out var count);
			count++;
			await JS.InvokeVoidAsync("localStorage.setItem", "mc.donateCard.sessionWins", count.ToString());
			if (count % 5 != 0)
			{
				return;
			}
			PostGameAskResponse postGameAskResponse = await Http.GetFromJsonAsync<PostGameAskResponse>("api/support/post-game-ask");
			if (postGameAskResponse != null && postGameAskResponse.MayShow)
			{
				showDonationCard = true;
				await Tracker.TrackViewAsync(DonateSurface);
				PostGameContextDto? postGameContextDto = context;
				if (postGameContextDto != null && postGameContextDto.WinsThisWeek >= 5)
				{
					donationHeading = $"That's {context.WinsThisWeek} wins this week.";
				}
				else
				{
					donationHeading = $"That's {count} wins on this device.";
				}
			}
		}
		catch
		{
		}
	}

	private async Task DismissDonationCard()
	{
		showDonationCard = false;
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "mc.donateCard.dismissedAt", DateTime.UtcNow.ToString("o"));
		}
		catch
		{
		}
		StateHasChanged();
	}

	private async Task DismissDonationCardExplicitly()
	{
		await Tracker.TrackDismissAsync(DonateSurface);
		await DismissDonationCard();
	}

	private async Task OnDonationClick()
	{
		await Tracker.TrackClickAsync(DonateSurface);
		await DismissDonationCard();
	}

	private async Task ShareResult()
	{
		string value = (string.IsNullOrEmpty(EffectiveDifficulty) ? "" : (" on " + EffectiveDifficulty));
		string shareText;
		if (IsVictory && (context?.IsNewPersonalBest ?? false) && (context?.PriorBestTurns.HasValue ?? false))
		{
			shareText = $"New personal best: beat {VillainName}{value} with {HeroName} in {Turns} turns ({context.PriorBestTurns} → {Turns}). Try it: {Navigation.BaseUri.TrimEnd('/')}/test";
		}
		else
		{
			shareText = ((!IsVictory) ? $"Took {VillainName}{value} to {Turns} turns with {HeroName}. Anyone want to try? {Navigation.BaseUri.TrimEnd('/')}/test" : $"Just beat {VillainName}{value} with {HeroName} in {Turns} turns. Try it: {Navigation.BaseUri.TrimEnd('/')}/test");
		}
		await ShareTextAsync("Marvel Champions Result", shareText);
	}

	private async Task ShareTextAsync(string title, string shareText)
	{
		try
		{
			if (await JSRuntimeExtensions.InvokeAsync<bool>(JS, "eval", new object[1] { "typeof navigator.share === 'function'" }))
			{
				await JS.InvokeVoidAsync("navigator.share", new
				{
					title = title,
					text = shareText
				});
			}
			else
			{
				await JS.InvokeVoidAsync("navigator.clipboard.writeText", shareText);
				ToastService.ShowSuccess("Copied to clipboard");
			}
		}
		catch
		{
			try
			{
				await JS.InvokeVoidAsync("navigator.clipboard.writeText", shareText);
				ToastService.ShowSuccess("Copied to clipboard");
			}
			catch
			{
				ToastService.ShowError("Couldn't copy. Manually: " + shareText);
			}
		}
	}

	private async Task ShareAsChallenge()
	{
		if (sharingChallenge || replaySetup == null)
		{
			return;
		}
		sharingChallenge = true;
		try
		{
			if (challengeLinkCode == null)
			{
				string value = (string.IsNullOrEmpty(EffectiveDifficulty) ? "" : (" on " + EffectiveDifficulty));
				HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge", new CreateChallengeRequest
				{
					Name = HeroName + " vs " + VillainName,
					Description = (IsVictory ? $"Beat {VillainName}{value} in fewer than {Turns} turns." : $"{VillainName}{value} won on turn {Turns}. Do better."),
					DeckId = replaySetup.DeckId,
					HeroName = replaySetup.HeroId,
					Aspect = replaySetup.Aspect,
					VillainId = replaySetup.VillainId,
					ModuleIds = replaySetup.ModuleIds,
					Difficulty = ((replaySetup.Difficulty == "Expert") ? "Expert" : "Standard"),
					AllowedPlayerCounts = new List<int> { 1, 2, 3, 4 }
				});
				if (!httpResponseMessage.IsSuccessStatusCode)
				{
					IToastService toastService = ToastService;
					toastService.ShowError("Could not make a challenge link: " + await httpResponseMessage.Content.ReadAsStringAsync());
					return;
				}
				ChallengeLinkDto challengeLinkDto = await httpResponseMessage.Content.ReadFromJsonAsync<ChallengeLinkDto>();
				if (string.IsNullOrEmpty(challengeLinkDto?.LinkCode))
				{
					ToastService.ShowError("Could not make a challenge link.");
					return;
				}
				challengeLinkCode = challengeLinkDto.LinkCode;
			}
			string value2 = Navigation.BaseUri.TrimEnd('/') + "/play/" + challengeLinkCode;
			string value3 = (string.IsNullOrEmpty(EffectiveDifficulty) ? "" : (" on " + EffectiveDifficulty));
			string shareText = (IsVictory ? $"I beat {VillainName}{value3} with {HeroName} in {Turns} turns. Same deck, same scenario, your turn: {value2}" : $"{VillainName}{value3} beat my {HeroName} on turn {Turns}. Same deck, same scenario, think you can do better? {value2}");
			await ShareTextAsync("Marvel Champions Challenge", shareText);
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Could not make a challenge link: " + ex.Message);
		}
		finally
		{
			sharingChallenge = false;
		}
	}

	private async Task ExportGameLog()
	{
		if (exportingLog)
		{
			return;
		}
		exportingLog = true;
		try
		{
			string text = await Http.GetStringAsync("api/game/" + GameSessionId + "/log");
			string value = string.Join("-", (HeroName + "-vs-" + VillainName).Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries)).Replace(' ', '-');
			string text2 = $"mc-log-{value}-{DateTime.Now:yyyyMMdd-HHmm}.txt";
			await JS.InvokeVoidAsync("downloadFile", text2, text);
		}
		catch
		{
			ToastService.ShowError("Couldn't export the game log. The game may no longer be loaded on the server.");
		}
		finally
		{
			exportingLog = false;
		}
	}

	private async Task ViewDetailedStats()
	{
		await OnViewDetailedStats.InvokeAsync();
	}

	private void GoHome()
	{
		Navigation.NavigateTo("/test");
	}

	private Task PlayAgain()
	{
		if (replayRequestJson != null)
		{
			return LaunchReplayAsync(replayRequestJson, saveAsNew: false);
		}
		return Task.CompletedTask;
	}

	private async Task LaunchReplayAsync(string requestJson, bool saveAsNew)
	{
		if (startingReplay)
		{
			return;
		}
		startingReplay = true;
		StateHasChanged();
		try
		{
			if (replayEndpoint == "api/game/local")
			{
				JsonObject jsonObject = JsonNode.Parse(requestJson).AsObject();
				jsonObject["GameId"] = Guid.NewGuid().ToString();
				requestJson = jsonObject.ToJsonString();
			}
			StringContent content = new StringContent(requestJson, Encoding.UTF8, "application/json");
			HttpResponseMessage httpResponseMessage = await Http.PostAsync(replayEndpoint, content);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				PlayAgainResponse result = await httpResponseMessage.Content.ReadFromJsonAsync<PlayAgainResponse>();
				if (result != null && string.IsNullOrEmpty(result.GameSessionId))
				{
					result.GameSessionId = result.GameId ?? result.Id ?? "";
				}
				if (result != null && !string.IsNullOrEmpty(result.GameSessionId))
				{
					LastGameSetupStorage.ChallengeContext challenge = await LastGameSetupStorage.GetChallengeForSessionAsync(JS, GameSessionId);
					if (challenge != null)
					{
						try
						{
							await ChallengeProgressService.StartChallengeAsync(challenge.ChallengeId, challenge.Difficulty, result.GameSessionId, challenge.StandardLevel, challenge.ExpertLevel);
						}
						catch
						{
						}
					}
					if (!saveAsNew)
					{
						await LastGameSetupStorage.UpdateSessionIdAsync(JS, result.GameSessionId);
					}
					else
					{
						await LastGameSetupStorage.SaveAsync(JS, result.GameSessionId, JsonNode.Parse(requestJson), challenge, replayEndpoint);
					}
					Navigation.NavigateTo("/game/" + result.GameSessionId, forceLoad: true);
					return;
				}
			}
			ToastService.ShowError("Couldn't start a new game. Use Home to set one up.");
		}
		catch
		{
			ToastService.ShowError("Couldn't start a new game. Use Home to set one up.");
		}
		finally
		{
			startingReplay = false;
		}
	}

	private async Task PlayWithDeck(string input)
	{
		if (startingReplay || replayRequestJson == null)
		{
			return;
		}
		deckSwapError = null;
		if (!MarvelCdbDeckInput.TryExtractDeckId(input, out var deckId))
		{
			deckSwapError = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).";
			return;
		}
		startingReplay = true;
		StateHasChanged();
		string launchJson = null;
		try
		{
			bool endeavor = !string.IsNullOrEmpty(replaySetup?.EndeavorVtChallengeId);
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", new
			{
				DeckId = deckId,
				Endeavor = endeavor
			});
			DeckSwapValidation deckSwapValidation = ((!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<DeckSwapValidation>()));
			DeckSwapValidation validation = deckSwapValidation;
			if (validation == null || !validation.IsValid || string.IsNullOrEmpty(validation.HeroName))
			{
				deckSwapError = validation?.Error ?? "Couldn't check that deck.";
				return;
			}
			try
			{
				await Recents.RememberAsync(deckId, validation.HeroName, validation.Aspect, validation.Aspect2, validation.DeckName);
			}
			catch
			{
			}
			JsonObject jsonObject = JsonNode.Parse(replayRequestJson).AsObject();
			if (IsPlaytestReplay)
			{
				jsonObject["MarvelCdbDeckId"] = deckId;
				jsonObject["PreconId"] = null;
			}
			else
			{
				jsonObject["DeckId"] = deckId;
			}
			jsonObject["HeroId"] = validation.HeroName;
			jsonObject["Aspect"] = validation.Aspect;
			launchJson = jsonObject.ToJsonString();
		}
		catch
		{
			deckSwapError = "Couldn't check that deck.";
		}
		finally
		{
			startingReplay = false;
		}
		if (launchJson != null)
		{
			await LaunchReplayAsync(launchJson, saveAsNew: true);
		}
	}

	private static string OrdinalSuffix(int n)
	{
		int num = n % 100;
		if (num >= 11 && num <= 13)
		{
			return n + "th";
		}
		return (n % 10) switch
		{
			1 => n + "st",
			2 => n + "nd",
			3 => n + "rd",
			_ => n + "th",
		};
	}
}
