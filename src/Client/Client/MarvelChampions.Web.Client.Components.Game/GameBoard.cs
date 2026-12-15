using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game;

public class GameBoard : ComponentBase, IDisposable
{
	private ControlBar? controlBarRef;

	private bool sidebarCollapsed;

	private Dictionary<string, int> PreviousDamage = new Dictionary<string, int>();

	private Dictionary<string, int> PreviousThreat = new Dictionary<string, int>();

	private List<GameLog.GameLogEntry> GameLogEntries = new List<GameLog.GameLogEntry>();

	private CardZoom? CardZoomRef;

	private double _viewportWidth = 1920.0;

	private double _viewportHeight = 900.0;

	private int _viewingPlayerNumber = 1;

	private bool _viewerPinnedSeat;

	private string? _lastProcessedDecisionId;

	private static readonly string[] _debugPrefixes = new string[4] { "[DEBUG", "[CREATE GENERIC CHOICE", "[PlaceThreat", "[UseInterrupt" };

	private bool _boardTargetChoiceActive;

	private string? _answeredCardChoiceDecisionId;

	private bool _boardResizeInitialized;

	private bool ShowFeedbackDialog;

	private int? FeedbackFrameIndex;

	private bool tableMode;

	[Parameter]
	public GameStateSnapshot? GameState { get; set; }

	[Parameter]
	public string MyPlayerId { get; set; } = "";

	[Parameter]
	public bool IsReplayMode { get; set; }

	[Parameter]
	public string GameId { get; set; } = "";

	[Parameter]
	public EventCallback<PlayerAction> OnAction { get; set; }

	[Parameter]
	public EventCallback OnRequestAISuggestions { get; set; }

	[Parameter]
	public EventCallback<string> OnDefenderSelected { get; set; }

	[Parameter]
	public EventCallback<InterruptDecision> OnInterruptSelected { get; set; }

	[Parameter]
	public EventCallback<string> OnCardChoiceSelected { get; set; }

	[Parameter]
	public EventCallback OnVillainPhaseContinue { get; set; }

	[Parameter]
	public EventCallback<List<string>> OnMulligan { get; set; }

	[Parameter]
	public EventCallback OnUndo { get; set; }

	[Parameter]
	public EventCallback OnResetGame { get; set; }

	[Parameter]
	public EventCallback OnSimulateTurn { get; set; }

	[Parameter]
	public bool ShowSimulateTurn { get; set; }

	[Parameter]
	public bool IsSimulating { get; set; }

	[Parameter]
	public EventCallback OnAcknowledgmentContinue { get; set; }

	[Parameter]
	public EventCallback OnRulesLookup { get; set; }

	[Parameter]
	public DecisionRequest? PendingDecision { get; set; }

	[Parameter]
	public bool IsSpectator { get; set; }

	private List<AISuggestionDto> AISuggestions { get; set; } = new List<AISuggestionDto>();

	private bool ShowPaymentModal { get; set; }

	private CardDto? CardBeingPaid { get; set; }

	private CardDto? PendingAllyUpgrade { get; set; }

	private PlayerAction? PendingAllyUpgradeAction { get; set; }

	private string? _autoPlayingCardId { get; set; }

	private bool _paymentCancelledLocally { get; set; }

	private string? SelectedTargetId { get; set; }

	private AvailableActionDto? PendingTargetAction { get; set; }

	private bool IsCombatActive { get; set; }

	private string CombatAttackerName { get; set; } = "";

	private string CombatTargetName { get; set; } = "";

	private int CombatBaseAttack { get; set; }

	private int CombatCurrentHealth { get; set; }

	private int CombatMaxHealth { get; set; }

	private List<BoostCardDto>? CombatBoostCards { get; set; }

	private int CombatTotalBoost { get; set; }

	private List<DefenderOptionDto>? CombatDefenderOptions { get; set; }

	private List<InterruptOptionDto>? CombatInterruptOptions { get; set; }

	private string? CombatDefenderName { get; set; }

	private int CombatDefenseUsed { get; set; }

	private int CombatFinalDamage { get; set; }

	private int CombatPreviousHealth { get; set; }

	private bool CombatDefenderExhausted { get; set; }

	private bool ShowDetailedStats { get; set; }

	private bool ShowGameBoard { get; set; }

	private bool GameOverAcknowledged { get; set; }

	private bool ShowDeckViewer { get; set; }

	private bool ShowKeyboardGuide { get; set; }

	private GameStateSnapshot? PreviousGameState { get; set; }

	private bool IsTargetSelectionMode { get; set; }

	private string TargetSelectionTitle { get; set; } = "Select Target";

	private string TargetSelectionDescription { get; set; } = "";

	private string TargetSelectionIcon { get; set; } = "\ud83c\udfaf";

	private bool TargetSelectionCanSkip { get; set; }

	private string TargetSelectionSkipText { get; set; } = "Skip";

	private bool TargetSelectionShowCancel { get; set; } = true;

	private bool TargetSelectionIsDefender { get; set; }

	private Func<string, Task>? OnTargetSelected { get; set; }

	private CardDto? PreviewCard { get; set; }

	private bool ShowingPreview { get; set; }

	private double PreviewX { get; set; }

	private double PreviewY { get; set; }

	private CardDto? ContextMenuCard { get; set; }

	private List<AvailableActionDto> ContextMenuActions { get; set; } = new List<AvailableActionDto>();

	private bool ShowContextMenu { get; set; }

	private double ContextMenuX { get; set; }

	private double ContextMenuY { get; set; }

	private bool ShowDiscardInContextMenu { get; set; }

	private PlayerStateDto? CurrentPlayer => GetCurrentViewingPlayer();

	private int? MySeat
	{
		get
		{
			if (GameState != null && !GameState.IsLocalMultiplayer && GameState.PlayerCount > 1)
			{
				return GameState.Players.GetValueOrDefault(MyPlayerId)?.PlayerNumber;
			}
			return null;
		}
	}

	private bool IsMyTurn
	{
		get
		{
			if (GameState != null && !IsSpectator)
			{
				int? mySeat = MySeat;
				if (mySeat.HasValue)
				{
					int valueOrDefault = mySeat.GetValueOrDefault();
					return valueOrDefault == GameState.CurrentPlayerNumber;
				}
				return CurrentPlayer?.PlayerNumber == GameState.CurrentPlayerNumber;
			}
			return false;
		}
	}

	private bool ControlsPendingDecision
	{
		get
		{
			if (IsSpectator)
			{
				return false;
			}
			int valueOrDefault = (GameState?.PendingDecision?.OwnerPlayerNumber).GetValueOrDefault();
			if (valueOrDefault > 0)
			{
				return ControlsSeat(valueOrDefault);
			}
			return true;
		}
	}

	private string PendingDecisionOwnerName
	{
		get
		{
			int owner = (GameState?.PendingDecision?.OwnerPlayerNumber).GetValueOrDefault();
			return (GameState?.Players.Values.FirstOrDefault((PlayerStateDto p) => p.PlayerNumber == owner))?.HeroName ?? $"Player {owner}";
		}
	}

	private bool IsVictory => GameStateSnapshot.IsVictoryResult(GameState?.Result);

	private string PgrHeroName => GetCurrentViewingPlayer()?.HeroName ?? "Hero";

	private string PgrVillainName => GameState?.Villain?.Name ?? "Villain";

	private int PgrHeroHealth => GetCurrentViewingPlayer()?.Health ?? 0;

	private int PgrMaxHeroHealth => GetCurrentViewingPlayer()?.MaxHealth ?? 0;

	private int PgrVillainHpPct
	{
		get
		{
			if (GameState?.Villain == null || GameState.Villain.MaxHealth <= 0)
			{
				return 0;
			}
			return (int)Math.Round(100.0 * (double)GameState.Villain.Health / (double)GameState.Villain.MaxHealth);
		}
	}

	private bool IsDiscardPhase
	{
		get
		{
			if (GameState?.CurrentPhase == "Discard Phase" && GameState.PendingDecision == null)
			{
				return GameState.PendingAcknowledgment == null;
			}
			return false;
		}
	}

	private List<DefenderOptionDto> CrossSeatDefenderOptions
	{
		get
		{
			PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
			if (!IsTargetSelectionMode || !TargetSelectionIsDefender || pendingDecisionDto?.DecisionType != "DefendDecision" || pendingDecisionDto.DefenderSelected)
			{
				return new List<DefenderOptionDto>();
			}
			return pendingDecisionDto.Options.Where((DefenderOptionDto o) => o.IsOtherPlayer && o.CanDefend).ToList();
		}
	}

	private CardDto? HoveredCardForZoom { get; set; }

	private string? CurrentDeckViewerTab { get; set; }

	[Inject]
	private ReplayRecorderService ReplayRecorder { get; set; }

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	[Inject]
	private SoundService SoundService { get; set; }

	[Inject]
	private AnimationService AnimationService { get; set; }

	[Inject]
	private KeyboardService KeyboardService { get; set; }

	[Inject]
	private NavigationManager NavigationManager { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<SettingsPanel>(0);
		__builder.AddComponentParameter(1, "GameId", RuntimeHelpers.TypeCheck(GameId));
		__builder.CloseComponent();
		if (IsSpectator)
		{
			__builder.AddMarkupContent(2, "<div class=\"spectator-banner\"><span class=\"spectator-icon\">\ud83d\udc41</span>\n        <span>Spectator Mode - View Only</span></div>");
		}
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "game-board " + (IsSpectator ? "spectator-mode" : "") + " " + (tableMode ? "table-mode" : "") + " " + (IsTargetSelectionMode ? "targeting-active" : ""));
		__builder.AddAttribute(5, "oncontextmenu", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)HandleCardZoom));
		__builder.AddEventPreventDefaultAttribute(6, "oncontextmenu", value: true);
		if (GameState == null)
		{
			__builder.OpenComponent<LoadingSpinner>(7);
			__builder.AddComponentParameter(8, "IsVisible", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(9, "Message", "Assembling heroes...");
			__builder.AddComponentParameter(10, "Theme", "hero");
			__builder.AddComponentParameter(11, "ShowLogo", RuntimeHelpers.TypeCheck(value: true));
			__builder.CloseComponent();
		}
		else
		{
			__builder.OpenComponent<PhaseRibbon>(12);
			__builder.AddComponentParameter(13, "CurrentPhase", RuntimeHelpers.TypeCheck(GameState.CurrentPhase));
			__builder.AddComponentParameter(14, "TurnNumber", RuntimeHelpers.TypeCheck(GameState.TurnNumber));
			__builder.AddComponentParameter(15, "SubPhase", RuntimeHelpers.TypeCheck(GetSubPhaseText()));
			__builder.AddComponentParameter(16, "ActivePlayerName", RuntimeHelpers.TypeCheck((GameState.PlayerCount > 1) ? GetActivePlayerDisplay() : null));
			__builder.CloseComponent();
			__builder.OpenElement(17, "div");
			__builder.AddAttribute(18, "class", "board-layout");
			__builder.OpenElement(19, "div");
			__builder.AddAttribute(20, "class", "board-main " + (sidebarCollapsed ? "sidebar-collapsed" : ""));
			__builder.OpenComponent<TargetSelectionPrompt>(21);
			__builder.AddComponentParameter(22, "IsActive", RuntimeHelpers.TypeCheck(IsTargetSelectionMode));
			__builder.AddComponentParameter(23, "Title", RuntimeHelpers.TypeCheck(TargetSelectionTitle));
			__builder.AddComponentParameter(24, "Description", RuntimeHelpers.TypeCheck(TargetSelectionDescription));
			__builder.AddComponentParameter(25, "Icon", RuntimeHelpers.TypeCheck(TargetSelectionIcon));
			__builder.AddComponentParameter(26, "ShowSkipButton", RuntimeHelpers.TypeCheck(TargetSelectionCanSkip));
			__builder.AddComponentParameter(27, "SkipButtonText", RuntimeHelpers.TypeCheck(TargetSelectionSkipText));
			__builder.AddComponentParameter(28, "ShowCancelButton", RuntimeHelpers.TypeCheck(TargetSelectionShowCancel));
			__builder.AddComponentParameter(29, "IsDefenderSelection", RuntimeHelpers.TypeCheck(TargetSelectionIsDefender));
			__builder.AddComponentParameter(30, "BoostCards", RuntimeHelpers.TypeCheck(GameState?.RevealedBoostCards));
			__builder.AddComponentParameter(31, "CrossSeatDefenders", RuntimeHelpers.TypeCheck(CrossSeatDefenderOptions));
			__builder.AddComponentParameter(32, "OnDefenderPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)HandleTargetClick)));
			__builder.AddComponentParameter(33, "OnCancelClicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)CancelTargetSelection)));
			__builder.AddComponentParameter(34, "OnSkipClicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)SkipTargetSelection)));
			__builder.CloseComponent();
			GameStateSnapshot? gameState = GameState;
			if (gameState != null && gameState.PlayerCount > 1)
			{
				__builder.OpenElement(35, "div");
				__builder.AddAttribute(36, "class", "multiplayer-turn-indicator " + (GameState.IsLocalMultiplayer ? "local-mode" : ""));
				if (GameState.IsLocalMultiplayer)
				{
					__builder.OpenElement(37, "span");
					__builder.AddAttribute(38, "class", "local-mode-label");
					__builder.AddAttribute(39, "title", "One player is running " + GameState.PlayerCount + " heroes");
					__builder.AddContent(40, GameState.PlayerCount);
					__builder.AddContent(41, "-Handed");
					__builder.CloseElement();
				}
				__builder.OpenElement(42, "div");
				__builder.AddAttribute(43, "class", "player-tabs");
				foreach (KeyValuePair<string, PlayerStateDto> item in GameState.Players.OrderBy((KeyValuePair<string, PlayerStateDto> p) => p.Value.PlayerNumber))
				{
					PlayerStateDto player = item.Value;
					bool isActivePlayer = player.IsActivePlayer;
					bool flag = ((GameState.IsLocalMultiplayer || IsSpectator) ? (player.PlayerNumber == _viewingPlayerNumber) : (item.Key == MyPlayerId));
					bool num = GameState.IsLocalMultiplayer || IsSpectator;
					bool flag2 = player.PlayerNumber == GameState.FirstPlayerNumber;
					string value = (flag ? "Showing " : "Switch to ") + player.HeroName + (isActivePlayer ? ", their turn" : "") + (flag2 ? ", first player" : "");
					if (num)
					{
						__builder.OpenElement(44, "button");
						__builder.AddAttribute(45, "class", "player-tab clickable " + (isActivePlayer ? "active" : "") + " " + (flag ? "viewing" : ""));
						__builder.AddAttribute(46, "aria-current", flag ? "true" : "false");
						__builder.AddAttribute(47, "title", value);
						__builder.AddAttribute(48, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SwitchToHero(player.PlayerNumber);
						}));
						if (flag2)
						{
							__builder.AddMarkupContent(49, "<span class=\"first-player-star\" aria-label=\"First player\">&#9733;</span>");
						}
						__builder.OpenElement(50, "span");
						__builder.AddAttribute(51, "class", "player-number");
						__builder.AddContent(52, "P");
						__builder.AddContent(53, player.PlayerNumber);
						__builder.CloseElement();
						__builder.AddMarkupContent(54, "\n                                ");
						__builder.OpenElement(55, "span");
						__builder.AddAttribute(56, "class", "player-name");
						__builder.AddContent(57, player.HeroName);
						__builder.CloseElement();
						if (isActivePlayer)
						{
							__builder.AddMarkupContent(58, "<span class=\"turn-badge\">Turn</span>");
						}
						if (GameState.PendingDecision?.OwnerPlayerNumber == player.PlayerNumber)
						{
							__builder.AddMarkupContent(59, "<span class=\"decision-badge\" title=\"This hero has a decision to make\">!</span>");
						}
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(60, "div");
						__builder.AddAttribute(61, "class", "player-tab " + (isActivePlayer ? "active" : "") + " " + (flag ? "is-me" : ""));
						if (flag2)
						{
							__builder.AddMarkupContent(62, "<span class=\"first-player-star\" aria-label=\"First player\">&#9733;</span>");
						}
						__builder.OpenElement(63, "span");
						__builder.AddAttribute(64, "class", "player-number");
						__builder.AddContent(65, "P");
						__builder.AddContent(66, player.PlayerNumber);
						__builder.CloseElement();
						__builder.AddMarkupContent(67, "\n                                ");
						__builder.OpenElement(68, "span");
						__builder.AddAttribute(69, "class", "player-name");
						__builder.AddContent(70, player.HeroName);
						__builder.CloseElement();
						if (isActivePlayer)
						{
							__builder.AddMarkupContent(71, "<span class=\"turn-badge\">Active</span>");
						}
						if (flag)
						{
							__builder.AddMarkupContent(72, "<span class=\"you-badge\">You</span>");
						}
						if (!player.IsConnected && !flag)
						{
							__builder.AddMarkupContent(73, "<span class=\"offline-badge\" title=\"This player has lost connection\">Offline</span>");
						}
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenComponent<VillainArea>(74);
			__builder.AddComponentParameter(75, "Villain", RuntimeHelpers.TypeCheck(GameState.Villain));
			__builder.AddComponentParameter(76, "AdditionalVillains", RuntimeHelpers.TypeCheck(GameState.AdditionalVillains));
			__builder.AddComponentParameter(77, "MainSchemes", RuntimeHelpers.TypeCheck(GameState.MainSchemes));
			__builder.AddComponentParameter(78, "SideSchemes", RuntimeHelpers.TypeCheck(GameState.SideSchemes));
			__builder.AddComponentParameter(79, "Minions", RuntimeHelpers.TypeCheck(GameState.Minions));
			__builder.AddComponentParameter(80, "Environments", RuntimeHelpers.TypeCheck(GameState.Environments));
			__builder.AddComponentParameter(81, "Collection", RuntimeHelpers.TypeCheck(GameState.Collection));
			__builder.AddComponentParameter(82, "CollectionLimit", RuntimeHelpers.TypeCheck(5 * Math.Max(1, GameState.PlayerCount)));
			__builder.AddComponentParameter(83, "EncounterDeckCount", RuntimeHelpers.TypeCheck(GameState.EncounterDeckCount));
			__builder.AddComponentParameter(84, "EncounterDiscardCount", RuntimeHelpers.TypeCheck(GameState.EncounterDiscardCount));
			__builder.AddComponentParameter(85, "CanPeekEncounterTop", RuntimeHelpers.TypeCheck(GameState.CanPeekEncounterTop));
			__builder.AddComponentParameter(86, "TopEncounterCard", RuntimeHelpers.TypeCheck(GameState.TopEncounterCard));
			__builder.AddComponentParameter(87, "AccelerationTokens", RuntimeHelpers.TypeCheck(GameState.AccelerationTokens));
			__builder.AddComponentParameter(88, "TotalAccelerationThreat", RuntimeHelpers.TypeCheck(GameState.TotalAccelerationThreat));
			__builder.AddComponentParameter(89, "DealtEncounterCardsCount", RuntimeHelpers.TypeCheck(GameState.DealtEncounterCardsCount));
			__builder.AddComponentParameter(90, "DealtBoostCardsCount", RuntimeHelpers.TypeCheck(GameState.DealtBoostCardsCount));
			__builder.AddComponentParameter(91, "TargetableIds", RuntimeHelpers.TypeCheck(GetTargetableIds()));
			__builder.AddComponentParameter(92, "SelectedTargetId", RuntimeHelpers.TypeCheck(SelectedTargetId));
			__builder.AddComponentParameter(93, "OnCardHover", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<(CardDto, double, double)>)OnCardHover)));
			__builder.AddComponentParameter(94, "OnCardClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<(CardDto, double, double), Task>)OnVillainCardClick)));
			__builder.AddComponentParameter(95, "SetAsideCount", RuntimeHelpers.TypeCheck(GameState?.SetAsideCount ?? 0));
			__builder.AddComponentParameter(96, "VictoryDisplayCount", RuntimeHelpers.TypeCheck(GameState?.VictoryDisplayCount ?? 0));
			__builder.AddComponentParameter(97, "InfinityStoneDeckCount", RuntimeHelpers.TypeCheck(GameState?.InfinityStoneDeckCount ?? 0));
			__builder.AddComponentParameter(98, "InfinityStoneDiscardCount", RuntimeHelpers.TypeCheck(GameState?.InfinityStoneDiscardCount ?? 0));
			__builder.AddComponentParameter(99, "OnDeckClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)HandleDeckClick)));
			__builder.CloseComponent();
			__builder.AddMarkupContent(100, "\n\n        \n        ");
			__builder.AddMarkupContent(101, "<div class=\"board-resizer\" id=\"board-villain-resizer\" title=\"Drag to resize the villain and hero areas. Double-click to reset.\"><div class=\"board-resizer-grip\"></div></div>");
			GameStateSnapshot? gameState2 = GameState;
			if (gameState2 != null && gameState2.PlayerCount > 1 && !GameState.IsLocalMultiplayer)
			{
				__builder.OpenElement(102, "div");
				__builder.AddAttribute(103, "class", "other-players-section");
				__builder.AddMarkupContent(104, "<div class=\"other-players-header\"><span class=\"section-title\">Other Players</span></div>\n                ");
				__builder.OpenElement(105, "div");
				__builder.AddAttribute(106, "class", "other-players-boards");
				foreach (KeyValuePair<string, PlayerStateDto> item2 in from p in GameState.Players
					where p.Value.PlayerNumber != CurrentPlayer?.PlayerNumber
					orderby p.Value.PlayerNumber
					select p)
				{
					PlayerStateDto value2 = item2.Value;
					__builder.OpenElement(107, "div");
					__builder.AddAttribute(108, "class", "other-player-wrapper " + (value2.IsActivePlayer ? "active-turn" : ""));
					if (value2.IsActivePlayer)
					{
						__builder.AddMarkupContent(109, "<div class=\"active-player-indicator\">Their Turn</div>");
					}
					__builder.OpenComponent<PlayerBoardArea>(110);
					__builder.AddComponentParameter(111, "Player", RuntimeHelpers.TypeCheck(value2));
					__builder.AddComponentParameter(112, "IsCurrentPlayer", RuntimeHelpers.TypeCheck(value: false));
					__builder.AddComponentParameter(113, "AvailableActions", RuntimeHelpers.TypeCheck(new List<AvailableActionDto>()));
					__builder.AddComponentParameter(114, "TargetableIds", RuntimeHelpers.TypeCheck(GetTargetableIds()));
					__builder.AddComponentParameter(115, "SelectedTargetId", RuntimeHelpers.TypeCheck(SelectedTargetId));
					__builder.AddComponentParameter(116, "OnCardHover", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<(CardDto, double, double)>)OnCardHover)));
					__builder.AddComponentParameter(117, "OnCardClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<(CardDto, double, double, List<AvailableActionDto>), Task>)OnPlayerCardClick)));
					__builder.AddComponentParameter(118, "OnDeckClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)HandleDeckClick)));
					__builder.CloseComponent();
					__builder.AddMarkupContent(119, "\n                            ");
					__builder.OpenElement(120, "div");
					__builder.AddAttribute(121, "class", "other-player-hand-info");
					__builder.OpenElement(122, "span");
					__builder.AddAttribute(123, "class", "hand-count");
					__builder.AddContent(124, "Hand: ");
					__builder.AddContent(125, value2.HandCount);
					__builder.AddContent(126, " cards");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (CurrentPlayer != null)
			{
				__builder.OpenElement(127, "div");
				__builder.AddAttribute(128, "class", "my-player-section " + (CurrentPlayer.IsActivePlayer ? "my-turn" : ""));
				GameStateSnapshot? gameState3 = GameState;
				if (gameState3 != null && gameState3.PlayerCount > 1 && !GameState.IsLocalMultiplayer && !IsSpectator)
				{
					__builder.OpenElement(129, "div");
					__builder.AddAttribute(130, "class", "my-player-header");
					__builder.AddMarkupContent(131, "<span class=\"section-title\">Your Board</span>");
					if (CurrentPlayer.IsActivePlayer)
					{
						__builder.AddMarkupContent(132, "<span class=\"your-turn-badge\">Your Turn</span>");
					}
					else
					{
						__builder.AddMarkupContent(133, "<span class=\"waiting-badge\">Waiting...</span>");
					}
					__builder.CloseElement();
				}
				__builder.OpenComponent<PlayerBoardArea>(134);
				__builder.AddComponentParameter(135, "Player", RuntimeHelpers.TypeCheck(CurrentPlayer));
				__builder.AddComponentParameter(136, "IsCurrentPlayer", RuntimeHelpers.TypeCheck(value: true));
				__builder.AddComponentParameter(137, "AvailableActions", RuntimeHelpers.TypeCheck(GameState.AvailableActions));
				__builder.AddComponentParameter(138, "VictoryDisplayIds", RuntimeHelpers.TypeCheck((IReadOnlySet<string>)(GameState.VictoryDisplay?.Select((CardDto c) => c.UniqueId.ToString()).ToHashSet())));
				__builder.AddComponentParameter(139, "TargetableIds", RuntimeHelpers.TypeCheck(GetTargetableIds()));
				__builder.AddComponentParameter(140, "SelectedTargetId", RuntimeHelpers.TypeCheck(SelectedTargetId));
				__builder.AddComponentParameter(141, "OnCardHover", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<(CardDto, double, double)>)OnCardHover)));
				__builder.AddComponentParameter(142, "OnCardClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<(CardDto, double, double, List<AvailableActionDto>), Task>)OnPlayerCardClick)));
				__builder.AddComponentParameter(143, "OnDeckClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)HandleDeckClick)));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			__builder.OpenComponent<CardZoom>(144);
			__builder.AddComponentReferenceCapture(145, (object __value) =>
			{
				CardZoomRef = (CardZoom)__value;
			});
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.AddMarkupContent(146, "\n\n        \n        ");
			__builder.OpenElement(147, "div");
			__builder.AddAttribute(148, "class", "board-sidebar " + (sidebarCollapsed ? "collapsed" : ""));
			__builder.OpenElement(149, "button");
			__builder.AddAttribute(150, "class", "sidebar-toggle");
			__builder.AddAttribute(151, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ToggleSidebar));
			__builder.AddAttribute(152, "title", sidebarCollapsed ? "Show log" : "Hide log");
			__builder.AddContent(153, sidebarCollapsed ? "<" : ">");
			__builder.CloseElement();
			if (sidebarCollapsed)
			{
				__builder.OpenElement(154, "div");
				__builder.AddAttribute(155, "class", "sidebar-rail-label");
				__builder.AddAttribute(156, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ToggleSidebar));
				__builder.AddAttribute(157, "title", "Show log");
				__builder.AddContent(158, "Log");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(159, "div");
				__builder.AddAttribute(160, "class", "sidebar-status");
				__builder.OpenElement(161, "div");
				__builder.AddAttribute(162, "class", "sidebar-turn");
				__builder.AddContent(163, "Turn ");
				__builder.AddContent(164, GameState.TurnNumber);
				__builder.CloseElement();
				__builder.AddMarkupContent(165, "\n                    ");
				__builder.OpenElement(166, "div");
				__builder.AddAttribute(167, "class", "sidebar-phase " + GetSidebarPhaseClass());
				__builder.AddContent(168, GameState.CurrentPhase);
				__builder.CloseElement();
				if (IsMyTurn)
				{
					__builder.AddMarkupContent(169, "<div class=\"sidebar-your-turn\">Your Turn</div>");
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(170, "\n                ");
				__builder.OpenElement(171, "div");
				__builder.AddAttribute(172, "class", "sidebar-log");
				__builder.AddMarkupContent(173, "<div class=\"sidebar-log-header\">Game Log</div>\n                    ");
				__builder.OpenElement(174, "div");
				__builder.AddAttribute(175, "class", "sidebar-log-content");
				__builder.AddAttribute(176, "id", "sidebar-log-content");
				if (GameState.RecentLog != null)
				{
					foreach (GameLogEntryDto item3 in GetFilteredLog())
					{
						__builder.OpenElement(177, "div");
						__builder.AddAttribute(178, "class", "sidebar-log-entry " + GetSidebarLogClass(item3.ActionType));
						__builder.OpenElement(179, "span");
						__builder.AddAttribute(180, "class", "sidebar-log-turn");
						__builder.AddContent(181, "[");
						__builder.AddContent(182, item3.TurnNumber);
						__builder.AddContent(183, "]");
						__builder.CloseElement();
						__builder.AddMarkupContent(184, "\n                                    ");
						__builder.OpenElement(185, "span");
						__builder.AddAttribute(186, "class", "sidebar-log-msg");
						__builder.AddContent(187, item3.Message);
						__builder.CloseElement();
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(188, "\n                ");
				__builder.OpenElement(189, "div");
				__builder.AddAttribute(190, "class", "sidebar-actions");
				if (GameState.CanUndo)
				{
					__builder.OpenElement(191, "button");
					__builder.AddAttribute(192, "class", "sidebar-btn");
					__builder.AddAttribute(193, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)UndoLastAction));
					__builder.AddAttribute(194, "title", "Undo");
					__builder.AddContent(195, "Undo");
					__builder.CloseElement();
				}
				__builder.OpenElement(196, "button");
				__builder.AddAttribute(197, "class", "sidebar-btn sidebar-btn-look");
				__builder.AddAttribute(198, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ToggleTableMode));
				__builder.AddAttribute(199, "title", "Switch between the classic panel look and a play-mat table look");
				__builder.AddContent(200, tableMode ? "Classic look" : "Table look");
				__builder.CloseElement();
				if (!IsDiscardPhase)
				{
					__builder.OpenElement(201, "button");
					__builder.AddAttribute(202, "class", "sidebar-btn sidebar-btn-end");
					__builder.AddAttribute(203, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PassTurn));
					__builder.AddAttribute(204, "disabled", !IsMyTurn);
					__builder.AddAttribute(205, "title", "End Turn");
					__builder.AddContent(206, "End Turn");
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(207, "div");
			__builder.AddAttribute(208, "class", "bottom-panel");
			__builder.OpenComponent<ControlBar>(209);
			__builder.AddComponentParameter(210, "TurnNumber", RuntimeHelpers.TypeCheck(GameState.TurnNumber));
			__builder.AddComponentParameter(211, "CurrentPhase", RuntimeHelpers.TypeCheck(GameState.CurrentPhase));
			__builder.AddComponentParameter(212, "IsMyTurn", RuntimeHelpers.TypeCheck(IsMyTurn));
			__builder.AddComponentParameter(213, "IsDiscardPhase", RuntimeHelpers.TypeCheck(IsDiscardPhase));
			__builder.AddComponentParameter(214, "CanUndo", RuntimeHelpers.TypeCheck(GameState.CanUndo));
			__builder.AddComponentParameter(215, "UndoDescription", RuntimeHelpers.TypeCheck(GameState.UndoDescription));
			__builder.AddComponentParameter(216, "GameLog", RuntimeHelpers.TypeCheck(GameState.RecentLog));
			__builder.AddComponentParameter(217, "AISuggestions", RuntimeHelpers.TypeCheck(AISuggestions));
			__builder.AddComponentParameter(218, "OnEndTurn", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)PassTurn)));
			__builder.AddComponentParameter(219, "OnUndo", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)UndoLastAction)));
			__builder.AddComponentParameter(220, "OnRequestAI", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)RequestAISuggestions)));
			__builder.AddComponentParameter(221, "OnCardManipulation", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<ControlBar.CardManipulationRequest, Task>)HandleCardManipulation)));
			__builder.AddComponentParameter(222, "OnResetGame", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleResetGame)));
			__builder.AddComponentParameter(223, "OnSimulateTurn", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleSimulateTurn)));
			__builder.AddComponentParameter(224, "ShowSimulateTurn", RuntimeHelpers.TypeCheck(ShowSimulateTurn));
			__builder.AddComponentParameter(225, "IsSimulating", RuntimeHelpers.TypeCheck(IsSimulating));
			__builder.AddComponentParameter(226, "OnFeedback", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)OpenFeedbackDialog)));
			__builder.AddComponentParameter(227, "OnRulesLookup", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnRulesLookup)));
			__builder.AddComponentParameter(228, "OnShowKeyboardGuide", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
			{
				ShowKeyboardGuide = true;
			})));
			__builder.AddComponentParameter(229, "SuppressFeedbackCallout", RuntimeHelpers.TypeCheck(IsReplayMode));
			__builder.AddComponentReferenceCapture(230, (object __value) =>
			{
				controlBarRef = (ControlBar)__value;
			});
			__builder.CloseComponent();
			if (CurrentPlayer != null && CurrentPlayer.Hand != null)
			{
				__builder.OpenComponent<HandArea>(231);
				__builder.AddComponentParameter(232, "Cards", RuntimeHelpers.TypeCheck(CurrentPlayer.Hand));
				__builder.AddComponentParameter(233, "OwnerName", RuntimeHelpers.TypeCheck(IsSpectator ? CurrentPlayer.HeroName : null));
				__builder.AddComponentParameter(234, "IsDiscardPhase", RuntimeHelpers.TypeCheck(IsDiscardPhase));
				__builder.AddComponentParameter(235, "HandSizeLimit", RuntimeHelpers.TypeCheck(GetHandSizeLimit()));
				__builder.AddComponentParameter(236, "OnCardHover", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<(CardDto, double, double)>)OnCardHover)));
				__builder.AddComponentParameter(237, "OnCardClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<(CardDto, double, double)>)OnHandCardClick)));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			__builder.OpenComponent<FeedbackDialog>(238);
			__builder.AddComponentParameter(239, "IsOpen", RuntimeHelpers.TypeCheck(ShowFeedbackDialog));
			__builder.AddComponentParameter(240, "GameId", RuntimeHelpers.TypeCheck(GameId));
			__builder.AddComponentParameter(241, "GameState", RuntimeHelpers.TypeCheck(GameState));
			__builder.AddComponentParameter(242, "FrameIndex", RuntimeHelpers.TypeCheck(FeedbackFrameIndex));
			__builder.AddComponentParameter(243, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
			{
				ShowFeedbackDialog = false;
			})));
			__builder.CloseComponent();
			__builder.OpenComponent<CardContextMenu>(244);
			__builder.AddComponentParameter(245, "Card", RuntimeHelpers.TypeCheck(ContextMenuCard));
			__builder.AddComponentParameter(246, "Actions", RuntimeHelpers.TypeCheck(ContextMenuActions));
			__builder.AddComponentParameter(247, "IsVisible", RuntimeHelpers.TypeCheck(ShowContextMenu));
			__builder.AddComponentParameter(248, "PositionX", RuntimeHelpers.TypeCheck(ContextMenuX));
			__builder.AddComponentParameter(249, "PositionY", RuntimeHelpers.TypeCheck(ContextMenuY));
			__builder.AddComponentParameter(250, "ShowDiscardOption", RuntimeHelpers.TypeCheck(ShowDiscardInContextMenu));
			__builder.AddComponentParameter(251, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)CloseContextMenu)));
			__builder.AddComponentParameter(252, "OnActionSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<PlayerAction, Task>)HandleContextAction)));
			__builder.AddComponentParameter(253, "OnDiscard", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)HandleCardDiscard)));
			__builder.CloseComponent();
			__builder.OpenComponent<GameCardPreview>(254);
			__builder.AddComponentParameter(255, "Card", RuntimeHelpers.TypeCheck(PreviewCard));
			__builder.AddComponentParameter(256, "IsVisible", RuntimeHelpers.TypeCheck(ShowingPreview && !ShowContextMenu));
			__builder.AddComponentParameter(257, "PositionX", RuntimeHelpers.TypeCheck(PreviewX));
			__builder.AddComponentParameter(258, "PositionY", RuntimeHelpers.TypeCheck(PreviewY));
			__builder.AddComponentParameter(259, "ViewportWidth", RuntimeHelpers.TypeCheck(_viewportWidth));
			__builder.AddComponentParameter(260, "ViewportHeight", RuntimeHelpers.TypeCheck(_viewportHeight));
			__builder.AddComponentParameter(261, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)ClosePreview)));
			__builder.CloseComponent();
			if (!IsReplayMode && GameState.PendingDecision != null && !ControlsPendingDecision)
			{
				__builder.OpenElement(262, "div");
				__builder.AddAttribute(263, "class", "waiting-for-player");
				__builder.AddMarkupContent(264, "<div class=\"waiting-spinner\"></div>\n                ");
				__builder.OpenElement(265, "span");
				__builder.AddContent(266, "Waiting for ");
				__builder.OpenElement(267, "strong");
				__builder.AddContent(268, PendingDecisionOwnerName);
				__builder.CloseElement();
				__builder.AddContent(269, "...");
				__builder.CloseElement();
				__builder.AddMarkupContent(270, "\n                ");
				__builder.OpenElement(271, "span");
				__builder.AddAttribute(272, "class", "waiting-prompt");
				__builder.AddContent(273, GameState.PendingDecision.Prompt);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (!IsReplayMode && ControlsPendingDecision)
			{
				__builder.OpenComponent<InterruptSelectionPanel>(274);
				__builder.AddComponentParameter(275, "PendingDecision", RuntimeHelpers.TypeCheck(GameState.PendingDecision));
				__builder.AddComponentParameter(276, "AvailableCards", RuntimeHelpers.TypeCheck(CurrentPlayer?.Hand ?? new List<CardDto>()));
				__builder.AddComponentParameter(277, "ResourceAbilities", RuntimeHelpers.TypeCheck(CurrentPlayer?.AvailableResourceAbilities ?? new List<ResourceAbilityDto>()));
				__builder.AddComponentParameter(278, "OnInterruptSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<InterruptDecision, Task>)HandleInterruptDecision)));
				__builder.CloseComponent();
				if (!_boardTargetChoiceActive && GameState.PendingDecision?.DecisionId != _answeredCardChoiceDecisionId)
				{
					__builder.OpenComponent<CardChoicePanel>(279);
					__builder.AddComponentParameter(280, "PendingDecision", RuntimeHelpers.TypeCheck(GameState.PendingDecision));
					__builder.AddComponentParameter(281, "GameState", RuntimeHelpers.TypeCheck(GameState));
					__builder.AddComponentParameter(282, "OnChoiceSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)HandleCardChoiceSelected)));
					__builder.CloseComponent();
				}
				__builder.OpenComponent<VillainPhasePanel>(283);
				__builder.AddComponentParameter(284, "PendingDecision", RuntimeHelpers.TypeCheck(GameState.PendingDecision));
				__builder.AddComponentParameter(285, "OnContinue", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleVillainPhaseContinue)));
				__builder.AddComponentParameter(286, "OnInterrupt", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)HandleInterruptSelected)));
				__builder.CloseComponent();
				__builder.OpenComponent<MulliganPanel>(287);
				__builder.AddComponentParameter(288, "PendingDecision", RuntimeHelpers.TypeCheck(GameState.PendingDecision));
				__builder.AddComponentParameter(289, "Hand", RuntimeHelpers.TypeCheck(CurrentPlayer?.Hand));
				__builder.AddComponentParameter(290, "OnMulligan", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<List<string>, Task>)HandleMulligan)));
				__builder.CloseComponent();
			}
			__builder.OpenComponent<ResourcePaymentModal>(291);
			__builder.AddComponentParameter(292, "IsOpen", RuntimeHelpers.TypeCheck(ShowPaymentModal));
			__builder.AddComponentParameter(293, "CardToPlay", RuntimeHelpers.TypeCheck(CardBeingPaid));
			__builder.AddComponentParameter(294, "AvailableCards", RuntimeHelpers.TypeCheck(CurrentPlayer?.Hand ?? new List<CardDto>()));
			__builder.AddComponentParameter(295, "ResourceAbilities", RuntimeHelpers.TypeCheck(CurrentPlayer?.AvailableResourceAbilities ?? new List<ResourceAbilityDto>()));
			__builder.AddComponentParameter(296, "PlayerIsStunned", RuntimeHelpers.TypeCheck(CurrentPlayer?.Stunned ?? false));
			__builder.AddComponentParameter(297, "PlayerIsConfused", RuntimeHelpers.TypeCheck(CurrentPlayer?.Confused ?? false));
			__builder.AddComponentParameter(298, "OnConfirm", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<PaymentSelection, Task>)OnPaymentConfirmed)));
			__builder.AddComponentParameter(299, "OnCancel", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)OnPaymentCancelled)));
			__builder.CloseComponent();
			__builder.OpenComponent<DeckViewerModal>(300);
			__builder.AddComponentParameter(301, "IsVisible", RuntimeHelpers.TypeCheck(ShowDeckViewer));
			__builder.AddComponentParameter(302, "PlayerDeck", RuntimeHelpers.TypeCheck(GetPlayerDeckCards()));
			__builder.AddComponentParameter(303, "PlayerDiscard", RuntimeHelpers.TypeCheck(GetPlayerDiscardCards()));
			__builder.AddComponentParameter(304, "EncounterDeck", RuntimeHelpers.TypeCheck(GetEncounterDeckCards()));
			__builder.AddComponentParameter(305, "EncounterDiscard", RuntimeHelpers.TypeCheck(GetEncounterDiscardCards()));
			__builder.AddComponentParameter(306, "SetAside", RuntimeHelpers.TypeCheck(GameState?.SetAside ?? new List<SetAsideGroupDto>()));
			__builder.AddComponentParameter(307, "SenseDeck", RuntimeHelpers.TypeCheck(CurrentPlayer?.SenseDeck ?? new List<CardDto>()));
			__builder.AddComponentParameter(308, "VictoryDisplay", RuntimeHelpers.TypeCheck(GameState?.VictoryDisplay ?? new List<CardDto>()));
			__builder.AddComponentParameter(309, "InvocationDiscard", RuntimeHelpers.TypeCheck(CurrentPlayer?.InvocationDiscards ?? new List<CardDto>()));
			__builder.AddComponentParameter(310, "InitialTab", RuntimeHelpers.TypeCheck(CurrentDeckViewerTab));
			__builder.AddComponentParameter(311, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)CloseDeckViewer)));
			__builder.AddComponentParameter(312, "OnCardSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<CardDto>)HandleDeckViewerCardSelected)));
			__builder.CloseComponent();
			__builder.OpenComponent<KeyboardGuide>(313);
			__builder.AddComponentParameter(314, "IsVisible", RuntimeHelpers.TypeCheck(ShowKeyboardGuide));
			__builder.AddComponentParameter(315, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
			{
				ShowKeyboardGuide = false;
			})));
			__builder.CloseComponent();
			if (!IsReplayMode)
			{
				__builder.OpenComponent<AcknowledgmentOverlay>(316);
				__builder.AddComponentParameter(317, "PendingAcknowledgment", RuntimeHelpers.TypeCheck(GameState.PendingAcknowledgment));
				__builder.AddComponentParameter(318, "OnContinue", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleAcknowledgmentContinue)));
				__builder.CloseComponent();
				__builder.OpenComponent<DiscardPhaseModal>(319);
				__builder.AddComponentParameter(320, "IsVisible", RuntimeHelpers.TypeCheck(IsDiscardPhase));
				__builder.AddComponentParameter(321, "Hand", RuntimeHelpers.TypeCheck(CurrentPlayer?.Hand));
				__builder.AddComponentParameter(322, "HandSizeLimit", RuntimeHelpers.TypeCheck(GetHandSizeLimit()));
				__builder.AddComponentParameter(323, "OnDiscard", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<List<string>, Task>)HandleDiscardPhaseComplete)));
				__builder.CloseComponent();
			}
			if (GameState.GameOver && !IsReplayMode)
			{
				if (!GameOverAcknowledged)
				{
					__builder.OpenElement(324, "div");
					__builder.AddAttribute(325, "class", "game-over-banner " + (IsVictory ? "victory" : "defeat"));
					__builder.OpenElement(326, "div");
					__builder.AddAttribute(327, "class", "banner-title");
					__builder.AddContent(328, IsVictory ? "VICTORY" : "DEFEAT");
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(GameState.ResultMessage))
					{
						__builder.OpenElement(329, "div");
						__builder.AddAttribute(330, "class", "banner-message");
						__builder.AddContent(331, GameState.ResultMessage);
						__builder.CloseElement();
					}
					__builder.OpenElement(332, "div");
					__builder.AddAttribute(333, "class", "banner-log");
					foreach (string item4 in GetGameLogMessages().TakeLast(5))
					{
						__builder.OpenElement(334, "div");
						__builder.AddAttribute(335, "class", "banner-log-line");
						__builder.AddContent(336, item4);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(337, "\n                    ");
					__builder.OpenElement(338, "button");
					__builder.AddAttribute(339, "class", "banner-continue");
					__builder.AddAttribute(340, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						GameOverAcknowledged = true;
					}));
					__builder.AddContent(341, "Continue");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				else if (ShowDetailedStats && GameState.GameStats != null)
				{
					if (!ShowGameBoard)
					{
						__builder.OpenElement(342, "div");
						__builder.AddAttribute(343, "class", "game-over-overlay");
						__builder.OpenElement(344, "div");
						__builder.AddAttribute(345, "class", "game-over-modal-large");
						__builder.OpenComponent<GameStatsDisplay>(346);
						__builder.AddComponentParameter(347, "Stats", RuntimeHelpers.TypeCheck(GameState.GameStats));
						__builder.AddComponentParameter(348, "OnReturnToLobby", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							NavigationManager.NavigateTo("/test");
						})));
						__builder.AddComponentParameter(349, "ShowGameBoard", RuntimeHelpers.TypeCheck(ShowGameBoard));
						__builder.AddComponentParameter(350, "ToggleGameBoard", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							ShowGameBoard = !ShowGameBoard;
						})));
						__builder.CloseComponent();
						__builder.CloseElement();
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(351, "div");
						__builder.AddAttribute(352, "class", "game-over-overlay-transparent");
						__builder.OpenElement(353, "div");
						__builder.AddAttribute(354, "class", "gameboard-view-controls");
						__builder.OpenElement(355, "button");
						__builder.AddAttribute(356, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							ShowGameBoard = false;
						}));
						__builder.AddAttribute(357, "class", "btn-secondary");
						__builder.AddMarkupContent(358, "\n                                Back to Stats\n                            ");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.CloseElement();
					}
				}
				else
				{
					__builder.OpenComponent<PostGameRouter>(359);
					__builder.AddComponentParameter(360, "GameSessionId", RuntimeHelpers.TypeCheck(GameId));
					__builder.AddComponentParameter(361, "IsVictory", RuntimeHelpers.TypeCheck(IsVictory));
					__builder.AddComponentParameter(362, "HeroName", RuntimeHelpers.TypeCheck(PgrHeroName));
					__builder.AddComponentParameter(363, "VillainName", RuntimeHelpers.TypeCheck(PgrVillainName));
					__builder.AddComponentParameter(364, "Difficulty", "");
					__builder.AddComponentParameter(365, "Turns", RuntimeHelpers.TypeCheck(GameState.TurnNumber));
					__builder.AddComponentParameter(366, "HeroHealthRemaining", RuntimeHelpers.TypeCheck(PgrHeroHealth));
					__builder.AddComponentParameter(367, "MaxHeroHealth", RuntimeHelpers.TypeCheck(PgrMaxHeroHealth));
					__builder.AddComponentParameter(368, "VillainHealthPercent", RuntimeHelpers.TypeCheck(PgrVillainHpPct));
					__builder.AddComponentParameter(369, "HasDetailedStats", RuntimeHelpers.TypeCheck(GameState.GameStats != null));
					__builder.AddComponentParameter(370, "ResultMessage", RuntimeHelpers.TypeCheck(GameState.ResultMessage));
					__builder.AddComponentParameter(371, "RecentLog", RuntimeHelpers.TypeCheck(GameState.RecentLog ?? new List<GameLogEntryDto>()));
					__builder.AddComponentParameter(372, "OnViewDetailedStats", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						ShowDetailedStats = true;
						StateHasChanged();
					})));
					__builder.CloseComponent();
				}
			}
		}
		__builder.OpenElement(373, "div");
		__builder.AddAttribute(374, "class", "mobile-log-viewer");
		__builder.OpenComponent<GameLogViewer>(375);
		__builder.AddComponentParameter(376, "GameLog", RuntimeHelpers.TypeCheck(GetGameLogMessages()));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(377, "\n\n\n\n");
		__builder.AddMarkupContent(378, "<style>\n    /* Spectator Mode Banner */\n    .spectator-banner {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        z-index: 1000;\n        background: var(--surface-base);\n        backdrop-filter: blur(20px);\n        -webkit-backdrop-filter: blur(20px);\n        border-bottom: 0.5px solid var(--border-default);\n        color: var(--text-primary);\n        padding: 8px 16px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        gap: 8px;\n        font-family: var(--font-system);\n        font-weight: 600;\n        font-size: 0.9rem;\n    }\n\n    .spectator-banner .spectator-icon {\n        font-size: 1.1rem;\n    }\n\n    .game-board {\n        width: 100%;\n        max-width: 100vw;\n        height: 100vh;\n        background: #1a1a1c;\n        box-sizing: border-box;\n        overflow: hidden;\n        font-family: var(--font-system);\n        /* Flex column so .board-layout fills whatever is left after the phase\n           banner — the old fixed calc(100vh - panel) ignored the banner's\n           height and pushed the player board under the fixed hand panel. */\n        display: flex;\n        flex-direction: column;\n\n        /* Adaptive board scale: on short viewports the cards shrink instead of\n           forcing the player to zoom the browser out. Every zone/hand card size\n           derives from these variables (PlayerBoardArea, HandArea). */\n        --board-card-w: clamp(48px, 7.8vh, 68px);\n        --board-card-h: calc(var(--board-card-w) * 1.41);\n        /* Minions carry far more overlay chrome than any other board card (HP/SCH/ATK,\n           status chips, keyword strip, counters, boost tuck), so they get their own\n           larger scale — a minion at --board-card-w was unreadable once a few of those\n           stacked up. Still well under the villain card so several fit a row. */\n        --minion-card-w: clamp(68px, 10.6vh, 96px);\n        /* Allies carry the same overlay load as minions — three stats, status chips,\n           counters, attachment stack — on what was the plain board-card footprint, so the\n           stat bar wrapped to two rows and ate a third of the art. Sized just under the\n           minion scale: readable, but several still fit a row. */\n        --ally-card-w: clamp(62px, 9.6vh, 88px);\n        --hand-card-w: clamp(66px, 11.2vh, 95px);\n        --hand-card-h: calc(var(--hand-card-w) * 1.4);\n        /* Real bottom-panel height (control bar ~46px + hand header/padding\n           ~40px + hand cards). The old fixed 290px reserve left ~75px of dead\n           space between the player board and the hand. */\n        --bottom-panel-height: calc(var(--hand-card-h) + 88px);\n    }\n\n    /* The shared MainLayout adds a footer + .page/main/.content wrappers with\n       min-height: 100vh that push the document past the viewport. Lock the entire\n       ancestor chain to the viewport and hide the footer whenever the game\n       board is rendered. */\n    html:has(.game-board),\n    body:has(.game-board) {\n        overflow: hidden !important;\n        height: 100vh !important;\n        max-height: 100vh !important;\n        margin: 0 !important;\n    }\n\n    body:has(.game-board) .page,\n    body:has(.game-board) main,\n    body:has(.game-board) main.full-width,\n    body:has(.game-board) .content {\n        min-height: 0 !important;\n        height: 100vh !important;\n        max-height: 100vh !important;\n        overflow: hidden !important;\n    }\n\n    body:has(.game-board) > footer,\n    body:has(.game-board) footer.footer,\n    body:has(.game-board) footer {\n        display: none !important;\n    }\n\n    /* Main layout: board + sidebar. Fills the space between the phase banner\n       above and the fixed bottom panel (reserved via margin) below. */\n    .board-layout {\n        display: flex;\n        flex: 1 1 auto;\n        min-height: 0;\n        margin-bottom: var(--bottom-panel-height, 290px);\n    }\n\n    .board-main {\n        flex: 1;\n        min-width: 0;\n        padding: 6px 8px 0 8px;\n        margin-right: 280px;\n        overflow: hidden;\n        display: flex;\n        flex-direction: column;\n        /* Villain pinned top, player pinned bottom. We use margin-top:auto on the player\n           section (below) rather than justify-content:space-between so the draggable\n           divider can sit directly beneath the villain area without floating. */\n        gap: 4px;\n        transition: margin-right 0.2s ease;\n    }\n\n    /* When the player collapses the right sidebar, reclaim the 280px of board space. */\n    .board-main.sidebar-collapsed {\n        margin-right: 36px;\n    }\n\n    /* Player section keeps its natural content height, pinned to the bottom\n       (just above the hand panel) via the auto top margin. When it outgrows\n       the space (lots of upgrades/allies), it scrolls internally instead of\n       being clipped — and it can never crush the villain area below ~148px.\n       The identity card is sticky inside this scroller (see PlayerBoardArea)\n       so the hero stays visible no matter how much is in play. */\n    .board-main > .my-player-section {\n        flex: 0 0 auto;\n        display: flex;\n        flex-direction: column;\n        margin-top: auto;\n        min-height: 0;\n        /* Leave the villain area ~300px when there's room; degrade to an even\n           split in short embeds (replay viewer, sim modal) instead of letting\n           either side collapse to nothing. */\n        max-height: max(50%, calc(100% - 300px));\n        overflow-y: auto;\n    }\n\n    .board-main > .my-player-section > .player-board-area {\n        flex: 0 0 auto;\n    }\n\n    /* VillainArea sizes to content but can shrink-and-scroll if needed.\n     * Why flex: 0 1 auto instead of 0 0 auto:\n     *   When the villain has attachments (or lots of minions / side\n     *   schemes), the natural villain-area height grows. Without\n     *   flex-shrink, board-main's space-between layout fails over to\n     *   flex-start packing once villain + player exceed the container\n     *   — player overflows past the bottom and gets clipped by\n     *   .board-main's overflow:hidden, which is what was \"pushing the\n     *   player section back under the hand.\"\n     *   With flex-shrink: 1 (the \"1\" in 0 1 auto) + min-height: 0 +\n     *   overflow-y: auto, the villain area gives up height first and\n     *   scrolls internally, leaving the player section fully visible. */\n    .board-main > .villain-area {\n        /* flex-GROW 1: leftover vertical space used to pool as a large empty\n         * band between the villain and player panels (player feedback). Let\n         * the villain zone absorb it instead — that's where minions and side\n         * schemes appear during play — so the two panels meet at the thin\n         * resizer divider. Shrink behavior (the \"1\" middle term) unchanged. */\n        flex: 1 1 auto;\n        min-height: 0;\n        overflow-y: auto;\n        overflow-x: hidden;\n    }\n\n    /* ── Resizable villain / player split ──────────────────────────────────\n     * The divider lets players reallocate vertical space (the villain area\n     * shrinks first by default and could get cramped when it holds lots of\n     * content). Dragging it makes board-resize.js set --villain-pane-height on\n     * .board-main; the [style*=...] rules below then give the villain a fixed,\n     * user-chosen height (scrolling internally) and let the player area take the\n     * remaining space and scroll, still anchored above the hand. With no variable\n     * set, the automatic shrink-to-fit behavior above is unchanged. */\n    .board-resizer {\n        flex: 0 0 12px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        cursor: row-resize;\n        margin: -4px 0;\n        touch-action: none;\n        z-index: 5;\n    }\n    .board-resizer-grip {\n        width: 44px;\n        height: 4px;\n        border-radius: 2px;\n        background: var(--border-default);\n        transition: background 0.15s ease, width 0.15s ease;\n        /* Two gentle pulses shortly after the board loads so players discover\n           the villain/player split is draggable. */\n        animation: resizer-hint 1.5s ease-in-out 1.5s 2 backwards;\n    }\n\n    @keyframes resizer-hint {\n        0%, 100% { background: var(--border-default); width: 44px; }\n        50%      { background: var(--marvel-gold); width: 80px; }\n    }\n    .board-resizer:hover .board-resizer-grip {\n        background: var(--marvel-gold);\n        width: 72px;\n    }\n    body.board-resizing,\n    body.board-resizing * {\n        cursor: row-resize !important;\n        user-select: none !important;\n    }\n\n    .board-main[style*=\"--villain-pane-height\"] > .villain-area {\n        flex: 0 0 var(--villain-pane-height);\n        max-height: var(--villain-pane-height);\n    }\n    .board-main[style*=\"--villain-pane-height\"] > .my-player-section {\n        flex: 1 1 auto;\n        min-height: 0;\n        overflow-y: auto;\n        justify-content: flex-end;\n        margin-top: 0;\n    }\n\n    /* Right Sidebar */\n    .board-sidebar {\n        position: fixed;\n        top: 0;\n        right: 0;\n        width: 280px;\n        height: calc(100vh - var(--bottom-panel-height, 290px));\n        background: var(--surface-base);\n        border-left: 1px solid var(--border-default);\n        display: flex;\n        flex-direction: column;\n        overflow: hidden;\n        z-index: 901;\n        transition: width 0.2s ease;\n    }\n\n    .board-sidebar.collapsed {\n        width: 36px;\n    }\n\n    /* Toggle chevron — tabbed out of the sidebar's inner-left edge so it sits on the\n     * boundary between sidebar and board. Keeps it well away from the auth/connection\n     * icons in the top-right corner. */\n    .sidebar-toggle {\n        position: absolute;\n        top: 14px;\n        left: -14px;\n        width: 22px;\n        height: 38px;\n        border: 0.5px solid var(--border-default);\n        border-right: none;\n        background: var(--surface-input);\n        color: var(--text-secondary);\n        border-radius: 6px 0 0 6px;\n        cursor: pointer;\n        font-family: var(--font-system);\n        font-weight: 700;\n        font-size: 0.85rem;\n        line-height: 1;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        padding: 0;\n        z-index: 902;\n        box-shadow: -2px 0 6px rgba(0, 0, 0, 0.3);\n    }\n    .sidebar-toggle:hover {\n        background: var(--surface-hover);\n        color: var(--text-primary);\n    }\n    .sidebar-rail-label {\n        margin-top: 70px;\n        writing-mode: vertical-rl;\n        transform: rotate(180deg);\n        text-align: center;\n        color: var(--text-tertiary);\n        font-size: 0.7rem;\n        font-weight: 600;\n        text-transform: uppercase;\n        letter-spacing: 0.1em;\n        cursor: pointer;\n        padding: 8px 0;\n    }\n    .sidebar-rail-label:hover {\n        color: var(--text-primary);\n    }\n\n    .sidebar-status {\n        padding: 16px;\n        border-bottom: 1px solid var(--border-default);\n        display: flex;\n        flex-direction: column;\n        gap: 8px;\n    }\n\n    .sidebar-turn {\n        font-size: 1.1rem;\n        font-weight: 700;\n        color: var(--text-primary);\n    }\n\n    .sidebar-phase {\n        font-size: 0.85rem;\n        font-weight: 600;\n        padding: 4px 12px;\n        border-radius: 12px;\n        text-align: center;\n        background: var(--surface-input);\n        color: var(--text-secondary);\n    }\n\n    .sidebar-phase-player {\n        background: rgba(63, 185, 80, 0.15);\n        color: var(--color-success);\n    }\n\n    .sidebar-phase-villain {\n        background: rgba(248, 81, 73, 0.15);\n        color: var(--color-danger);\n    }\n\n    .sidebar-your-turn {\n        font-size: 0.8rem;\n        font-weight: 600;\n        padding: 4px 12px;\n        border-radius: 12px;\n        text-align: center;\n        background: rgba(63, 185, 80, 0.15);\n        color: var(--color-success);\n    }\n\n    .sidebar-log {\n        flex: 1;\n        display: flex;\n        flex-direction: column;\n        overflow: hidden;\n    }\n\n    .sidebar-log-header {\n        padding: 10px 16px;\n        font-size: 0.8rem;\n        font-weight: 600;\n        color: var(--text-tertiary);\n        text-transform: uppercase;\n        letter-spacing: 0.05em;\n        border-bottom: 1px solid var(--border-default);\n    }\n\n    .sidebar-log-content {\n        flex: 1;\n        overflow-y: auto;\n        padding: 8px 12px;\n    }\n\n    .sidebar-log-entry {\n        padding: 4px 0;\n        font-size: 0.75rem;\n        color: var(--text-secondary);\n        border-left: 2px solid transparent;\n        padding-left: 8px;\n        line-height: 1.3;\n    }\n\n    .sidebar-log-entry.log-damage {\n        border-left-color: var(--color-danger);\n    }\n\n    .sidebar-log-entry.log-heal {\n        border-left-color: var(--color-success);\n    }\n\n    .sidebar-log-entry.log-action {\n        border-left-color: var(--color-info);\n    }\n\n    .sidebar-log-turn {\n        color: var(--text-quaternary);\n        margin-right: 4px;\n    }\n\n    .sidebar-log-msg {\n        color: var(--text-secondary);\n    }\n\n    .sidebar-actions {\n        padding: 12px 16px;\n        border-top: 1px solid var(--border-default);\n        display: flex;\n        gap: 8px;\n    }\n\n    .sidebar-btn {\n        flex: 1;\n        padding: 8px 12px;\n        border: 1px solid var(--border-default);\n        border-radius: var(--radius-md);\n        background: var(--surface-input);\n        color: var(--text-primary);\n        font-size: 0.8rem;\n        font-weight: 600;\n        cursor: pointer;\n        transition: background 0.15s;\n    }\n\n    .sidebar-btn:hover:not(:disabled) {\n        background: var(--surface-hover);\n    }\n\n    .sidebar-btn:disabled {\n        opacity: 0.4;\n        cursor: not-allowed;\n    }\n\n    .sidebar-btn-end {\n        background: rgba(63, 185, 80, 0.15);\n        border-color: rgba(63, 185, 80, 0.3);\n        color: var(--color-success);\n    }\n\n    .sidebar-btn-end:hover:not(:disabled) {\n        background: rgba(63, 185, 80, 0.25);\n    }\n\n    /* ── Table look ─────────────────────────────────────────────────────────\n     * Alternate skin: felt play-mat background, unboxed zones, card drop\n     * shadows, gently fanned hand. Purely cosmetic — same DOM, same layout\n     * math, toggled from the sidebar and persisted per player. */\n    .game-board.table-mode {\n        background:\n            radial-gradient(ellipse 120% 90% at 50% 20%, rgba(46, 92, 62, 0.55) 0%, rgba(24, 52, 35, 0.6) 45%, rgba(10, 24, 16, 0.75) 100%),\n            #0c1a12;\n    }\n    .table-mode .board-main > .villain-area,\n    .table-mode .my-player-section .player-board-area {\n        background: rgba(0, 0, 0, 0.22);\n        border-color: rgba(255, 255, 255, 0.07);\n        box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.03);\n    }\n    .table-mode .card-group {\n        background: transparent;\n        border: 1px dashed rgba(255, 255, 255, 0.06);\n    }\n    .table-mode .board-card,\n    .table-mode .minion-card,\n    .table-mode .obligation-card,\n    .table-mode .environment-card,\n    .table-mode .hand-card {\n        box-shadow: 0 4px 10px rgba(0, 0, 0, 0.55);\n    }\n    .table-mode .bottom-panel {\n        background: rgba(8, 16, 11, 0.88);\n        backdrop-filter: blur(10px);\n        border-top-color: rgba(255, 255, 255, 0.08);\n    }\n    .table-mode .hand-area { background: transparent; }\n    .table-mode .board-sidebar {\n        background: rgba(8, 16, 11, 0.92);\n        border-left-color: rgba(255, 255, 255, 0.08);\n    }\n    /* Gently fanned hand: cards overlap and tilt like held cards; hovering\n       straightens and lifts the card. */\n    .table-mode .hand-cards { align-items: flex-end; }\n    .table-mode .hand-card-wrapper { margin: 0 -7px; transform-origin: 50% 115%; }\n    .table-mode .hand-card-wrapper:nth-child(odd)  { transform: rotate(-1.6deg) translateY(2px); }\n    .table-mode .hand-card-wrapper:nth-child(even) { transform: rotate(1.6deg); }\n    .table-mode .hand-card-wrapper:hover {\n        transform: translateY(-22px) scale(1.1) rotate(0deg);\n        z-index: 10;\n    }\n\n    /* Unified bottom panel: control bar + hand */\n    .bottom-panel {\n        position: fixed;\n        bottom: 0;\n        left: 0;\n        right: 280px;\n        z-index: 900;\n        background: var(--surface-base);\n        border-top: 1px solid var(--border-default);\n        display: flex;\n        flex-direction: column;\n    }\n\n    /* ===== Targeting focus (mobile plan M3) =====\n     *\n     * While a target selection is active, cards that are NOT valid targets\n     * recede so the pulsing .targetable ones (styled in VillainArea /\n     * PlayerBoardArea) pop — the .target-invalid half of the mobile.css\n     * Phase 4 primitives, wired board-wide. Cards stay clickable; this is\n     * visual guidance only. Applies on desktop too, but it's what makes\n     * target picking survivable on a phone. */\n    .game-board.targeting-active :is(.minion-card,\n                                     .board-card,\n                                     .environment-card,\n                                     .attachment-card,\n                                     .obligation-card,\n                                     .collection-card,\n                                     .featured-slot):not(.targetable):not(.targeted) {\n        opacity: 0.4;\n        filter: grayscale(0.5);\n        transition: opacity 0.2s ease, filter 0.2s ease;\n    }\n\n    .game-board.spectator-mode {\n        padding-top: 50px;\n    }\n\n    /* NOTE: no pointer-events games on .game-board while the hover preview is\n       up. A previous \".preview-active > * { pointer-events: auto }\" rule\n       out-specificity'd the pointer-events:none on full-screen decision\n       overlays (villain phase, interrupts, ...), so showing the preview made\n       the transparent overlay swallow the mouse, which un-hovered the card,\n       which hid the preview — an enter/leave loop that flickered ~40x/sec. */\n\n    /* Game Status Bar */\n    .game-status-bar {\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        gap: 32px;\n        background: var(--surface-base);\n        backdrop-filter: blur(20px);\n        -webkit-backdrop-filter: blur(20px);\n        border-bottom: 0.5px solid var(--border-default);\n        padding: 12px 20px;\n        margin: -10px -10px 16px -10px;\n        position: sticky;\n        top: 0;\n        z-index: 100;\n    }\n\n    .status-item {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n        padding: 8px 16px;\n        background: var(--surface-input);\n        border-radius: var(--radius-md);\n        border: 0.5px solid var(--border-default);\n        transition: background 0.2s ease;\n    }\n\n    .status-item:hover {\n        background: rgba(255, 255, 255, 0.08);\n    }\n\n    .status-label {\n        color: var(--text-tertiary);\n        font-size: 0.75rem;\n        letter-spacing: 0.04em;\n        font-weight: 600;\n    }\n\n    .status-value {\n        color: var(--text-primary);\n        font-size: 1.1rem;\n        font-weight: 600;\n    }\n\n    .turn-counter .status-value {\n        color: var(--color-info);\n        font-size: 1.3rem;\n    }\n\n    .phase-indicator.phase-player {\n        background: var(--color-info-bg);\n        border-color: var(--color-info-border);\n    }\n\n    .phase-indicator.phase-player .status-value {\n        color: var(--color-info);\n    }\n\n    .phase-indicator.phase-villain {\n        background: var(--color-danger-bg);\n        border-color: var(--color-danger-border);\n    }\n\n    .phase-indicator.phase-villain .status-value {\n        color: var(--color-danger);\n    }\n\n    .active-player .status-value {\n        color: var(--color-success);\n    }\n\n    .loading-state {\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        min-height: 60vh;\n    }\n\n    .game-over-banner {\n        position: fixed;\n        top: 4rem;\n        left: 50%;\n        transform: translateX(-50%);\n        z-index: 1000;\n        max-width: 34rem;\n        width: calc(100% - 2rem);\n        background: rgba(13, 17, 23, 0.97);\n        border: 2px solid #6c757d;\n        border-radius: 12px;\n        padding: 1.1rem 1.4rem;\n        box-shadow: 0 8px 30px rgba(0, 0, 0, 0.7);\n        text-align: center;\n    }\n    .game-over-banner.victory { border-color: #2e7d4a; }\n    .game-over-banner.defeat { border-color: #c54040; }\n    .game-over-banner .banner-title { font-size: 1.4rem; font-weight: 800; letter-spacing: 0.08em; margin-bottom: 0.3rem; }\n    .game-over-banner.victory .banner-title { color: #5bd685; }\n    .game-over-banner.defeat .banner-title { color: #ff7676; }\n    .game-over-banner .banner-message { color: #e8eaed; margin-bottom: 0.6rem; font-size: 1rem; }\n    .game-over-banner .banner-log { text-align: left; background: rgba(0, 0, 0, 0.35); border-radius: 6px; padding: 0.5rem 0.7rem; margin-bottom: 0.75rem; max-height: 8rem; overflow-y: auto; }\n    .game-over-banner .banner-log-line { color: #9aa3af; font-size: 0.8rem; line-height: 1.35; }\n    .game-over-banner .banner-continue { background: #2a2f37; color: #e8eaed; border: 1px solid #3a414c; padding: 0.5rem 1.6rem; border-radius: 6px; cursor: pointer; font-size: 0.95rem; }\n    .game-over-banner .banner-continue:hover { background: #343b46; }\n\n    .game-over-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.6);\n        backdrop-filter: blur(20px);\n        -webkit-backdrop-filter: blur(20px);\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        z-index: 2000;\n    }\n\n    .game-over-overlay-transparent {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.3);\n        pointer-events: none;\n        z-index: 1999;\n    }\n\n    .gameboard-view-controls {\n        position: fixed;\n        top: 20px;\n        right: 20px;\n        pointer-events: auto;\n        z-index: 2001;\n    }\n\n    .gameboard-view-controls button {\n        padding: 10px 20px;\n        background: var(--color-success-bg);\n        color: var(--color-success);\n        border: 0.5px solid var(--color-success-border);\n        border-radius: var(--radius-md);\n        cursor: pointer;\n        font-family: var(--font-system);\n        font-size: 16px;\n        font-weight: 600;\n    }\n\n    .gameboard-view-controls button:hover {\n        background: rgba(52, 199, 89, 0.2);\n    }\n\n    .game-over-modal {\n        background: var(--surface-base);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-lg);\n        box-shadow: var(--shadow-panel);\n        padding: 40px;\n        text-align: center;\n        max-width: 500px;\n        font-family: var(--font-system);\n        animation: scaleIn 0.4s ease-out;\n    }\n\n    .game-over-modal-large {\n        background: var(--surface-base);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-lg);\n        box-shadow: var(--shadow-panel);\n        padding: 20px;\n        max-width: 90vw;\n        max-height: 90vh;\n        overflow-y: auto;\n        font-family: var(--font-system);\n        animation: scaleIn 0.4s ease-out;\n    }\n\n    .game-over-modal.victory {\n        border-color: var(--color-success-border);\n    }\n\n    .game-over-modal.victory h1 {\n        color: var(--color-success);\n    }\n\n    .game-over-modal.defeat {\n        border-color: var(--color-danger-border);\n    }\n\n    .game-over-modal.defeat h1 {\n        color: var(--color-danger);\n    }\n\n    .game-over-modal h1 {\n        font-size: 3rem;\n        margin-bottom: 20px;\n        font-weight: 600;\n    }\n\n    .result-message {\n        color: var(--text-tertiary);\n        font-size: 1.1rem;\n        margin-bottom: 30px;\n    }\n\n    .game-stats {\n        display: flex;\n        justify-content: center;\n        gap: 40px;\n        margin-bottom: 30px;\n    }\n\n    .stat {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n    }\n\n    .stat-value {\n        font-size: 1.5rem;\n        font-weight: 600;\n        color: var(--text-primary);\n    }\n\n    .stat-label {\n        color: var(--text-tertiary);\n        font-size: 0.85rem;\n    }\n\n    .game-over-actions {\n        display: flex;\n        gap: 16px;\n        justify-content: center;\n    }\n\n    .game-over-actions a {\n        padding: 12px 24px;\n        border-radius: var(--radius-md);\n        text-decoration: none;\n        font-weight: 600;\n        transition: background 0.2s ease;\n    }\n\n    .btn-secondary {\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        color: var(--text-primary);\n    }\n\n    .btn-secondary:hover {\n        background: rgba(255, 255, 255, 0.1);\n    }\n\n    .btn-primary {\n        background: var(--color-success-bg);\n        border: 0.5px solid var(--color-success-border);\n        color: var(--color-success);\n    }\n\n    .btn-primary:hover {\n        background: rgba(52, 199, 89, 0.2);\n    }\n\n    @keyframes scaleIn {\n        from {\n            opacity: 0;\n            transform: translateY(12px) scale(0.98);\n        }\n        to {\n            opacity: 1;\n            transform: none;\n        }\n    }\n\n    /* Multiplayer Styles — one compact strip. It sits above the villain board on every\n       turn of every game, so it is kept to a single row: the seat tabs carry the first-player\n       star and the turn chip rather than spending extra rows on them. */\n    .multiplayer-turn-indicator {\n        display: flex;\n        flex-wrap: wrap;\n        justify-content: space-between;\n        align-items: center;\n        gap: 8px;\n        background: var(--surface-base);\n        backdrop-filter: blur(20px);\n        -webkit-backdrop-filter: blur(20px);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-lg);\n        padding: 5px 10px;\n        margin-bottom: 8px;\n    }\n\n    .player-tabs {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 6px;\n    }\n\n    .player-tab {\n        display: flex;\n        align-items: center;\n        gap: 6px;\n        padding: 3px 9px;\n        background: var(--surface-input);\n        border-radius: var(--radius-md);\n        border: 0.5px solid transparent;\n        transition: background 0.2s ease, border-color 0.2s ease;\n    }\n\n    /* Replaces the old full-width \"First Player: P1\" row. */\n    .first-player-star {\n        color: var(--color-warning);\n        font-size: 0.72rem;\n        line-height: 1;\n    }\n\n    .player-tab.active {\n        background: var(--color-info-bg);\n        border-color: var(--color-info-border);\n    }\n\n    .player-tab.is-me {\n        border-color: var(--color-success-border);\n    }\n\n    .player-tab.active.is-me {\n        border-color: var(--color-success-border);\n        background: var(--color-success-bg);\n    }\n\n    .player-number {\n        font-weight: 600;\n        color: var(--text-tertiary);\n        font-size: 0.72rem;\n    }\n\n    .player-name {\n        color: var(--text-primary);\n        font-weight: 500;\n        font-size: 0.85rem;\n        white-space: nowrap;\n    }\n\n    .turn-badge {\n        background: var(--color-info-bg);\n        color: var(--color-info);\n        padding: 1px 6px;\n        border-radius: 10px;\n        font-size: 0.65rem;\n        font-weight: 600;\n    }\n\n    .you-badge {\n        background: var(--color-success-bg);\n        color: var(--color-success);\n        padding: 2px 8px;\n        border-radius: 10px;\n        font-size: 0.7rem;\n        font-weight: 600;\n    }\n\n    /* Local Multiplayer (Two-Handed Solo) Styles — label and tabs share the one row. */\n    .multiplayer-turn-indicator.local-mode {\n        justify-content: flex-start;\n        gap: 10px;\n    }\n\n    .local-mode-label {\n        background: var(--color-purple-bg);\n        color: var(--color-purple);\n        padding: 2px 8px;\n        border-radius: 10px;\n        font-size: 0.65rem;\n        font-weight: 600;\n        letter-spacing: 0.04em;\n        white-space: nowrap;\n        flex-shrink: 0;\n    }\n\n    .player-tab.clickable {\n        cursor: pointer;\n        background: var(--surface-input);\n        border: 0.5px solid transparent;\n        font-family: inherit;\n        font-size: inherit;\n    }\n\n    .player-tab.clickable:hover {\n        background: var(--color-info-bg);\n        border-color: var(--color-info-border);\n    }\n\n    .player-tab.clickable.viewing {\n        border-color: var(--color-purple);\n        background: var(--color-purple-bg);\n        box-shadow: inset 0 0 0 1px var(--color-purple-border);\n    }\n\n    .player-tab.clickable.viewing .player-name {\n        color: var(--color-purple);\n        font-weight: 600;\n    }\n\n    .player-tab.clickable.active {\n        background: var(--color-info-bg);\n    }\n\n    .player-tab.clickable.active.viewing {\n        background: var(--color-purple-bg);\n        border-color: var(--color-purple-border);\n    }\n\n    /* A seat whose player has dropped. Presence-driven, so it clears as soon as they\n       reconnect and rejoin the group. */\n    .offline-badge {\n        background: rgba(255, 255, 255, 0.1);\n        color: #9aa0aa;\n        padding: 2px 8px;\n        border-radius: 10px;\n        font-size: 0.7rem;\n        font-weight: 600;\n    }\n\n    /* Marks the hero who owes the current decision, so a hotseat player can see at a\n       glance which tab to be on. */\n    .decision-badge {\n        display: inline-flex;\n        align-items: center;\n        justify-content: center;\n        min-width: 16px;\n        height: 16px;\n        padding: 0 4px;\n        border-radius: 8px;\n        background: var(--color-warning-bg);\n        color: var(--color-warning);\n        font-size: 0.72rem;\n        font-weight: 700;\n    }\n\n    /* Other Players Section */\n    .other-players-section {\n        margin-bottom: 16px;\n        background: var(--surface-input);\n        border-radius: var(--radius-lg);\n        padding: 12px;\n        border: 0.5px solid var(--border-default);\n    }\n\n    .other-players-header {\n        display: flex;\n        align-items: center;\n        margin-bottom: 12px;\n        padding-bottom: 8px;\n        border-bottom: 0.5px solid var(--border-default);\n    }\n\n    .section-title {\n        color: var(--text-tertiary);\n        font-size: 0.9rem;\n        font-weight: 600;\n        letter-spacing: 0.04em;\n    }\n\n    .other-players-boards {\n        display: grid;\n        grid-template-columns: repeat(auto-fit, minmax(400px, 1fr));\n        gap: 16px;\n    }\n\n    .other-player-wrapper {\n        position: relative;\n        border-radius: var(--radius-lg);\n        transition: border-color 0.2s ease;\n    }\n\n    .other-player-wrapper.active-turn {\n        box-shadow: none;\n        border: 0.5px solid var(--color-info-border);\n        border-radius: var(--radius-lg);\n    }\n\n    .other-player-wrapper.active-turn::before {\n        content: '';\n        position: absolute;\n        top: -2px;\n        left: -2px;\n        right: -2px;\n        bottom: -2px;\n        border: 0.5px solid var(--color-info-border);\n        border-radius: calc(var(--radius-lg) + 2px);\n        z-index: -1;\n        animation: pulse-border-mp 3s ease-in-out infinite;\n    }\n\n    @keyframes pulse-border-mp {\n        0%, 100% { opacity: 0.3; }\n        50% { opacity: 0.7; }\n    }\n\n    .active-player-indicator {\n        position: absolute;\n        top: -12px;\n        left: 50%;\n        transform: translateX(-50%);\n        background: var(--color-info-bg);\n        color: var(--color-info);\n        padding: 4px 16px;\n        border-radius: 12px;\n        font-size: 0.8rem;\n        font-weight: 600;\n        z-index: 10;\n    }\n\n    .other-player-hand-info {\n        text-align: center;\n        padding: 8px;\n        background: var(--surface-input);\n        border-radius: 0 0 var(--radius-lg) var(--radius-lg);\n        margin-top: -12px;\n    }\n\n    .hand-count {\n        color: var(--text-tertiary);\n        font-size: 0.85rem;\n    }\n\n    /* My Player Section */\n    .my-player-section {\n        position: relative;\n    }\n\n    .my-player-section.my-turn {\n        box-shadow: none;\n    }\n\n    .my-player-header {\n        display: flex;\n        align-items: center;\n        justify-content: space-between;\n        margin-bottom: 12px;\n        padding: 8px 12px;\n        background: var(--color-success-bg);\n        border-radius: var(--radius-md);\n        border: 0.5px solid var(--color-success-border);\n    }\n\n    .your-turn-badge {\n        background: var(--color-success-bg);\n        color: var(--color-success);\n        padding: 6px 16px;\n        border-radius: 16px;\n        font-weight: 600;\n        font-size: 0.9rem;\n    }\n\n    .waiting-badge {\n        background: var(--surface-input);\n        color: var(--text-tertiary);\n        padding: 6px 16px;\n        border-radius: 16px;\n        font-size: 0.9rem;\n    }\n\n    /* Hide GameLogViewer on desktop (sidebar has the log) */\n    .mobile-log-viewer {\n        display: none;\n    }\n\n    /* Desktop: the top phase ribbon duplicated the bottom control bar's\n     * Turn/Phase/Your-Turn readout and cost a full row (player feedback).\n     * Mobile keeps it — there the sidebar is hidden and the sticky ribbon\n     * is the only always-visible phase cue. */\n    @media (min-width: 1024px) {\n        .game-board .phase-ribbon {\n            display: none;\n        }\n    }\n\n    /* Hide sidebar on small screens, restore full-width bottom panel and mobile log */\n    @media (max-width: 1023px) {\n        .board-sidebar {\n            display: none;\n        }\n\n        .board-main {\n            margin-right: 0;\n        }\n\n        .bottom-panel {\n            right: 0;\n        }\n\n        .mobile-log-viewer {\n            display: block;\n        }\n    }\n\n    /* ===== Phone (≤767px) — single vertical page scroll (mobile plan M2) =====\n     *\n     * The desktop model locks the page to 100vh and gives the villain pane and\n     * player pane inner scrollbars. That can't hold the M1 single-column\n     * villain stack (it just clips), and it buried the control bar underneath\n     * the fixed hand dock. On phones the page flows and scrolls naturally,\n     * and the control bar rides above the hand peek. */\n    @media (max-width: 767px) {\n        html:has(.game-board),\n        body:has(.game-board) {\n            overflow: auto !important;\n            height: auto !important;\n            max-height: none !important;\n        }\n\n        /* The MainLayout wrapper chain gets the same viewport lock at\n         * desktop (rule above at base scope) — unlock it too or the page\n         * still can't scroll to the player board. */\n        body:has(.game-board) .page,\n        body:has(.game-board) main,\n        body:has(.game-board) main.full-width,\n        body:has(.game-board) .content {\n            height: auto !important;\n            max-height: none !important;\n            overflow: visible !important;\n            /* .content's 1.1rem top padding pushed the 100dvh board 18px\n             * past the viewport — the one-screen lock needs every wrapper\n             * flush. */\n            padding-top: 0 !important;\n        }\n\n        /* ===== Truly one screen, always (plan M10) =====\n         * The board is locked to the viewport: a flex column whose zones\n         * get bounded boxes and NEVER grow the page. When a busy state\n         * won't fit its box, js/board-fit.js scales the zone's content\n         * down to fit (readability lives in tap-to-inspect). */\n        .board-layout {\n            display: flex;\n            flex-direction: column;\n            flex: 1 1 auto;\n            min-height: 0;\n            /* Reserve the fixed bottom stack: hand peek + control bar. */\n            margin-bottom: calc(var(--command-deck-peek-h, 92px) + var(--control-bar-h, 56px) + var(--safe-bottom, 0px));\n        }\n\n        .board-main {\n            display: flex;\n            flex-direction: column;\n            flex: 1 1 auto;\n            min-height: 0;\n            margin-right: 0;\n            overflow: hidden;\n            padding: 2px 4px 0;\n        }\n\n        /* Zones take natural height while it fits; when the pair is too\n         * tall they shrink proportionally and board-fit.js scales their\n         * contents into the shrunken boxes. */\n        .board-main > .villain-area {\n            flex: 0 1 auto;\n            min-height: 0;\n            overflow: hidden;\n        }\n\n        .board-main > .my-player-section {\n            flex: 0 1 auto;\n            min-height: 0;\n            max-height: none;\n            overflow: hidden;\n            margin-top: 3px;\n        }\n\n        .game-board {\n            height: 100vh;\n            height: 100dvh;\n            overflow: hidden;\n            display: flex;\n            flex-direction: column;\n            /* One-screen dashboard: tiles are deliberately tiny — the whole\n             * board fits the viewport and tapping a card opens the big\n             * image + actions sheet (CardContextMenu). Readability lives in\n             * the tap, not the tile. */\n            --board-card-w: 44px;\n            /* Mobile keeps the tiny-tile dashboard: readability lives in the tap,\n               and these rows scroll horizontally, so minions and allies stay tile-sized. */\n            --minion-card-w: 44px;\n            --ally-card-w: 44px;\n        }\n\n        /* Scale the overlay chrome down with the tiles, or it swallows\n         * them: status chips, token badges, and stat overlays. */\n        .game-board .status-chip--compact {\n            width: 15px;\n            height: 15px;\n            min-width: 15px;\n            min-height: 15px;\n        }\n\n        .game-board .status-chip {\n            font-size: 8px;\n        }\n\n        .game-board .status-chip svg,\n        .game-board .token-badge svg {\n            width: 9px;\n            height: 9px;\n        }\n\n        .game-board .token-badge {\n            font-size: 8px;\n            padding: 1px 4px;\n            gap: 2px;\n        }\n\n        .game-board .minion-overlay {\n            font-size: 8px;\n            gap: 1px;\n        }\n\n        .game-board .minion-overlay svg {\n            width: 7px;\n            height: 7px;\n        }\n\n        .board-main > .villain-area {\n            flex: none;\n            overflow-y: visible;\n        }\n\n        /* Neutralize a dragged villain/player split from a desktop session. */\n        .board-main[style*=\"--villain-pane-height\"] > .villain-area {\n            height: auto;\n        }\n\n        /* No pane split to resize when the page scrolls. */\n        .board-resizer {\n            display: none;\n        }\n\n        /* The control bar sits above the hand peek; the hand area (its DOM\n         * child) is itself position:fixed so it stays at the viewport bottom.\n         * .game-board prefix outranks the desktop .bottom-panel rule. */\n        .game-board .bottom-panel {\n            left: 0;\n            right: 0;\n            bottom: calc(var(--command-deck-peek-h, 92px) + var(--safe-bottom, 0px));\n            border-top: none;\n        }\n\n        body.deck-expanded .game-board .bottom-panel {\n            bottom: calc(var(--command-deck-expanded-h, 50vh) + var(--safe-bottom, 0px));\n        }\n    }\n\n    /* Shown to everyone at the table except the player who owes the decision. Deliberately\n       non-modal — you can still read the board and plan while you wait. */\n    .waiting-for-player {\n        position: fixed;\n        top: 50%;\n        left: 50%;\n        transform: translate(-50%, -50%);\n        z-index: 900;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 0.6rem;\n        padding: 1.25rem 2rem;\n        border-radius: 12px;\n        background: rgba(18, 20, 28, 0.92);\n        border: 1px solid rgba(255, 255, 255, 0.14);\n        box-shadow: 0 12px 40px rgba(0, 0, 0, 0.5);\n        color: #e8eaf0;\n        font-size: 1rem;\n        pointer-events: none;\n        max-width: min(90vw, 30rem);\n        text-align: center;\n    }\n\n    .waiting-for-player .waiting-prompt {\n        font-size: 0.85rem;\n        opacity: 0.72;\n    }\n\n    .waiting-spinner {\n        width: 24px;\n        height: 24px;\n        border-radius: 50%;\n        border: 3px solid rgba(255, 255, 255, 0.18);\n        border-top-color: rgba(255, 255, 255, 0.75);\n        animation: waiting-spin 0.9s linear infinite;\n    }\n\n    @keyframes waiting-spin {\n        to { transform: rotate(360deg); }\n    }\n</style>");
	}

	private bool ControlsSeat(int seat)
	{
		if (MySeat.HasValue)
		{
			return MySeat == seat;
		}
		return true;
	}

	private PlayerStateDto? GetCurrentViewingPlayer()
	{
		if (GameState == null)
		{
			return null;
		}
		if (GameState.IsLocalMultiplayer)
		{
			return GameState.Players.Values.FirstOrDefault((PlayerStateDto p) => p.PlayerNumber == _viewingPlayerNumber);
		}
		PlayerStateDto valueOrDefault = GameState.Players.GetValueOrDefault(MyPlayerId);
		if (valueOrDefault != null)
		{
			return valueOrDefault;
		}
		if (IsSpectator)
		{
			return GameState.Players.Values.FirstOrDefault((PlayerStateDto p) => p.PlayerNumber == _viewingPlayerNumber) ?? GameState.Players.Values.FirstOrDefault((PlayerStateDto p) => p.IsActivePlayer) ?? GameState.Players.Values.OrderBy((PlayerStateDto p) => p.PlayerNumber).FirstOrDefault();
		}
		return null;
	}

	private string GetEffectivePlayerId()
	{
		GameStateSnapshot? gameState = GameState;
		if (gameState != null && gameState.IsLocalMultiplayer)
		{
			return $"local_{_viewingPlayerNumber}";
		}
		return MyPlayerId;
	}

	private void SwitchToHero(int playerNumber)
	{
		GameStateSnapshot? gameState = GameState;
		if ((gameState != null && gameState.IsLocalMultiplayer) || IsSpectator)
		{
			_viewingPlayerNumber = playerNumber;
			if (IsSpectator)
			{
				_viewerPinnedSeat = true;
			}
			StateHasChanged();
		}
	}

	protected override void OnParametersSet()
	{
		base.OnParametersSet();
		if (PreviousGameState != null && GameState != null)
		{
			TriggerStateChangeAnimations();
			LogStateChanges();
		}
		if (ShowingPreview && PreviewCard != null && PreviewCard.UniqueId != Guid.Empty && IsCardInState(PreviousGameState, PreviewCard.UniqueId) && !IsCardInState(GameState, PreviewCard.UniqueId))
		{
			HoveredCardForZoom = null;
			ClosePreview();
		}
		PreviousGameState = GameState;
		GameStateSnapshot? gameState = GameState;
		if ((gameState != null && gameState.IsLocalMultiplayer) || (IsSpectator && !_viewerPinnedSeat))
		{
			GameStateSnapshot? gameState2 = GameState;
			int num = ((gameState2 != null && gameState2.PendingDecision?.OwnerPlayerNumber > 0) ? GameState.PendingDecision.OwnerPlayerNumber : (GameState?.CurrentPlayerNumber ?? 0));
			if (num > 0 && _viewingPlayerNumber != num)
			{
				_viewingPlayerNumber = num;
			}
		}
		if (GameState?.PendingDecision != null)
		{
			if (GameState.PendingDecision.DecisionType == "DefenderSelection" && GameState.PendingDecision.DecisionId != _lastProcessedDecisionId)
			{
				_lastProcessedDecisionId = GameState.PendingDecision.DecisionId;
				if (!IsCombatActive && GameState.PendingDecision.AttackerName != null)
				{
					InitiateCombat(GameState.PendingDecision.AttackerName, CurrentPlayer?.HeroName ?? "Hero", GameState.PendingDecision.IncomingDamage.GetValueOrDefault());
					List<BoostCardDto> revealedBoostCards = GameState.RevealedBoostCards;
					if (revealedBoostCards != null && revealedBoostCards.Any())
					{
						CombatBoostCards = GameState.RevealedBoostCards;
						CombatTotalBoost = GameState.RevealedBoostCards.Sum((BoostCardDto b) => b.BoostIcons);
					}
					else
					{
						CombatDefenderOptions = GameState.PendingDecision.Options;
						CombatInterruptOptions = GameState.PendingDecision.InterruptOptions;
					}
				}
			}
			else if (GameState.PendingDecision.DecisionType == "DefendDecision")
			{
				string text = $"{GameState.PendingDecision.DecisionId}_{GameState.PendingDecision.DefenderSelected}";
				if (text != _lastProcessedDecisionId)
				{
					_lastProcessedDecisionId = text;
					if (GameState.PendingDecision.DefenderSelected)
					{
						SetupAttackConfirmation();
					}
					else
					{
						SetupDefenderSelection();
					}
				}
			}
			else if (GameState.PendingDecision.DecisionType == "CardChoice" && IsBoardTargetableChoice(GameState.PendingDecision) && GameState.PendingDecision.DecisionId != _lastProcessedDecisionId)
			{
				_lastProcessedDecisionId = GameState.PendingDecision.DecisionId;
				_boardTargetChoiceActive = true;
				List<string> boardTargetIds = GetBoardTargetIds(GameState.PendingDecision);
				PendingDecisionDto decision = GameState.PendingDecision;
				string text2 = decision.SourceCardShortName ?? decision.SourceCard?.Name ?? "Choice";
				EnterTargetSelectionMode(text2, decision.Prompt ?? ("Choose a target for " + text2), "\ud83c\udfaf", boardTargetIds, async (string selectedTargetId) =>
				{
					if (selectedTargetId == "no_defend" || selectedTargetId == "pass")
					{
						_boardTargetChoiceActive = false;
						await HandleCardChoiceSelected("pass");
					}
					else
					{
						string choiceIdForTargetId = GetChoiceIdForTargetId(selectedTargetId, decision);
						if (choiceIdForTargetId != null)
						{
							_boardTargetChoiceActive = false;
							await HandleCardChoiceSelected(choiceIdForTargetId);
						}
					}
				}, decision.AllowPass, "Pass", decision.AllowCancel);
			}
			else if (IsTargetSelectionMode && !_boardTargetChoiceActive && GameState.PendingDecision.DecisionType != "DefendDecision" && GameState.PendingDecision.DecisionType != "DefenderSelection")
			{
				ExitTargetSelectionMode();
			}
		}
		else
		{
			if (IsCombatActive)
			{
				CompleteCombat();
			}
			if (_lastProcessedDecisionId != null)
			{
				_lastProcessedDecisionId = null;
			}
			_boardTargetChoiceActive = false;
			if (IsTargetSelectionMode)
			{
				ExitTargetSelectionMode();
			}
		}
		if (GameState?.PendingUpgradePayment != null && !ShowPaymentModal && !_paymentCancelledLocally)
		{
			PendingUpgradePaymentDto pup = GameState.PendingUpgradePayment;
			CardDto cardDto = CurrentPlayer?.Hand?.FirstOrDefault((CardDto c) => c.UniqueId.ToString() == pup.CardId);
			if (cardDto != null)
			{
				CardBeingPaid = cardDto;
				PendingAllyUpgradeAction = new PlayerAction
				{
					ActionType = "PlayCard",
					SourceCardId = pup.CardId,
					TargetCardId = pup.TargetCardId
				};
				ShowPaymentModal = true;
			}
		}
		Console.WriteLine($"[DEBUG Client] PendingCardPayment check: exists={GameState?.PendingCardPayment != null}, ShowPaymentModal={ShowPaymentModal}");
		if (GameState?.PendingCardPayment == null && GameState?.PendingUpgradePayment == null && _paymentCancelledLocally)
		{
			_paymentCancelledLocally = false;
		}
		if (GameState?.PendingCardPayment == null || _paymentCancelledLocally)
		{
			return;
		}
		PendingCardPaymentDto pcp = GameState.PendingCardPayment;
		Console.WriteLine($"[DEBUG Client] PendingCardPayment: Card={pcp.CardName}, OriginalCost={pcp.OriginalCost}, CurrentCost={pcp.CurrentCost}");
		if (pcp.CurrentCost == 0 && !pcp.VariableCost && !pcp.CanOverpay && (pcp.Requirement == null || pcp.Requirement.Count == 0) && _autoPlayingCardId != pcp.CardUniqueId)
		{
			Console.WriteLine("[DEBUG Client] Cost is 0, playing card directly without payment");
			CardDto cardDto2 = CurrentPlayer?.Hand?.FirstOrDefault((CardDto c) => c.UniqueId.ToString() == pcp.CardUniqueId);
			if (cardDto2 == null)
			{
				return;
			}
			_autoPlayingCardId = pcp.CardUniqueId;
			ShowPaymentModal = false;
			CardBeingPaid = null;
			CardDto cardToPlay = cardDto2;
			string targetId = pcp.TargetCardId;
			InvokeAsync(async () =>
			{
				try
				{
					await PlayCardWithTarget(cardToPlay, new PaymentSelection(), targetId);
				}
				finally
				{
					_autoPlayingCardId = null;
				}
			});
		}
		else if (ShowPaymentModal && CardBeingPaid != null && CardBeingPaid.Cost != pcp.CurrentCost)
		{
			Console.WriteLine($"[DEBUG Client] Updating CardBeingPaid.Cost from {CardBeingPaid.Cost} to {pcp.CurrentCost}");
			CardBeingPaid.Cost = pcp.CurrentCost;
		}
		else
		{
			if (ShowPaymentModal)
			{
				return;
			}
			CardDto cardDto3 = CurrentPlayer?.Hand?.FirstOrDefault((CardDto c) => c.UniqueId.ToString() == pcp.CardUniqueId);
			if (cardDto3 == null)
			{
				return;
			}
			Console.WriteLine($"[DEBUG Client] Creating CardBeingPaid with Cost={pcp.CurrentCost}");
			CardBeingPaid = new CardDto
			{
				UniqueId = cardDto3.UniqueId,
				CardId = cardDto3.CardId,
				Name = cardDto3.Name,
				Type = cardDto3.Type,
				Cost = pcp.CurrentCost,
				VariableCost = pcp.VariableCost,
				CanOverpay = pcp.CanOverpay,
				ImageUrl = cardDto3.ImageUrl,
				Resources = cardDto3.Resources,
				Aspect = cardDto3.Aspect,
				Keywords = cardDto3.Keywords,
				DoubleResourcesWhenPaying = cardDto3.DoubleResourcesWhenPaying
			};
			Console.WriteLine($"[DEBUG Client] CardBeingPaid.Cost = {CardBeingPaid.Cost}");
			if (!string.IsNullOrEmpty(pcp.TargetCardId))
			{
				PendingAllyUpgradeAction = new PlayerAction
				{
					ActionType = "PlayCard",
					SourceCardId = pcp.CardUniqueId,
					TargetCardId = pcp.TargetCardId
				};
			}
			Console.WriteLine($"[DEBUG Client] ResourceAbilities count: {(CurrentPlayer?.AvailableResourceAbilities?.Count).GetValueOrDefault()}");
			if (CurrentPlayer?.AvailableResourceAbilities != null)
			{
				foreach (ResourceAbilityDto availableResourceAbility in CurrentPlayer.AvailableResourceAbilities)
				{
					Console.WriteLine($"[DEBUG Client] ResourceAbility: {availableResourceAbility.SourceCardName} ({availableResourceAbility.ResourceType} x{availableResourceAbility.Amount}), Available={availableResourceAbility.Available}, Exhausted={availableResourceAbility.IsExhausted}");
				}
			}
			ShowPaymentModal = true;
		}
	}

	private async Task TriggerStateChangeAnimations()
	{
		if (GameState?.Players != null && PreviousGameState?.Players != null)
		{
			foreach (KeyValuePair<string, PlayerStateDto> player in GameState.Players)
			{
				string key = player.Key;
				PlayerStateDto value = player.Value;
				if (PreviousGameState.Players.TryGetValue(key, out PlayerStateDto value2) && value.Health != value2.Health)
				{
					if (value.Health < value2.Health)
					{
						AnimationService.ShowDamagePopup("hero-" + key, value2.Health - value.Health);
						SoundService.DamageSound();
					}
					else if (value.Health > value2.Health)
					{
						AnimationService.ShowHealPopup("hero-" + key, value.Health - value2.Health);
						SoundService.HealSound();
					}
				}
			}
		}
		if (GameState?.MainSchemes != null && PreviousGameState?.MainSchemes != null)
		{
			foreach (SchemeStateDto scheme in GameState.MainSchemes)
			{
				SchemeStateDto schemeStateDto = PreviousGameState.MainSchemes.FirstOrDefault((SchemeStateDto s) => s.Name == scheme.Name);
				if (schemeStateDto != null && scheme.Threat != schemeStateDto.Threat && scheme.Threat > schemeStateDto.Threat)
				{
					AnimationService.ThreatPlacementAnimation("scheme-" + scheme.Name?.Replace(" ", "-"));
				}
			}
		}
		if (GameState?.CurrentPhase != PreviousGameState?.CurrentPhase)
		{
			AnimationService.PhaseTransition("game-phase-indicator");
			SoundService.PhaseChangeSound();
		}
		if (!(GameState?.GameOver ?? false))
		{
			return;
		}
		GameStateSnapshot? previousGameState = PreviousGameState;
		if (previousGameState == null || !previousGameState.GameOver)
		{
			if (GameStateSnapshot.IsVictoryResult(GameState.Result))
			{
				AnimationService.VictoryAnimation("game-board");
				SoundService.VictorySound();
			}
			else if (GameState.Result == "Defeat")
			{
				AnimationService.DefeatAnimation("game-board");
				SoundService.DefeatSound();
			}
		}
	}

	private void SetupDefenderSelection()
	{
		PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
		if (pendingDecisionDto != null)
		{
			List<string> list = (from o in pendingDecisionDto.Options
				where o.CanDefend
				select o.Id).ToList();
			bool flag = pendingDecisionDto.Options.Any((DefenderOptionDto o) => o.Id == "no_defend");
			if (flag && !list.Contains("no_defend"))
			{
				list.Add("no_defend");
			}
			string text = pendingDecisionDto.AttackerName ?? "Enemy";
			string text2 = (pendingDecisionDto.IncomingDamage.HasValue ? $" ({pendingDecisionDto.IncomingDamage} damage)" : "");
			bool attackAlreadyDefended = pendingDecisionDto.AttackAlreadyDefended;
			GameBoard gameBoard = this;
			string title = (attackAlreadyDefended ? "Attack Defended" : "Choose Defender");
			string description;
			if (attackAlreadyDefended)
			{
				description = text + " is attacking." + text2 + " Already defended by a defense ability. You may still declare your hero for a basic defense.";
			}
			else
			{
				description = (flag ? (text + " is attacking!" + text2 + " Click a character to defend or take it undefended.") : (text + " is attacking!" + text2 + " Choose the target."));
			}
			gameBoard.EnterTargetSelectionMode(title, description, "\ud83d\udee1\ufe0f", list, async (string targetId) =>
			{
				await HandleDefenderSelected(targetId);
			}, flag, attackAlreadyDefended ? "Take damage (defended)" : "Undefended", showCancel: false, isDefenderSelection: true);
		}
	}

	private void SetupAttackConfirmation()
	{
		PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
		if (pendingDecisionDto != null)
		{
			string value = pendingDecisionDto.AttackerName ?? "Enemy";
			string value2 = (pendingDecisionDto.IncomingDamage.HasValue ? $"{pendingDecisionDto.IncomingDamage}" : "?");
			EnterTargetSelectionMode("Attack Confirmed", $"Boost cards revealed! {value} deals {value2} total damage.", "⚔\ufe0f", new List<string>(), async (string targetId) =>
			{
				await HandleDefenderSelected("confirm");
			}, canSkip: true, "Resolve Attack", showCancel: false);
		}
	}

	private void OnCardHover((CardDto? card, double x, double y) args)
	{
		PreviewCard = args.card;
		ShowingPreview = args.card != null;
		PreviewX = args.x;
		PreviewY = args.y;
		(HoveredCardForZoom, _, _) = args;
	}

	private void ClosePreview()
	{
		ShowingPreview = false;
		PreviewCard = null;
	}

	private static bool IsCardInState(GameStateSnapshot? state, Guid uniqueId)
	{
		if (state == null)
		{
			return false;
		}
		if (state.Minions != null && state.Minions.Any((MinionStateDto m) => m.UniqueId == uniqueId))
		{
			return true;
		}
		if (state.SideSchemes != null && state.SideSchemes.Any((SchemeStateDto s) => s.UniqueId == uniqueId))
		{
			return true;
		}
		if (state.MainSchemes != null && state.MainSchemes.Any((SchemeStateDto s) => s.UniqueId == uniqueId))
		{
			return true;
		}
		if (state.Players == null)
		{
			return false;
		}
		foreach (PlayerStateDto value in state.Players.Values)
		{
			if (ContainsCard(value.Allies, uniqueId) || ContainsCard(value.Supports, uniqueId) || ContainsCard(value.Upgrades, uniqueId) || ContainsCard(value.IdentityAttachments, uniqueId) || ContainsCard(value.Obligations, uniqueId) || ContainsCard(value.Hand, uniqueId))
			{
				return true;
			}
		}
		return false;
	}

	private static bool ContainsCard(IEnumerable<CardDto>? cards, Guid uniqueId)
	{
		if (cards == null)
		{
			return false;
		}
		foreach (CardDto card in cards)
		{
			if (card.UniqueId == uniqueId)
			{
				return true;
			}
			if (ContainsCard(card.AttachedCards, uniqueId))
			{
				return true;
			}
		}
		return false;
	}

	private void OnHandCardClick((CardDto card, double x, double y) args)
	{
		if (!(GameState?.CurrentPhase == "Villain Phase"))
		{
			ShowContextMenu = true;
			ContextMenuCard = args.card;
			ContextMenuX = args.x;
			ContextMenuY = args.y;
			ShowDiscardInContextMenu = IsDiscardPhase;
			AvailableActionDto availableActionDto = GameState?.AvailableActions?.FirstOrDefault((AvailableActionDto a) => a.ActionType == "PlayCard" && (a.SourceCardName == args.card.Name || a.SourceCardId == args.card.CardId));
			if (availableActionDto != null)
			{
				ContextMenuActions = new List<AvailableActionDto> { availableActionDto };
			}
			else
			{
				ContextMenuActions = new List<AvailableActionDto>
				{
					new AvailableActionDto
					{
						ActionType = "PlayCard",
						Description = "Play " + args.card.Name,
						SourceCardId = args.card.CardId,
						IsEnabled = (!IsDiscardPhase && args.card.Cost >= 0 && args.card.CanPlay)
					}
				};
			}
			AvailableActionDto availableActionDto2 = GameState?.AvailableActions?.FirstOrDefault((AvailableActionDto a) => a.ActionType == "UseAbility" && a.SourceCardId == args.card.UniqueId.ToString());
			if (availableActionDto2 != null && !ShowDiscardInContextMenu)
			{
				ContextMenuActions.Add(availableActionDto2);
			}
		}
	}

	private async Task OnPlayerCardClick((CardDto card, double x, double y, List<AvailableActionDto> actions) args)
	{
		if (IsTargetSelectionMode)
		{
			string text;
			if (args.card.Type == "Hero" || args.card.Type == "Alter-Ego")
			{
				text = "identity";
			}
			else if (args.card.Type == "Ally")
			{
				text = args.card.UniqueId.ToString();
			}
			else
			{
				text = args.card.CardId ?? args.card.Name;
				if (!(PendingTargetAction?.TargetOptions?.Select((TargetOptionDto t) => t.TargetId).ToList() ?? new List<string>()).Contains(text) && args.card.UniqueId != Guid.Empty)
				{
					text = args.card.UniqueId.ToString();
				}
			}
			await HandleTargetClick(text);
			return;
		}
		if (GameState?.CurrentPhase == "Villain Phase")
		{
			List<AvailableActionDto> list = args.actions.Where((AvailableActionDto a) => a.ActionType == "Defend" || (a.Description?.Contains("Interrupt", StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
			if (!list.Any())
			{
				return;
			}
			ContextMenuActions = list;
		}
		else
		{
			ContextMenuActions = args.actions;
		}
		ShowContextMenu = true;
		ContextMenuCard = args.card;
		ContextMenuX = args.x;
		ContextMenuY = args.y;
		ShowDiscardInContextMenu = false;
	}

	private async Task OnVillainCardClick((CardDto card, double x, double y) args)
	{
		if (IsTargetSelectionMode)
		{
			string text;
			if (args.card.Type == "Villain")
			{
				text = ((args.card.UniqueId != Guid.Empty) ? args.card.UniqueId.ToString() : "villain");
				if (!(PendingTargetAction?.TargetOptions?.Select((TargetOptionDto t) => t.TargetId).ToList() ?? new List<string>()).Contains(text))
				{
					text = "villain";
				}
			}
			else
			{
				text = args.card.CardId ?? args.card.Name;
				if (!(PendingTargetAction?.TargetOptions?.Select((TargetOptionDto t) => t.TargetId).ToList() ?? new List<string>()).Contains(text) && args.card.UniqueId != Guid.Empty)
				{
					text = args.card.UniqueId.ToString();
				}
			}
			await HandleTargetClick(text);
			return;
		}
		List<AvailableActionDto> list = GameState?.AvailableActions?.Where((AvailableActionDto a) => a.SourceCardId == args.card.CardId || a.SourceCardId == args.card.UniqueId.ToString() || a.SourceCardName == args.card.Name).ToList() ?? new List<AvailableActionDto>();
		if (list.Count == 0 && args.card.CanUseAbility)
		{
			list.Add(new AvailableActionDto
			{
				ActionType = "UseAbility",
				Description = "Use " + args.card.Name + "'s ability",
				SourceCardId = args.card.UniqueId.ToString(),
				SourceCardName = args.card.Name,
				IsEnabled = true
			});
		}
		if (list.Count > 0)
		{
			ShowContextMenu = true;
			ContextMenuCard = args.card;
			ContextMenuX = args.x;
			ContextMenuY = args.y;
			ShowDiscardInContextMenu = false;
			ContextMenuActions = list;
		}
	}

	private void CloseContextMenu()
	{
		ShowContextMenu = false;
		ContextMenuCard = null;
		ContextMenuActions.Clear();
	}

	private void HandleDeckClick(string deckType)
	{
		ShowDeckViewer = true;
		CurrentDeckViewerTab = deckType switch
		{
			"encounter" => "encounter-deck",
			"encounter-discard" => "encounter-discard",
			"set-aside" => "set-aside",
			"victory-display" => "victory-display",
			"player" => "player-deck",
			"player-discard" => "player-discard",
			"sense" => "sense",
			_ => deckType,
		};
	}

	private void OpenDeckViewer()
	{
		ShowDeckViewer = true;
	}

	private void CloseDeckViewer()
	{
		ShowDeckViewer = false;
	}

	private void HandleDeckViewerCardSelected(CardDto card)
	{
		PreviewCard = card;
		ShowingPreview = true;
	}

	private List<CardDto> GetPlayerDeckCards()
	{
		return new List<CardDto>();
	}

	private List<CardDto> GetPlayerDiscardCards()
	{
		return GameState?.Players?.GetValueOrDefault(MyPlayerId)?.DiscardPile ?? new List<CardDto>();
	}

	private List<CardDto> GetEncounterDeckCards()
	{
		return GameState?.EncounterDeck ?? new List<CardDto>();
	}

	private List<CardDto> GetEncounterDiscardCards()
	{
		return GameState?.EncounterDiscard ?? new List<CardDto>();
	}

	private string GetPhaseDisplay()
	{
		return GameState?.CurrentPhase switch
		{
			"Player Phase" => "Player",
			"Villain Phase" => "Villain",
			"Discard Phase" => "Discard",
			"Draw Phase" => "Draw",
			_ => GameState?.CurrentPhase ?? "Unknown",
		};
	}

	private string GetPhaseClass()
	{
		return GameState?.CurrentPhase switch
		{
			"Player Phase" => "phase-player",
			"Villain Phase" => "phase-villain",
			"Discard Phase" => "phase-discard",
			"Draw Phase" => "phase-draw",
			_ => "",
		};
	}

	private string GetSidebarPhaseClass()
	{
		string text = GameState?.CurrentPhase;
		if (!(text == "Player Phase"))
		{
			if (text == "Villain Phase")
			{
				return "sidebar-phase-villain";
			}
			return "";
		}
		return "sidebar-phase-player";
	}

	private string GetSidebarLogClass(string? actionType)
	{
		return actionType?.ToLower() switch
		{
			"damage" => "log-damage",
			"heal" => "log-heal",
			"action" => "log-action",
			_ => "",
		};
	}

	private List<GameLogEntryDto> GetFilteredLog()
	{
		return GameState?.RecentLog?.Where((GameLogEntryDto e) => !_debugPrefixes.Any((string p) => e.Message.StartsWith(p))).TakeLast(100).ToList() ?? new List<GameLogEntryDto>();
	}

	private bool IsBoardTargetableChoice(PendingDecisionDto decision)
	{
		if (decision.DecisionType != "CardChoice")
		{
			return false;
		}
		if (decision.MaxSelections > 1)
		{
			return false;
		}
		if (decision.CardChoiceOptions == null || decision.CardChoiceOptions.Count == 0)
		{
			return false;
		}
		List<string> list = decision.CardChoiceOptions.Select((CardChoiceOptionDto o) => o.EffectType).Distinct().ToList();
		if (list.Contains("Effect") || list.Contains("Resource") || list.Contains("Continue"))
		{
			return false;
		}
		HashSet<Guid> boardIds = GetBoardVisibleUniqueIds();
		return decision.CardChoiceOptions.All((CardChoiceOptionDto o) =>
		{
			if (o.Card == null)
			{
				return false;
			}
			if (o.Card.Type == "Hero" || o.Card.Type == "Alter-Ego")
			{
				return CurrentPlayer != null;
			}
			return o.Card.UniqueId != Guid.Empty && boardIds.Contains(o.Card.UniqueId);
		});
	}

	private HashSet<Guid> GetBoardVisibleUniqueIds()
	{
		HashSet<Guid> hashSet = new HashSet<Guid>();
		if (GameState == null)
		{
			return hashSet;
		}
		if (GameState.Villain?.UniqueId != Guid.Empty)
		{
			hashSet.Add(GameState.Villain.UniqueId);
		}
		if (GameState.AdditionalVillains != null)
		{
			foreach (VillainStateDto additionalVillain in GameState.AdditionalVillains)
			{
				if (additionalVillain.UniqueId != Guid.Empty)
				{
					hashSet.Add(additionalVillain.UniqueId);
				}
			}
		}
		if (GameState.Minions != null)
		{
			foreach (MinionStateDto minion in GameState.Minions)
			{
				hashSet.Add(minion.UniqueId);
			}
		}
		if (GameState.MainSchemes != null)
		{
			foreach (SchemeStateDto mainScheme in GameState.MainSchemes)
			{
				hashSet.Add(mainScheme.UniqueId);
			}
		}
		if (GameState.SideSchemes != null)
		{
			foreach (SchemeStateDto sideScheme in GameState.SideSchemes)
			{
				hashSet.Add(sideScheme.UniqueId);
			}
		}
		if (CurrentPlayer?.Allies != null)
		{
			foreach (CardDto ally in CurrentPlayer.Allies)
			{
				hashSet.Add(ally.UniqueId);
			}
		}
		return hashSet;
	}

	private List<string> GetBoardTargetIds(PendingDecisionDto decision)
	{
		List<string> list = new List<string>();
		foreach (CardChoiceOptionDto cardChoiceOption in decision.CardChoiceOptions)
		{
			if (cardChoiceOption.Card != null)
			{
				if (cardChoiceOption.Card.Type == "Hero" || cardChoiceOption.Card.Type == "Alter-Ego")
				{
					list.Add("identity");
				}
				else
				{
					list.Add(cardChoiceOption.ChoiceId);
				}
			}
		}
		return list;
	}

	private string? GetChoiceIdForTargetId(string targetId, PendingDecisionDto decision)
	{
		if (targetId == "identity")
		{
			return decision.CardChoiceOptions.FirstOrDefault((CardChoiceOptionDto o) => o.Card?.Type == "Hero" || o.Card?.Type == "Alter-Ego")?.ChoiceId;
		}
		return decision.CardChoiceOptions.FirstOrDefault((CardChoiceOptionDto o) => o.ChoiceId == targetId)?.ChoiceId;
	}

	private string GetActivePlayerDisplay()
	{
		if (GameState?.ActivePlayerId == MyPlayerId)
		{
			return "You";
		}
		return (GameState?.Players?.GetValueOrDefault(GameState.ActivePlayerId ?? ""))?.HeroName ?? "Waiting...";
	}

	private string? GetSubPhaseText()
	{
		if (IsDiscardPhase)
		{
			return "Discard down to hand size";
		}
		return null;
	}

	private List<string> GetTargetableIds()
	{
		List<string> list = new List<string>();
		if (PendingTargetAction?.TargetOptions != null)
		{
			foreach (TargetOptionDto targetOption in PendingTargetAction.TargetOptions)
			{
				list.Add(targetOption.TargetId);
			}
		}
		else if (GameState?.AvailableActions != null)
		{
			foreach (AvailableActionDto availableAction in GameState.AvailableActions)
			{
				if (availableAction.TargetOptions == null)
				{
					continue;
				}
				foreach (TargetOptionDto targetOption2 in availableAction.TargetOptions)
				{
					if (!list.Contains(targetOption2.TargetId))
					{
						list.Add(targetOption2.TargetId);
					}
				}
			}
		}
		return list;
	}

	private List<string> GetGameLogMessages()
	{
		return GameState?.RecentLog?.Select((GameLogEntryDto e) => e.Message).ToList() ?? new List<string>();
	}

	private void EnterTargetSelectionMode(string title, string description, string icon, List<string> validTargetIds, Func<string, Task> onSelected, bool canSkip = false, string skipText = "Skip", bool showCancel = true, bool isDefenderSelection = false)
	{
		if (!IsReplayMode && !IsSpectator)
		{
			IsTargetSelectionMode = true;
			TargetSelectionTitle = title;
			TargetSelectionDescription = description;
			TargetSelectionIcon = icon;
			TargetSelectionCanSkip = canSkip;
			TargetSelectionSkipText = skipText;
			TargetSelectionShowCancel = showCancel;
			TargetSelectionIsDefender = isDefenderSelection;
			OnTargetSelected = onSelected;
			PendingTargetAction = new AvailableActionDto
			{
				TargetOptions = validTargetIds.Select((string id) => new TargetOptionDto
				{
					TargetId = id
				}).ToList()
			};
			StateHasChanged();
		}
	}

	private void ExitTargetSelectionMode()
	{
		IsTargetSelectionMode = false;
		TargetSelectionTitle = "Select Target";
		TargetSelectionDescription = "";
		TargetSelectionIcon = "\ud83c\udfaf";
		TargetSelectionCanSkip = false;
		TargetSelectionShowCancel = true;
		TargetSelectionIsDefender = false;
		OnTargetSelected = null;
		PendingTargetAction = null;
		SelectedTargetId = null;
		StateHasChanged();
	}

	private async Task CancelTargetSelection()
	{
		if (_boardTargetChoiceActive)
		{
			_boardTargetChoiceActive = false;
			ExitTargetSelectionMode();
			await HandleCardChoiceSelected("cancel");
		}
		else
		{
			ExitTargetSelectionMode();
			await Task.CompletedTask;
		}
	}

	private async Task SkipTargetSelection()
	{
		string decisionIdBefore = GameState?.PendingDecision?.DecisionId;
		bool? defenderSelectedBefore = GameState?.PendingDecision?.DefenderSelected;
		if (OnTargetSelected != null)
		{
			await OnTargetSelected("no_defend");
		}
		string text = GameState?.PendingDecision?.DecisionId;
		bool? flag = GameState?.PendingDecision?.DefenderSelected;
		if (decisionIdBefore == text && defenderSelectedBefore == flag)
		{
			ExitTargetSelectionMode();
		}
	}

	private async Task HandleTargetClick(string targetId)
	{
		if (IsTargetSelectionMode && (PendingTargetAction?.TargetOptions?.Select((TargetOptionDto t) => t.TargetId).ToList() ?? new List<string>()).Contains(targetId))
		{
			SelectedTargetId = targetId;
			string decisionIdBefore = GameState?.PendingDecision?.DecisionId;
			bool? defenderSelectedBefore = GameState?.PendingDecision?.DefenderSelected;
			if (OnTargetSelected != null)
			{
				await OnTargetSelected(targetId);
			}
			string text = GameState?.PendingDecision?.DecisionId;
			bool? flag = GameState?.PendingDecision?.DefenderSelected;
			if (decisionIdBefore == text && defenderSelectedBefore == flag)
			{
				ExitTargetSelectionMode();
			}
		}
	}

	private async Task HandleContextAction(PlayerAction action)
	{
		CardDto contextMenuCard = ContextMenuCard;
		CloseContextMenu();
		bool flag = action.ActionType == "PlayCard" && !string.IsNullOrEmpty(action.TargetCardId) && contextMenuCard?.Type == "Upgrade";
		if (action.ActionType == "PlayCard" && ((contextMenuCard != null && contextMenuCard.Cost > 0) || (contextMenuCard != null && contextMenuCard.VariableCost) || (contextMenuCard != null && contextMenuCard.CanOverpay)) && !flag)
		{
			PlayerAction action2 = new PlayerAction
			{
				ActionType = "InitiatePlayCard",
				PlayerId = MyPlayerId,
				SourceCardId = contextMenuCard?.UniqueId.ToString(),
				TargetCardId = action.TargetCardId
			};
			await SubmitAction(action2);
		}
		else
		{
			if (flag)
			{
				PendingAllyUpgrade = contextMenuCard;
				PendingAllyUpgradeAction = action;
			}
			await SubmitAction(action);
		}
	}

	private async Task HandleCardDiscard(CardDto card)
	{
		PlayerAction action = new PlayerAction
		{
			ActionType = "DiscardCard",
			PlayerId = MyPlayerId,
			SourceCardId = card.CardId
		};
		await SubmitAction(action);
	}

	private async Task OnPaymentConfirmed(PaymentSelection payment)
	{
		if (CardBeingPaid != null)
		{
			if (PendingAllyUpgradeAction == null)
			{
				await PlayCard(CardBeingPaid, payment);
			}
			else
			{
				await PlayCardWithTarget(CardBeingPaid, payment, PendingAllyUpgradeAction.TargetCardId);
				PendingAllyUpgradeAction = null;
			}
		}
		ShowPaymentModal = false;
		CardBeingPaid = null;
	}

	private async Task OnPaymentCancelled()
	{
		ShowPaymentModal = false;
		CardBeingPaid = null;
		PendingAllyUpgradeAction = null;
		_paymentCancelledLocally = true;
		await SubmitAction(new PlayerAction
		{
			ActionType = "CancelPayment",
			PlayerId = MyPlayerId
		});
		_paymentCancelledLocally = false;
	}

	private async Task PlayCard(CardDto card, PaymentSelection payment)
	{
		await PlayCardWithTarget(card, payment, null);
	}

	private async Task PlayCardWithTarget(CardDto card, PaymentSelection payment, string? targetCardId)
	{
		List<string> list = payment.Cards.Select((CardDto c) => c.UniqueId.ToString()).ToList();
		foreach (ResourceAbilityDto resourceAbility in payment.ResourceAbilities)
		{
			list.Add(resourceAbility.Key);
		}
		PlayerAction action = new PlayerAction
		{
			ActionType = "PlayCard",
			PlayerId = MyPlayerId,
			SourceCardId = card.UniqueId.ToString(),
			TargetCardId = targetCardId,
			ResourceCardIds = list
		};
		string cardElementId = "card-" + card.CardId;
		AnimationService.PlayCardAnimation(cardElementId);
		await SubmitAction(action);
	}

	private async Task SubmitAction(PlayerAction action)
	{
		if (IsSpectator)
		{
			Console.WriteLine("[GameBoard] Spectator attempted action - ignoring");
			return;
		}
		action.PlayerId = GetEffectivePlayerId();
		LogPlayerAction(action);
		switch (action.ActionType)
		{
		case "Attack":
			AnimationService.AttackAnimation("villain-main");
			SoundService.AttackSound();
			break;
		case "Thwart":
			AnimationService.ShowThwartPopup("scheme-main", 1);
			SoundService.ThwartSound();
			break;
		case "Defend":
			AnimationService.ReadyAnimation("hero-" + action.PlayerId);
			SoundService.DefendSound();
			break;
		case "PlayCard":
			SoundService.PlayCardSound();
			break;
		case "Recover":
			SoundService.HealSound();
			break;
		case "ChangeForm":
			SoundService.PhaseChangeSound();
			break;
		}
		if (OnAction.HasDelegate)
		{
			await OnAction.InvokeAsync(action);
		}
	}

	private void LogPlayerAction(PlayerAction action)
	{
		string text = CurrentPlayer?.HeroName ?? "Hero";
		switch (action.ActionType)
		{
		case "PlayCard":
			AddLogEntry(text + " played \"" + action.SourceCardId + "\"");
			break;
		case "Attack":
			AddLogEntry($"{text} attacks for {CurrentPlayer?.Attack ?? 0} damage", isImportant: true);
			break;
		case "Thwart":
			AddLogEntry($"{text} thwarts for {CurrentPlayer?.Thwart ?? 0} threat", isImportant: true);
			break;
		case "Defend":
			AddLogEntry(text + " defends");
			break;
		case "Recover":
			AddLogEntry($"{text} recovers {CurrentPlayer?.Recovery ?? 0} damage");
			break;
		case "ChangeForm":
		{
			PlayerStateDto? currentPlayer = CurrentPlayer;
			string text2 = ((currentPlayer != null && currentPlayer.IsHeroForm) ? "Alter-Ego" : "Hero");
			AddLogEntry(text + " changes to " + text2 + " form");
			break;
		}
		case "Pass":
			AddLogEntry(text + " passes");
			break;
		case "UseAbility":
			AddLogEntry(text + " uses ability on \"" + action.SourceCardId + "\"");
			break;
		case "DiscardCard":
			AddLogEntry(text + " discards a card");
			break;
		default:
			AddLogEntry(text + " performs " + action.ActionType);
			break;
		}
	}

	private async Task HandleDefenderSelected(string defenderId)
	{
		if (!IsSpectator && OnDefenderSelected.HasDelegate)
		{
			await OnDefenderSelected.InvokeAsync(defenderId);
		}
	}

	private async Task HandleInterruptDecision(InterruptDecision decision)
	{
		if (!IsSpectator && OnInterruptSelected.HasDelegate)
		{
			await OnInterruptSelected.InvokeAsync(decision);
		}
	}

	private async Task HandleInterruptSelected(string? interruptId)
	{
		await HandleInterruptDecision(new InterruptDecision
		{
			InterruptId = interruptId
		});
	}

	private async Task HandleCardChoiceSelected(string choiceId)
	{
		if (!IsSpectator)
		{
			string answered = (_answeredCardChoiceDecisionId = GameState?.PendingDecision?.DecisionId);
			if (OnCardChoiceSelected.HasDelegate)
			{
				await OnCardChoiceSelected.InvokeAsync(choiceId);
			}
			if (answered != null && GameState?.PendingDecision?.DecisionId == answered)
			{
				_answeredCardChoiceDecisionId = null;
			}
		}
	}

	private async Task HandleVillainPhaseContinue()
	{
		if (!IsSpectator && OnVillainPhaseContinue.HasDelegate)
		{
			await OnVillainPhaseContinue.InvokeAsync();
		}
	}

	private async Task HandleMulligan(List<string> cardIdsToMulligan)
	{
		if (!IsSpectator && OnMulligan.HasDelegate)
		{
			await OnMulligan.InvokeAsync(cardIdsToMulligan);
		}
	}

	private async Task HandleAcknowledgmentContinue()
	{
		if (!IsSpectator && OnAcknowledgmentContinue.HasDelegate)
		{
			await OnAcknowledgmentContinue.InvokeAsync();
		}
	}

	private async Task PassTurn()
	{
		if (!(GameState?.CurrentPhase == "Villain Phase"))
		{
			PlayerAction action = new PlayerAction
			{
				ActionType = "Pass",
				PlayerId = MyPlayerId
			};
			await SubmitAction(action);
		}
	}

	private async Task ConfirmDiscardPhase()
	{
		PlayerAction action = new PlayerAction
		{
			ActionType = "ConfirmDiscard",
			PlayerId = MyPlayerId
		};
		await SubmitAction(action);
	}

	private async Task HandleDiscardPhaseComplete(List<string> cardIdsToDiscard)
	{
		foreach (string item in cardIdsToDiscard)
		{
			PlayerAction action = new PlayerAction
			{
				ActionType = "DiscardCard",
				SourceCardId = item,
				PlayerId = MyPlayerId
			};
			await SubmitAction(action);
		}
		await ConfirmDiscardPhase();
	}

	private async Task RequestAISuggestions()
	{
		if (OnRequestAISuggestions.HasDelegate)
		{
			await OnRequestAISuggestions.InvokeAsync();
		}
	}

	private async Task UndoLastAction()
	{
		if (!IsSpectator && OnUndo.HasDelegate)
		{
			await OnUndo.InvokeAsync();
		}
	}

	private async Task HandleSimulateTurn()
	{
		if (!IsSpectator && OnSimulateTurn.HasDelegate)
		{
			await OnSimulateTurn.InvokeAsync();
		}
	}

	private async Task HandleResetGame()
	{
		if (!IsSpectator && OnResetGame.HasDelegate)
		{
			await OnResetGame.InvokeAsync();
		}
	}

	private async Task HandleCardManipulation(ControlBar.CardManipulationRequest request)
	{
		_ = 3;
		try
		{
			PlayerAction action = new PlayerAction
			{
				ActionType = "DebugCardManipulation",
				PlayerId = MyPlayerId,
				Parameters = new Dictionary<string, object>
				{
					{ "action", request.Action },
					{ "cardType", request.CardType },
					{ "sourceLocation", request.SourceLocation },
					{ "destinationLocation", request.DestinationLocation },
					{
						"cardId",
						request.CardId ?? ""
					},
					{
						"searchTerm",
						request.CardSearchTerm ?? ""
					}
				}
			};
			if (request.Action == "search")
			{
				await SubmitAction(action);
				await Task.Delay(100);
				List<ControlBar.FoundCard> cards = GameState?.DebugSearchResults?.Select((DebugCardSearchResult r) => new ControlBar.FoundCard
				{
					Id = r.CardId,
					Name = r.CardName,
					Location = r.Location
				}).ToList() ?? new List<ControlBar.FoundCard>();
				controlBarRef?.UpdateFoundCards(cards);
			}
			else if (request.Action == "move")
			{
				await SubmitAction(action);
				controlBarRef?.ShowDebugMessage("Card moved successfully", success: true);
			}
			else
			{
				await SubmitAction(action);
			}
		}
		catch (Exception ex)
		{
			controlBarRef?.ShowDebugMessage("Error: " + ex.Message, success: false);
		}
	}

	public void UpdateAISuggestions(List<AISuggestionDto> suggestions)
	{
		AISuggestions = suggestions;
		controlBarRef?.UpdateSuggestions(suggestions);
		StateHasChanged();
	}

	private int GetHandSizeLimit()
	{
		PlayerStateDto? currentPlayer = CurrentPlayer;
		if (currentPlayer != null && currentPlayer.HandSize > 0)
		{
			return CurrentPlayer.HandSize;
		}
		PlayerStateDto? currentPlayer2 = CurrentPlayer;
		if (currentPlayer2 == null || !currentPlayer2.IsHeroForm)
		{
			return 7;
		}
		return 6;
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			await InitializeKeyboardShortcuts();
			await SoundService.InitializeAsync();
			await UpdateViewportSize();
			await LoadSidebarCollapsedPref();
			await LoadTableModePref();
		}
		if (!_boardResizeInitialized)
		{
			try
			{
				_boardResizeInitialized = await JSRuntimeExtensions.InvokeAsync<bool>(JSRuntime, "boardResize.init", new object[2] { ".board-main", "#board-villain-resizer" });
			}
			catch
			{
			}
		}
		try
		{
			await JSRuntime.InvokeVoidAsync("eval", "var el = document.getElementById('sidebar-log-content'); if (el) el.scrollTop = el.scrollHeight;");
		}
		catch
		{
		}
	}

	private async Task UpdateViewportSize()
	{
		_ = 1;
		try
		{
			_viewportWidth = await JSRuntimeExtensions.InvokeAsync<double>(JSRuntime, "eval", new object[1] { "window.innerWidth" });
			_viewportHeight = await JSRuntimeExtensions.InvokeAsync<double>(JSRuntime, "eval", new object[1] { "window.innerHeight" });
			StateHasChanged();
		}
		catch
		{
		}
	}

	private async Task LoadSidebarCollapsedPref()
	{
		try
		{
			if (await JSRuntimeExtensions.InvokeAsync<string>(JSRuntime, "localStorage.getItem", new object[1] { "boardSidebarCollapsed" }) == "true")
			{
				sidebarCollapsed = true;
				StateHasChanged();
			}
		}
		catch
		{
		}
	}

	private async Task ToggleSidebar()
	{
		sidebarCollapsed = !sidebarCollapsed;
		try
		{
			await JSRuntime.InvokeVoidAsync("localStorage.setItem", "boardSidebarCollapsed", sidebarCollapsed ? "true" : "false");
		}
		catch
		{
		}
	}

	private void OpenFeedbackDialog()
	{
		FeedbackFrameIndex = ((ReplayRecorder.IsRecording && ReplayRecorder.FrameCount > 0) ? new int?(ReplayRecorder.FrameCount - 1) : ((int?)null));
		ShowFeedbackDialog = true;
	}

	private async Task LoadTableModePref()
	{
		try
		{
			if (await JSRuntimeExtensions.InvokeAsync<string>(JSRuntime, "localStorage.getItem", new object[1] { "mc_table_mode" }) == "true")
			{
				tableMode = true;
				StateHasChanged();
			}
		}
		catch
		{
		}
	}

	private async Task ToggleTableMode()
	{
		tableMode = !tableMode;
		try
		{
			await JSRuntime.InvokeVoidAsync("localStorage.setItem", "mc_table_mode", tableMode ? "true" : "false");
		}
		catch
		{
		}
	}

	private async Task InitializeKeyboardShortcuts()
	{
		await KeyboardService.InitializeAsync();
		KeyboardService.RegisterHandler("Space", HandlePass);
		KeyboardService.RegisterHandler("Escape", HandleCancel);
		KeyboardService.RegisterHandler("Enter", HandleConfirm);
		KeyboardService.RegisterHandler("Q", () => HandleQuickAction("Attack"));
		KeyboardService.RegisterHandler("W", () => HandleQuickAction("Thwart"));
		KeyboardService.RegisterHandler("E", () => HandleQuickAction("Defend"));
		KeyboardService.RegisterHandler("R", () => HandleQuickAction("Recover"));
		KeyboardService.RegisterHandler("F", () => HandleQuickAction("ChangeForm"));
		KeyboardService.RegisterHandler("V", HandleViewDeck);
		KeyboardService.RegisterHandler("Tab", HandleNextTarget);
		KeyboardService.RegisterHandler("Shift+Tab", HandlePreviousTarget);
		for (int num = 1; num <= 9; num++)
		{
			int index = num - 1;
			KeyboardService.RegisterHandler(num.ToString(), () => HandleCardFromHand(index));
		}
		KeyboardService.RegisterHandler("?", () =>
		{
			ShowKeyboardGuide = !ShowKeyboardGuide;
			StateHasChanged();
			return Task.CompletedTask;
		});
		KeyboardService.RegisterHandler("z", () => HandleCardZoom());
		KeyboardService.RegisterHandler("Z", () => HandleCardZoom());
	}

	private async Task HandlePass()
	{
		if (GameState?.CurrentPhase == "Villain Phase")
		{
			return;
		}
		GameStateSnapshot? gameState = GameState;
		if (gameState != null && gameState.AvailableActions?.Any((AvailableActionDto a) => a.ActionType == "Pass") == true)
		{
			await OnAction.InvokeAsync(new PlayerAction
			{
				ActionType = "Pass"
			});
			return;
		}
		GameStateSnapshot? gameState2 = GameState;
		if (gameState2 != null && gameState2.AvailableActions?.Any((AvailableActionDto a) => a.ActionType == "ConfirmDiscard") == true)
		{
			await OnAction.InvokeAsync(new PlayerAction
			{
				ActionType = "ConfirmDiscard"
			});
		}
	}

	private async Task HandleCancel()
	{
		if (ShowDeckViewer)
		{
			CloseDeckViewer();
		}
		else if (ShowContextMenu)
		{
			ShowContextMenu = false;
		}
		else if (IsTargetSelectionMode && TargetSelectionShowCancel)
		{
			await CancelTargetSelection();
		}
	}

	private async Task HandleConfirm()
	{
		if (SelectedTargetId != null && OnTargetSelected != null)
		{
			await OnTargetSelected(SelectedTargetId);
		}
	}

	private async Task HandleQuickAction(string actionType)
	{
		if (GameState?.CurrentPhase == "Villain Phase" && actionType != "Defend")
		{
			return;
		}
		AvailableActionDto action = GameState?.AvailableActions?.FirstOrDefault((AvailableActionDto a) => a.ActionType == actionType);
		if (action == null)
		{
			return;
		}
		if (action.RequiresTarget)
		{
			PendingTargetAction = action;
			List<string> validTargetIds = action.ValidTargets ?? action.TargetOptions?.Select((TargetOptionDto t) => t.TargetId).ToList() ?? new List<string>();
			EnterTargetSelectionMode("Select target for " + action.ActionType, action.Description, "\ud83c\udfaf", validTargetIds, async (string targetId) =>
			{
				await OnAction.InvokeAsync(new PlayerAction
				{
					ActionType = action.ActionType,
					TargetCardId = targetId
				});
				ExitTargetSelectionMode();
			}, canSkip: false, "Cancel");
		}
		else
		{
			await OnAction.InvokeAsync(new PlayerAction
			{
				ActionType = action.ActionType
			});
		}
	}

	private async Task HandleCardFromHand(int index)
	{
		if (GameState?.CurrentPhase == "Villain Phase")
		{
			return;
		}
		List<CardDto> list = CurrentPlayer?.Hand;
		if (list == null || index >= list.Count)
		{
			return;
		}
		CardDto cardDto = list[index];
		if (cardDto.CanPlay)
		{
			if (cardDto.Cost > 0 || cardDto.VariableCost || cardDto.CanOverpay)
			{
				ShowPaymentModal = true;
				CardBeingPaid = cardDto;
			}
			else
			{
				await PlayCard(cardDto, new PaymentSelection());
			}
		}
	}

	private Task HandleViewDeck()
	{
		if (!ShowDeckViewer)
		{
			OpenDeckViewer();
		}
		else
		{
			CloseDeckViewer();
		}
		return Task.CompletedTask;
	}

	private Task HandleNextTarget()
	{
		if (IsTargetSelectionMode && PendingTargetAction?.TargetOptions != null)
		{
			List<TargetOptionDto> list = PendingTargetAction.TargetOptions.ToList();
			if (list.Any())
			{
				int index = (list.FindIndex((TargetOptionDto t) => t.TargetId == SelectedTargetId) + 1) % list.Count;
				SelectedTargetId = list[index].TargetId;
				StateHasChanged();
			}
		}
		return Task.CompletedTask;
	}

	private Task HandlePreviousTarget()
	{
		if (IsTargetSelectionMode && PendingTargetAction?.TargetOptions != null)
		{
			List<TargetOptionDto> list = PendingTargetAction.TargetOptions.ToList();
			if (list.Any())
			{
				int num = list.FindIndex((TargetOptionDto t) => t.TargetId == SelectedTargetId);
				int index = ((num <= 0) ? (list.Count - 1) : (num - 1));
				SelectedTargetId = list[index].TargetId;
				StateHasChanged();
			}
		}
		return Task.CompletedTask;
	}

	private void LogStateChanges()
	{
		if (GameState == null || PreviousGameState == null)
		{
			return;
		}
		if (GameState.CurrentPhase != PreviousGameState.CurrentPhase)
		{
			AddLogEntry("Phase changed to " + GameState.CurrentPhase, isImportant: true);
		}
		if (GameState.TurnNumber != PreviousGameState.TurnNumber)
		{
			AddLogEntry($"Turn {GameState.TurnNumber} begins", isImportant: true);
		}
		foreach (KeyValuePair<string, PlayerStateDto> player in GameState.Players)
		{
			string key = player.Key;
			PlayerStateDto value = player.Value;
			if (PreviousGameState.Players.TryGetValue(key, out PlayerStateDto value2))
			{
				if (value.Health < value2.Health)
				{
					AddLogEntry($"{value.HeroName} took {value2.Health - value.Health} damage");
				}
				else if (value.Health > value2.Health)
				{
					AddLogEntry($"{value.HeroName} healed {value.Health - value2.Health} damage");
				}
			}
		}
		if (GameState.Villain != null && PreviousGameState.Villain != null && GameState.Villain.Health < PreviousGameState.Villain.Health)
		{
			AddLogEntry($"{GameState.Villain.Name} took {PreviousGameState.Villain.Health - GameState.Villain.Health} damage");
		}
		if (GameState.MainSchemes?.FirstOrDefault() != null && PreviousGameState.MainSchemes?.FirstOrDefault() != null)
		{
			SchemeStateDto schemeStateDto = GameState.MainSchemes.First();
			SchemeStateDto schemeStateDto2 = PreviousGameState.MainSchemes.First();
			if (schemeStateDto.Threat > schemeStateDto2.Threat)
			{
				AddLogEntry($"{schemeStateDto.Name} gained {schemeStateDto.Threat - schemeStateDto2.Threat} threat");
			}
			else if (schemeStateDto.Threat < schemeStateDto2.Threat)
			{
				AddLogEntry($"{schemeStateDto.Name} removed {schemeStateDto2.Threat - schemeStateDto.Threat} threat");
			}
		}
		if (GameState.GameOver && !PreviousGameState.GameOver)
		{
			if (GameStateSnapshot.IsVictoryResult(GameState.Result))
			{
				AddLogEntry("VICTORY! The heroes have won!", isImportant: true);
			}
			else
			{
				AddLogEntry("DEFEAT! The villain has won!", isImportant: true);
			}
		}
	}

	private void AddLogEntry(string message, bool isImportant = false)
	{
		GameLogEntries.Add(new GameLog.GameLogEntry
		{
			Message = message,
			IsImportant = isImportant,
			Timestamp = DateTime.Now
		});
		if (GameLogEntries.Count > 200)
		{
			GameLogEntries.RemoveAt(0);
		}
	}

	private Task HandleCardZoom()
	{
		if (HoveredCardForZoom != null && CardZoomRef != null)
		{
			CardZoomRef.Show(HoveredCardForZoom);
		}
		return Task.CompletedTask;
	}

	private void InitiateCombat(string attackerName, string targetName, int baseAttack)
	{
		IsCombatActive = true;
		CombatAttackerName = attackerName;
		CombatTargetName = targetName;
		CombatBaseAttack = baseAttack;
		PlayerStateDto currentPlayer = CurrentPlayer;
		if (currentPlayer != null)
		{
			CombatCurrentHealth = currentPlayer.Health;
			CombatMaxHealth = currentPlayer.MaxHealth;
		}
		StateHasChanged();
	}

	private async Task RevealBoostCard()
	{
		if (GameState?.RevealedBoostCards != null)
		{
			CombatBoostCards = GameState.RevealedBoostCards;
			CombatTotalBoost = GameState.RevealedBoostCards.Sum((BoostCardDto b) => b.BoostIcons);
		}
		StateHasChanged();
		await Task.Delay(1500);
	}

	private async Task ProceedToDefenseChoice()
	{
		if (GameState?.PendingDecision != null)
		{
			CombatDefenderOptions = GameState.PendingDecision.Options;
			CombatInterruptOptions = GameState.PendingDecision.InterruptOptions;
		}
		StateHasChanged();
	}

	private async Task SelectDefender(DefenderOptionDto defender)
	{
		CombatDefenderName = defender.DefenderName;
		CombatDefenseUsed = defender.DefenseValue;
		int num = CombatBaseAttack + CombatTotalBoost;
		CombatFinalDamage = Math.Max(0, num - CombatDefenseUsed);
		CombatPreviousHealth = CombatCurrentHealth;
		CombatCurrentHealth = Math.Max(0, CombatCurrentHealth - CombatFinalDamage);
		CombatDefenderExhausted = true;
		StateHasChanged();
		await OnDefenderSelected.InvokeAsync(defender.DefenderId);
	}

	private async Task UseInterrupt(InterruptOptionDto interrupt)
	{
		InterruptDecision arg = new InterruptDecision
		{
			InterruptId = interrupt.InterruptId,
			SourceCardId = interrupt.SourceCardId
		};
		await OnInterruptSelected.InvokeAsync(arg);
		CompleteCombat();
	}

	private async Task TakeFullDamage()
	{
		CombatDefenderName = null;
		CombatDefenseUsed = 0;
		int combatFinalDamage = CombatBaseAttack + CombatTotalBoost;
		CombatFinalDamage = combatFinalDamage;
		CombatPreviousHealth = CombatCurrentHealth;
		CombatCurrentHealth = Math.Max(0, CombatCurrentHealth - CombatFinalDamage);
		CombatDefenderExhausted = false;
		StateHasChanged();
		await OnDefenderSelected.InvokeAsync("no_defend");
	}

	private void CompleteCombat()
	{
		IsCombatActive = false;
		CombatBoostCards = null;
		CombatDefenderOptions = null;
		CombatInterruptOptions = null;
		StateHasChanged();
	}

	public void Dispose()
	{
		KeyboardService?.Dispose();
	}
}
