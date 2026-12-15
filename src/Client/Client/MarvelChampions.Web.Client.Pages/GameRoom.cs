using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using MarvelChampions.Web.Client.Components;
using MarvelChampions.Web.Client.Components.Game;
using MarvelChampions.Web.Client.Components.Game.V2;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/game/{GameId}")]
public class GameRoom : ComponentBase, IDisposable
{
	private GameSessionDto? game;

	private GameStateSnapshot? gameState;

	private bool isLoading = true;

	private string? errorMessage;

	private bool isReady;

	private string selectedHero = "";

	private string selectedAspect = "aggression";

	private bool inviteCopied;

	private string marvelCdbDeckId = "";

	private string currentPlayerId = "guest";

	private List<HeroInfoDto> availableHeroes = new List<HeroInfoDto>();

	private GameBoard? gameBoardRef;

	private string? attemptId;

	private bool isSpectator;

	private List<string> playingNames = new List<string>();

	private bool gameEnded;

	private bool isSimulatingTurn;

	private SimulateTurnResponse? simulationResult;

	private string? gameLostMessage;

	private bool isStartingTable;

	private CancellationTokenSource? _lobbyWatch;

	private bool challengeCompletionRecorded;

	private long _newestStateSequence;

	[Parameter]
	public string GameId { get; set; } = "";

	private bool simulateTurnEnabled => HostEnvironment.IsDevelopment();

	private bool isHost
	{
		get
		{
			GameSessionDto? gameSessionDto = game;
			if (gameSessionDto == null)
			{
				return false;
			}
			return gameSessionDto.Players.FirstOrDefault()?.IsHost == true;
		}
	}

	private bool CanStartGame
	{
		get
		{
			GameSessionDto? gameSessionDto = game;
			if (gameSessionDto != null && gameSessionDto.Players.Any((GamePlayerDto p) => p.IsReady))
			{
				return game.CurrentPlayerCount >= 1;
			}
			return false;
		}
	}

	private string InviteLink => Navigation.ToAbsoluteUri("/game/" + GameId).ToString();

	[Inject]
	private ChallengeProgressService ChallengeProgress { get; set; }

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private IWebAssemblyHostEnvironment HostEnvironment { get; set; }

	[Inject]
	private SocialService SocialService { get; set; }

	[Inject]
	private TableChatService TableChat { get; set; }

	[Inject]
	private SpectatorService SpectatorService { get; set; }

	[Inject]
	private AchievementService AchievementService { get; set; }

	[Inject]
	private ReplayService ReplayService { get; set; }

	[Inject]
	private ReplayRecorderService ReplayRecorder { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private GameStateService GameState { get; set; }

	[Inject]
	private GameHubService HubService { get; set; }

	[Inject]
	private CustomContentFilter Custom { get; set; }

	[Inject]
	private ICardDataApiService CardDataApi { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "Marvel Champions - Game");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "container-fluid");
		if (isLoading)
		{
			__builder.OpenComponent<LoadingSpinner>(6);
			__builder.AddComponentParameter(7, "IsVisible", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(8, "FullScreen", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(9, "Message", "Entering the game...");
			__builder.AddComponentParameter(10, "Theme", "default");
			__builder.AddComponentParameter(11, "ShowLogo", RuntimeHelpers.TypeCheck(value: true));
			__builder.CloseComponent();
		}
		else if (game == null)
		{
			__builder.AddMarkupContent(12, "<div class=\"alert alert-danger text-center py-5\"><h4>Game not found</h4>\n            <p>The game you're looking for doesn't exist or has ended.</p>\n            <a href=\"/\" class=\"btn btn-danger\">Back to Lobby</a></div>");
		}
		else if (game.Status == GameStatus.WaitingForPlayers && Ui.IsV2 && game.Competitive != null)
		{
			__builder.OpenComponent<CivilWarRoom>(13);
			__builder.AddComponentParameter(14, "Game", RuntimeHelpers.TypeCheck(game));
			__builder.AddComponentParameter(15, "MyUserId", RuntimeHelpers.TypeCheck(currentPlayerId));
			__builder.AddComponentParameter(16, "InviteLink", RuntimeHelpers.TypeCheck(InviteLink));
			__builder.AddComponentParameter(17, "Busy", RuntimeHelpers.TypeCheck(isStartingTable));
			__builder.AddComponentParameter(18, "Error", RuntimeHelpers.TypeCheck(errorMessage));
			__builder.AddComponentParameter(19, "OnLockIn", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<(string, string, long?), Task>)LockInSeat)));
			__builder.AddComponentParameter(20, "OnStart", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (int first) => StartTable(first))));
			__builder.AddComponentParameter(21, "OnLeave", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LeaveGame)));
			__builder.AddComponentParameter(22, "OnRemovePlayer", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)RemoveOfflinePlayer)));
			__builder.AddComponentParameter(23, "OnChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LoadGame)));
			__builder.CloseComponent();
		}
		else if (game.Status == GameStatus.WaitingForPlayers && Ui.IsV2)
		{
			__builder.OpenComponent<TableRoom>(24);
			__builder.AddComponentParameter(25, "Game", RuntimeHelpers.TypeCheck(game));
			__builder.AddComponentParameter(26, "MyUserId", RuntimeHelpers.TypeCheck(currentPlayerId));
			__builder.AddComponentParameter(27, "InviteLink", RuntimeHelpers.TypeCheck(InviteLink));
			__builder.AddComponentParameter(28, "Busy", RuntimeHelpers.TypeCheck(isStartingTable));
			__builder.AddComponentParameter(29, "Error", RuntimeHelpers.TypeCheck(errorMessage));
			__builder.AddComponentParameter(30, "OnLockIn", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<(string, string, long?, Dictionary<string, int>), Task>)LockInTableSeat)));
			__builder.AddComponentParameter(31, "OnStart", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, ((int FirstPlayer, bool WaitForAbsent) s) => StartTable(s.FirstPlayer, s.WaitForAbsent))));
			__builder.AddComponentParameter(32, "OnLeave", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LeaveGame)));
			__builder.AddComponentParameter(33, "OnSeats", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<int, Task>)TrimSeats)));
			__builder.AddComponentParameter(34, "OnRemovePlayer", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)RemoveOfflinePlayer)));
			__builder.AddComponentParameter(35, "OnLfg", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)PostLfg)));
			__builder.AddComponentParameter(36, "OnLfgRemove", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)RemoveLfg)));
			__builder.CloseComponent();
		}
		else if (game.Status == GameStatus.WaitingForPlayers)
		{
			__builder.OpenElement(37, "div");
			__builder.AddAttribute(38, "class", "row");
			__builder.OpenElement(39, "div");
			__builder.AddAttribute(40, "class", "col-md-8");
			__builder.OpenElement(41, "div");
			__builder.AddAttribute(42, "class", "card bg-dark border-secondary mb-4");
			__builder.OpenElement(43, "div");
			__builder.AddAttribute(44, "class", "card-header bg-secondary");
			__builder.OpenElement(45, "h3");
			__builder.AddAttribute(46, "class", "mb-0");
			__builder.AddContent(47, game.Name);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(48, "\n                    ");
			__builder.OpenElement(49, "div");
			__builder.AddAttribute(50, "class", "card-body");
			__builder.OpenElement(51, "div");
			__builder.AddAttribute(52, "class", "row mb-3");
			__builder.OpenElement(53, "div");
			__builder.AddAttribute(54, "class", "col-md-6");
			__builder.AddMarkupContent(55, "<strong>Villain:</strong> ");
			__builder.AddContent(56, game.VillainName ?? "Not selected");
			__builder.CloseElement();
			__builder.AddMarkupContent(57, "\n                            ");
			__builder.OpenElement(58, "div");
			__builder.AddAttribute(59, "class", "col-md-6");
			__builder.AddMarkupContent(60, "<strong>Difficulty:</strong> ");
			__builder.AddContent(61, game.Difficulty);
			__builder.CloseElement();
			__builder.CloseElement();
			if (game.MaxPlayers > 1)
			{
				__builder.OpenElement(62, "div");
				__builder.AddAttribute(63, "class", "alert alert-secondary d-flex align-items-center gap-2 py-2");
				__builder.OpenElement(64, "div");
				__builder.AddAttribute(65, "class", "flex-grow-1");
				__builder.AddMarkupContent(66, "<div class=\"small text-muted\">Invite link — send this to your friends</div>\n                                    ");
				__builder.OpenElement(67, "code");
				__builder.AddAttribute(68, "class", "small");
				__builder.AddContent(69, InviteLink);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(70, "\n                                ");
				__builder.OpenElement(71, "button");
				__builder.AddAttribute(72, "class", "btn btn-sm btn-outline-light");
				__builder.AddAttribute(73, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)CopyInviteLink));
				__builder.AddContent(74, inviteCopied ? "Copied" : "Copy");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(75, "h5");
			__builder.AddContent(76, "Players (");
			__builder.AddContent(77, game.CurrentPlayerCount);
			__builder.AddContent(78, "/");
			__builder.AddContent(79, game.MaxPlayers);
			__builder.AddContent(80, ")");
			__builder.CloseElement();
			__builder.AddMarkupContent(81, "\n                        ");
			__builder.OpenElement(82, "div");
			__builder.AddAttribute(83, "class", "list-group bg-dark");
			foreach (GamePlayerDto player in game.Players)
			{
				__builder.OpenElement(84, "div");
				__builder.AddAttribute(85, "class", "list-group-item bg-dark border-secondary d-flex justify-content-between align-items-center");
				__builder.OpenElement(86, "div");
				__builder.OpenElement(87, "span");
				__builder.AddAttribute(88, "class", "fw-bold");
				__builder.AddContent(89, player.DisplayName);
				__builder.CloseElement();
				__builder.AddMarkupContent(90, "\n                                        ");
				__builder.OpenComponent<NameplateTitle>(91);
				__builder.AddComponentParameter(92, "Title", RuntimeHelpers.TypeCheck(player.Title));
				__builder.AddComponentParameter(93, "Class", "ms-2");
				__builder.CloseComponent();
				if (player.IsHost)
				{
					__builder.AddMarkupContent(94, "<span class=\"badge bg-warning text-dark ms-2\">Host</span>");
				}
				if (!string.IsNullOrEmpty(player.HeroName))
				{
					__builder.OpenElement(95, "span");
					__builder.AddAttribute(96, "class", "text-muted ms-2");
					__builder.AddContent(97, "playing ");
					__builder.OpenComponent<HeroRing>(98);
					__builder.AddComponentParameter(99, "Tier", RuntimeHelpers.TypeCheck(player.HeroRingTier));
					__builder.AddComponentParameter(100, "Hero", RuntimeHelpers.TypeCheck(player.HeroName));
					__builder.CloseComponent();
					__builder.AddContent(101, " ");
					__builder.AddContent(102, player.HeroName);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(103, "\n                                    ");
				__builder.OpenElement(104, "span");
				__builder.AddAttribute(105, "class", "badge " + (player.IsReady ? "bg-success" : "bg-secondary"));
				__builder.AddContent(106, player.IsReady ? "Ready" : "Not Ready");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			for (int num = game.CurrentPlayerCount; num < game.MaxPlayers; num++)
			{
				__builder.AddMarkupContent(107, "<div class=\"list-group-item bg-dark border-secondary text-muted\"><em>Waiting for player...</em></div>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(108, "\n                    ");
			__builder.OpenElement(109, "div");
			__builder.AddAttribute(110, "class", "card-footer bg-transparent border-secondary d-flex gap-2");
			__builder.OpenElement(111, "button");
			__builder.AddAttribute(112, "class", "btn btn-outline-secondary");
			__builder.AddAttribute(113, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LeaveGame));
			__builder.AddContent(114, "Leave Game");
			__builder.CloseElement();
			__builder.AddMarkupContent(115, "\n                        ");
			__builder.OpenElement(116, "button");
			__builder.AddAttribute(117, "class", "btn " + (isReady ? "btn-success" : "btn-outline-success"));
			__builder.AddAttribute(118, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ToggleReady));
			__builder.AddContent(119, isReady ? "Ready!" : "Mark Ready");
			__builder.CloseElement();
			if (isHost)
			{
				__builder.OpenElement(120, "button");
				__builder.AddAttribute(121, "class", "btn btn-danger ms-auto");
				__builder.AddAttribute(122, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)StartGame));
				__builder.AddAttribute(123, "disabled", !CanStartGame);
				__builder.AddAttribute(124, "title", (!CanStartGame) ? "At least one player must select a hero and be ready" : "Start the game");
				if (!CanStartGame)
				{
					__builder.AddMarkupContent(125, "<span>Select Hero First</span>");
				}
				else
				{
					__builder.AddMarkupContent(126, "<span>Start Game</span>");
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(127, "\n\n            ");
			__builder.OpenElement(128, "div");
			__builder.AddAttribute(129, "class", "col-md-4");
			__builder.OpenElement(130, "div");
			__builder.AddAttribute(131, "class", "card bg-dark border-secondary");
			__builder.AddMarkupContent(132, "<div class=\"card-header bg-secondary\"><h5 class=\"mb-0\">Your Deck</h5></div>\n                    ");
			__builder.OpenElement(133, "div");
			__builder.AddAttribute(134, "class", "card-body");
			GamePlayerDto gamePlayerDto = game.Players.FirstOrDefault((GamePlayerDto p) => p.UserId == currentPlayerId);
			if (gamePlayerDto == null || string.IsNullOrEmpty(gamePlayerDto.HeroName))
			{
				__builder.OpenElement(135, "div");
				__builder.AddAttribute(136, "class", "mb-2");
				__builder.AddMarkupContent(137, "<label class=\"form-label small text-muted\">Your hero</label>\n                                ");
				__builder.OpenElement(138, "select");
				__builder.AddAttribute(139, "class", "form-select form-select-sm");
				__builder.AddAttribute(140, "value", BindConverter.FormatValue(selectedHero));
				__builder.AddAttribute(141, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					selectedHero = __value;
				}, selectedHero));
				__builder.SetUpdatesAttributeName("value");
				__builder.OpenElement(142, "option");
				__builder.AddAttribute(143, "value");
				__builder.AddMarkupContent(144, "Choose a hero…");
				__builder.CloseElement();
				foreach (HeroInfoDto item in availableHeroes.OrderBy((HeroInfoDto h) => h.Name))
				{
					__builder.OpenElement(145, "option");
					__builder.AddAttribute(146, "value", item.Name);
					__builder.AddContent(147, item.Name);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(148, "\n                            ");
				__builder.OpenElement(149, "div");
				__builder.AddAttribute(150, "class", "mb-2");
				__builder.AddMarkupContent(151, "<label class=\"form-label small text-muted\">Aspect</label>\n                                ");
				__builder.OpenElement(152, "select");
				__builder.AddAttribute(153, "class", "form-select form-select-sm");
				__builder.AddAttribute(154, "value", BindConverter.FormatValue(selectedAspect));
				__builder.AddAttribute(155, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					selectedAspect = __value;
				}, selectedAspect));
				__builder.SetUpdatesAttributeName("value");
				__builder.OpenElement(156, "option");
				__builder.AddAttribute(157, "value", "aggression");
				__builder.AddContent(158, "Aggression");
				__builder.CloseElement();
				__builder.AddMarkupContent(159, "\n                                    ");
				__builder.OpenElement(160, "option");
				__builder.AddAttribute(161, "value", "justice");
				__builder.AddContent(162, "Justice");
				__builder.CloseElement();
				__builder.AddMarkupContent(163, "\n                                    ");
				__builder.OpenElement(164, "option");
				__builder.AddAttribute(165, "value", "leadership");
				__builder.AddContent(166, "Leadership");
				__builder.CloseElement();
				__builder.AddMarkupContent(167, "\n                                    ");
				__builder.OpenElement(168, "option");
				__builder.AddAttribute(169, "value", "protection");
				__builder.AddContent(170, "Protection");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(171, "\n                            ");
				__builder.OpenElement(172, "div");
				__builder.AddAttribute(173, "class", "mb-2");
				__builder.AddMarkupContent(174, "<label class=\"form-label small text-muted\">MarvelCDB deck (optional)</label>\n                                ");
				__builder.OpenElement(175, "input");
				__builder.AddAttribute(176, "class", "form-control form-control-sm");
				__builder.AddAttribute(177, "placeholder", "Deck id or url");
				__builder.AddAttribute(178, "value", BindConverter.FormatValue(marvelCdbDeckId));
				__builder.AddAttribute(179, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					marvelCdbDeckId = __value;
				}, marvelCdbDeckId));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(180, "\n                            ");
				__builder.OpenElement(181, "button");
				__builder.AddAttribute(182, "class", "btn btn-sm btn-success w-100");
				__builder.AddAttribute(183, "disabled", string.IsNullOrEmpty(selectedHero));
				__builder.AddAttribute(184, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SelectHero));
				__builder.AddMarkupContent(185, "\n                                Lock in ");
				__builder.AddContent(186, string.IsNullOrEmpty(selectedHero) ? "hero" : selectedHero);
				__builder.CloseElement();
			}
			else if (gamePlayerDto != null && !string.IsNullOrEmpty(gamePlayerDto.HeroName))
			{
				__builder.OpenElement(187, "div");
				__builder.AddAttribute(188, "class", "text-center");
				__builder.OpenElement(189, "h6");
				__builder.AddAttribute(190, "class", "text-light");
				__builder.AddContent(191, gamePlayerDto.HeroName);
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(gamePlayerDto.DeckName))
				{
					__builder.OpenElement(192, "p");
					__builder.AddAttribute(193, "class", "text-muted small mb-2");
					__builder.AddContent(194, gamePlayerDto.DeckName);
					__builder.CloseElement();
				}
				__builder.AddMarkupContent(195, "<span class=\"badge bg-success\">Deck Loaded</span>");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(196, "\n\n                ");
			__builder.OpenElement(197, "div");
			__builder.AddAttribute(198, "class", "card bg-dark border-secondary mt-3");
			__builder.AddMarkupContent(199, "<div class=\"card-header bg-secondary\"><h5 class=\"mb-0\">Chat</h5></div>\n                    ");
			__builder.OpenElement(200, "div");
			__builder.AddAttribute(201, "class", "card-body p-0");
			__builder.AddAttribute(202, "style", "height: 280px;");
			__builder.OpenComponent<ChatPanel>(203);
			__builder.AddComponentParameter(204, "GameId", RuntimeHelpers.TypeCheck(GameId));
			__builder.AddComponentParameter(205, "CurrentPlayerId", RuntimeHelpers.TypeCheck(currentPlayerId));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else if (game.Status == GameStatus.InProgress && gameState == null && gameLostMessage != null)
		{
			__builder.OpenElement(206, "div");
			__builder.AddAttribute(207, "class", "alert alert-secondary text-center py-5");
			__builder.AddMarkupContent(208, "<h4>This game can't be restored</h4>\n            ");
			__builder.OpenElement(209, "p");
			__builder.AddContent(210, gameLostMessage);
			__builder.CloseElement();
			__builder.AddMarkupContent(211, "\n            ");
			__builder.AddMarkupContent(212, "<a href=\"/campaigns\" class=\"btn btn-primary me-2\">Campaigns</a>\n            ");
			__builder.AddMarkupContent(213, "<a href=\"/\" class=\"btn btn-secondary\">Back to Lobby</a>");
			__builder.CloseElement();
		}
		else if (game.Status == GameStatus.InProgress)
		{
			if (Ui.IsV2)
			{
				__builder.OpenComponent<BeatTheatre>(214);
				__builder.AddComponentParameter(215, "State", RuntimeHelpers.TypeCheck(gameState));
				__builder.AddAttribute(216, "ChildContent", (RenderFragment<GameStateSnapshot>)((GameStateSnapshot shown) => (RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenComponent<BoardV2>(217);
					renderTreeBuilder.AddComponentParameter(218, "GameState", RuntimeHelpers.TypeCheck(shown));
					renderTreeBuilder.AddComponentParameter(219, "GameId", RuntimeHelpers.TypeCheck(GameId));
					renderTreeBuilder.AddComponentParameter(220, "PlayingNames", RuntimeHelpers.TypeCheck(playingNames));
					renderTreeBuilder.AddComponentParameter(221, "MyPlayerId", RuntimeHelpers.TypeCheck(currentPlayerId));
					renderTreeBuilder.AddComponentParameter(222, "IsSpectator", RuntimeHelpers.TypeCheck(isSpectator));
					renderTreeBuilder.AddComponentParameter(223, "OnAction", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<PlayerAction, Task>)HandleAction)));
					renderTreeBuilder.AddComponentParameter(224, "OnDefenderSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)HandleDefenderSelection)));
					renderTreeBuilder.AddComponentParameter(225, "OnInterruptSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<InterruptDecision, Task>)HandleInterruptSelection)));
					renderTreeBuilder.AddComponentParameter(226, "OnCardChoiceSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)HandleCardChoiceSelection)));
					renderTreeBuilder.AddComponentParameter(227, "OnVillainPhaseContinue", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleVillainPhaseContinue)));
					renderTreeBuilder.AddComponentParameter(228, "OnMulligan", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<List<string>, Task>)HandleMulligan)));
					renderTreeBuilder.AddComponentParameter(229, "OnUndo", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleUndo)));
					renderTreeBuilder.AddComponentParameter(230, "OnRewind", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<int, Task>)HandleRewind)));
					renderTreeBuilder.AddComponentParameter(231, "OnAcknowledgmentContinue", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleAcknowledgmentContinue)));
					renderTreeBuilder.AddComponentParameter(232, "OnRulesLookup", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleRulesLookup)));
					renderTreeBuilder.AddComponentParameter(233, "OnResetGame", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleResetGame)));
					renderTreeBuilder.AddComponentParameter(234, "OnStateReplaced", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<GameStateSnapshot>)UpdateGameState)));
					renderTreeBuilder.AddComponentParameter(235, "OnSimulateTurn", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleSimulateTurn)));
					renderTreeBuilder.AddComponentParameter(236, "IsSimulating", RuntimeHelpers.TypeCheck(isSimulatingTurn));
					renderTreeBuilder.CloseComponent();
				}));
				__builder.CloseComponent();
				if (gameState?.TutorialId != null && !isSpectator)
				{
					__builder.OpenComponent<TutorialCoach>(237);
					__builder.AddComponentParameter(238, "GameState", RuntimeHelpers.TypeCheck(gameState));
					__builder.AddComponentParameter(239, "MyPlayerId", RuntimeHelpers.TypeCheck(currentPlayerId));
					__builder.AddComponentParameter(240, "GameId", RuntimeHelpers.TypeCheck(GameId));
					__builder.AddComponentParameter(241, "OnRestart", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleResetGame)));
					__builder.CloseComponent();
				}
				else if (gameState != null && !isSpectator)
				{
					__builder.OpenComponent<FirstTurnGuide>(242);
					__builder.AddComponentParameter(243, "GameState", RuntimeHelpers.TypeCheck(gameState));
					__builder.AddComponentParameter(244, "MyPlayerId", RuntimeHelpers.TypeCheck(currentPlayerId));
					__builder.AddComponentParameter(245, "GameId", RuntimeHelpers.TypeCheck(GameId));
					__builder.CloseComponent();
				}
			}
			else
			{
				__builder.OpenComponent<GameBoard>(246);
				__builder.AddComponentParameter(247, "GameState", RuntimeHelpers.TypeCheck(gameState));
				__builder.AddComponentParameter(248, "GameId", RuntimeHelpers.TypeCheck(GameId));
				__builder.AddComponentParameter(249, "MyPlayerId", RuntimeHelpers.TypeCheck(currentPlayerId));
				__builder.AddComponentParameter(250, "IsSpectator", RuntimeHelpers.TypeCheck(isSpectator));
				__builder.AddComponentParameter(251, "OnAction", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<PlayerAction, Task>)HandleAction)));
				__builder.AddComponentParameter(252, "OnDefenderSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)HandleDefenderSelection)));
				__builder.AddComponentParameter(253, "OnInterruptSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<InterruptDecision, Task>)HandleInterruptSelection)));
				__builder.AddComponentParameter(254, "OnCardChoiceSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)HandleCardChoiceSelection)));
				__builder.AddComponentParameter(255, "OnVillainPhaseContinue", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleVillainPhaseContinue)));
				__builder.AddComponentParameter(256, "OnMulligan", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<List<string>, Task>)HandleMulligan)));
				__builder.AddComponentParameter(257, "OnUndo", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleUndo)));
				__builder.AddComponentParameter(258, "OnResetGame", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleResetGame)));
				__builder.AddComponentParameter(259, "OnAcknowledgmentContinue", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleAcknowledgmentContinue)));
				__builder.AddComponentParameter(260, "OnRulesLookup", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleRulesLookup)));
				__builder.AddComponentParameter(261, "OnRequestAISuggestions", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)RequestAISuggestions)));
				__builder.AddComponentParameter(262, "OnSimulateTurn", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleSimulateTurn)));
				__builder.AddComponentParameter(263, "ShowSimulateTurn", RuntimeHelpers.TypeCheck(simulateTurnEnabled));
				__builder.AddComponentParameter(264, "IsSimulating", RuntimeHelpers.TypeCheck(isSimulatingTurn));
				__builder.AddComponentReferenceCapture(265, (object __value) =>
				{
					gameBoardRef = (GameBoard)__value;
				});
				__builder.CloseComponent();
			}
			__builder.OpenComponent<GameEndConfirm>(266);
			__builder.AddComponentParameter(267, "GameState", RuntimeHelpers.TypeCheck(gameState));
			__builder.AddComponentParameter(268, "GameId", RuntimeHelpers.TypeCheck(GameId));
			__builder.AddComponentParameter(269, "IsSpectator", RuntimeHelpers.TypeCheck(isSpectator));
			__builder.AddComponentParameter(270, "OnStateReplaced", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<GameStateSnapshot>)UpdateGameState)));
			__builder.CloseComponent();
			__builder.OpenComponent<SimulationReplayModal>(271);
			__builder.AddComponentParameter(272, "IsVisible", RuntimeHelpers.TypeCheck(simulationResult != null));
			__builder.AddComponentParameter(273, "Result", RuntimeHelpers.TypeCheck(simulationResult));
			__builder.AddComponentParameter(274, "OnApply", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleApplySimulation)));
			__builder.AddComponentParameter(275, "OnDiscard", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleDiscardSimulation)));
			__builder.CloseComponent();
			if (!Ui.IsV2)
			{
				__builder.OpenComponent<GameToastNotifications>(276);
				__builder.AddComponentParameter(277, "Events", RuntimeHelpers.TypeCheck(gameState?.Narration?.RecentEvents));
				__builder.CloseComponent();
			}
			if (HostEnvironment.IsDevelopment() && gameState != null && !Ui.IsV2)
			{
				__builder.OpenComponent<DebugDeckViewer>(278);
				__builder.AddComponentParameter(279, "GameState", RuntimeHelpers.TypeCheck(gameState));
				__builder.AddComponentParameter(280, "PlayerState", RuntimeHelpers.TypeCheck(gameState.Players.GetValueOrDefault(currentPlayerId)));
				__builder.AddComponentParameter(281, "OnDebugCommand", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<DebugDeckViewer.DebugCommand, Task>)HandleDebugCommand)));
				__builder.CloseComponent();
			}
			if (!Ui.IsV2)
			{
				__builder.OpenComponent<FriendsList>(282);
				__builder.AddComponentParameter(283, "CurrentGameId", RuntimeHelpers.TypeCheck(GameId));
				__builder.CloseComponent();
			}
		}
		else
		{
			__builder.AddMarkupContent(284, "<div class=\"alert alert-secondary text-center py-5\"><h4>Game Ended</h4>\n            <p>This game has ended.</p>\n            <a href=\"/\" class=\"btn btn-danger\">Back to Lobby</a></div>");
		}
		if (!string.IsNullOrEmpty(errorMessage))
		{
			__builder.OpenElement(285, "div");
			__builder.AddAttribute(286, "class", "alert alert-danger mt-3");
			__builder.AddContent(287, errorMessage);
			__builder.AddMarkupContent(288, "\n            ");
			__builder.OpenElement(289, "button");
			__builder.AddAttribute(290, "type", "button");
			__builder.AddAttribute(291, "class", "btn-close");
			__builder.AddAttribute(292, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				errorMessage = null;
			}));
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(293, "\n\n\n\n");
		__builder.AddMarkupContent(294, "<style>\n    .recording-indicator {\n        position: fixed;\n        top: 70px;\n        right: 20px;\n        background: rgba(26, 26, 46, 0.95);\n        border: 2px solid var(--marvel-red);\n        border-radius: 8px;\n        padding: 8px 15px;\n        color: white;\n        display: flex;\n        align-items: center;\n        gap: 10px;\n        z-index: 1050;\n        animation: pulse-border 2s infinite;\n    }\n    \n    @keyframes pulse-border {\n        0%, 100% { border-color: var(--marvel-red); }\n        50% { border-color: #ff4444; }\n    }\n    \n    .recording-dot {\n        width: 12px;\n        height: 12px;\n        background: var(--marvel-red);\n        border-radius: 50%;\n        animation: blink 1s infinite;\n    }\n    \n    @keyframes blink {\n        0%, 100% { opacity: 1; }\n        50% { opacity: 0.3; }\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		Timer loadingTimer = new Timer((object? _) =>
		{
			if (isLoading)
			{
				Console.WriteLine("[GameRoom] Loading timeout - forcing isLoading=false");
				isLoading = false;
				errorMessage = "Loading took too long. Please refresh the page.";
				InvokeAsync((Action)StateHasChanged);
			}
		}, null, TimeSpan.FromSeconds(10L), TimeSpan.FromMilliseconds(-1L, 0L));
		try
		{
			_ = 4;
			try
			{
				Console.WriteLine("[GameRoom] OnInitializedAsync starting for GameId: " + GameId);
				isLoading = true;
				StateHasChanged();
				NameValueCollection nameValueCollection = HttpUtility.ParseQueryString(new Uri(Navigation.Uri).Query);
				isSpectator = nameValueCollection["spectate"] == "true";
				if (isSpectator)
				{
					Console.WriteLine("[GameRoom] Spectator mode enabled for game " + GameId);
				}
				attemptId = nameValueCollection["attempt"];
				if (!string.IsNullOrEmpty(attemptId))
				{
					Console.WriteLine("[GameRoom] Challenge attempt ID: " + attemptId);
				}
				SubscribeToHubEvents();
				Console.WriteLine("[GameRoom] Loading heroes...");
				try
				{
					availableHeroes = await CardDataApi.GetHeroesAsync();
					await Custom.LoadAsync();
					availableHeroes = availableHeroes.Where((HeroInfoDto h) => !Custom.HidesHero(h.Name)).ToList();
					Console.WriteLine($"[GameRoom] Loaded {availableHeroes?.Count ?? 0} heroes");
				}
				catch (Exception ex)
				{
					Console.WriteLine("[GameRoom] Failed to load heroes: " + ex.Message);
				}
				Console.WriteLine("[GameRoom] Loading game...");
				await LoadGame();
				await JoinIfSeatFree();
				StartLobbyWatch();
				if (game != null)
				{
					Console.WriteLine("[GameRoom] Connecting to hub...");
					try
					{
						await ConnectToHubAsync();
						Console.WriteLine("[GameRoom] Connected to hub");
					}
					catch (Exception ex2)
					{
						Console.WriteLine("[GameRoom] Hub connection failed (non-fatal): " + ex2.Message);
					}
				}
				else
				{
					Console.WriteLine("[GameRoom] Game is null, not connecting to hub");
					errorMessage = "Failed to load game data";
				}
			}
			catch (Exception ex3)
			{
				errorMessage = "Failed to initialize game room: " + ex3.Message;
				Console.WriteLine($"[GameRoom] OnInitializedAsync error: {ex3}");
			}
		}
		finally
		{
			loadingTimer?.Dispose();
			isLoading = false;
			Console.WriteLine("[GameRoom] OnInitializedAsync complete, isLoading=false, game=" + game?.Name);
			await InvokeAsync((Action)StateHasChanged);
		}
	}

	private async Task ConnectToHubAsync()
	{
		_ = 5;
		try
		{
			if (!HubService.IsConnected)
			{
				Console.WriteLine("[GameRoom] Starting hub service...");
				await HubService.StartAsync();
			}
			if (string.IsNullOrEmpty(currentPlayerId))
			{
				currentPlayerId = await ResolveMyPlayerIdAsync(gameState);
				Console.WriteLine("[GameRoom] Resolved currentPlayerId: " + currentPlayerId);
			}
			if (isSpectator)
			{
				string text = await ResolveSpectatorNameAsync();
				Console.WriteLine("[GameRoom] Watching game " + GameId + " as " + text);
				await SpectatorService.JoinAsSpectator(GameId, text);
				playingNames = await GameApi.GetGamePlayerNamesAsync(GameId);
				StateHasChanged();
			}
			else
			{
				Console.WriteLine("[GameRoom] Joining game " + GameId + " as " + currentPlayerId);
				await HubService.JoinGameAsync(GameId, currentPlayerId, selectedHero);
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine($"[GameRoom] ConnectToHubAsync error: {ex}");
			errorMessage = "Failed to connect to game server: " + ex.Message;
		}
	}

	private void SubscribeToHubEvents()
	{
		HubService.OnPlayerJoined += HandlePlayerJoined;
		HubService.OnPlayerLeft += HandlePlayerLeft;
		HubService.OnPlayerReadyChanged += HandlePlayerReadyChanged;
		HubService.OnPlayerHeroChanged += HandlePlayerHeroChanged;
		HubService.OnGameStarted += HandleGameStarted;
		HubService.OnGameOver += HandleGameOver;
		HubService.OnActionFailed += HandleActionFailed;
		HubService.OnStartGameFailed += HandleStartGameFailed;
		HubService.OnLobbyInfo += HandleLobbyInfo;
		HubService.OnAISuggestions += HandleAISuggestions;
		HubService.OnGameReset += HandleGameReset;
		SpectatorService.OnSpectatorMessage += HandleWatcherNote;
		HubService.OnSpectatorJoined += HandleWatcherArrived;
	}

	private void HandleWatcherNote(string note)
	{
		TableChat.Note(note);
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandleWatcherArrived(SpectatorInfo watcher)
	{
		if (!isSpectator)
		{
			ToastService.ShowInfo(watcher.Name + " is watching your game", "Spectator");
			InvokeAsync((Action)StateHasChanged);
		}
	}

	private async Task LoadGame()
	{
		Console.WriteLine("[GameRoom] LoadGame starting for GameId: " + GameId);
		try
		{
			Console.WriteLine("[GameRoom] Calling GetGameAsync...");
			game = await GameApi.GetGameAsync(GameId);
			Console.WriteLine("[GameRoom] GetGameAsync returned: " + ((game != null) ? $"Game '{game.Name}' status={game.Status}" : "null"));
			string text = game?.YourUserId;
			if (text != null && text.Length > 0 && !currentPlayerId.StartsWith("local_", StringComparison.OrdinalIgnoreCase))
			{
				currentPlayerId = text;
			}
			if (game == null)
			{
				Console.WriteLine("[GameRoom] Game not in database, trying to load state directly (may be local multiplayer)...");
				await LoadGameState();
				if (gameState != null)
				{
					Console.WriteLine("[GameRoom] Found local multiplayer game state");
					game = new GameSessionDto
					{
						Id = GameId,
						Name = "Multi-handed",
						Status = GameStatus.InProgress,
						MaxPlayers = gameState.PlayerCount,
						CurrentPlayerCount = gameState.PlayerCount,
						VillainName = (gameState.Villain?.Name ?? "Unknown")
					};
					return;
				}
			}
			GameSessionDto? gameSessionDto = game;
			if (gameSessionDto != null && gameSessionDto.Status == GameStatus.InProgress)
			{
				Console.WriteLine("[GameRoom] Game is in progress, loading state...");
				await LoadGameState();
				if (!ReplayRecorder.IsRecording && !gameEnded)
				{
					List<string> playerNames = game.Players?.Select((GamePlayerDto p) => p.DisplayName).ToList() ?? new List<string>();
					string villainName = game.VillainName ?? "Unknown Villain";
					ReplayRecorder.StartRecording(GameId, game.Name ?? ("Game " + GameId), playerNames, villainName, null, attemptId);
					Console.WriteLine("[GameRoom] Started recording for in-progress game " + GameId);
				}
			}
			else
			{
				GameSessionDto? gameSessionDto2 = game;
				if (gameSessionDto2 != null && gameSessionDto2.Status == GameStatus.WaitingForPlayers && game.MaxPlayers == 1)
				{
					Console.WriteLine("[GameRoom] Solo game detected, auto-starting...");
					await AutoStartSoloGame();
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine($"[GameRoom] LoadGame exception: {ex}");
			errorMessage = "Failed to load game: " + ex.Message;
			throw;
		}
	}

	private async Task AutoStartSoloGame()
	{
		_ = 3;
		try
		{
			if (!isReady && await GameApi.UpdateReadyAsync(GameId, isReady: true))
			{
				isReady = true;
				Console.WriteLine("[GameRoom] Auto-marked as ready");
			}
			if (await GameApi.StartGameAsync(GameId))
			{
				Console.WriteLine("[GameRoom] Auto-started solo game");
				List<string> playerNames = game?.Players.Select((GamePlayerDto p) => p.DisplayName).ToList() ?? new List<string>();
				string villainName = game?.VillainName ?? "Unknown Villain";
				ReplayRecorder.StartRecording(GameId, "Game " + GameId, playerNames, villainName, null, attemptId);
				game = await GameApi.GetGameAsync(GameId);
				GameSessionDto? gameSessionDto = game;
				if (gameSessionDto != null && gameSessionDto.Status == GameStatus.InProgress)
				{
					await LoadGameState();
				}
			}
			else
			{
				Console.WriteLine("[GameRoom] Failed to auto-start solo game");
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("[GameRoom] AutoStartSoloGame error: " + ex.Message);
		}
	}

	private async Task<string> ResolveMyPlayerIdAsync(GameStateSnapshot? state)
	{
		if (state?.IsLocalMultiplayer ?? false)
		{
			return $"local_{((state.CurrentPlayerNumber <= 0) ? 1 : state.CurrentPlayerNumber)}";
		}
		if (!isSpectator && !string.IsNullOrEmpty(state?.ViewerPlayerId) && state.Players.ContainsKey(state.ViewerPlayerId))
		{
			return state.ViewerPlayerId;
		}
		string userId = null;
		try
		{
			userId = (await AuthState.GetAuthenticationStateAsync()).User?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;
		}
		catch
		{
		}
		if (string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(game?.YourUserId))
		{
			userId = game.YourUserId;
		}
		if (!string.IsNullOrEmpty(userId))
		{
			string text = state?.Players.Keys.FirstOrDefault((string k) => string.Equals(k, userId, StringComparison.OrdinalIgnoreCase));
			if (text != null)
			{
				return text;
			}
		}
		if (!isSpectator)
		{
			if (state != null && state.Players.Count == 1)
			{
				return state.Players.Keys.First();
			}
		}
		return userId ?? state?.Players.Keys.FirstOrDefault() ?? "guest";
	}

	private async Task LoadGameState()
	{
		_ = 3;
		try
		{
			GameStateSnapshot state = await GameApi.GetGameStateAsync(GameId, isSpectator);
			if (!IsOlderSnapshot(state))
			{
				gameState = state;
			}
			if (gameState != null)
			{
				gameLostMessage = null;
				currentPlayerId = await ResolveMyPlayerIdAsync(gameState);
				await ProcessGameStateUpdate();
			}
			else
			{
				await ExplainMissingState();
			}
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to load game state: " + ex.Message;
		}
	}

	private async Task ExplainMissingState()
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.GetAsync("api/game/" + GameId + "/state" + (isSpectator ? "?spectate=true" : ""));
			HttpStatusCode statusCode = httpResponseMessage.StatusCode;
			if ((statusCode == HttpStatusCode.NotFound || statusCode == HttpStatusCode.Gone) ? true : false)
			{
				string text = (await httpResponseMessage.Content.ReadAsStringAsync()).Trim().Trim('"');
				gameLostMessage = (string.IsNullOrWhiteSpace(text) ? "This game is no longer on the server." : text);
			}
		}
		catch
		{
		}
	}

	private Task LockInSeat((string Hero, string Aspect, long? DeckId) pick)
	{
		return LockInTableSeat((Hero: pick.Hero, Aspect: pick.Aspect, DeckId: pick.DeckId, DeckSlots: null));
	}

	private async Task LockInTableSeat((string Hero, string Aspect, long? DeckId, Dictionary<string, int>? DeckSlots) pick)
	{
		isStartingTable = true;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/game/" + GameId + "/hero", new UpdateHeroRequest
			{
				HeroId = pick.Hero,
				Aspect = pick.Aspect,
				DeckId = pick.DeckId,
				DeckSlots = pick.DeckSlots
			});
			bool ok = httpResponseMessage.IsSuccessStatusCode;
			if (!ok)
			{
				string text = await httpResponseMessage.Content.ReadAsStringAsync();
				errorMessage = (string.IsNullOrWhiteSpace(text) ? "Could not lock in that hero." : text.Trim('"'));
			}
			if (ok)
			{
				ok = await GameApi.UpdateReadyAsync(GameId, isReady: true);
			}
			if (ok)
			{
				isReady = true;
				errorMessage = null;
				await LoadGame();
			}
			else if (errorMessage == null)
			{
				errorMessage = "Could not lock in that hero.";
			}
		}
		finally
		{
			isStartingTable = false;
		}
	}

	private async Task PostLfg(string wants)
	{
		errorMessage = await GameApi.PostLfgAsync(GameId, wants);
		if (errorMessage == null)
		{
			await LoadGame();
		}
	}

	private async Task RemoveLfg()
	{
		if (await GameApi.RemoveLfgAsync(GameId))
		{
			await LoadGame();
		}
		else
		{
			errorMessage = "The Discord post could not be taken down.";
		}
	}

	private async Task RemoveOfflinePlayer(string userId)
	{
		_ = 2;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsync($"api/game/{GameId}/players/{Uri.EscapeDataString(userId)}/remove", null);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				errorMessage = null;
				await LoadGame();
			}
			else
			{
				errorMessage = (await httpResponseMessage.Content.ReadAsStringAsync()).Trim().Trim('"');
			}
		}
		catch (Exception ex)
		{
			errorMessage = ex.Message;
		}
	}

	private async Task TrimSeats(int maxPlayers)
	{
		_ = 2;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/game/" + GameId + "/seats", new UpdateSeatsRequest
			{
				MaxPlayers = maxPlayers
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				await LoadGame();
			}
			else
			{
				errorMessage = await httpResponseMessage.Content.ReadAsStringAsync();
			}
		}
		catch (Exception ex)
		{
			errorMessage = ex.Message;
		}
	}

	private async Task ToggleReady()
	{
		bool newReadyState = !isReady;
		try
		{
			if (await GameApi.UpdateReadyAsync(GameId, newReadyState))
			{
				isReady = newReadyState;
				await LoadGame();
			}
			else
			{
				errorMessage = "Failed to update ready status";
			}
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to update ready status: " + ex.Message;
		}
	}

	private Task StartGame()
	{
		return StartTable(1);
	}

	private async Task StartTable(int firstPlayer, bool waitForAbsent = false)
	{
		_ = 2;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsync($"api/game/{GameId}/start?firstPlayer={firstPlayer}&waitForAbsent={(waitForAbsent ? "true" : "false")}", null);
			bool isSuccessStatusCode = httpResponseMessage.IsSuccessStatusCode;
			if (!isSuccessStatusCode)
			{
				string text = await httpResponseMessage.Content.ReadAsStringAsync();
				errorMessage = (string.IsNullOrWhiteSpace(text) ? "Failed to start game" : text.Trim('"'));
				return;
			}
			ToastService.ShowSuccess("Game is starting!");
			if (isSuccessStatusCode)
			{
				List<string> playerNames = game?.Players.Select((GamePlayerDto p) => p.DisplayName).ToList() ?? new List<string>();
				string villainName = game?.VillainName ?? "Unknown Villain";
				ReplayRecorder.StartRecording(GameId, "Game " + GameId, playerNames, villainName, null, attemptId);
				await LoadGame();
			}
			else
			{
				errorMessage = "Failed to start game";
			}
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to start game: " + ex.Message;
		}
	}

	private async Task LeaveGame()
	{
		try
		{
			await GameApi.LeaveGameAsync(GameId);
			Navigation.NavigateTo("/");
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to leave game: " + ex.Message;
		}
	}

	private async Task<string> ResolveSpectatorNameAsync()
	{
		try
		{
			string text = (await AuthState.GetAuthenticationStateAsync()).User?.Identity?.Name;
			if (!string.IsNullOrWhiteSpace(text))
			{
				return text;
			}
		}
		catch
		{
		}
		string text2 = await SpectatorService.GetSpectatorName();
		return string.IsNullOrWhiteSpace(text2) ? "Guest" : text2;
	}

	private async Task CopyInviteLink()
	{
		try
		{
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", InviteLink);
			inviteCopied = true;
		}
		catch
		{
			inviteCopied = false;
		}
		StateHasChanged();
	}

	private void StartLobbyWatch()
	{
		if (game == null || game.Status != GameStatus.WaitingForPlayers)
		{
			return;
		}
		_lobbyWatch?.Cancel();
		_lobbyWatch = new CancellationTokenSource();
		CancellationToken token = _lobbyWatch.Token;
		Task.Run(async () =>
		{
			_ = 1;
			try
			{
				while (!token.IsCancellationRequested)
				{
					await Task.Delay(2000, token);
					if (token.IsCancellationRequested)
					{
						break;
					}
					await InvokeAsync(async () =>
					{
						_ = game?.Status;
						await LoadGame();
						StateHasChanged();
						if (game != null && game.Status != GameStatus.WaitingForPlayers)
						{
							_lobbyWatch?.Cancel();
						}
					});
				}
			}
			catch (TaskCanceledException)
			{
			}
			catch (Exception ex2)
			{
				Console.WriteLine("[GameRoom] Lobby watch stopped: " + ex2.Message);
			}
		}, token);
	}

	private async Task JoinIfSeatFree()
	{
		if (game == null || isSpectator || game.Status != GameStatus.WaitingForPlayers || game.MaxPlayers <= 1 || game.Players.Any((GamePlayerDto p) => string.Equals(p.UserId, currentPlayerId, StringComparison.OrdinalIgnoreCase)) || string.Equals(game.HostUserId, currentPlayerId, StringComparison.OrdinalIgnoreCase) || game.CurrentPlayerCount >= game.MaxPlayers)
		{
			return;
		}
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/game/" + GameId + "/join", new JoinGameRequest());
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				await LoadGame();
				return;
			}
			Console.WriteLine($"[GameRoom] Not joining: {(int)httpResponseMessage.StatusCode}");
			if (game.CampaignRunId.HasValue || !string.IsNullOrEmpty(game.EndeavorVtChallengeId))
			{
				string text = (await httpResponseMessage.Content.ReadAsStringAsync()).Trim().Trim('"');
				if (!string.IsNullOrWhiteSpace(text) && !text.StartsWith("{"))
				{
					errorMessage = text;
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("[GameRoom] Join skipped: " + ex.Message);
		}
	}

	private async Task SelectHero()
	{
		if (string.IsNullOrEmpty(selectedHero))
		{
			return;
		}
		try
		{
			long? deckId = null;
			if (!string.IsNullOrEmpty(marvelCdbDeckId) && MarvelCdbDeckInput.TryExtractDeckId(marvelCdbDeckId, out var deckId2))
			{
				deckId = deckId2;
			}
			if (await GameApi.UpdateHeroAsync(GameId, selectedHero, selectedAspect, deckId))
			{
				if (!isReady && await GameApi.UpdateReadyAsync(GameId, isReady: true))
				{
					isReady = true;
				}
				await LoadGame();
			}
			else
			{
				errorMessage = "Failed to select hero";
			}
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to select hero: " + ex.Message;
		}
	}

	private async Task HandleAction(PlayerAction action)
	{
		if (isSpectator)
		{
			return;
		}
		try
		{
			GameStateSnapshot gameStateSnapshot = await GameApi.SubmitActionAsync(GameId, action);
			if (gameStateSnapshot != null)
			{
				UpdateGameState(gameStateSnapshot);
			}
			else
			{
				errorMessage = "Failed to submit action";
			}
		}
		catch (GameConflictException ex)
		{
			errorMessage = ex.Message;
			await LoadGameState();
		}
		catch (Exception ex2)
		{
			errorMessage = "Failed to submit action: " + ex2.Message;
		}
	}

	private async Task HandleDefenderSelection(string defenderId)
	{
		if (isSpectator)
		{
			return;
		}
		try
		{
			GameStateSnapshot gameStateSnapshot = await GameApi.SubmitDefenderDecisionAsync(GameId, defenderId);
			if (gameStateSnapshot != null)
			{
				UpdateGameState(gameStateSnapshot);
			}
			else
			{
				errorMessage = "Failed to submit defender selection";
			}
		}
		catch (GameConflictException ex)
		{
			errorMessage = ex.Message;
			await LoadGameState();
		}
		catch (Exception ex2)
		{
			errorMessage = "Failed to select defender: " + ex2.Message;
		}
	}

	private async Task HandleInterruptSelection(InterruptDecision decision)
	{
		if (isSpectator)
		{
			return;
		}
		try
		{
			GameStateSnapshot gameStateSnapshot = await GameApi.SubmitInterruptDecisionAsync(GameId, decision.InterruptId, decision.ResourceCardIds, decision.ResourceAbilityIds);
			if (gameStateSnapshot != null)
			{
				UpdateGameState(gameStateSnapshot);
				return;
			}
			errorMessage = "That answer didn't go through, so the board was reloaded from the server.";
			await LoadGameState();
		}
		catch (GameConflictException ex)
		{
			errorMessage = ex.Message;
			await LoadGameState();
		}
		catch (Exception ex2)
		{
			errorMessage = "Failed to process interrupt: " + ex2.Message;
		}
	}

	private async Task HandleCardChoiceSelection(string choiceId)
	{
		if (isSpectator)
		{
			return;
		}
		try
		{
			GameStateSnapshot gameStateSnapshot;
			if (gameState?.PendingDecision?.DecisionType == "IndirectDamage")
			{
				gameStateSnapshot = await GameApi.SubmitIndirectDamageAsync(GameId, choiceId);
				goto IL_01b3;
			}
			object obj;
			if (gameState?.IsLocalMultiplayer ?? false)
			{
				PendingDecisionDto? pendingDecision = gameState.PendingDecision;
				if (pendingDecision != null && pendingDecision.OwnerPlayerNumber > 0)
				{
					obj = $"local_{gameState.PendingDecision.OwnerPlayerNumber}";
					goto IL_0142;
				}
			}
			obj = null;
			goto IL_0142;
			IL_01b3:
			if (gameStateSnapshot != null)
			{
				UpdateGameState(gameStateSnapshot);
				return;
			}
			errorMessage = "That answer didn't go through, so the board was reloaded from the server.";
			await LoadGameState();
			goto end_IL_0040;
			IL_0142:
			string playerId = (string)obj;
			gameStateSnapshot = await GameApi.SubmitCardChoiceAsync(GameId, choiceId, playerId);
			goto IL_01b3;
			end_IL_0040:;
		}
		catch (GameConflictException ex)
		{
			errorMessage = ex.Message;
			await LoadGameState();
		}
		catch (Exception ex2)
		{
			errorMessage = "Failed to process card choice: " + ex2.Message;
		}
	}

	private async Task HandleVillainPhaseContinue()
	{
		if (isSpectator)
		{
			return;
		}
		try
		{
			GameStateSnapshot gameStateSnapshot = await GameApi.ContinueVillainPhaseAsync(GameId);
			if (gameStateSnapshot != null)
			{
				UpdateGameState(gameStateSnapshot);
				return;
			}
			errorMessage = "Failed to continue villain phase";
			await LoadGameState();
		}
		catch (GameConflictException ex)
		{
			errorMessage = ex.Message;
			await LoadGameState();
		}
		catch (Exception ex2)
		{
			errorMessage = "Failed to continue villain phase: " + ex2.Message;
		}
	}

	private async Task HandleMulligan(List<string> cardIdsToMulligan)
	{
		if (isSpectator)
		{
			return;
		}
		try
		{
			string decisionId = ((gameState?.PendingDecision?.DecisionType == "Mulligan") ? gameState.PendingDecision.DecisionId : null);
			GameStateSnapshot gameStateSnapshot = await GameApi.SubmitMulliganAsync(GameId, cardIdsToMulligan, decisionId);
			if (gameStateSnapshot != null)
			{
				UpdateGameState(gameStateSnapshot);
			}
			else
			{
				errorMessage = "Failed to submit mulligan";
			}
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to submit mulligan: " + ex.Message;
		}
	}

	private async Task HandleAcknowledgmentContinue()
	{
		if (isSpectator)
		{
			return;
		}
		try
		{
			GameStateSnapshot gameStateSnapshot = await GameApi.AcknowledgeNotificationAsync(GameId);
			if (gameStateSnapshot != null)
			{
				UpdateGameState(gameStateSnapshot);
			}
			else
			{
				errorMessage = "Failed to acknowledge notification";
			}
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to acknowledge notification: " + ex.Message;
		}
	}

	private async Task HandleRulesLookup()
	{
		GameStateSnapshot gameStateSnapshot = await GameApi.NotifyRuleLookupAsync(GameId, currentPlayerId);
		if (gameStateSnapshot != null)
		{
			UpdateGameState(gameStateSnapshot);
		}
	}

	private async Task HandleSimulateTurn()
	{
		if (isSimulatingTurn)
		{
			return;
		}
		isSimulatingTurn = true;
		StateHasChanged();
		ToastService.ShowInfo("The AI is playing this turn on a copy of the game. This can take up to a minute.", "Simulate Turn");
		try
		{
			SimulateTurnResponse simulateTurnResponse = (simulationResult = await GameApi.SimulateTurnAsync(GameId, 500));
			if (simulateTurnResponse == null)
			{
				errorMessage = "Simulate Turn returned no result (request may have timed out).";
			}
			else if (simulateTurnResponse.IsBlocked)
			{
				ToastService.ShowInfo(simulateTurnResponse.BlockedReason ?? "Simulation could not run.", "Simulate Turn");
			}
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to simulate turn: " + ex.Message;
			Console.WriteLine($"[GameRoom] Simulate exception: {ex}");
		}
		finally
		{
			isSimulatingTurn = false;
			StateHasChanged();
		}
	}

	private async Task HandleApplySimulation()
	{
		if (simulationResult == null || string.IsNullOrEmpty(simulationResult.SimulationId))
		{
			return;
		}
		string simulationId = simulationResult.SimulationId;
		try
		{
			ApplySimulationResponse applySimulationResponse = await GameApi.ApplySimulationAsync(GameId, simulationId);
			if (applySimulationResponse == null)
			{
				ToastService.ShowError("Apply simulation returned no response.", "Simulate Turn");
				return;
			}
			if (applySimulationResponse.IsBlocked || applySimulationResponse.NewState == null)
			{
				ToastService.ShowError(applySimulationResponse.BlockedReason ?? "Failed to apply simulation.", "Simulate Turn");
				return;
			}
			UpdateGameState(applySimulationResponse.NewState);
			simulationResult = null;
			ToastService.ShowSuccess("Simulated turn applied. Use Undo to revert.", "Simulate Turn");
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to apply simulation: " + ex.Message;
			Console.WriteLine($"[GameRoom] ApplySimulation exception: {ex}");
		}
		finally
		{
			StateHasChanged();
		}
	}

	private async Task HandleDiscardSimulation()
	{
		if (simulationResult == null)
		{
			return;
		}
		string simulationId = simulationResult.SimulationId;
		simulationResult = null;
		StateHasChanged();
		if (string.IsNullOrEmpty(simulationId))
		{
			return;
		}
		try
		{
			await GameApi.DiscardSimulationAsync(GameId, simulationId);
		}
		catch (Exception value)
		{
			Console.WriteLine($"[GameRoom] DiscardSimulation exception: {value}");
		}
	}

	private Task HandleUndo()
	{
		return HandleRewind(1);
	}

	private async Task HandleRewind(int steps)
	{
		if (isSpectator)
		{
			return;
		}
		try
		{
			Console.WriteLine("[GameRoom] HandleUndo called");
			GameStateSnapshot gameStateSnapshot = await GameApi.UndoLastActionAsync(GameId, steps);
			Console.WriteLine("[GameRoom] Undo response received: " + ((gameStateSnapshot != null) ? "success" : "null"));
			if (gameStateSnapshot != null)
			{
				Console.WriteLine($"[GameRoom] Updating game state, turn {gameStateSnapshot.TurnNumber}, hand count: {(gameStateSnapshot.Players?.Values.FirstOrDefault()?.Hand?.Count).GetValueOrDefault()}");
				UpdateGameState(gameStateSnapshot);
				Console.WriteLine("[GameRoom] Game state updated after undo");
			}
			else
			{
				errorMessage = "Failed to undo action";
				Console.WriteLine("[GameRoom] Undo returned null state");
			}
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to undo action: " + ex.Message;
			Console.WriteLine($"[GameRoom] Undo exception: {ex}");
		}
	}

	private async Task HandleResetGame()
	{
		try
		{
			Console.WriteLine("[GameRoom] HandleResetGame called");
			await HubService.ResetGameAsync(GameId);
			Console.WriteLine("[GameRoom] Reset game request sent");
			ToastService.ShowInfo("Resetting game...", "Reset");
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to reset game: " + ex.Message;
			Console.WriteLine($"[GameRoom] Reset game exception: {ex}");
		}
	}

	private async Task HandleDebugCommand(DebugDeckViewer.DebugCommand command)
	{
		try
		{
			GameStateSnapshot gameStateSnapshot = await GameApi.ExecuteDebugCommandAsync(GameId, command);
			if (gameStateSnapshot != null)
			{
				UpdateGameState(gameStateSnapshot);
				ToastService.ShowSuccess("Debug: " + command.CommandType + " executed for " + command.CardName, "Debug Command");
			}
			else
			{
				errorMessage = "Failed to execute debug command";
			}
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to execute debug command: " + ex.Message;
		}
	}

	private async Task RequestAISuggestions()
	{
		try
		{
			await HubService.RequestAISuggestionAsync(GameId, currentPlayerId);
			ToastService.ShowInfo("Analyzing game state...", "AI Suggestions");
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to get AI suggestions: " + ex.Message;
			ToastService.ShowError("Failed to get AI suggestions: " + ex.Message, "Error");
			Console.WriteLine($"AI Suggestions error: {ex}");
		}
	}

	private void HandleAISuggestions(List<AISuggestionDto> suggestions)
	{
		if (suggestions == null || suggestions.Count == 0)
		{
			ToastService.ShowWarning("No AI suggestions available for current game state", "AI Suggestions");
		}
		else
		{
			AISuggestionDto aISuggestionDto = suggestions.FirstOrDefault((AISuggestionDto s) => s.ActionType == "Error");
			if (aISuggestionDto != null)
			{
				ToastService.ShowError(aISuggestionDto.Description, "AI Suggestions Failed");
				Console.WriteLine("AI Suggestions error from server: " + aISuggestionDto.Description);
				return;
			}
			ToastService.ShowSuccess($"Received {suggestions.Count} AI suggestions", "AI Suggestions");
		}
		gameBoardRef?.UpdateAISuggestions(suggestions ?? new List<AISuggestionDto>());
		InvokeAsync((Action)StateHasChanged);
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			GameState.OnStateChanged += HandleStateChanged;
			HubService.OnStateUpdated += HandleStateUpdated;
			await Task.CompletedTask;
		}
	}

	private void HandleStateChanged()
	{
		gameState = GameState.CurrentState;
		SyncLocalSeat(gameState);
		InvokeAsync((Action)StateHasChanged);
	}

	private void SyncLocalSeat(GameStateSnapshot? state)
	{
		if (state != null && state.IsLocalMultiplayer)
		{
			currentPlayerId = $"local_{((state.CurrentPlayerNumber <= 0) ? 1 : state.CurrentPlayerNumber)}";
		}
	}

	private void RecordChallengeCompletion(GameStateSnapshot? state)
	{
		if (state == null || !state.GameOver || challengeCompletionRecorded)
		{
			return;
		}
		challengeCompletionRecorded = true;
		JS.InvokeVoidAsync("localStorage.setItem", "mc-first-game", "done").AsTask();
		bool isVictory = GameStateSnapshot.IsVictoryResult(state.Result);
		string myHero = game?.Players?.FirstOrDefault((GamePlayerDto p) => p.UserId == currentPlayerId)?.HeroName ?? game?.Players?.FirstOrDefault()?.HeroName;
		PlayerStateDto myState = ((currentPlayerId != null && state.Players.TryGetValue(currentPlayerId, out PlayerStateDto value)) ? value : null) ?? state.Players.Values.FirstOrDefault((PlayerStateDto p) => !string.IsNullOrEmpty(myHero) && p.HeroName == myHero);
		string myHeroCard = myState?.IdentityCardId;
		List<(string, string IdentityCardId)> otherHands = (state.IsLocalMultiplayer ? (from p in state.Players.Values
			where p != myState && !string.IsNullOrWhiteSpace(p.HeroName)
			select (p.HeroName, IdentityCardId: p.IdentityCardId)).ToList() : null);
		InvokeAsync(async () =>
		{
			try
			{
				await ChallengeProgress.CompleteCurrentChallengeAsync(isVictory, GameId, myHero, myHeroCard, otherHands);
			}
			catch
			{
			}
		});
	}

	private bool IsOlderSnapshot(GameStateSnapshot? state)
	{
		if (state == null || state.StateSequence == 0L)
		{
			return false;
		}
		if (state.StateSequence < _newestStateSequence)
		{
			return true;
		}
		_newestStateSequence = state.StateSequence;
		return false;
	}

	private void UpdateGameState(GameStateSnapshot newState)
	{
		if (!IsOlderSnapshot(newState))
		{
			gameState = newState;
			SyncLocalSeat(newState);
			RecordChallengeCompletion(newState);
			if (ReplayRecorder.IsRecording && newState != null)
			{
				ReplayRecorder.RecordFrame(newState);
				Console.WriteLine($"[GameRoom] Recorded frame {ReplayRecorder.FrameCount} for turn {newState.TurnNumber}, phase {newState.CurrentPhase}");
			}
			StateHasChanged();
		}
	}

	private void HandleStateUpdated(GameStateSnapshot state)
	{
		if ((state != null && !string.IsNullOrEmpty(state.GameId) && !string.Equals(state.GameId, GameId, StringComparison.OrdinalIgnoreCase)) || IsOlderSnapshot(state))
		{
			return;
		}
		gameState = state;
		SyncLocalSeat(state);
		RecordChallengeCompletion(state);
		if (game != null && game.Status == GameStatus.WaitingForPlayers)
		{
			InvokeAsync(async () =>
			{
				await LoadGame();
				StateHasChanged();
			});
		}
		if (ReplayRecorder.IsRecording && state != null)
		{
			ReplayRecorder.RecordFrame(state);
			if (state.GameOver)
			{
				AchievementService.ProcessGameEnd(state);
			}
		}
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandlePlayerJoined(PlayerJoinedEvent evt)
	{
		InvokeAsync(async () =>
		{
			HashSet<string> before = game?.Players.Select((GamePlayerDto p) => p.UserId).ToHashSet(StringComparer.OrdinalIgnoreCase) ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			await LoadGame();
			AnnounceNewSeat(before);
		});
	}

	private void AnnounceNewSeat(HashSet<string> before)
	{
		if (game == null || game.Status != GameStatus.WaitingForPlayers || !string.Equals(game.HostUserId, currentPlayerId, StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		GamePlayerDto gamePlayerDto = game.Players.FirstOrDefault((GamePlayerDto p) => !before.Contains(p.UserId) && !string.Equals(p.UserId, currentPlayerId, StringComparison.OrdinalIgnoreCase));
		if (gamePlayerDto == null)
		{
			return;
		}
		string text = ((string.IsNullOrEmpty(gamePlayerDto.DisplayName) || gamePlayerDto.DisplayName == "Unknown") ? "Someone" : gamePlayerDto.DisplayName);
		int num = game.MaxPlayers - game.Players.Count;
		string text2 = ((num > 0) ? $"{text} took a seat at your table. {num} still open." : (text + " took the last seat. Once everyone locks in, you can start."));
		ToastService.ShowInfo(text2, "Your table");
		try
		{
			JS.InvokeVoidAsync("mcTurn.notify", text2);
		}
		catch
		{
		}
	}

	private void HandlePlayerLeft(PlayerLeftEvent evt)
	{
		InvokeAsync(async () =>
		{
			await LoadGame();
		});
	}

	private void HandlePlayerReadyChanged(PlayerReadyChangedEvent evt)
	{
		InvokeAsync(async () =>
		{
			await LoadGame();
		});
	}

	private void HandlePlayerHeroChanged(PlayerHeroChangedEvent evt)
	{
		InvokeAsync(async () =>
		{
			await LoadGame();
		});
	}

	private void HandleGameStarted(GameStartedEvent evt)
	{
		InvokeAsync(async () =>
		{
			if (evt.InitialState != null && !IsOlderSnapshot(evt.InitialState))
			{
				gameState = evt.InitialState;
			}
			await LoadGame();
			if (game != null && !ReplayRecorder.IsRecording)
			{
				List<string> playerNames = game.Players.Select((GamePlayerDto p) => p.DisplayName).ToList();
				ReplayRecorder.StartRecording(GameId, game.Name, playerNames, game.VillainName ?? "Unknown", null, attemptId);
				Console.WriteLine("[GameRoom] Started recording for game " + GameId);
				ToastService.ShowInfo("Recording game for replay", "Recording Started");
			}
			else
			{
				Console.WriteLine($"[GameRoom] Could not start recording: game={game != null}, IsRecording={ReplayRecorder.IsRecording}");
			}
			await SpectatorService.InitializeAsync(GameId);
		});
	}

	private void HandleGameOver(GameOverEvent evt)
	{
		Console.WriteLine("[GameRoom] HandleGameOver received: Result=" + evt.Result + ", Message=" + evt.Message);
		gameEnded = true;
		InvokeAsync(async () =>
		{
			Console.WriteLine($"[GameRoom] HandleGameOver InvokeAsync - IsRecording: {ReplayRecorder.IsRecording}");
			if (ReplayRecorder.IsRecording)
			{
				Console.WriteLine("[GameRoom] Calling StopRecording from HandleGameOver");
				await StopRecording();
				Console.WriteLine("[GameRoom] StopRecording completed");
			}
			else
			{
				Console.WriteLine("[GameRoom] Not recording, skipping StopRecording");
			}
			if (gameState != null)
			{
				AchievementService.ProcessGameEnd(gameState);
			}
			RecordChallengeCompletion(gameState);
			await LoadGame();
		});
	}

	private void HandleActionFailed(ActionFailedEvent evt)
	{
		errorMessage = "Action failed: " + evt.ErrorMessage;
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandleStartGameFailed(string error)
	{
		errorMessage = "Failed to start game: " + error;
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandleGameReset(GameResetEvent evt)
	{
		Console.WriteLine("[GameRoom] Game reset received for " + evt.GameId);
		InvokeAsync(() =>
		{
			if (evt.NewState != null)
			{
				UpdateGameState(evt.NewState);
				ToastService.ShowSuccess("Game has been reset to initial state", "Game Reset");
			}
			else
			{
				errorMessage = "Game reset failed - no new state received";
			}
			StateHasChanged();
		});
	}

	private void HandleLobbyInfo(LobbyInfoEvent evt)
	{
		InvokeAsync(async () =>
		{
			await LoadGame();
		});
	}

	private async Task StopRecording()
	{
		Console.WriteLine("[GameRoom] StopRecording called");
		ReplayData replayData = await ReplayRecorder.StopRecording();
		if (replayData != null)
		{
			Console.WriteLine($"[GameRoom] Replay stopped: {replayData.Frames.Count} frames, Outcome: {replayData.Metadata?.Outcome}");
			ToastService.ShowSuccess($"Recording saved: {replayData.Frames.Count} frames");
		}
		else
		{
			Console.WriteLine("[GameRoom] StopRecording returned null (was not recording or already stopped)");
		}
	}

	private async Task ProcessGameStateUpdate()
	{
		if (ReplayRecorder.IsRecording && gameState != null)
		{
			ReplayRecorder.RecordFrame(gameState);
		}
		if (gameState != null)
		{
			await SpectatorService.UpdateGameState(gameState);
		}
	}

	public void Dispose()
	{
		_lobbyWatch?.Cancel();
		_lobbyWatch?.Dispose();
		GameState.OnStateChanged -= HandleStateChanged;
		HubService.OnStateUpdated -= HandleStateUpdated;
		HubService.OnPlayerJoined -= HandlePlayerJoined;
		HubService.OnPlayerLeft -= HandlePlayerLeft;
		HubService.OnPlayerReadyChanged -= HandlePlayerReadyChanged;
		HubService.OnPlayerHeroChanged -= HandlePlayerHeroChanged;
		HubService.OnGameStarted -= HandleGameStarted;
		HubService.OnGameOver -= HandleGameOver;
		HubService.OnActionFailed -= HandleActionFailed;
		HubService.OnStartGameFailed -= HandleStartGameFailed;
		HubService.OnLobbyInfo -= HandleLobbyInfo;
		HubService.OnAISuggestions -= HandleAISuggestions;
		HubService.OnGameReset -= HandleGameReset;
		SpectatorService.OnSpectatorMessage -= HandleWatcherNote;
		HubService.OnSpectatorJoined -= HandleWatcherArrived;
		if (isSpectator)
		{
			SpectatorService.LeaveSpectatorMode();
		}
		else
		{
			HubService.LeaveGameAsync(GameId);
		}
		if (!ReplayRecorder.IsRecording)
		{
			return;
		}
		Task.Run(async () =>
		{
			ReplayData replayData = await ReplayRecorder.StopRecording();
			if (replayData != null)
			{
				Console.WriteLine($"[GameRoom] Replay saved on dispose: {replayData.Frames.Count} frames");
			}
		});
	}
}
