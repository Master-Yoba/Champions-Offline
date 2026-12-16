using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using __Blazor.MarvelChampions.Web.Client.Components.Game.V2.BoardV2;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class BoardV2 : ComponentBase, IDisposable
{
	private record Power(string Type, string Label, string Icon, string? Hint, AvailableActionDto? Action = null);

	private sealed record SpotCardAct(CardDto Card, string Verb, string Kind, string? Out, string Title, Func<Task> Run);

	private readonly CardPeek _peek = new CardPeek();

	private readonly CardMenuHost _cardMenu = new CardMenuHost();

	private readonly BoardDeltas _deltas = new BoardDeltas();

	private GameStateSnapshot? _deltaBaseline;

	private bool _railOpen;

	private string _railTab = "log";

	private BoardTargeting _targeting = BoardTargeting.None;

	private AvailableActionDto? _pendingAction;

	private CardDto? _cardAwaitingPayment;

	private VillainTheme _theme = VillainThemes.Default;

	private string? _villainKey;

	private string? _viewSeat;

	private string? _lastActing;

	private string? _iconLit;

	private string? _promptLit;

	private string? _promptLitFor;

	private string? _lastDecisionNotified;

	private int _lastDefeatSeq = -1;

	private string? _declinedDefend;

	private string? _offeredDefend;

	private static readonly string SurgeBurstPoints = string.Join(" ", Enumerable.Range(0, 28).Select((int i) =>
	{
		double num = Math.PI * (double)i / 14.0 - Math.PI / 2.0;
		int num2 = ((i % 2 == 1) ? 30 : (new int[14]
		{
			49, 42, 47, 40, 48, 44, 46, 41, 49, 43,
			45, 40, 47, 42
		})[i / 2]);
		return FormattableString.Invariant($"{(double)num2 * Math.Cos(num):0.#},{(double)num2 * Math.Sin(num):0.#}");
	}));

	private CardDto? _allyActs;

	private PermanentZones? _zones;

	private bool _peekLatched;

	private bool _hadPrompt;

	private string? _peekPromptKey;

	private bool _overPeeking;

	private bool _wasPicking;

	private HandPayment? _pay;

	private ResourceDemand? _demand;

	private readonly List<Guid> _handPicked = new List<Guid>();

	private string? _handKey;

	private string? _facedFor;

	private bool _turnBanner;

	private DateTime _turnBannerAt;

	private string? _turnBannerLog;

	private CancellationTokenSource? _turnBannerCts;

	private const int TurnBannerMs = 5000;

	public const string FollowActiveKey = "mc.followActive";

	private bool _followActive;

	private string? _followActing;

	private bool? _followWasMine;

	private HashSet<Guid> _justPlayed = new HashSet<Guid>();

	private CancellationTokenSource? _justPlayedCts;

	private const int BeatHoldMs = 750;

	private string? _beatPhase;

	private bool _holdingBeat;

	private CancellationTokenSource? _beatHold;

	private bool _motionOn = true;

	private bool _zoomMode;

	private DotNetObjectReference<CardPeek>? _peekRef;

	private BoardTargeting _promptTargeting = BoardTargeting.None;

	private string? _promptKey;

	private List<DefenderOptionDto> _defendButtons = new List<DefenderOptionDto>();

	private bool _defendingOnBoard;

	private static readonly HashSet<Guid> NoResponders = new HashSet<Guid>();

	private List<Guid>? _blankedSource;

	private HashSet<Guid> _blanked = new HashSet<Guid>();

	private string? _autoAnswered;

	private int _trailAt;

	private string? _revealShown;

	private string? _drawnFromDeck;

	private static readonly string[] PowerOrder = new string[4] { "Attack", "Thwart", "Recover", "ChangeForm" };

	private (string CardId, string Seat)? _actAs;

	private bool _endArmed;

	private const string Pass = "pass";

	private bool _settings;

	private bool _leaveConfirm;

	private bool _leaveConcedeArmed;

	private bool _feedback;

	private bool _debug;

	public const string ArenaStorageKey = "mc-arena";

	public const string BoardThemeStorageKey = "mc-board-theme";

	private string _boardTheme = "classic";

	private bool _moreOpen;

	private bool _isAdmin;

	private bool _signedIn;

	private List<PileSheet.Group> _pile = new List<PileSheet.Group>();

	private string _pileTitle = "";

	private static readonly (string Type, string Label)[] EncounterTypeOrder = new (string, string)[6]
	{
		("Minion", "Minions"),
		("SideScheme", "Side schemes"),
		("Treachery", "Treacheries"),
		("Attachment", "Attachments"),
		("Environment", "Environments"),
		("Obligation", "Obligations")
	};

	private string? _arrowKey;

	private List<string> ArenaFeed
	{
		get
		{
			List<string> list = new List<string>();
			string text = null;
			foreach (GameLogEntryDto item in (GameState?.RecentLog ?? new List<GameLogEntryDto>()).AsEnumerable().Reverse().Where(BoardRail.IsForPlayers))
			{
				string text2 = BoardRail.Clean(item.Message);
				if (text2.Length != 0 && !(text2 == text))
				{
					text = text2;
					list.Add(text2);
					if (list.Count == 3)
					{
						break;
					}
				}
			}
			return list;
		}
	}

	[Parameter]
	public GameStateSnapshot? GameState { get; set; }

	[Parameter]
	public string GameId { get; set; } = "";

	[Parameter]
	public EventCallback OnSimulateTurn { get; set; }

	[Parameter]
	public bool IsSimulating { get; set; }

	[Parameter]
	public string MyPlayerId { get; set; } = "";

	[Parameter]
	public bool IsSpectator { get; set; }

	[Parameter]
	public bool IsReplay { get; set; }

	[Parameter]
	public List<string> PlayingNames { get; set; } = new List<string>();

	[Parameter]
	public EventCallback<PlayerAction> OnAction { get; set; }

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
	public EventCallback<int> OnRewind { get; set; }

	[Parameter]
	public EventCallback OnAcknowledgmentContinue { get; set; }

	[Parameter]
	public EventCallback OnRulesLookup { get; set; }

	[Parameter]
	public EventCallback OnResetGame { get; set; }

	[Parameter]
	public EventCallback<GameStateSnapshot> OnStateReplaced { get; set; }

	private int CityMapSeat
	{
		get
		{
			if (!IsSpectator)
			{
				return Viewing?.PlayerNumber ?? Me?.PlayerNumber ?? 0;
			}
			return 0;
		}
	}

	private PlayerStateDto? Me
	{
		get
		{
			PlayerStateDto? playerStateDto = GameState?.Players?.GetValueOrDefault(MyPlayerId);
			if (playerStateDto == null)
			{
				GameStateSnapshot? gameState = GameState;
				if (gameState == null)
				{
					return null;
				}
				Dictionary<string, PlayerStateDto> players = gameState.Players;
				if (players == null)
				{
					return null;
				}
				playerStateDto = players.Values.FirstOrDefault();
			}
			return playerStateDto;
		}
	}

	private List<CardDto> StoredEvents => (from c in (Me?.Supports ?? new List<CardDto>()).SelectMany((CardDto s) => s.AttachedCards ?? new List<CardDto>())
		where c.Type == "Event"
		select c).ToList();

	private List<PlayerStateDto> Seats => GameState?.Players?.Values.OrderBy((PlayerStateDto p) => p.PlayerNumber).ToList() ?? new List<PlayerStateDto>();

	private PlayerStateDto? Viewing => ((_viewSeat == null) ? null : GameState?.Players?.GetValueOrDefault(_viewSeat)) ?? (IsSpectator ? Seats.FirstOrDefault((PlayerStateDto p) => p.IsActivePlayer) : null) ?? Me;

	private GameAreaDto? ViewedArea
	{
		get
		{
			List<GameAreaDto> list = GameState?.GameAreas;
			if (list == null || list.Count <= 0 || Viewing == null)
			{
				return null;
			}
			return list.FirstOrDefault((GameAreaDto a) => a.Id == Viewing.GameAreaId);
		}
	}

	private bool ViewedAreaIsActing
	{
		get
		{
			if (ViewedArea != null)
			{
				return Seats.FirstOrDefault((PlayerStateDto p) => p.IsActivePlayer)?.GameAreaId == ViewedArea.Id;
			}
			return true;
		}
	}

	private VillainStateDto StageVillain
	{
		get
		{
			VillainStateDto villain;
			if (ViewedArea != null && !ViewedAreaIsActing)
			{
				villain = ViewedArea.Villain;
				if (villain == null)
				{
					return new VillainStateDto
					{
						Name = "No villain in play"
					};
				}
			}
			else
			{
				villain = GameState.Villain;
			}
			return villain;
		}
	}

	private List<SchemeStateDto> StageMainSchemes
	{
		get
		{
			if (ViewedArea != null && !ViewedAreaIsActing)
			{
				return ViewedArea.MainSchemes;
			}
			return GameState.MainSchemes;
		}
	}

	private List<SchemeStateDto> StageSideSchemes
	{
		get
		{
			if (ViewedArea != null && !ViewedAreaIsActing)
			{
				return ViewedArea.SideSchemes;
			}
			return GameState.SideSchemes;
		}
	}

	private string? PromptLitKey
	{
		get
		{
			string text = GameState?.PendingDecision?.DecisionId;
			if (text == null)
			{
				if (!_targeting.Active)
				{
					return null;
				}
				text = "basic:" + _pendingAction?.SourceCardId + ":" + _pendingAction?.ActionType;
			}
			return text;
		}
	}

	private int StageAcceleration
	{
		get
		{
			if (ViewedArea != null && !ViewedAreaIsActing)
			{
				return ViewedArea.AccelerationTokens;
			}
			return GameState.TotalAccelerationThreat;
		}
	}

	private int StageEncounterDeck
	{
		get
		{
			if (ViewedArea != null && !ViewedAreaIsActing && GameState?.Competitive != null)
			{
				return ViewedArea.EncounterDeckCount;
			}
			return GameState.EncounterDeckCount;
		}
	}

	private int StageEncounterDiscard
	{
		get
		{
			if (ViewedArea != null && !ViewedAreaIsActing && GameState?.Competitive != null)
			{
				return ViewedArea.EncounterDiscardCount;
			}
			return GameState.EncounterDiscardCount;
		}
	}

	private CardDto? StageEncounterDiscardTop
	{
		get
		{
			if (ViewedArea != null && !ViewedAreaIsActing && GameState?.Competitive != null)
			{
				return null;
			}
			return GameState?.EncounterDiscard?.FirstOrDefault();
		}
	}

	private bool ViewingEnemySide
	{
		get
		{
			if (GameState?.Competitive != null && Viewing != null && Me != null)
			{
				return Viewing.Side != Me.Side;
			}
			return false;
		}
	}

	private bool ViewingMine
	{
		get
		{
			if (!IsSpectator && Viewing != null)
			{
				return Viewing.PlayerId == Me?.PlayerId;
			}
			return false;
		}
	}

	private string? LocalByRequestSeat
	{
		get
		{
			if (!IsSpectator)
			{
				GameStateSnapshot gameState = GameState;
				if (gameState != null && gameState.PlayerCount > 1 && gameState.IsLocalMultiplayer)
				{
					PlayerStateDto viewing = Viewing;
					if (viewing != null && !viewing.IsActivePlayer && GameState.ByRequestActionsBySeat.ContainsKey(viewing.PlayerId))
					{
						return Viewing.PlayerId;
					}
				}
			}
			return null;
		}
	}

	private bool CanActOnViewedBoard
	{
		get
		{
			if (!ViewingMine)
			{
				return LocalByRequestSeat != null;
			}
			return true;
		}
	}

	private HashSet<string>? ByRequestSeats
	{
		get
		{
			if (IsSpectator || GameState == null || GameState.PendingDecision != null)
			{
				return null;
			}
			if (GameState.ByRequestActionsBySeat.Count > 0)
			{
				return GameState.ByRequestActionsBySeat.Keys.ToHashSet();
			}
			if (!ByRequest || Me == null)
			{
				return null;
			}
			return new HashSet<string> { Me.PlayerId };
		}
	}

	private IReadOnlySet<string>? ByRequestUsableIds
	{
		get
		{
			if (LocalByRequestSeat == null && !ByRequest)
			{
				return null;
			}
			return (from a in BoardActions
				where a.ActionType == "UseAbility" && a.IsEnabled && a.SourceCardId != null
				select a.SourceCardId).ToHashSet();
		}
	}

	private List<AvailableActionDto> BoardActions
	{
		get
		{
			string localByRequestSeat = LocalByRequestSeat;
			List<AvailableActionDto> list;
			if (localByRequestSeat != null)
			{
				GameStateSnapshot? gameState = GameState;
				if (gameState != null && gameState.ByRequestActionsBySeat.TryGetValue(localByRequestSeat, out List<AvailableActionDto> value))
				{
					list = value;
					goto IL_0043;
				}
			}
			list = GameState?.AvailableActions;
			if (list == null)
			{
				return new List<AvailableActionDto>();
			}
			goto IL_0043;
			IL_0043:
			return list;
		}
	}

	private bool IsMyTurn
	{
		get
		{
			PlayerStateDto? me = Me;
			if (me != null && me.IsActivePlayer)
			{
				PlayerStateDto? me2 = Me;
				if (me2 == null || !me2.IsEliminated)
				{
					GameStateSnapshot? gameState = GameState;
					if (gameState == null)
					{
						return false;
					}
					return gameState.CurrentPhase?.Contains("Player", StringComparison.OrdinalIgnoreCase) == true;
				}
			}
			return false;
		}
	}

	private bool IsActingSeat
	{
		get
		{
			if (!IsSpectator)
			{
				return Me?.IsActivePlayer ?? false;
			}
			return false;
		}
	}

	private bool ByRequest
	{
		get
		{
			if (Online && !IsSpectator)
			{
				PlayerStateDto me = Me;
				if (me != null && !me.IsActivePlayer)
				{
					GameStateSnapshot? gameState = GameState;
					if (gameState != null && gameState.AvailableActionsAreByRequest && GameState.CurrentPhase == "Player Phase" && GameState.PendingDecision == null && ActivePayment == null)
					{
						return !GameState.GameOver;
					}
				}
			}
			return false;
		}
	}

	private bool MayAct
	{
		get
		{
			if (!IsActingSeat && !ByRequest)
			{
				return LocalByRequestSeat != null;
			}
			return true;
		}
	}

	private bool Online
	{
		get
		{
			GameStateSnapshot gameState = GameState;
			if (gameState != null && gameState.PlayerCount > 1)
			{
				return !gameState.IsLocalMultiplayer;
			}
			return false;
		}
	}

	private string? RailViewerId
	{
		get
		{
			GameStateSnapshot? gameState = GameState;
			if (gameState == null || !gameState.IsLocalMultiplayer)
			{
				return Me?.PlayerId;
			}
			return null;
		}
	}

	private string ActingBeatLabel
	{
		get
		{
			PlayerStateDto playerStateDto = Seats.FirstOrDefault((PlayerStateDto s) => s.IsActivePlayer);
			if (playerStateDto == null)
			{
				return "";
			}
			if (!Online || string.IsNullOrEmpty(playerStateDto.PlayerName) || !(playerStateDto.PlayerName != playerStateDto.HeroName))
			{
				return playerStateDto.HeroName;
			}
			return playerStateDto.HeroName + " · " + playerStateDto.PlayerName;
		}
	}

	private PlayerStateDto? WaitingOnSeat
	{
		get
		{
			if (GameState == null)
			{
				return null;
			}
			if (IsSpectator)
			{
				PendingDecisionDto spd = GameState.PendingDecision;
				if (spd != null)
				{
					return Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == spd.OwnerPlayerNumber) ?? Seats.FirstOrDefault((PlayerStateDto s) => s.IsActivePlayer) ?? Seats.FirstOrDefault();
				}
				if (ActivePayment != null || IsDiscardPhase)
				{
					return Seats.FirstOrDefault((PlayerStateDto s) => s.IsActivePlayer) ?? Seats.FirstOrDefault();
				}
				return null;
			}
			if (!Online)
			{
				return null;
			}
			PendingDecisionDto pd = GameState.PendingDecision;
			if (pd != null && pd.OwnerPlayerNumber > 0 && pd.OwnerPlayerNumber != Me?.PlayerNumber)
			{
				return Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == pd.OwnerPlayerNumber);
			}
			if (GameState.PendingDecision == null && ActivePayment != null && !IsActingSeat)
			{
				return Seats.FirstOrDefault((PlayerStateDto s) => s.IsActivePlayer);
			}
			if (IsDiscardPhase && !IsActingSeat)
			{
				return Seats.FirstOrDefault((PlayerStateDto s) => s.IsActivePlayer);
			}
			return null;
		}
	}

	private bool WaitingOnMulligan
	{
		get
		{
			if (WaitingOnSeat != null)
			{
				return GameState?.PendingDecision?.DecisionType == "Mulligan";
			}
			return false;
		}
	}

	private bool ViewingOtherSeatDuringOwnMulligan
	{
		get
		{
			if (Online && !IsSpectator && !ViewingMine && WaitingOnSeat == null)
			{
				return GameState?.PendingDecision?.DecisionType == "Mulligan";
			}
			return false;
		}
	}

	private string? WaitingForMeElsewhere
	{
		get
		{
			if (!Online || IsSpectator || Me == null || ViewingMine || Viewing == null)
			{
				return null;
			}
			PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
			if (pendingDecisionDto != null && pendingDecisionDto.OwnerPlayerNumber > 0 && pendingDecisionDto.OwnerPlayerNumber == Me.PlayerNumber)
			{
				return "You have a decision waiting";
			}
			if (IsActingSeat && GameState?.PendingDecision == null)
			{
				return "It's your turn";
			}
			return null;
		}
	}

	private int AttackedSeat
	{
		get
		{
			PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
			if (pendingDecisionDto == null || !(pendingDecisionDto.DecisionType == "DefendDecision") || pendingDecisionDto.DefenderSelected)
			{
				PendingDecisionDto pendingDecisionDto2 = GameState?.PendingDecision;
				if (pendingDecisionDto2 == null || !(pendingDecisionDto2.DecisionType == "DefendRequest") || !pendingDecisionDto2.DefendRequestIsOffer)
				{
					PendingDecisionDto pendingDecisionDto3 = GameState?.PendingDecision;
					if (pendingDecisionDto3 == null || !(pendingDecisionDto3.DecisionType == "DefendRequest"))
					{
						return 0;
					}
					return pendingDecisionDto3.DefendRequestFromPlayerNumber;
				}
				return pendingDecisionDto2.OwnerPlayerNumber;
			}
			return pendingDecisionDto.OwnerPlayerNumber;
		}
	}

	private PlayerStateDto? PromptSeat
	{
		get
		{
			if (GameState == null || Seats.Count < 2)
			{
				return null;
			}
			PendingDecisionDto pendingDecision = GameState.PendingDecision;
			int num;
			if (pendingDecision == null || pendingDecision.OwnerPlayerNumber <= 0)
			{
				if (GameState.PendingDecision == null)
				{
					PendingCardPaymentDto activePayment = ActivePayment;
					if (activePayment != null && activePayment.PayerPlayerNumber > 0)
					{
						num = activePayment.PayerPlayerNumber;
						goto IL_0072;
					}
				}
				num = GameState.CurrentPlayerNumber;
			}
			else
			{
				num = pendingDecision.OwnerPlayerNumber;
			}
			goto IL_0072;
			IL_0072:
			int n = num;
			return Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == n);
		}
	}

	private string? PromptHue
	{
		get
		{
			PlayerStateDto promptSeat = PromptSeat;
			if (promptSeat == null)
			{
				return null;
			}
			return "seat-hue " + SeatHue.Css(promptSeat.Aspect);
		}
	}

	private int AskedSeat
	{
		get
		{
			if (!PanelMode && !StripMode && !StagedPanel)
			{
				return 0;
			}
			return PromptSeat?.PlayerNumber ?? 0;
		}
	}

	private List<DefenderOptionDto>? MyDefendOptions
	{
		get
		{
			if (!Online || IsSpectator || Me == null)
			{
				return null;
			}
			PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
			if (pendingDecisionDto == null || pendingDecisionDto.DecisionType != "DefendDecision" || pendingDecisionDto.DefenderSelected)
			{
				return null;
			}
			if (pendingDecisionDto.OwnerPlayerNumber == Me.PlayerNumber)
			{
				return null;
			}
			return pendingDecisionDto.Options.Where((DefenderOptionDto o) => o.CanDefend && o.OwnerPlayerNumber == Me.PlayerNumber).ToList();
		}
	}

	private AvailableActionDto? PassAction => GameState?.AvailableActions?.FirstOrDefault((AvailableActionDto a) => a.ActionType == "Pass");

	private bool TableNoticeQuiet
	{
		get
		{
			if (CanEndTurn && !_targeting.Active && !HasPrompt)
			{
				GameStateSnapshot? gameState = GameState;
				if (gameState == null || !gameState.GameOver)
				{
					return !WatchingPhase;
				}
			}
			return false;
		}
	}

	private bool CanEndTurn
	{
		get
		{
			if (IsActingSeat)
			{
				AvailableActionDto? passAction = PassAction;
				if ((passAction == null || passAction.IsEnabled) && GameState?.PendingDecision == null && !PickingOnBoard && !PickingInHand)
				{
					return !IsDiscardPhase;
				}
			}
			return false;
		}
	}

	private string? TargetingSource
	{
		get
		{
			if (!_targeting.Active)
			{
				PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
				if (pendingDecisionDto == null || !(pendingDecisionDto.DecisionType == "DefendDecision"))
				{
					return WithChooser(GameState?.PendingDecision?.SourceCardShortName ?? GameState?.PendingDecision?.SourceCard?.Name);
				}
				if (!string.IsNullOrEmpty(pendingDecisionDto.AttackSourceName))
				{
					return pendingDecisionDto.AttackSourceName;
				}
				return pendingDecisionDto.AttackerName;
			}
			string text = _pendingAction?.SourceCardName;
			if (text == null)
			{
				AvailableActionDto? pendingAction = _pendingAction;
				if (pendingAction == null)
				{
					return null;
				}
				text = pendingAction.ActionType;
			}
			return text;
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

	private int HandSizeLimit
	{
		get
		{
			PlayerStateDto? me = Me;
			if (me == null || me.HandSize <= 0)
			{
				PlayerStateDto? me2 = Me;
				if (me2 == null || !me2.IsHeroForm)
				{
					return 7;
				}
				return 6;
			}
			return Me.HandSize;
		}
	}

	private bool HasPrompt
	{
		get
		{
			if (GameState != null && !GameState.GameOver)
			{
				if (GameState.PendingAcknowledgment == null && ActivePayment == null && GameState.PendingDecision == null)
				{
					return IsDiscardPhase;
				}
				return true;
			}
			return false;
		}
	}

	private PendingCardPaymentDto? ActivePayment
	{
		get
		{
			PendingCardPaymentDto pendingCardPaymentDto = GameState?.PendingCardPayment;
			if (pendingCardPaymentDto == null)
			{
				PendingUpgradePaymentDto pendingUpgradePaymentDto = GameState?.PendingUpgradePayment;
				if (pendingUpgradePaymentDto == null)
				{
					return null;
				}
				pendingCardPaymentDto = new PendingCardPaymentDto
				{
					CardUniqueId = pendingUpgradePaymentDto.CardId,
					CardId = pendingUpgradePaymentDto.CardId,
					CardName = pendingUpgradePaymentDto.CardName,
					OriginalCost = pendingUpgradePaymentDto.OriginalCost,
					CurrentCost = pendingUpgradePaymentDto.RequiredCost,
					TargetCardId = pendingUpgradePaymentDto.TargetCardId,
					ImageUrl = pendingUpgradePaymentDto.ImageUrl
				};
			}
			return pendingCardPaymentDto;
		}
	}

	private bool WatchingPhase
	{
		get
		{
			if (GameState?.PendingDecision?.DecisionType == "VillainPhaseStep" && !GameState.GameOver && !HoldingBeat)
			{
				return GameState.PendingAcknowledgment == null;
			}
			return false;
		}
	}

	private bool StagedPanel
	{
		get
		{
			if (Staged)
			{
				return !WatchingPhase;
			}
			return false;
		}
	}

	private bool CanStepPhase
	{
		get
		{
			if (WatchingPhase && !IsSpectator)
			{
				return PhaseStepOwner == null;
			}
			return false;
		}
	}

	private List<string>? SpotPhaseSoFar
	{
		get
		{
			VillainLedgerDto villainLedgerDto = GameState?.VillainLedger;
			if (villainLedgerDto != null && villainLedgerDto.Live)
			{
				List<VillainLedgerEntryDto> entries = villainLedgerDto.Entries;
				if (entries != null && entries.Count > 0)
				{
					return (from e in villainLedgerDto.Entries
						where e.StepType != "Note"
						select e.Lines.FirstOrDefault((string l) => l.Length <= 70) ?? e.Title into l
						where !string.IsNullOrWhiteSpace(l)
						select l).TakeLast(6).ToList();
				}
			}
			return null;
		}
	}

	private PlayerStateDto? PhaseStepOwner
	{
		get
		{
			if (Online)
			{
				PendingDecisionDto pd = GameState?.PendingDecision;
				if (pd != null && pd.OwnerPlayerNumber > 0 && pd.OwnerPlayerNumber != Me?.PlayerNumber)
				{
					return Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == pd.OwnerPlayerNumber);
				}
			}
			return null;
		}
	}

	private string PhaseStepText => PhaseStep.Text(GameState?.PendingDecision);

	private VillainLedgerEntryDto? PhaseBeat
	{
		get
		{
			VillainLedgerDto villainLedgerDto = GameState?.VillainLedger;
			if (villainLedgerDto != null)
			{
				List<VillainLedgerEntryDto> entries = villainLedgerDto.Entries;
				if (entries != null && entries.Count > 0)
				{
					VillainLedgerEntryDto villainLedgerEntryDto = villainLedgerDto.Entries.LastOrDefault((VillainLedgerEntryDto e) => e.StepType == GameState.PendingDecision?.VillainPhaseStepType);
					if (villainLedgerEntryDto == null)
					{
						List<VillainLedgerEntryDto> entries2 = villainLedgerDto.Entries;
						villainLedgerEntryDto = entries2[entries2.Count - 1];
					}
					return villainLedgerEntryDto;
				}
			}
			return null;
		}
	}

	private List<string> PhaseRevealLines
	{
		get
		{
			VillainLedgerEntryDto phaseBeat = PhaseBeat;
			if (phaseBeat != null)
			{
				List<string> lines = phaseBeat.Lines;
				if (lines != null && lines.Count > 0)
				{
					return phaseBeat.Lines;
				}
			}
			string text = GameState?.PendingDecision?.VillainPhaseStepDetails;
			if (!string.IsNullOrWhiteSpace(text))
			{
				return new List<string> { text };
			}
			return new List<string>();
		}
	}

	private List<VillainLedgerCardDto>? PhaseRevealCards
	{
		get
		{
			List<VillainLedgerCardDto> list = new List<VillainLedgerCardDto>();
			VillainLedgerEntryDto phaseBeat = PhaseBeat;
			if (phaseBeat != null)
			{
				List<VillainLedgerCardDto> cards = phaseBeat.Cards;
				if (cards != null && cards.Count > 0)
				{
					list.AddRange(phaseBeat.Cards);
				}
			}
			foreach (BoostCardDto b in BoostToShow ?? new List<BoostCardDto>())
			{
				if (!list.Any((VillainLedgerCardDto c) => c.Role == "boost" && string.Equals(c.Name, b.Name, StringComparison.OrdinalIgnoreCase)))
				{
					list.Add(new VillainLedgerCardDto
					{
						Name = b.Name,
						ImageUrl = (b.ImageUrl ?? ""),
						Type = (b.Type ?? ""),
						Role = "boost",
						BoostIcons = b.BoostIcons,
						Surge = b.HasSurge,
						AbilityText = (b.BoostAbilityText ?? "")
					});
				}
			}
			foreach (EncounterCardDto e in EncounterCardsToShow())
			{
				if (list.Any((VillainLedgerCardDto c) => string.Equals(c.Name, e.Name, StringComparison.OrdinalIgnoreCase)))
				{
					continue;
				}
				list.Add(new VillainLedgerCardDto
				{
					Name = e.Name,
					ImageUrl = (e.ImageUrl ?? ""),
					Type = e.CardType,
					Role = "encounter",
					Surge = e.HasSurge,
					Cancelled = e.WasCancelled,
					Source = (e.Source ?? "")
				});
				string from = "Revealed by " + e.Name;
				foreach (VillainLedgerCardDto b2 in GameState?.VillainLedger?.Entries.SelectMany((VillainLedgerEntryDto r) => r.Cards).Where((VillainLedgerCardDto c) => c.Role == "brought-in" && c.Source == from) ?? Enumerable.Empty<VillainLedgerCardDto>())
				{
					if (!list.Any((VillainLedgerCardDto c) => c.UniqueId == b2.UniqueId && c.Role == "brought-in"))
					{
						list.Add(b2);
					}
				}
			}
			if (list.Count != 0)
			{
				return list;
			}
			return null;
		}
	}

	private (string Name, List<string> Lines)? PreviousEncounterOutcome
	{
		get
		{
			List<VillainLedgerEntryDto> list = GameState?.VillainLedger?.Entries;
			if (list == null || list.Count <= 0)
			{
				return null;
			}
			VillainLedgerEntryDto phaseBeat = PhaseBeat;
			bool flag;
			if (phaseBeat != null)
			{
				string stepType = phaseBeat.StepType;
				if (stepType == "DealEncounterCard" || stepType == "EncounterCardRevealed")
				{
					flag = true;
					goto IL_0068;
				}
			}
			flag = false;
			goto IL_0068;
			IL_0068:
			if (!flag)
			{
				return null;
			}
			for (int num = list.Count - 1; num >= 0; num--)
			{
				VillainLedgerEntryDto villainLedgerEntryDto = list[num];
				VillainLedgerCardDto villainLedgerCardDto = villainLedgerEntryDto.Cards.FirstOrDefault((VillainLedgerCardDto c) => c.Role == "encounter");
				if (villainLedgerCardDto != null && villainLedgerEntryDto != phaseBeat)
				{
					if (villainLedgerEntryDto.Outcome.Count <= 0)
					{
						return null;
					}
					return (villainLedgerCardDto.Name, villainLedgerEntryDto.Outcome);
				}
			}
			return null;
		}
	}

	private bool StageVillainActing
	{
		get
		{
			PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
			if (pendingDecisionDto != null && pendingDecisionDto.DecisionType == "DefendDecision" && !pendingDecisionDto.DefenderSelected)
			{
				if (pendingDecisionDto.AttackerUniqueId.HasValue)
				{
					Guid? attackerUniqueId = pendingDecisionDto.AttackerUniqueId;
					Guid? guid = GameState.Villain?.UniqueId;
					if (attackerUniqueId.HasValue != guid.HasValue)
					{
						return false;
					}
					if (!attackerUniqueId.HasValue)
					{
						return true;
					}
					return attackerUniqueId.GetValueOrDefault() == guid.GetValueOrDefault();
				}
				return true;
			}
			if (WatchingPhase)
			{
				VillainLedgerEntryDto phaseBeat = PhaseBeat;
				if (phaseBeat != null)
				{
					string stepType = phaseBeat.StepType;
					if ((!(stepType == "VillainActivates") && !(stepType == "MinionActivates")) || 1 == 0)
					{
						return false;
					}
					string text = GameState?.Villain?.ImageUrl;
					if (!string.IsNullOrEmpty(text))
					{
						return string.Equals(text, phaseBeat.ImageUrl, StringComparison.OrdinalIgnoreCase);
					}
					return false;
				}
			}
			return false;
		}
	}

	private Guid? ActingEnemyId
	{
		get
		{
			PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
			if (pendingDecisionDto != null)
			{
				string decisionType = pendingDecisionDto.DecisionType;
				if (!(decisionType == "DefendDecision"))
				{
					if (decisionType == "InterruptSelection")
					{
						return pendingDecisionDto.AttackerUniqueId;
					}
				}
				else if (!pendingDecisionDto.DefenderSelected)
				{
					return pendingDecisionDto.AttackerUniqueId;
				}
			}
			return null;
		}
	}

	private List<BoostCardDto>? BoostToShow
	{
		get
		{
			List<BoostCardDto> list = GameState?.RevealedBoostCards;
			if (list == null || list.Count <= 0)
			{
				return GameState?.PendingDecision?.VillainPhaseBoostCards;
			}
			return list;
		}
	}

	private bool IsVictory => GameStateSnapshot.IsVictoryResult(GameState?.Result);

	private List<MinionStateDto> VisibleMinions
	{
		get
		{
			List<MinionStateDto> list = GameState?.Minions ?? new List<MinionStateDto>();
			if (GameState?.Competitive == null || Viewing == null)
			{
				return list;
			}
			int side = Viewing.Side;
			return list.Where((MinionStateDto m) =>
			{
				PlayerStateDto playerStateDto = Seats.FirstOrDefault((PlayerStateDto p) => p.PlayerId == m.EngagedWithPlayerId);
				return playerStateDto == null || playerStateDto.Side == side;
			}).ToList();
		}
	}

	private string PhaseLabel
	{
		get
		{
			CompetitiveStateDto competitiveStateDto = GameState?.Competitive;
			string text;
			if (competitiveStateDto == null || competitiveStateDto.Resolved)
			{
				text = GameState?.CurrentPhase;
				if (text == null)
				{
					return "";
				}
			}
			else
			{
				text = ((competitiveStateDto.ActiveSide == 1) ? "Registration" : "Resistance") + " " + ((competitiveStateDto.ActivePhase == "Villain") ? "villain" : "hero") + " phase";
			}
			return text;
		}
	}

	private string ActingLabel
	{
		get
		{
			GameStateSnapshot? gameState = GameState;
			if (gameState == null || !gameState.GameOver)
			{
				if (!IsMyTurn)
				{
					if (!ByRequest)
					{
						return Me?.HeroName + " waiting";
					}
					return Me?.HeroName + " can act now: use an ability or play a card";
				}
				return Me?.HeroName + " to act";
			}
			CompetitiveStateDto competitiveStateDto = GameState?.Competitive;
			if (competitiveStateDto == null)
			{
				if (!IsVictory)
				{
					return "Defeat";
				}
				return "Victory";
			}
			if (competitiveStateDto.WinningSide <= 0)
			{
				if (!competitiveStateDto.IsTie)
				{
					return "Both lost";
				}
				return "Tie";
			}
			return ((competitiveStateDto.WinningSide == 1) ? "Registration" : "Resistance") + " wins";
		}
	}

	private string? HandKey
	{
		get
		{
			if (IsSpectator || Me == null || !ViewingMine || GameState == null)
			{
				return null;
			}
			PendingCardPaymentDto allianceAsk = AllianceAsk;
			List<CardDto> hand;
			if (allianceAsk != null)
			{
				hand = Me.Hand;
				if (hand != null && hand.Count > 0)
				{
					return "ally:" + allianceAsk.CardUniqueId;
				}
			}
			if (WaitingOnSeat != null)
			{
				return null;
			}
			hand = Me.Hand;
			if (hand == null || hand.Count <= 0)
			{
				return null;
			}
			if (IsDiscardPhase)
			{
				return "discard";
			}
			if (GameState.PendingAcknowledgment != null)
			{
				return null;
			}
			PendingCardPaymentDto activePayment = ActivePayment;
			if (activePayment != null && GameState.PendingDecision == null)
			{
				return "pay:" + activePayment.CardUniqueId;
			}
			PendingDecisionDto pendingDecision = GameState.PendingDecision;
			if (pendingDecision != null && pendingDecision.DecisionType == "Mulligan")
			{
				return "mull:" + pendingDecision.DecisionId;
			}
			PendingDecisionDto pendingDecision2 = GameState.PendingDecision;
			if (pendingDecision2 != null && (pendingDecision2.ResourceRequirements?.Total ?? 0) > 0)
			{
				List<CardChoiceOptionDto> cardChoiceOptions = pendingDecision2.CardChoiceOptions;
				if (cardChoiceOptions != null && cardChoiceOptions.Count > 0)
				{
					return "res:" + pendingDecision2.DecisionId;
				}
			}
			PendingDecisionDto pendingDecision3 = GameState.PendingDecision;
			if (pendingDecision3 != null && pendingDecision3.DecisionType == "CardChoice")
			{
				ResourceRequirementsDto? resourceRequirements = pendingDecision3.ResourceRequirements;
				if (resourceRequirements == null || resourceRequirements.Total == 0)
				{
					List<CardChoiceOptionDto> cardChoiceOptions2 = pendingDecision3.CardChoiceOptions;
					if (cardChoiceOptions2 != null && cardChoiceOptions2.Count > 0 && cardChoiceOptions2.All((CardChoiceOptionDto o) =>
					{
						CardDto c = o.Card;
						return c != null && Me.Hand.Any((CardDto h) => h.UniqueId == c.UniqueId);
					}))
					{
						return "pick:" + pendingDecision3.DecisionId;
					}
				}
			}
			return null;
		}
	}

	private bool PickingInHand => ActiveHandPick != null;

	private bool Staged
	{
		get
		{
			if (HasPrompt && !PickingOnBoard && !PickingInHand && !WaitingOnMulligan)
			{
				return !ViewingOtherSeatDuringOwnMulligan;
			}
			return false;
		}
	}

	private HandPick? ActiveHandPick
	{
		get
		{
			string handKey = _handKey;
			if (handKey == null || Me == null || IsSpectator)
			{
				return null;
			}
			GameStateSnapshot? gameState = GameState;
			if (gameState != null && gameState.GameOver)
			{
				return null;
			}
			if (_promptTargeting.Active)
			{
				return null;
			}
			if (handKey.StartsWith("pay:"))
			{
				if (_pay != null && ActivePayment != null)
				{
					return PaymentPick();
				}
				return null;
			}
			if (handKey.StartsWith("ally:"))
			{
				if (_pay != null && AllianceAsk != null)
				{
					return AllianceOfferPick();
				}
				return null;
			}
			if (handKey.StartsWith("res:"))
			{
				if (_demand != null && GameState?.PendingDecision != null)
				{
					return WithUndo(ResourcePick());
				}
				return null;
			}
			if (handKey.StartsWith("pick:"))
			{
				if (GameState?.PendingDecision != null)
				{
					return WithUndo(CardChoiceHandPick());
				}
				return null;
			}
			if (handKey == "discard")
			{
				return WithUndo(DiscardPick());
			}
			return MulliganPick();
		}
	}

	private bool ShowTurnBanner
	{
		get
		{
			if (_turnBanner && !HasPrompt && !PickingOnBoard && !PickingInHand && !WatchingPhase)
			{
				GameStateSnapshot? gameState = GameState;
				if (gameState == null || !gameState.GameOver)
				{
					return !_settings;
				}
			}
			return false;
		}
	}

	private string LogMark => $"{GameState?.RecentLog?.Count}|{GameState?.RecentLog?.LastOrDefault()?.Message}";

	private bool MineToAnswer
	{
		get
		{
			if (HasPrompt && WaitingOnSeat == null)
			{
				return !WaitingOnMulligan;
			}
			return false;
		}
	}

	private List<PlayerStateDto> AllianceTeamMates
	{
		get
		{
			PendingCardPaymentDto activePayment = ActivePayment;
			if (activePayment != null && activePayment.Alliance)
			{
				GameStateSnapshot gameState = GameState;
				if (gameState != null && gameState.IsLocalMultiplayer && Me != null)
				{
					return Seats.Where((PlayerStateDto s) => s.PlayerNumber != Me.PlayerNumber && !s.IsEliminated).ToList();
				}
			}
			return new List<PlayerStateDto>();
		}
	}

	private PendingCardPaymentDto? AllianceAsk
	{
		get
		{
			if (Online && !IsSpectator && Me != null && GameState?.PendingDecision == null)
			{
				PendingCardPaymentDto activePayment = ActivePayment;
				if (activePayment != null && activePayment.Alliance && activePayment.PayerPlayerNumber != Me.PlayerNumber)
				{
					AllianceSeatDto allianceSeatDto = activePayment.AllianceSeats.FirstOrDefault((AllianceSeatDto s) => s.PlayerNumber == Me.PlayerNumber);
					if (allianceSeatDto != null && !allianceSeatDto.Answered)
					{
						return activePayment;
					}
				}
			}
			return null;
		}
	}

	private bool HoldingBeat => _holdingBeat;

	private string ZoomTitle
	{
		get
		{
			if (!_zoomMode)
			{
				return "Zoom cards: tap a card to see it big";
			}
			return "Zoom cards: on (tap a card to see it big)";
		}
	}

	private bool DefendingOnBoard
	{
		get
		{
			if (_defendingOnBoard && !_targeting.Active)
			{
				return _promptTargeting.Active;
			}
			return false;
		}
	}

	private DefenderOptionDto? TakeHitOption
	{
		get
		{
			if (!DefendingOnBoard)
			{
				return null;
			}
			return _defendButtons.FirstOrDefault((DefenderOptionDto o) => o.CanDefend && o.Type.Equals("None", StringComparison.OrdinalIgnoreCase));
		}
	}

	[CascadingParameter]
	public BeatPlayback? Playback { get; set; }

	private bool VillainPhaseLive
	{
		get
		{
			GameStateSnapshot gameState = GameState;
			if (gameState != null && !gameState.GameOver)
			{
				VillainLedgerDto villainLedger = gameState.VillainLedger;
				if (villainLedger != null)
				{
					return villainLedger.Live;
				}
			}
			return false;
		}
	}

	private bool ReplayHidesWait
	{
		get
		{
			if (IsReplay && !WatchingPhase)
			{
				return WaitingOnSeat != null;
			}
			return false;
		}
	}

	private bool PanelMode
	{
		get
		{
			BeatPlayback? playback = Playback;
			if (playback == null || !playback.Active)
			{
				if (!ReplayHidesWait)
				{
					GameStateSnapshot gameState = GameState;
					if (gameState != null && !gameState.GameOver)
					{
						if (!VillainPhaseLive || ActivePayment != null || IsDiscardPhase || (!WatchingPhase && !HasPrompt && !PickingOnBoard))
						{
							if (Staged)
							{
								return !HoldingBeat;
							}
							return false;
						}
						return true;
					}
				}
				return false;
			}
			return true;
		}
	}

	private bool StripMode
	{
		get
		{
			if (!PanelMode)
			{
				GameStateSnapshot gameState = GameState;
				if (gameState != null && !gameState.GameOver)
				{
					if (ActiveHandPick == null)
					{
						return PickingOnBoard;
					}
					return true;
				}
			}
			return false;
		}
	}

	private string PanelPhase
	{
		get
		{
			string text = GameState?.CurrentPhase;
			if (text == null)
			{
				return "";
			}
			if (text.Contains("Mulligan", StringComparison.OrdinalIgnoreCase) || text.Contains("Setup", StringComparison.OrdinalIgnoreCase))
			{
				return "Setup";
			}
			if (text.Contains("Discard", StringComparison.OrdinalIgnoreCase))
			{
				return "End of turn";
			}
			return text;
		}
	}

	private PendingDecisionDto? PanelDecision => GameState?.PendingDecision;

	private PendingDecisionDto? MyResponseWindow
	{
		get
		{
			PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
			if (pendingDecisionDto == null || !(pendingDecisionDto.DecisionType == "InterruptSelection") || !Staged || WaitingOnSeat != null || IsSpectator)
			{
				return null;
			}
			return pendingDecisionDto;
		}
	}

	private HashSet<Guid> TextBlankedIds
	{
		get
		{
			List<Guid> list = GameState?.TextBlankedCardIds;
			if (list != _blankedSource)
			{
				_blankedSource = list;
				_blanked = list?.ToHashSet() ?? new HashSet<Guid>();
			}
			return _blanked;
		}
	}

	private HashSet<Guid> ResponderIds
	{
		get
		{
			PendingDecisionDto myResponseWindow = MyResponseWindow;
			if (myResponseWindow == null)
			{
				return NoResponders;
			}
			return (from o in myResponseWindow.InterruptOptions
				select o.SourceCardUniqueId into g
				where g != Guid.Empty
				select g).ToHashSet();
		}
	}

	private string PanelEyebrow
	{
		get
		{
			if (!VillainPhaseLive && PanelDecision?.DecisionType != "InterruptSelection" && PanelDecision?.DecisionType != "DefendDecision")
			{
				return PanelPhase;
			}
			PendingDecisionDto panelDecision = PanelDecision;
			if (panelDecision == null)
			{
				goto IL_00a4;
			}
			string decisionType = panelDecision.DecisionType;
			string result;
			if (!(decisionType == "DefendDecision"))
			{
				if (!(decisionType == "InterruptSelection"))
				{
					goto IL_00a4;
				}
				result = (VillainPhaseLive ? "Villain phase · you can respond" : "Your cards can respond");
			}
			else
			{
				result = panelDecision.AttackerName + " activates";
			}
			goto IL_00b9;
			IL_00b9:
			return result;
			IL_00a4:
			result = (VillainPhaseLive ? "Villain phase" : "");
			goto IL_00b9;
		}
	}

	private string PanelTitle
	{
		get
		{
			if (WatchingPhase)
			{
				return PhaseStepText;
			}
			PendingDecisionDto d = PanelDecision;
			if (d != null && d.DecisionType == "DefendDecision")
			{
				string text = Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == d.OwnerPlayerNumber)?.HeroName ?? Me?.HeroName;
				if (!string.IsNullOrEmpty(d.TargetName) && !(d.TargetName == text))
				{
					return d.AttackerName + " attacks " + d.TargetName;
				}
				return d.AttackerName + " attacks " + text;
			}
			PendingDecisionDto panelDecision = PanelDecision;
			if (panelDecision != null && panelDecision.DecisionType == "InterruptSelection")
			{
				return panelDecision.TriggerSourceCard?.Name ?? panelDecision.TriggerTargetCard?.Name ?? "Respond?";
			}
			if (!VillainPhaseLive)
			{
				string text2 = GameState?.PendingAcknowledgment?.Title;
				if (text2 != null && text2.Length > 0)
				{
					return text2;
				}
				string text3 = PanelDecision?.SourceCard?.Name;
				if (text3 != null)
				{
					int length = text3.Length;
					if (length > 0 && length <= 40 && !string.Equals(text3, PanelDecision?.Prompt, StringComparison.Ordinal))
					{
						return text3;
					}
				}
				return "";
			}
			if (!PickingOnBoard || string.IsNullOrEmpty(TargetingSource))
			{
				return GameState?.VillainLedger?.Entries.LastOrDefault()?.Title ?? "The villain acts";
			}
			return TargetingSource;
		}
	}

	private string? PanelWho
	{
		get
		{
			PendingDecisionDto panelDecision = PanelDecision;
			if (panelDecision != null && panelDecision.DecisionType == "DefendDecision")
			{
				Guid? attackerUniqueId = panelDecision.AttackerUniqueId;
				if (attackerUniqueId.HasValue)
				{
					Guid aid = attackerUniqueId.GetValueOrDefault();
					string text = GameState.AdditionalVillains.Prepend(GameState.Villain).FirstOrDefault((VillainStateDto v) => v != null && v.UniqueId == aid)?.ImageUrl ?? GameState.Minions.FirstOrDefault((MinionStateDto m) => m.UniqueId == aid)?.ImageUrl;
					if (text != null || !Spotlight)
					{
						return text;
					}
				}
			}
			if (Spotlight)
			{
				panelDecision = PanelDecision;
				if (panelDecision != null && panelDecision.DecisionType == "DefendDecision")
				{
					return GameState?.Villain?.ImageUrl;
				}
			}
			if (WatchingPhase)
			{
				VillainLedgerEntryDto phaseBeat = PhaseBeat;
				if (phaseBeat != null)
				{
					string imageUrl = phaseBeat.ImageUrl;
					if (imageUrl != null && imageUrl.Length > 0)
					{
						return phaseBeat.ImageUrl;
					}
				}
			}
			if (Spotlight && WatchingPhase && PhaseBeat?.StepType == "PlaceThreat")
			{
				string text2 = StageMainSchemes.FirstOrDefault()?.ImageUrl;
				if (text2 != null && text2.Length > 0)
				{
					return text2;
				}
			}
			PendingDecisionDto panelDecision2 = PanelDecision;
			if (panelDecision2 != null && panelDecision2.DecisionType == "InterruptSelection" && IsCharacterOnBoard(panelDecision2.TriggerSourceCard?.CardType))
			{
				return panelDecision2.TriggerSourceCard.ImageUrl;
			}
			if (!VillainPhaseLive)
			{
				CardDto cardDto = PanelDecision?.SourceCard;
				if (cardDto != null)
				{
					string imageUrl = cardDto.ImageUrl;
					if (imageUrl != null && imageUrl.Length > 0)
					{
						return cardDto.ImageUrl;
					}
				}
			}
			if (Spotlight)
			{
				CardDto cardDto2 = PanelDecision?.SourceCard;
				if (cardDto2 != null)
				{
					string imageUrl = cardDto2.ImageUrl;
					if (imageUrl != null && imageUrl.Length > 0)
					{
						return cardDto2.ImageUrl;
					}
				}
			}
			return null;
		}
	}

	private bool PanelWhoWide
	{
		get
		{
			if (WatchingPhase)
			{
				return PhaseBeat?.StepType == "PlaceThreat";
			}
			return false;
		}
	}

	private (string? Sum, string? Label) PanelSum
	{
		get
		{
			PendingDecisionDto panelDecision = PanelDecision;
			if (panelDecision != null)
			{
				string decisionType = panelDecision.DecisionType;
				if (!(decisionType == "DefendDecision"))
				{
					if (decisionType == "InterruptSelection")
					{
						int? incomingDamage = panelDecision.IncomingDamage;
						if (incomingDamage.HasValue)
						{
							int valueOrDefault = incomingDamage.GetValueOrDefault();
							int value = valueOrDefault;
							return (Sum: $"{value}", Label: "damage incoming");
						}
					}
				}
				else
				{
					int? incomingDamage = panelDecision.IncomingDamage;
					if (incomingDamage.HasValue)
					{
						int valueOrDefault = incomingDamage.GetValueOrDefault();
						if (!panelDecision.DefenderSelected)
						{
							if (panelDecision.PendingBoostCount > 0)
							{
								int value2 = valueOrDefault;
								return (Sum: $"{value2} + ?", Label: "ATK + boost");
							}
							int value3 = valueOrDefault;
							return (Sum: $"{value3}", Label: "ATK");
						}
						return (Sum: $"{valueOrDefault}", Label: "total damage");
					}
				}
			}
			return (Sum: null, Label: null);
		}
	}

	private List<PanelCard> PanelCards
	{
		get
		{
			if (WatchingPhase)
			{
				List<VillainLedgerCardDto>? source = PhaseRevealCards ?? new List<VillainLedgerCardDto>();
				int boostIx = 0;
				return source.Select((VillainLedgerCardDto c, int i) => new PanelCard
				{
					Key = ((c.Role == "boost") ? ("boost:" + boostIx++) : (c.Role + ":" + (string.IsNullOrEmpty(c.UniqueId) ? c.Name : c.UniqueId) + ":" + i)),
					Art = c.ImageUrl,
					Name = c.Name,
					Wide = CardShape.IsWide(c.Type),
					FaceUp = true,
					Tag = ((c.Role == "boost") ? "Boost" : ((c.Role == "encounter") ? "Encounter" : ((c.Role == "brought-in") ? c.Source : null))),
					Icons = ((c.Role == "boost") ? new int?(c.BoostIcons) : ((int?)null)),
					Lit = c.BoostIcons,
					Ability = ((c.Role == "boost" && !string.IsNullOrEmpty(c.AbilityText)) ? c.AbilityText : null),
					AbilityState = "done",
					Note = ((c.Role == "brought-in") ? c.Note : string.Join(" · ", new string[3]
					{
						IsSurging(c) ? "surge" : null,
						c.Cancelled ? "cancelled" : null,
						string.IsNullOrEmpty(c.Source) ? null : c.Source
					}.Where((string x) => x != null)))
				}).ToList();
			}
			List<PanelCard> list = (BoostToShow ?? new List<BoostCardDto>()).Select((BoostCardDto b, int i) => new PanelCard
			{
				Key = "boost:" + i,
				Art = b.ImageUrl,
				Name = b.Name,
				Wide = CardShape.IsWide(b.Type),
				FaceUp = true,
				Tag = $"Boost {i + 1}",
				Icons = b.BoostIcons,
				Lit = b.BoostIcons,
				Ability = b.BoostAbilityText,
				AbilityState = "done"
			}).ToList();
			PendingDecisionDto panelDecision = PanelDecision;
			if (panelDecision != null && panelDecision.DecisionType == "DefendDecision" && !panelDecision.DefenderSelected)
			{
				for (int num = list.Count; num < panelDecision.PendingBoostCount; num++)
				{
					list.Add(new PanelCard
					{
						Key = "boost:" + num,
						Tag = $"Boost {num + 1}"
					});
				}
			}
			if (list.Count == 0)
			{
				PendingDecisionDto panelDecision2 = PanelDecision;
				if (panelDecision2 != null && panelDecision2.DecisionType == "InterruptSelection")
				{
					TriggerTargetCardDto[] array = new TriggerTargetCardDto[2] { panelDecision2.TriggerTargetCard, panelDecision2.TriggerSourceCard };
					foreach (TriggerTargetCardDto t in array)
					{
						if (t != null && t.ImageUrl != null && !IsCharacterOnBoard(t.CardType) && list.All((PanelCard c) => c.Name != t.Name))
						{
							list.Add(new PanelCard
							{
								Key = "trig:" + t.CardId,
								Art = t.ImageUrl,
								Name = t.Name,
								Wide = CardShape.IsWide(t.CardType),
								FaceUp = true
							});
						}
					}
				}
			}
			return list;
		}
	}

	private List<string> PanelLines
	{
		get
		{
			if (!WatchingPhase)
			{
				return new List<string>();
			}
			List<string> list = PhaseRevealLines.ToList();
			(string, List<string>)? previousEncounterOutcome = PreviousEncounterOutcome;
			if (previousEncounterOutcome.HasValue)
			{
				(string Name, List<string> Lines) prev = previousEncounterOutcome.GetValueOrDefault();
				list.AddRange(prev.Lines.Select((string l) => prev.Name + ": " + l));
			}
			return list;
		}
	}

	private List<string> PanelTrail => new List<string>
	{
		"Threat",
		GameState?.Villain?.Name ?? "Villain",
		"Minions",
		"Encounter",
		"Done"
	};

	private int PanelTrailAt
	{
		get
		{
			BeatPlayback playback = Playback;
			if (playback != null && playback.Active)
			{
				if (!playback.Eyebrow.StartsWith("Encounter"))
				{
					if (!playback.Cards.Any((PanelCard c) => c.Key.StartsWith("boost:")))
					{
						return Math.Max(_trailAt, StepTrailIndex(LedgerStep));
					}
					return 1;
				}
				return 3;
			}
			PendingDecisionDto d = PanelDecision;
			if (d != null && d.DecisionType == "DefendDecision")
			{
				return _trailAt = ((!GameState.Minions.Any((MinionStateDto m) =>
				{
					Guid uniqueId = m.UniqueId;
					Guid? attackerUniqueId = d.AttackerUniqueId;
					return uniqueId == attackerUniqueId || (!d.AttackerUniqueId.HasValue && m.Name == d.AttackerName);
				})) ? 1 : 2);
			}
			PendingDecisionDto panelDecision = PanelDecision;
			if (panelDecision != null && panelDecision.DecisionType != "VillainPhaseStep")
			{
				List<string> names = new string[4]
				{
					panelDecision.TriggerSourceCard?.Name,
					panelDecision.TriggerTargetCard?.Name,
					panelDecision.SourceCard?.Name,
					panelDecision.AttackerName
				}.Where((string n) => !string.IsNullOrEmpty(n)).ToList();
				if (GameState.Minions.Any((MinionStateDto m) => names.Contains(m.Name)))
				{
					return _trailAt = Math.Max(_trailAt, 2);
				}
				if (!GameState.AdditionalVillains.Prepend(GameState.Villain).Any((VillainStateDto v) => v != null && names.Contains(v.Name)))
				{
					List<BoostCardDto> revealedBoostCards = GameState.RevealedBoostCards;
					if (revealedBoostCards == null || revealedBoostCards.Count <= 0)
					{
						goto IL_0205;
					}
				}
				return _trailAt = Math.Max(_trailAt, 1);
			}
			goto IL_0205;
			IL_0205:
			return _trailAt = Math.Max(_trailAt, StepTrailIndex(PanelDecision?.VillainPhaseStepType ?? LedgerStep));
		}
	}

	private string? LedgerStep => GameState?.VillainLedger?.Entries.LastOrDefault()?.StepType;

	private BoardTargeting ActiveTargeting
	{
		get
		{
			GameStateSnapshot? gameState = GameState;
			if ((gameState == null || !gameState.GameOver) && !IsSpectator)
			{
				if (!_targeting.Active)
				{
					return _promptTargeting;
				}
				return _targeting;
			}
			return BoardTargeting.None;
		}
	}

	private bool PickingOnBoard => ActiveTargeting.Active;

	private IEnumerable<Power> Powers
	{
		get
		{
			if (GameState == null || Me == null || !MayAct || HasPrompt)
			{
				yield break;
			}
			PlayerStateDto who = Viewing ?? Me;
			string[] powerOrder = PowerOrder;
			foreach (string type in powerOrder)
			{
				if (BoardActions.FirstOrDefault((AvailableActionDto x) => x.ActionType == type && x.IsEnabled) != null)
				{
					yield return type switch
					{
						"Attack" => new Power(type, "Attack", "atk", $"Deal {who.Attack} damage"),
						"Thwart" => new Power(type, "Thwart", "thw", $"Remove {who.Thwart} threat"),
						"Recover" => new Power(type, "Recover", "rec", $"Heal {who.Recovery}"),
						_ => new Power(type, who.IdentityHasThirdForm ? "Change form" : (who.IsHeroForm ? "Alter-ego" : "Hero"), "identity", who.IdentityHasThirdForm ? "Choose a form to change to" : (who.IsHeroForm ? "Change to alter-ego" : "Change to hero form")),
					};
				}
			}
			foreach (AvailableActionDto identityAbility in IdentityAbilities)
			{
				yield return new Power(identityAbility.ActionType, "Ability", "ability", identityAbility.Description, identityAbility);
			}
			foreach (AvailableActionDto victoryAbility in VictoryAbilities)
			{
				yield return new Power(victoryAbility.ActionType, victoryAbility.SourceCardName ?? "Ability", "ability", victoryAbility.Description, victoryAbility);
			}
		}
	}

	private IEnumerable<AvailableActionDto> IdentityAbilities
	{
		get
		{
			if (MayAct && Viewing?.IdentityCardId != null)
			{
				return BoardActions.Where((AvailableActionDto a) =>
				{
					bool flag = a.IsEnabled && a.SourceCardId == Viewing.IdentityCardId;
					if (flag)
					{
						bool flag2;
						switch (a.ActionType)
						{
						case "Attack":
						case "Thwart":
						case "Defend":
						case "Recover":
						case "ChangeForm":
							flag2 = true;
							break;
						default:
							flag2 = false;
							break;
						}
						flag = !flag2;
					}
					return flag;
				});
			}
			return Array.Empty<AvailableActionDto>();
		}
	}

	private ILookup<string, AvailableActionDto> Activations => ((MayAct && !HasPrompt) ? BoardActions : new List<AvailableActionDto>()).Where((AvailableActionDto a) =>
	{
		bool flag = a.IsEnabled && a.SourceCardId != null;
		if (flag)
		{
			string actionType = a.ActionType;
			bool flag2 = ((actionType == "AllyAttack" || actionType == "AllyThwart") ? true : false);
			flag = flag2;
		}
		return flag;
	}).ToLookup((AvailableActionDto a) => a.SourceCardId);

	private ILookup<string, AvailableActionDto> Abilities
	{
		get
		{
			List<AvailableActionDto> list = OtherSeatsAnyPlayerActions.ToList();
			HashSet<string> sharedIds = list.Select((AvailableActionDto a) => a.SourceCardId).ToHashSet();
			IEnumerable<AvailableActionDto> source;
			if (!MayAct || HasPrompt)
			{
				IEnumerable<AvailableActionDto> enumerable = new List<AvailableActionDto>();
				source = enumerable;
			}
			else
			{
				source = BoardActions.Concat(list);
			}
			return source.Where((AvailableActionDto a) => a.IsEnabled && a.SourceCardId != null && a.ActionType == "UseAbility" && (a.AbilityIndex.HasValue || a.AnyPlayerMayTrigger || sharedIds.Contains(a.SourceCardId))).ToLookup((AvailableActionDto a) => a.SourceCardId);
		}
	}

	private ILookup<string, AvailableActionDto> CrossSeatAbilities
	{
		get
		{
			IEnumerable<AvailableActionDto> source;
			if (!MayAct || HasPrompt)
			{
				IEnumerable<AvailableActionDto> enumerable = new List<AvailableActionDto>();
				source = enumerable;
			}
			else
			{
				source = BoardActions.Concat(OtherSeatsAnyPlayerActions);
			}
			return source.Where((AvailableActionDto a) => a.IsEnabled && a.SourceCardId != null && a.ActionType == "UseAbility" && a.AnyPlayerMayTrigger).ToLookup((AvailableActionDto a) => a.SourceCardId);
		}
	}

	private IEnumerable<AvailableActionDto> OtherSeatsAnyPlayerActions => from o in OtherSeatAnyPlayerOffers()
		select o.Action;

	private bool CanUseBoots
	{
		get
		{
			if (MayAct && !HasPrompt)
			{
				return GameState?.CurrentPhase == "Player Phase";
			}
			return false;
		}
	}

	private bool TurnUnfinished
	{
		get
		{
			PlayerStateDto? me = Me;
			if (me != null && me.IsHeroForm)
			{
				PlayerStateDto? me2 = Me;
				if (me2 != null && me2.Ready)
				{
					return true;
				}
			}
			PlayerStateDto? me3 = Me;
			if (me3 == null)
			{
				return false;
			}
			return me3.Hand?.Any((CardDto c) => c.CanPlay) == true;
		}
	}

	private string EndTurnLabel
	{
		get
		{
			AvailableActionDto passAction = PassAction;
			if (passAction == null || passAction.IsEnabled)
			{
				if (!_endArmed)
				{
					return "End turn";
				}
				return "End turn? Press again";
			}
			return passAction.Description;
		}
	}

	private bool CanUndo
	{
		get
		{
			if (!IsSpectator)
			{
				return GameState?.CanUndo ?? false;
			}
			return false;
		}
	}

	private string BackTitle
	{
		get
		{
			string text = GameState?.UndoDescription;
			if (text == null || text.Length <= 0)
			{
				return "Undo the last action";
			}
			return "Undo " + text;
		}
	}

	private bool CanConcedeFromLeave
	{
		get
		{
			if (!IsSpectator && !string.IsNullOrEmpty(GameId))
			{
				GameStateSnapshot gameState = GameState;
				if (gameState != null && !gameState.GameOver)
				{
					return gameState.TutorialId == null;
				}
				return false;
			}
			return false;
		}
	}

	private bool Arena => _boardTheme == "arena";

	private bool Spotlight => _boardTheme == "spotlight";

	private string? SpotEndTurnSub
	{
		get
		{
			if (Me == null || !IsMyTurn || !CanEndTurn || _endArmed)
			{
				return null;
			}
			int num = Math.Max(0, HandSizeLimit - Me.HandCount);
			string text;
			if (Me.Ready)
			{
				text = (Me.IsHeroForm ? "hero still ready" : "alter-ego still ready");
			}
			else
			{
				text = null;
			}
			string text2 = ((num > 0) ? $"draw {num}" : "no draw");
			if (text != null)
			{
				return text + " · " + text2;
			}
			return text2;
		}
	}

	private int VillainHpPct
	{
		get
		{
			VillainStateDto villainStateDto = GameState?.Villain;
			if (villainStateDto == null || villainStateDto.MaxHealth <= 0)
			{
				return 0;
			}
			return (int)Math.Round((double)villainStateDto.Health * 100.0 / (double)villainStateDto.MaxHealth);
		}
	}

	private IReadOnlyDictionary<string, AvailableActionDto>? PileActions
	{
		get
		{
			if (_pile.Count == 0)
			{
				return null;
			}
			Dictionary<string, AvailableActionDto> dictionary = new Dictionary<string, AvailableActionDto>();
			foreach (AvailableActionDto victoryAbility in VictoryAbilities)
			{
				if (!dictionary.ContainsKey(victoryAbility.SourceCardId))
				{
					dictionary[victoryAbility.SourceCardId] = victoryAbility;
				}
			}
			if (dictionary.Count <= 0)
			{
				return null;
			}
			return dictionary;
		}
	}

	private List<AvailableActionDto> VictoryAbilities
	{
		get
		{
			List<CardDto> list = GameState?.VictoryDisplay;
			if (list == null || list.Count <= 0)
			{
				return new List<AvailableActionDto>();
			}
			HashSet<string> ids = list.Select((CardDto c) => c.UniqueId.ToString()).ToHashSet();
			return BoardActions.Where((AvailableActionDto a) =>
			{
				if (a.ActionType == "UseAbility" && a.IsEnabled)
				{
					string sourceCardId = a.SourceCardId;
					if (sourceCardId != null)
					{
						return ids.Contains(sourceCardId);
					}
				}
				return false;
			}).ToList();
		}
	}

	[Inject]
	private SoundService Sounds { get; set; }

	[Inject]
	private ResponsePrefs Prefs { get; set; }

	[Inject]
	private NavigationManager LeaveNav { get; set; }

	[Inject]
	private TableChatService Chat { get; set; }

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private IToastService Toast { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		TypeInference.CreateCascadingValue_0(__builder, 0, 1, _peek, 2, __arg1: true, 3, (RenderTreeBuilder _builder) =>
		{
			TypeInference.CreateCascadingValue_1(_builder, 4, 5, _deltas, 6, __arg1: true, 7, (RenderTreeBuilder _builder2) =>
			{
				TypeInference.CreateCascadingValue_2(_builder2, 8, 9, _cardMenu, 10, __arg1: true, 11, (RenderTreeBuilder _builder3) =>
				{
					TypeInference.CreateCascadingValue_3(_builder3, 12, 13, "Responders", 14, ResponderIds, 15, (RenderTreeBuilder _builder4) =>
					{
						TypeInference.CreateCascadingValue_4(_builder4, 16, 17, "TextBlanked", 18, TextBlankedIds, 19, (RenderTreeBuilder _builder5) =>
						{
							TypeInference.CreateCascadingValue_5(_builder5, 20, 21, "JustPlayed", 22, _justPlayed, 23, (RenderTreeBuilder renderTreeBuilder) =>
							{
								renderTreeBuilder.OpenElement(24, "div");
								string[] array = new string[8]
								{
									"board mat ",
									_railOpen ? "is-rail-open" : "",
									" ",
									null,
									null,
									null,
									null,
									null
								};
								GameStateSnapshot? gameState = GameState;
								array[3] = ((gameState != null && gameState.GameOver) ? "is-over" : "");
								array[4] = " ";
								array[5] = (Arena ? "is-arena" : "");
								array[6] = " ";
								array[7] = (Spotlight ? "is-spotlight" : "");
								renderTreeBuilder.AddAttribute(25, "class", string.Concat(array));
								renderTreeBuilder.AddAttribute(26, "data-material", _theme.Material);
								renderTreeBuilder.AddAttribute(27, "style", VillainThemes.Style(_villainKey));
								renderTreeBuilder.AddContent(28, PromptLitStyle());
								if (Arena && GameState != null && !string.IsNullOrEmpty(StageVillain?.ImageUrl))
								{
									renderTreeBuilder.OpenElement(29, "div");
									renderTreeBuilder.AddAttribute(30, "class", "arena-bg");
									renderTreeBuilder.AddAttribute(31, "aria-hidden", "true");
									renderTreeBuilder.OpenElement(32, "img");
									renderTreeBuilder.AddAttribute(33, "src", StageVillain.ImageUrl);
									renderTreeBuilder.AddAttribute(34, "alt");
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.CloseElement();
								}
								if (GameState != null)
								{
									renderTreeBuilder.OpenElement(36, "div");
									renderTreeBuilder.AddAttribute(37, "class", "board__table " + ((Staged && WaitingOnSeat == null) ? "is-busy" : "") + " " + ((PickingOnBoard || PickingInHand) ? "is-picking" : ""));
									renderTreeBuilder.OpenComponent<BoardStrip>(38);
									renderTreeBuilder.AddComponentParameter(39, "Turn", RuntimeHelpers.TypeCheck(GameState.TurnNumber));
									renderTreeBuilder.AddComponentParameter(40, "Phase", RuntimeHelpers.TypeCheck(PhaseLabel));
									renderTreeBuilder.AddComponentParameter(41, "Acting", RuntimeHelpers.TypeCheck(ActingLabel));
									renderTreeBuilder.AddComponentParameter(42, "EncounterDeck", RuntimeHelpers.TypeCheck(GameState.EncounterDeckCount));
									renderTreeBuilder.AddComponentParameter(43, "EncounterDiscard", RuntimeHelpers.TypeCheck(GameState.EncounterDiscardCount));
									renderTreeBuilder.AddComponentParameter(44, "Acceleration", RuntimeHelpers.TypeCheck(GameState.TotalAccelerationThreat));
									renderTreeBuilder.AddComponentParameter(45, "Narration", RuntimeHelpers.TypeCheck(GameState.Narration?.CurrentAction));
									renderTreeBuilder.CloseComponent();
									CompetitiveStateDto competitive = GameState.Competitive;
									if (competitive != null && !competitive.Resolved)
									{
										renderTreeBuilder.OpenElement(46, "div");
										renderTreeBuilder.AddAttribute(47, "class", "cw-banner " + ((competitive.ActiveSide == 1) ? "is-reg" : "is-res") + " " + ((Me?.Side == competitive.ActiveSide) ? "is-mine" : ""));
										renderTreeBuilder.AddAttribute(48, "role", "status");
										renderTreeBuilder.OpenElement(49, "b");
										renderTreeBuilder.AddContent(50, (competitive.ActiveSide == 1) ? "Registration" : "Resistance");
										renderTreeBuilder.AddContent(51, " ");
										renderTreeBuilder.AddContent(52, (competitive.ActivePhase == "Villain") ? "villain" : "hero");
										renderTreeBuilder.AddContent(53, " phase");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(54, "\n                    ");
										renderTreeBuilder.OpenElement(55, "span");
										renderTreeBuilder.AddAttribute(56, "class", "t-tiny");
										if (Me?.Side == competitive.ActiveSide)
										{
											renderTreeBuilder.AddContent(57, "Your side is up.");
										}
										else
										{
											PlayerStateDto? me = Me;
											if (me != null && me.Side > 0)
											{
												renderTreeBuilder.AddContent(58, "Your side waits. Watch their board from the seat tabs.");
											}
										}
										if (competitive.PendingWinners.Count > 0)
										{
											renderTreeBuilder.AddMarkupContent(59, " · ");
											renderTreeBuilder.AddContent(60, (competitive.PendingWinners.Count == 1) ? ("The " + ((competitive.PendingWinners[0] == 1) ? "Registration" : "Resistance") + " team has met a victory condition; the game ends once the phases balance.") : "Both teams have met a victory condition; tie-breaks decide once the phases balance.");
										}
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
									}
									if (!PanelMode)
									{
										if (PickingOnBoard && StripMode)
										{
											renderTreeBuilder.OpenElement(61, "div");
											renderTreeBuilder.AddAttribute(62, "class", "prompt-hint");
											renderTreeBuilder.AddAttribute(63, "role", "status");
											renderTreeBuilder.OpenComponent<TablePanel>(64);
											renderTreeBuilder.AddComponentParameter(65, "Strip", RuntimeHelpers.TypeCheck(value: true));
											renderTreeBuilder.AddComponentParameter(66, "Class", RuntimeHelpers.TypeCheck(PromptHue));
											renderTreeBuilder.AddComponentParameter(67, "Eyebrow", RuntimeHelpers.TypeCheck(TargetingSource ?? PanelPhase));
											renderTreeBuilder.AddComponentParameter(68, "Title", RuntimeHelpers.TypeCheck(ActiveTargeting.Prompt ?? "Choose a target"));
											renderTreeBuilder.AddComponentParameter(69, "Lines", RuntimeHelpers.TypeCheck(string.IsNullOrEmpty(ActiveTargeting.Hint) ? new List<string>() : new List<string> { ActiveTargeting.Hint }));
											renderTreeBuilder.AddAttribute(70, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
											{
												renderTreeBuilder3.AddContent(71, BoardPickPrompt());
											}));
											renderTreeBuilder.CloseComponent();
											renderTreeBuilder.CloseElement();
										}
										else if (PickingOnBoard)
										{
											renderTreeBuilder.OpenElement(72, "div");
											renderTreeBuilder.AddAttribute(73, "class", "prompt-hint");
											renderTreeBuilder.AddAttribute(74, "role", "status");
											renderTreeBuilder.AddContent(75, BoardPickPrompt());
											renderTreeBuilder.AddMarkupContent(76, "\n                    ");
											renderTreeBuilder.OpenComponent<BoostReveal>(77);
											renderTreeBuilder.AddComponentParameter(78, "Cards", RuntimeHelpers.TypeCheck(BoostToShow));
											renderTreeBuilder.AddComponentParameter(79, "Compact", RuntimeHelpers.TypeCheck(value: true));
											renderTreeBuilder.CloseComponent();
											renderTreeBuilder.CloseElement();
										}
										else if (WatchingPhase)
										{
											renderTreeBuilder.OpenElement(80, "div");
											renderTreeBuilder.AddAttribute(81, "class", "reveal " + RevealShapeClass(PhaseRevealCards?.Count ?? 0));
											renderTreeBuilder.AddAttribute(82, "role", "status");
											renderTreeBuilder.OpenElement(83, "div");
											renderTreeBuilder.AddAttribute(84, "class", "reveal__what");
											renderTreeBuilder.OpenElement(85, "span");
											renderTreeBuilder.AddAttribute(86, "class", "reveal__step t-label");
											renderTreeBuilder.AddContent(87, PhaseStepText);
											renderTreeBuilder.CloseElement();
											foreach (var (textContent, num) in PhaseRevealLines.Select((string l, int i) => (l: l, i: i)))
											{
												renderTreeBuilder.OpenElement(88, "span");
												renderTreeBuilder.AddAttribute(89, "class", (num == 0) ? "reveal__headline" : "reveal__detail");
												renderTreeBuilder.AddContent(90, textContent);
												renderTreeBuilder.CloseElement();
											}
											(string, List<string>)? previousEncounterOutcome = PreviousEncounterOutcome;
											if (previousEncounterOutcome.HasValue)
											{
												(string, List<string>) valueOrDefault = previousEncounterOutcome.GetValueOrDefault();
												renderTreeBuilder.OpenElement(91, "div");
												renderTreeBuilder.AddAttribute(92, "class", "reveal__prev");
												renderTreeBuilder.OpenElement(93, "span");
												renderTreeBuilder.AddAttribute(94, "class", "reveal__prev-label t-label");
												renderTreeBuilder.AddMarkupContent(95, "Last card · ");
												renderTreeBuilder.AddContent(96, valueOrDefault.Item1);
												renderTreeBuilder.CloseElement();
												foreach (string item in valueOrDefault.Item2)
												{
													renderTreeBuilder.OpenElement(97, "span");
													renderTreeBuilder.AddAttribute(98, "class", "reveal__prev-line");
													renderTreeBuilder.AddContent(99, item);
													renderTreeBuilder.CloseElement();
												}
												renderTreeBuilder.CloseElement();
											}
											if (CanStepPhase)
											{
												renderTreeBuilder.OpenElement(100, "span");
												renderTreeBuilder.AddAttribute(101, "class", "reveal__go");
												renderTreeBuilder.OpenComponent<Button>(102);
												renderTreeBuilder.AddComponentParameter(103, "Weight", "primary");
												renderTreeBuilder.AddComponentParameter(104, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnVillainPhaseContinue)));
												renderTreeBuilder.AddAttribute(105, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
												{
													renderTreeBuilder3.AddContent(106, "Continue");
												}));
												renderTreeBuilder.CloseComponent();
												renderTreeBuilder.CloseElement();
											}
											else
											{
												PlayerStateDto phaseStepOwner = PhaseStepOwner;
												if (phaseStepOwner != null)
												{
													renderTreeBuilder.OpenElement(107, "span");
													renderTreeBuilder.AddAttribute(108, "class", "reveal__detail");
													renderTreeBuilder.AddContent(109, phaseStepOwner.PlayerName);
													renderTreeBuilder.AddContent(110, " (");
													renderTreeBuilder.AddContent(111, phaseStepOwner.HeroName);
													renderTreeBuilder.AddContent(112, ") continues");
													renderTreeBuilder.CloseElement();
												}
											}
											renderTreeBuilder.CloseElement();
											List<VillainLedgerCardDto> phaseRevealCards = PhaseRevealCards;
											if (phaseRevealCards != null && phaseRevealCards.Count > 0)
											{
												renderTreeBuilder.OpenElement(113, "div");
												renderTreeBuilder.AddAttribute(114, "class", "reveal__cards");
												for (int num2 = 0; num2 < phaseRevealCards.Count; num2++)
												{
													VillainLedgerCardDto villainLedgerCardDto = phaseRevealCards[num2];
													string text = villainLedgerCardDto.Role + ":" + (string.IsNullOrEmpty(villainLedgerCardDto.UniqueId) ? villainLedgerCardDto.Name : villainLedgerCardDto.UniqueId) + ":" + num2;
													renderTreeBuilder.OpenElement(115, "div");
													renderTreeBuilder.AddAttribute(116, "class", "reveal__slot " + (IsSurging(villainLedgerCardDto) ? "is-surging" : ""));
													renderTreeBuilder.AddAttribute(117, "data-draw", (villainLedgerCardDto.Role == "encounter") ? (GameState?.PendingDecision?.DecisionId + "|" + text) : null);
													renderTreeBuilder.SetKey(text);
													renderTreeBuilder.OpenComponent<Card>(118);
													renderTreeBuilder.AddComponentParameter(119, "Art", RuntimeHelpers.TypeCheck(villainLedgerCardDto.ImageUrl));
													renderTreeBuilder.AddComponentParameter(120, "Name", RuntimeHelpers.TypeCheck(villainLedgerCardDto.Name));
													renderTreeBuilder.AddComponentParameter(121, "Size", RuntimeHelpers.TypeCheck((phaseRevealCards.Count > 2) ? "board" : "reveal"));
													renderTreeBuilder.AddComponentParameter(122, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(villainLedgerCardDto.Type)));
													renderTreeBuilder.AddComponentParameter(123, "AriaLabel", RuntimeHelpers.TypeCheck(villainLedgerCardDto.Name));
													renderTreeBuilder.AddComponentParameter(124, "Class", RuntimeHelpers.TypeCheck((villainLedgerCardDto.Role == "encounter") ? "reveal__card m-turn" : "reveal__card"));
													renderTreeBuilder.AddComponentParameter(125, "TapToZoom", RuntimeHelpers.TypeCheck(value: true));
													renderTreeBuilder.CloseComponent();
													if (IsSurging(villainLedgerCardDto))
													{
														renderTreeBuilder.OpenElement(126, "span");
														renderTreeBuilder.AddAttribute(127, "class", "surge-burst " + ((phaseRevealCards.Count > 2) ? "surge-burst--small" : ""));
														renderTreeBuilder.AddAttribute(128, "aria-hidden", "true");
														renderTreeBuilder.OpenElement(129, "svg");
														renderTreeBuilder.AddAttribute(130, "class", "surge-burst__shape");
														renderTreeBuilder.AddAttribute(131, "viewBox", "-50 -50 100 100");
														renderTreeBuilder.AddMarkupContent(132, "<defs><pattern id=\"surge-dots\" width=\"5\" height=\"5\" patternUnits=\"userSpaceOnUse\" patternTransform=\"rotate(45)\"><circle cx=\"2.5\" cy=\"2.5\" r=\"1.1\"></circle></pattern></defs>\n                                                ");
														renderTreeBuilder.OpenElement(133, "polygon");
														renderTreeBuilder.AddAttribute(134, "class", "surge-burst__rim");
														renderTreeBuilder.AddAttribute(135, "points", SurgeBurstPoints);
														renderTreeBuilder.CloseElement();
														renderTreeBuilder.AddMarkupContent(136, "\n                                                ");
														renderTreeBuilder.OpenElement(137, "polygon");
														renderTreeBuilder.AddAttribute(138, "class", "surge-burst__fill");
														renderTreeBuilder.AddAttribute(139, "points", SurgeBurstPoints);
														renderTreeBuilder.CloseElement();
														renderTreeBuilder.AddMarkupContent(140, "\n                                                ");
														renderTreeBuilder.OpenElement(141, "polygon");
														renderTreeBuilder.AddAttribute(142, "class", "surge-burst__dots");
														renderTreeBuilder.AddAttribute(143, "points", SurgeBurstPoints);
														renderTreeBuilder.AddAttribute(144, "fill", "url(#surge-dots)");
														renderTreeBuilder.CloseElement();
														renderTreeBuilder.CloseElement();
														renderTreeBuilder.AddMarkupContent(145, "\n                                            ");
														renderTreeBuilder.AddMarkupContent(146, "<span class=\"surge-burst__word\">Surge!</span>");
														renderTreeBuilder.CloseElement();
													}
													string text2 = RevealNote(villainLedgerCardDto);
													if (text2 != null && text2.Length > 0)
													{
														renderTreeBuilder.OpenElement(147, "span");
														renderTreeBuilder.AddAttribute(148, "class", "reveal__note t-label");
														renderTreeBuilder.AddContent(149, text2);
														renderTreeBuilder.CloseElement();
													}
													renderTreeBuilder.CloseElement();
												}
												renderTreeBuilder.CloseElement();
											}
											renderTreeBuilder.CloseElement();
										}
										else if (ActiveHandPick == null || !StripMode)
										{
											HandPick activeHandPick = ActiveHandPick;
											if (activeHandPick != null)
											{
												renderTreeBuilder.OpenElement(150, "div");
												renderTreeBuilder.AddAttribute(151, "class", "prompt-hint");
												renderTreeBuilder.AddAttribute(152, "role", "status");
												renderTreeBuilder.OpenComponent<CaptionBox>(153);
												renderTreeBuilder.AddComponentParameter(154, "Source", RuntimeHelpers.TypeCheck(activeHandPick.Source));
												renderTreeBuilder.AddComponentParameter(155, "Text", RuntimeHelpers.TypeCheck(activeHandPick.Prompt));
												renderTreeBuilder.AddComponentParameter(156, "Hint", RuntimeHelpers.TypeCheck(activeHandPick.Hint));
												renderTreeBuilder.CloseComponent();
												renderTreeBuilder.AddMarkupContent(157, "\n                    ");
												renderTreeBuilder.OpenComponent<BoostReveal>(158);
												renderTreeBuilder.AddComponentParameter(159, "Cards", RuntimeHelpers.TypeCheck(BoostToShow));
												renderTreeBuilder.AddComponentParameter(160, "Compact", RuntimeHelpers.TypeCheck(value: true));
												renderTreeBuilder.CloseComponent();
												renderTreeBuilder.CloseElement();
											}
											else
											{
												if (WaitingOnMulligan)
												{
													PlayerStateDto waitingOnSeat = WaitingOnSeat;
													if (waitingOnSeat != null)
													{
														renderTreeBuilder.OpenElement(161, "div");
														renderTreeBuilder.AddAttribute(162, "class", "prompt-hint");
														renderTreeBuilder.AddAttribute(163, "role", "status");
														renderTreeBuilder.OpenComponent<CaptionBox>(164);
														renderTreeBuilder.AddComponentParameter(165, "Source", "Setup");
														renderTreeBuilder.AddComponentParameter(166, "Text", RuntimeHelpers.TypeCheck(waitingOnSeat.HeroName + " is choosing a mulligan"));
														renderTreeBuilder.AddComponentParameter(167, "Hint", "Your hand stays on screen and a team-mate's is a tab away - talk it over in chat.");
														renderTreeBuilder.CloseComponent();
														renderTreeBuilder.CloseElement();
														goto IL_144e;
													}
												}
												if (ViewingOtherSeatDuringOwnMulligan)
												{
													renderTreeBuilder.OpenElement(168, "div");
													renderTreeBuilder.AddAttribute(169, "class", "prompt-hint");
													renderTreeBuilder.AddAttribute(170, "role", "status");
													renderTreeBuilder.OpenComponent<CaptionBox>(171);
													renderTreeBuilder.AddComponentParameter(172, "Source", "Setup");
													renderTreeBuilder.AddComponentParameter(173, "Text", "Your mulligan is waiting");
													renderTreeBuilder.AddComponentParameter(174, "Hint", "Go back to your own board to choose.");
													renderTreeBuilder.CloseComponent();
													renderTreeBuilder.AddMarkupContent(175, "\n                    ");
													renderTreeBuilder.OpenComponent<Button>(176);
													renderTreeBuilder.AddComponentParameter(177, "Weight", "primary");
													renderTreeBuilder.AddComponentParameter(178, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
													{
														ViewSeat(Me.PlayerId);
													})));
													renderTreeBuilder.AddAttribute(179, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
													{
														renderTreeBuilder3.AddContent(180, "Back to my hand");
													}));
													renderTreeBuilder.CloseComponent();
													renderTreeBuilder.CloseElement();
												}
												else
												{
													string waitingForMeElsewhere = WaitingForMeElsewhere;
													if (waitingForMeElsewhere != null)
													{
														renderTreeBuilder.OpenElement(181, "div");
														renderTreeBuilder.AddAttribute(182, "class", "prompt-hint prompt-hint--mine");
														renderTreeBuilder.AddAttribute(183, "role", "status");
														renderTreeBuilder.OpenComponent<CaptionBox>(184);
														renderTreeBuilder.AddComponentParameter(185, "Source", RuntimeHelpers.TypeCheck(Me.HeroName));
														renderTreeBuilder.AddComponentParameter(186, "Text", RuntimeHelpers.TypeCheck(waitingForMeElsewhere));
														renderTreeBuilder.AddComponentParameter(187, "Hint", RuntimeHelpers.TypeCheck(ViewingEnemySide ? "You are looking at the other side of the table." : "You are looking at a team-mate's board."));
														renderTreeBuilder.CloseComponent();
														renderTreeBuilder.AddMarkupContent(188, "\n                    ");
														renderTreeBuilder.OpenComponent<Button>(189);
														renderTreeBuilder.AddComponentParameter(190, "Weight", "primary");
														renderTreeBuilder.AddComponentParameter(191, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
														{
															ViewSeat(Me.PlayerId);
														})));
														renderTreeBuilder.AddAttribute(192, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
														{
															renderTreeBuilder3.AddContent(193, "Back to my board");
														}));
														renderTreeBuilder.CloseComponent();
														renderTreeBuilder.CloseElement();
													}
													else if (_zoomMode)
													{
														renderTreeBuilder.OpenElement(194, "div");
														renderTreeBuilder.AddAttribute(195, "class", "prompt-hint");
														renderTreeBuilder.AddAttribute(196, "role", "status");
														renderTreeBuilder.OpenComponent<CaptionBox>(197);
														renderTreeBuilder.AddComponentParameter(198, "Source", "Zoom cards");
														renderTreeBuilder.AddComponentParameter(199, "Text", "Clicking a card shows it big");
														renderTreeBuilder.AddComponentParameter(200, "Hint", "Turn zoom off to play cards again.");
														renderTreeBuilder.CloseComponent();
														renderTreeBuilder.AddMarkupContent(201, "\n                    ");
														renderTreeBuilder.OpenComponent<Button>(202);
														renderTreeBuilder.AddComponentParameter(203, "Weight", "primary");
														renderTreeBuilder.AddComponentParameter(204, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
														{
															SetZoomMode(on: false);
														})));
														renderTreeBuilder.AddAttribute(205, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
														{
															renderTreeBuilder3.AddContent(206, "Done zooming");
														}));
														renderTreeBuilder.CloseComponent();
														renderTreeBuilder.CloseElement();
													}
												}
											}
										}
									}
									goto IL_144e;
								}
								renderTreeBuilder.AddMarkupContent(35, "<div class=\"board__table\" style=\"place-content:center;place-items:center\"><div class=\"stack stack--3\" style=\"align-items:center\"><span class=\"spinner\"></span>\n                <span class=\"t-label\">Dealing the board</span></div></div>");
								goto IL_69df;
								IL_2ccc:
								if (Arena && Viewing != null)
								{
									renderTreeBuilder.OpenElement(439, "div");
									renderTreeBuilder.AddAttribute(440, "class", "arena-me");
									renderTreeBuilder.OpenElement(441, "span");
									renderTreeBuilder.AddAttribute(442, "class", "arena-me__form");
									renderTreeBuilder.AddContent(443, Viewing.IsHeroForm ? "Hero" : "Alter-ego");
									renderTreeBuilder.AddContent(444, (Seats.Count > 1) ? $" · seat {Viewing.PlayerNumber}" : "");
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.AddMarkupContent(445, "\n                    ");
									renderTreeBuilder.OpenElement(446, "span");
									renderTreeBuilder.AddAttribute(447, "class", "arena-me__name");
									renderTreeBuilder.AddContent(448, ArenaHeroName(Viewing.HeroName));
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.AddMarkupContent(449, "\n                    ");
									renderTreeBuilder.OpenElement(450, "span");
									renderTreeBuilder.AddAttribute(451, "class", "arena-me__hp");
									renderTreeBuilder.OpenElement(452, "b");
									renderTreeBuilder.AddAttribute(453, "class", (Viewing.Health < Viewing.MaxHealth) ? "is-hurt" : "");
									renderTreeBuilder.AddContent(454, (Viewing.Health == int.MaxValue) ? "∞" : Viewing.Health.ToString());
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.AddContent(455, (Viewing.MaxHealth == int.MaxValue) ? "" : $" / {Viewing.MaxHealth}");
									renderTreeBuilder.AddContent(456, " HP");
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.CloseElement();
								}
								if (Spotlight)
								{
									PlayerStateDto viewing = Viewing;
									if (viewing != null)
									{
										renderTreeBuilder.OpenElement(457, "div");
										renderTreeBuilder.AddAttribute(458, "class", "spot-side spot-only");
										renderTreeBuilder.AddAttribute(459, "aria-label", ArenaHeroName(viewing.HeroName) + ", your board");
										renderTreeBuilder.OpenElement(460, "div");
										renderTreeBuilder.AddAttribute(461, "class", "spot-side__who");
										renderTreeBuilder.OpenElement(462, "span");
										renderTreeBuilder.AddAttribute(463, "class", "spot-side__name");
										renderTreeBuilder.AddAttribute(464, "translate", "no");
										renderTreeBuilder.AddContent(465, ArenaHeroName(viewing.HeroName));
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(466, "\n                        ");
										renderTreeBuilder.OpenElement(467, "span");
										renderTreeBuilder.AddAttribute(468, "class", "spot-side__tags");
										if (viewing.PlayerId == Me?.PlayerId && IsMyTurn)
										{
											renderTreeBuilder.AddMarkupContent(469, "<span class=\"spot-tag spot-tag--turn\">Your turn</span>");
										}
										renderTreeBuilder.OpenElement(470, "span");
										renderTreeBuilder.AddAttribute(471, "class", "spot-tag");
										renderTreeBuilder.AddContent(472, viewing.IsHeroForm ? "Hero form" : "Alter-ego");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(473, "\n                    ");
										renderTreeBuilder.OpenElement(474, "div");
										renderTreeBuilder.AddAttribute(475, "class", "spot-side__tiles");
										renderTreeBuilder.OpenElement(476, "div");
										renderTreeBuilder.AddAttribute(477, "class", "spot-tile spot-tile--hp " + ((viewing.Health < viewing.MaxHealth) ? "is-hurt" : ""));
										renderTreeBuilder.AddMarkupContent(478, "<span class=\"spot-tile__l\">Health</span>\n                            ");
										renderTreeBuilder.OpenElement(479, "span");
										renderTreeBuilder.AddAttribute(480, "class", "spot-tile__n");
										renderTreeBuilder.AddContent(481, (viewing.Health == int.MaxValue) ? "∞" : viewing.Health.ToString());
										if (viewing.MaxHealth != int.MaxValue)
										{
											renderTreeBuilder.OpenElement(482, "small");
											renderTreeBuilder.AddContent(483, "/");
											renderTreeBuilder.AddContent(484, viewing.MaxHealth);
											renderTreeBuilder.CloseElement();
										}
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(485, "\n                        ");
										renderTreeBuilder.OpenElement(486, "div");
										renderTreeBuilder.AddAttribute(487, "class", "spot-tile");
										renderTreeBuilder.AddMarkupContent(488, "<span class=\"spot-tile__l\">Hand</span>\n                            ");
										renderTreeBuilder.OpenElement(489, "span");
										renderTreeBuilder.AddAttribute(490, "class", "spot-tile__n");
										renderTreeBuilder.AddContent(491, viewing.HandCount);
										renderTreeBuilder.OpenElement(492, "small");
										renderTreeBuilder.AddContent(493, (viewing.HandCount == 1) ? " card" : " cards");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(494, "\n                    ");
										renderTreeBuilder.OpenElement(495, "div");
										renderTreeBuilder.AddAttribute(496, "class", "spot-side__stats");
										if (viewing.IsHeroForm)
										{
											renderTreeBuilder.OpenElement(497, "div");
											renderTreeBuilder.AddAttribute(498, "class", "spot-stat spot-stat--thw");
											renderTreeBuilder.OpenElement(499, "b");
											renderTreeBuilder.AddContent(500, viewing.Thwart);
											renderTreeBuilder.CloseElement();
											renderTreeBuilder.AddMarkupContent(501, "<small>THW</small>");
											renderTreeBuilder.CloseElement();
											renderTreeBuilder.AddMarkupContent(502, "\n                            ");
											renderTreeBuilder.OpenElement(503, "div");
											renderTreeBuilder.AddAttribute(504, "class", "spot-stat spot-stat--atk");
											renderTreeBuilder.OpenElement(505, "b");
											renderTreeBuilder.AddContent(506, viewing.Attack);
											renderTreeBuilder.CloseElement();
											renderTreeBuilder.AddMarkupContent(507, "<small>ATK</small>");
											renderTreeBuilder.CloseElement();
											renderTreeBuilder.AddMarkupContent(508, "\n                            ");
											renderTreeBuilder.OpenElement(509, "div");
											renderTreeBuilder.AddAttribute(510, "class", "spot-stat spot-stat--def");
											renderTreeBuilder.OpenElement(511, "b");
											renderTreeBuilder.AddContent(512, viewing.Defense);
											renderTreeBuilder.CloseElement();
											renderTreeBuilder.AddMarkupContent(513, "<small>DEF</small>");
											renderTreeBuilder.CloseElement();
										}
										else
										{
											renderTreeBuilder.OpenElement(514, "div");
											renderTreeBuilder.AddAttribute(515, "class", "spot-stat spot-stat--rec");
											renderTreeBuilder.OpenElement(516, "b");
											renderTreeBuilder.AddContent(517, viewing.Recovery);
											renderTreeBuilder.CloseElement();
											renderTreeBuilder.AddMarkupContent(518, "<small>REC</small>");
											renderTreeBuilder.CloseElement();
											renderTreeBuilder.AddMarkupContent(519, "\n                            ");
											renderTreeBuilder.OpenElement(520, "div");
											renderTreeBuilder.AddAttribute(521, "class", "spot-stat spot-stat--hand");
											renderTreeBuilder.OpenElement(522, "b");
											renderTreeBuilder.AddContent(523, HandSizeLimit);
											renderTreeBuilder.CloseElement();
											renderTreeBuilder.AddMarkupContent(524, "<small>Hand size</small>");
											renderTreeBuilder.CloseElement();
										}
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(525, "\n                    ");
										renderTreeBuilder.OpenElement(526, "div");
										renderTreeBuilder.AddAttribute(527, "class", "spot-side__label");
										renderTreeBuilder.OpenElement(528, "span");
										renderTreeBuilder.AddContent(529, viewing.IsHeroForm ? "Hero actions" : "Alter-ego actions");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(530, "\n                        ");
										renderTreeBuilder.OpenElement(531, "span");
										renderTreeBuilder.AddAttribute(532, "class", viewing.Ready ? "is-ready" : "is-spent");
										renderTreeBuilder.AddContent(533, viewing.Ready ? "Ready" : "Exhausted");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(534, "\n                    ");
										renderTreeBuilder.OpenElement(535, "div");
										renderTreeBuilder.AddAttribute(536, "class", "spot-side__verbs");
										if (CanActOnViewedBoard && Powers.Any())
										{
											int num3 = 0;
											foreach (Power p in Powers)
											{
												num3++;
												string text3 = SpotOutcome(p, viewing);
												renderTreeBuilder.OpenElement(537, "button");
												renderTreeBuilder.AddAttribute(538, "type", "button");
												renderTreeBuilder.AddAttribute(539, "class", "spot-verb spot-verb--" + p.Icon + " " + (IsArmed(p) ? "is-armed" : ""));
												renderTreeBuilder.AddAttribute(540, "title", p.Hint);
												renderTreeBuilder.AddAttribute(541, "data-spot-key", (num3 <= 9) ? num3.ToString() : null);
												renderTreeBuilder.AddAttribute(542, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => RunPower(p)));
												if (num3 <= 9)
												{
													renderTreeBuilder.OpenElement(543, "kbd");
													renderTreeBuilder.AddAttribute(544, "class", "spot-key");
													renderTreeBuilder.AddContent(545, num3);
													renderTreeBuilder.CloseElement();
												}
												renderTreeBuilder.OpenElement(546, "span");
												renderTreeBuilder.AddAttribute(547, "class", "spot-verb__what");
												renderTreeBuilder.OpenElement(548, "span");
												renderTreeBuilder.AddAttribute(549, "class", "spot-verb__label");
												renderTreeBuilder.AddContent(550, SpotVerbLabel(p, viewing));
												renderTreeBuilder.CloseElement();
												if (p.Action != null && !string.IsNullOrEmpty(p.Hint))
												{
													renderTreeBuilder.OpenElement(551, "span");
													renderTreeBuilder.AddAttribute(552, "class", "spot-verb__hint");
													renderTreeBuilder.AddContent(553, p.Hint);
													renderTreeBuilder.CloseElement();
												}
												renderTreeBuilder.CloseElement();
												if (!string.IsNullOrEmpty(text3))
												{
													renderTreeBuilder.OpenElement(554, "span");
													renderTreeBuilder.AddAttribute(555, "class", "spot-verb__out");
													renderTreeBuilder.AddContent(556, text3);
													renderTreeBuilder.CloseElement();
												}
												renderTreeBuilder.CloseElement();
											}
										}
										else
										{
											renderTreeBuilder.OpenElement(557, "span");
											renderTreeBuilder.AddAttribute(558, "class", "spot-side__idle");
											renderTreeBuilder.AddContent(559, SpotIdleLine(viewing));
											renderTreeBuilder.CloseElement();
										}
										renderTreeBuilder.CloseElement();
										List<SpotCardAct> list = SpotCardActs(viewing);
										if (list != null && list.Count > 0)
										{
											int num4 = (CanActOnViewedBoard ? Powers.Count() : 0);
											renderTreeBuilder.AddMarkupContent(560, "<div class=\"spot-side__label\"><span>Your cards</span></div>\n                        ");
											renderTreeBuilder.OpenElement(561, "div");
											renderTreeBuilder.AddAttribute(562, "class", "spot-side__verbs spot-side__verbs--cards");
											foreach (SpotCardAct item2 in list)
											{
												SpotCardAct act = item2;
												num4++;
												int num5 = num4;
												renderTreeBuilder.OpenElement(563, "button");
												renderTreeBuilder.AddAttribute(564, "type", "button");
												renderTreeBuilder.AddAttribute(565, "class", "spot-verb spot-verb--card spot-verb--" + act.Kind);
												renderTreeBuilder.AddAttribute(566, "title", act.Title);
												renderTreeBuilder.AddAttribute(567, "data-spot-key", (num5 <= 9) ? num5.ToString() : null);
												renderTreeBuilder.AddAttribute(568, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
												{
													LightCard(act.Card.UniqueId.ToString());
												}));
												renderTreeBuilder.AddAttribute(569, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
												{
													LightCard(null);
												}));
												renderTreeBuilder.AddAttribute(570, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, act.Run));
												if (num5 <= 9)
												{
													renderTreeBuilder.OpenElement(571, "kbd");
													renderTreeBuilder.AddAttribute(572, "class", "spot-key");
													renderTreeBuilder.AddContent(573, num5);
													renderTreeBuilder.CloseElement();
												}
												renderTreeBuilder.OpenElement(574, "span");
												renderTreeBuilder.AddAttribute(575, "class", "spot-verb__what");
												renderTreeBuilder.OpenElement(576, "span");
												renderTreeBuilder.AddAttribute(577, "class", "spot-verb__label");
												renderTreeBuilder.AddContent(578, act.Verb);
												renderTreeBuilder.CloseElement();
												renderTreeBuilder.AddMarkupContent(579, "\n                                        ");
												renderTreeBuilder.OpenElement(580, "span");
												renderTreeBuilder.AddAttribute(581, "class", "spot-verb__hint");
												renderTreeBuilder.AddContent(582, act.Card.Name);
												renderTreeBuilder.CloseElement();
												renderTreeBuilder.CloseElement();
												if (!string.IsNullOrEmpty(act.Out))
												{
													renderTreeBuilder.OpenElement(583, "span");
													renderTreeBuilder.AddAttribute(584, "class", "spot-verb__out");
													renderTreeBuilder.AddContent(585, act.Out);
													renderTreeBuilder.CloseElement();
												}
												renderTreeBuilder.CloseElement();
											}
											renderTreeBuilder.CloseElement();
										}
										renderTreeBuilder.OpenElement(586, "div");
										renderTreeBuilder.AddAttribute(587, "class", "spot-side__piles");
										renderTreeBuilder.OpenElement(588, "button");
										renderTreeBuilder.AddAttribute(589, "type", "button");
										renderTreeBuilder.AddAttribute(590, "class", "spot-pile");
										renderTreeBuilder.AddAttribute(591, "data-peek-through", "true");
										List<CardDto> deck = viewing.Deck;
										renderTreeBuilder.AddAttribute(592, "disabled", deck == null || deck.Count <= 0);
										renderTreeBuilder.AddAttribute(593, "title", "See what's left in your deck (in name order, not draw order)");
										renderTreeBuilder.AddAttribute(594, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											OpenPile("player-deck");
										}));
										renderTreeBuilder.AddMarkupContent(595, "<span class=\"spot-pile__back\" aria-hidden=\"true\"></span>\n                            ");
										renderTreeBuilder.OpenElement(596, "span");
										renderTreeBuilder.OpenElement(597, "b");
										renderTreeBuilder.AddContent(598, viewing.DeckCount);
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(599, "<small>deck</small>");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(600, "\n                        ");
										renderTreeBuilder.OpenElement(601, "button");
										renderTreeBuilder.AddAttribute(602, "type", "button");
										renderTreeBuilder.AddAttribute(603, "class", "spot-pile");
										renderTreeBuilder.AddAttribute(604, "data-peek-through", "true");
										renderTreeBuilder.AddAttribute(605, "disabled", viewing.DiscardCount == 0);
										renderTreeBuilder.AddAttribute(606, "title", "Look through your discard pile");
										renderTreeBuilder.AddAttribute(607, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											OpenPile("player-discard");
										}));
										renderTreeBuilder.AddMarkupContent(608, "<span class=\"spot-pile__back spot-pile__back--face\" aria-hidden=\"true\"></span>\n                            ");
										renderTreeBuilder.OpenElement(609, "span");
										renderTreeBuilder.OpenElement(610, "b");
										renderTreeBuilder.AddContent(611, viewing.DiscardCount);
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(612, "<small>discard</small>");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
									}
								}
								renderTreeBuilder.OpenElement(613, "div");
								renderTreeBuilder.AddAttribute(614, "class", "board__bar");
								if (CanStepPhase)
								{
									renderTreeBuilder.OpenElement(615, "span");
									renderTreeBuilder.AddAttribute(616, "class", "bar__go");
									renderTreeBuilder.OpenComponent<Button>(617);
									renderTreeBuilder.AddComponentParameter(618, "Weight", "primary");
									renderTreeBuilder.AddComponentParameter(619, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnVillainPhaseContinue)));
									renderTreeBuilder.AddAttribute(620, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
									{
										renderTreeBuilder3.AddContent(621, "Continue");
									}));
									renderTreeBuilder.CloseComponent();
									renderTreeBuilder.CloseElement();
								}
								else
								{
									HandPick bar = ActiveHandPick;
									if (bar != null)
									{
										renderTreeBuilder.OpenElement(622, "span");
										renderTreeBuilder.AddAttribute(623, "class", "bar__ask");
										List<ResourceCount> spent = bar.Spent;
										if (spent != null)
										{
											renderTreeBuilder.OpenComponent<ResourceChips>(624);
											renderTreeBuilder.AddComponentParameter(625, "Items", RuntimeHelpers.TypeCheck(spent));
											renderTreeBuilder.AddComponentParameter(626, "Bonus", RuntimeHelpers.TypeCheck(bar.SpentBonus));
											renderTreeBuilder.CloseComponent();
										}
										if (!string.IsNullOrEmpty(bar.Tally))
										{
											renderTreeBuilder.OpenElement(627, "span");
											renderTreeBuilder.AddAttribute(628, "class", "bar__tally t-label");
											renderTreeBuilder.AddContent(629, bar.Tally);
											renderTreeBuilder.CloseElement();
										}
										string backout = bar.CancelLabel;
										if (backout != null)
										{
											renderTreeBuilder.OpenComponent<Button>(630);
											renderTreeBuilder.AddComponentParameter(631, "Title", RuntimeHelpers.TypeCheck(bar.CancelTitle));
											renderTreeBuilder.AddComponentParameter(632, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, bar.OnCancel)));
											renderTreeBuilder.AddAttribute(633, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
											{
												renderTreeBuilder3.AddContent(634, backout);
											}));
											renderTreeBuilder.CloseComponent();
										}
										renderTreeBuilder.OpenComponent<Button>(635);
										renderTreeBuilder.AddComponentParameter(636, "Weight", "primary");
										renderTreeBuilder.AddComponentParameter(637, "Disabled", RuntimeHelpers.TypeCheck(!bar.CanConfirm));
										renderTreeBuilder.AddComponentParameter(638, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, bar.OnConfirm)));
										renderTreeBuilder.AddAttribute(639, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
										{
											renderTreeBuilder3.AddContent(640, bar.ConfirmLabel);
										}));
										renderTreeBuilder.CloseComponent();
										renderTreeBuilder.CloseElement();
									}
								}
								if (IsSpectator)
								{
									renderTreeBuilder.OpenElement(641, "span");
									renderTreeBuilder.AddAttribute(642, "class", "watching t-label");
									renderTreeBuilder.AddContent(643, (PlayingNames.Count > 0) ? ("Watching " + string.Join(", ", PlayingNames)) : "Watching");
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.OpenElement(644, "span");
								renderTreeBuilder.AddAttribute(645, "class", "bar__tools");
								renderTreeBuilder.OpenComponent<Button>(646);
								renderTreeBuilder.AddComponentParameter(647, "data-peek-through", "true");
								renderTreeBuilder.AddComponentParameter(648, "Icon", "log");
								renderTreeBuilder.AddComponentParameter(649, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
								{
									_railOpen = !_railOpen;
								})));
								renderTreeBuilder.AddAttribute(650, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
								{
									renderTreeBuilder3.AddContent(651, "Log");
								}));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.AddMarkupContent(652, "\n                ");
								renderTreeBuilder.OpenComponent<Button>(653);
								renderTreeBuilder.AddComponentParameter(654, "Icon", "eye");
								renderTreeBuilder.AddComponentParameter(655, "Title", "See the board");
								renderTreeBuilder.AddComponentParameter(656, "aria-pressed", _peekLatched ? "true" : "false");
								renderTreeBuilder.AddComponentParameter(657, "Class", RuntimeHelpers.TypeCheck(_peekLatched ? "is-peeking" : null));
								renderTreeBuilder.AddComponentParameter(658, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)TogglePeekLatch)));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.AddMarkupContent(659, "\n                ");
								renderTreeBuilder.OpenComponent<Button>(660);
								renderTreeBuilder.AddComponentParameter(661, "Icon", "search");
								renderTreeBuilder.AddComponentParameter(662, "Title", RuntimeHelpers.TypeCheck(ZoomTitle));
								renderTreeBuilder.AddComponentParameter(663, "aria-pressed", _zoomMode ? "true" : "false");
								renderTreeBuilder.AddComponentParameter(664, "Class", RuntimeHelpers.TypeCheck(_zoomMode ? "is-peeking" : null));
								renderTreeBuilder.AddComponentParameter(665, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)ToggleZoomMode)));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.AddMarkupContent(666, "\n                ");
								renderTreeBuilder.OpenComponent<Button>(667);
								renderTreeBuilder.AddComponentParameter(668, "Icon", "home");
								renderTreeBuilder.AddComponentParameter(669, "Title", "Home");
								renderTreeBuilder.AddComponentParameter(670, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
								{
									_leaveConfirm = true;
								})));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.AddMarkupContent(671, "\n                ");
								renderTreeBuilder.OpenComponent<Button>(672);
								renderTreeBuilder.AddComponentParameter(673, "data-peek-through", "true");
								renderTreeBuilder.AddComponentParameter(674, "Icon", "settings");
								renderTreeBuilder.AddComponentParameter(675, "Title", "Settings");
								renderTreeBuilder.AddComponentParameter(676, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
								{
									_settings = true;
								})));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.AddMarkupContent(677, "\n                ");
								renderTreeBuilder.OpenComponent<Button>(678);
								renderTreeBuilder.AddComponentParameter(679, "data-peek-through", "true");
								renderTreeBuilder.AddComponentParameter(680, "Icon", "flag");
								renderTreeBuilder.AddComponentParameter(681, "Title", "Report something");
								renderTreeBuilder.AddComponentParameter(682, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)OpenFeedback)));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.AddMarkupContent(683, "\n                ");
								renderTreeBuilder.OpenComponent<Button>(684);
								renderTreeBuilder.AddComponentParameter(685, "data-peek-through", "true");
								renderTreeBuilder.AddComponentParameter(686, "Icon", "cards");
								renderTreeBuilder.AddComponentParameter(687, "Title", "Scroll to your hand");
								renderTreeBuilder.AddComponentParameter(688, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)ScrollToHand)));
								renderTreeBuilder.AddAttribute(689, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
								{
									renderTreeBuilder3.AddContent(690, "Hand");
								}));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.CloseElement();
								if (!PickingInHand && !WatchingPhase)
								{
									PlayerStateDto me2 = Me;
									if (me2 != null && IsMyTurn)
									{
										renderTreeBuilder.OpenComponent<ResourceChips>(691);
										renderTreeBuilder.AddComponentParameter(692, "Class", "bar__res");
										renderTreeBuilder.AddComponentParameter(693, "Items", RuntimeHelpers.TypeCheck(ResourceTally.Of(me2.Hand.Where((CardDto c) => !c.IsPhantom), (me2.AvailableResourceAbilities ?? new List<ResourceAbilityDto>()).Where((ResourceAbilityDto a) => a.Available && !a.OverpayOnly))));
										renderTreeBuilder.CloseComponent();
									}
									renderTreeBuilder.OpenComponent<UndoControl>(694);
									renderTreeBuilder.AddComponentParameter(695, "CanUndo", RuntimeHelpers.TypeCheck(CanUndo));
									renderTreeBuilder.AddComponentParameter(696, "Description", RuntimeHelpers.TypeCheck(GameState?.UndoDescription));
									renderTreeBuilder.AddComponentParameter(697, "BlockedReason", RuntimeHelpers.TypeCheck(GameState?.UndoBlockedReason));
									renderTreeBuilder.AddComponentParameter(698, "History", RuntimeHelpers.TypeCheck(GameState?.UndoHistory ?? new List<UndoStepDto>()));
									renderTreeBuilder.AddComponentParameter(699, "OnRewind", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<int, Task>)Rewind)));
									renderTreeBuilder.CloseComponent();
									DefenderOptionDto hit = TakeHitOption;
									if (hit != null)
									{
										renderTreeBuilder.OpenComponent<Button>(700);
										renderTreeBuilder.AddComponentParameter(701, "Weight", "primary");
										renderTreeBuilder.AddComponentParameter(702, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)TakeTheHit)));
										renderTreeBuilder.AddAttribute(703, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
										{
											renderTreeBuilder3.AddContent(704, DefendOptionLabel(hit));
										}));
										renderTreeBuilder.CloseComponent();
									}
									else
									{
										renderTreeBuilder.OpenComponent<Button>(705);
										renderTreeBuilder.AddComponentParameter(706, "Weight", "primary");
										renderTreeBuilder.AddComponentParameter(707, "Icon", "end-turn");
										renderTreeBuilder.AddComponentParameter(708, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)EndTurn)));
										renderTreeBuilder.AddComponentParameter(709, "Disabled", RuntimeHelpers.TypeCheck(!CanEndTurn));
										renderTreeBuilder.AddAttribute(710, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
										{
											renderTreeBuilder3.AddContent(711, EndTurnLabel);
											if (Spotlight)
											{
												string spotEndTurnSub = SpotEndTurnSub;
												if (spotEndTurnSub != null)
												{
													renderTreeBuilder3.OpenElement(712, "small");
													renderTreeBuilder3.AddAttribute(713, "class", "spot-end__sub");
													renderTreeBuilder3.AddContent(714, spotEndTurnSub);
													renderTreeBuilder3.CloseElement();
												}
											}
										}));
										renderTreeBuilder.CloseComponent();
									}
								}
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.CloseElement();
								if (!Spotlight)
								{
									renderTreeBuilder.OpenElement(715, "div");
									renderTreeBuilder.AddAttribute(716, "class", "watch-float " + (_isAdmin ? "has-debug" : null));
									if (_isAdmin)
									{
										renderTreeBuilder.OpenComponent<Button>(717);
										renderTreeBuilder.AddComponentParameter(718, "Size", "sm");
										renderTreeBuilder.AddComponentParameter(719, "Weight", "quiet");
										renderTreeBuilder.AddComponentParameter(720, "Icon", "search");
										renderTreeBuilder.AddComponentParameter(721, "Title", "Debug tools");
										renderTreeBuilder.AddComponentParameter(722, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
										{
											_debug = true;
										})));
										renderTreeBuilder.CloseComponent();
									}
									renderTreeBuilder.OpenComponent<Watchers>(723);
									renderTreeBuilder.AddComponentParameter(724, "GameId", RuntimeHelpers.TypeCheck(GameId));
									renderTreeBuilder.AddComponentParameter(725, "IsSpectator", RuntimeHelpers.TypeCheck(IsSpectator));
									renderTreeBuilder.AddComponentParameter(726, "OnOpenChat", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)OpenChat)));
									renderTreeBuilder.AddComponentParameter(727, "IsPublic", RuntimeHelpers.TypeCheck(GameState?.IsPublicGame ?? false));
									renderTreeBuilder.AddComponentParameter(728, "Busy", RuntimeHelpers.TypeCheck(StagedPanel));
									renderTreeBuilder.CloseComponent();
									renderTreeBuilder.CloseElement();
								}
								if (Arena || Spotlight)
								{
									renderTreeBuilder.OpenElement(729, "div");
									renderTreeBuilder.AddAttribute(730, "class", "arena-tools " + (Spotlight ? "spot-tools" : ""));
									if (Spotlight)
									{
										renderTreeBuilder.OpenElement(731, "span");
										renderTreeBuilder.AddAttribute(732, "class", "spot-watch");
										renderTreeBuilder.OpenComponent<Watchers>(733);
										renderTreeBuilder.AddComponentParameter(734, "GameId", RuntimeHelpers.TypeCheck(GameId));
										renderTreeBuilder.AddComponentParameter(735, "IsSpectator", RuntimeHelpers.TypeCheck(IsSpectator));
										renderTreeBuilder.AddComponentParameter(736, "OnOpenChat", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)OpenChat)));
										renderTreeBuilder.AddComponentParameter(737, "IsPublic", RuntimeHelpers.TypeCheck(GameState?.IsPublicGame ?? false));
										renderTreeBuilder.AddComponentParameter(738, "Busy", RuntimeHelpers.TypeCheck(StagedPanel));
										renderTreeBuilder.CloseComponent();
										renderTreeBuilder.CloseElement();
									}
									if (Spotlight && GameState != null)
									{
										renderTreeBuilder.OpenElement(739, "button");
										renderTreeBuilder.AddAttribute(740, "type", "button");
										renderTreeBuilder.AddAttribute(741, "class", "spot-enc");
										renderTreeBuilder.AddAttribute(742, "data-peek-through", "true");
										renderTreeBuilder.AddAttribute(743, "title", $"Encounter deck {GameState.EncounterDeckCount}, discard {GameState.EncounterDiscardCount}. Open the discard pile.");
										renderTreeBuilder.AddAttribute(744, "disabled", GameState.EncounterDiscardCount == 0);
										renderTreeBuilder.AddAttribute(745, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											OpenPile("encounter-discard");
										}));
										renderTreeBuilder.AddMarkupContent(746, "<span class=\"spot-enc__back\" aria-hidden=\"true\"></span>\n                        ");
										renderTreeBuilder.OpenElement(747, "span");
										renderTreeBuilder.AddAttribute(748, "class", "spot-enc__n");
										renderTreeBuilder.AddContent(749, GameState.EncounterDeckCount);
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(750, "\n                        ");
										renderTreeBuilder.OpenElement(751, "span");
										renderTreeBuilder.AddAttribute(752, "class", "spot-enc__l");
										renderTreeBuilder.AddContent(753, "Encounter");
										renderTreeBuilder.OpenElement(754, "small");
										renderTreeBuilder.AddContent(755, GameState.EncounterDiscardCount);
										renderTreeBuilder.AddContent(756, " discarded");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
									}
									renderTreeBuilder.OpenElement(757, "div");
									renderTreeBuilder.AddAttribute(758, "class", "arena-tools__bar");
									renderTreeBuilder.OpenComponent<Button>(759);
									renderTreeBuilder.AddComponentParameter(760, "Size", "sm");
									renderTreeBuilder.AddComponentParameter(761, "Weight", "quiet");
									renderTreeBuilder.AddComponentParameter(762, "Icon", "log");
									renderTreeBuilder.AddComponentParameter(763, "Title", "Game log");
									renderTreeBuilder.AddComponentParameter(764, "Class", RuntimeHelpers.TypeCheck((_railOpen && _railTab == "log") ? "is-on" : null));
									renderTreeBuilder.AddComponentParameter(765, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)ToggleArenaLog)));
									renderTreeBuilder.AddAttribute(766, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
									{
										renderTreeBuilder3.AddContent(767, "Log");
									}));
									renderTreeBuilder.CloseComponent();
									if (Online || IsSpectator)
									{
										renderTreeBuilder.OpenElement(768, "span");
										renderTreeBuilder.AddAttribute(769, "class", "arena-tools__dot-host");
										renderTreeBuilder.OpenComponent<Button>(770);
										renderTreeBuilder.AddComponentParameter(771, "Size", "sm");
										renderTreeBuilder.AddComponentParameter(772, "Weight", "quiet");
										renderTreeBuilder.AddComponentParameter(773, "Icon", "chat");
										renderTreeBuilder.AddComponentParameter(774, "Title", "Table chat");
										renderTreeBuilder.AddComponentParameter(775, "Class", RuntimeHelpers.TypeCheck((_railOpen && _railTab == "chat") ? "is-on" : null));
										renderTreeBuilder.AddComponentParameter(776, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)ToggleArenaChat)));
										renderTreeBuilder.CloseComponent();
										if (Chat.Unread > 0 && (!_railOpen || !(_railTab == "chat")))
										{
											renderTreeBuilder.OpenElement(777, "span");
											renderTreeBuilder.AddAttribute(778, "class", "arena-tools__dot");
											renderTreeBuilder.AddAttribute(779, "aria-label", $"{Chat.Unread} unread");
											renderTreeBuilder.CloseElement();
										}
										renderTreeBuilder.CloseElement();
									}
									renderTreeBuilder.OpenComponent<Button>(780);
									renderTreeBuilder.AddComponentParameter(781, "Size", "sm");
									renderTreeBuilder.AddComponentParameter(782, "Weight", "quiet");
									renderTreeBuilder.AddComponentParameter(783, "Icon", "flag");
									renderTreeBuilder.AddComponentParameter(784, "Title", "Report something");
									renderTreeBuilder.AddComponentParameter(785, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)OpenFeedback)));
									renderTreeBuilder.CloseComponent();
									if (_isAdmin)
									{
										renderTreeBuilder.OpenElement(786, "span");
										renderTreeBuilder.AddAttribute(787, "class", "arena-tools__dot-host");
										renderTreeBuilder.OpenComponent<Button>(788);
										renderTreeBuilder.AddComponentParameter(789, "Size", "sm");
										renderTreeBuilder.AddComponentParameter(790, "Weight", "quiet");
										renderTreeBuilder.AddComponentParameter(791, "Icon", "search");
										renderTreeBuilder.AddComponentParameter(792, "Title", "Debug tools (admin)");
										renderTreeBuilder.AddComponentParameter(793, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
										{
											_debug = true;
										})));
										renderTreeBuilder.CloseComponent();
										renderTreeBuilder.AddMarkupContent(794, "\n                            ");
										renderTreeBuilder.AddMarkupContent(795, "<span class=\"arena-tools__admin\">Admin</span>");
										renderTreeBuilder.CloseElement();
									}
									renderTreeBuilder.AddMarkupContent(796, "<span class=\"arena-tools__sep\" aria-hidden=\"true\"></span>\n                    ");
									renderTreeBuilder.OpenComponent<Button>(797);
									renderTreeBuilder.AddComponentParameter(798, "Size", "sm");
									renderTreeBuilder.AddComponentParameter(799, "Weight", "quiet");
									renderTreeBuilder.AddComponentParameter(800, "Icon", "menu");
									renderTreeBuilder.AddComponentParameter(801, "Title", "More");
									renderTreeBuilder.AddComponentParameter(802, "aria-expanded", _moreOpen ? "true" : "false");
									renderTreeBuilder.AddComponentParameter(803, "Class", RuntimeHelpers.TypeCheck(_moreOpen ? "is-on" : null));
									renderTreeBuilder.AddComponentParameter(804, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
									{
										_moreOpen = !_moreOpen;
									})));
									renderTreeBuilder.CloseComponent();
									renderTreeBuilder.CloseElement();
									if (_moreOpen)
									{
										renderTreeBuilder.OpenElement(805, "div");
										renderTreeBuilder.AddAttribute(806, "class", "arena-more__scrim");
										renderTreeBuilder.AddAttribute(807, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											_moreOpen = false;
										}));
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(808, "\n                    ");
										renderTreeBuilder.OpenElement(809, "div");
										renderTreeBuilder.AddAttribute(810, "class", "arena-more");
										renderTreeBuilder.AddAttribute(811, "role", "menu");
										renderTreeBuilder.OpenElement(812, "button");
										renderTreeBuilder.AddAttribute(813, "type", "button");
										renderTreeBuilder.AddAttribute(814, "role", "menuitem");
										renderTreeBuilder.AddAttribute(815, "class", "arena-more__item " + (_peekLatched ? "is-on" : ""));
										renderTreeBuilder.AddAttribute(816, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											_moreOpen = false;
											TogglePeekLatch();
										}));
										renderTreeBuilder.OpenComponent<Glyph>(817);
										renderTreeBuilder.AddComponentParameter(818, "Name", "eye");
										renderTreeBuilder.AddComponentParameter(819, "Size", RuntimeHelpers.TypeCheck(16));
										renderTreeBuilder.CloseComponent();
										renderTreeBuilder.AddMarkupContent(820, "\n                            ");
										renderTreeBuilder.AddMarkupContent(821, "<span><b>See the board</b><small>Hide the hand and prompts</small></span>");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(822, "\n                        ");
										renderTreeBuilder.OpenElement(823, "button");
										renderTreeBuilder.AddAttribute(824, "type", "button");
										renderTreeBuilder.AddAttribute(825, "role", "menuitem");
										renderTreeBuilder.AddAttribute(826, "class", "arena-more__item " + (_zoomMode ? "is-on" : ""));
										renderTreeBuilder.AddAttribute(827, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											_moreOpen = false;
											ToggleZoomMode();
										}));
										renderTreeBuilder.OpenComponent<Glyph>(828);
										renderTreeBuilder.AddComponentParameter(829, "Name", "search");
										renderTreeBuilder.AddComponentParameter(830, "Size", RuntimeHelpers.TypeCheck(16));
										renderTreeBuilder.CloseComponent();
										renderTreeBuilder.AddMarkupContent(831, "\n                            ");
										renderTreeBuilder.AddMarkupContent(832, "<span><b>Zoom cards</b><small>Click any card to read it</small></span>");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(833, "\n                        ");
										renderTreeBuilder.OpenElement(834, "button");
										renderTreeBuilder.AddAttribute(835, "type", "button");
										renderTreeBuilder.AddAttribute(836, "role", "menuitem");
										renderTreeBuilder.AddAttribute(837, "class", "arena-more__item");
										renderTreeBuilder.AddAttribute(838, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											_moreOpen = false;
											_settings = true;
										}));
										renderTreeBuilder.OpenComponent<Glyph>(839);
										renderTreeBuilder.AddComponentParameter(840, "Name", "settings");
										renderTreeBuilder.AddComponentParameter(841, "Size", RuntimeHelpers.TypeCheck(16));
										renderTreeBuilder.CloseComponent();
										renderTreeBuilder.AddMarkupContent(842, "\n                            ");
										renderTreeBuilder.AddMarkupContent(843, "<span><b>Settings</b><small>Card size, sound, this layout</small></span>");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(844, "\n                        ");
										renderTreeBuilder.OpenElement(845, "button");
										renderTreeBuilder.AddAttribute(846, "type", "button");
										renderTreeBuilder.AddAttribute(847, "role", "menuitem");
										renderTreeBuilder.AddAttribute(848, "class", "arena-more__item");
										renderTreeBuilder.AddAttribute(849, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											_moreOpen = false;
											_leaveConfirm = true;
										}));
										renderTreeBuilder.OpenComponent<Glyph>(850);
										renderTreeBuilder.AddComponentParameter(851, "Name", "home");
										renderTreeBuilder.AddComponentParameter(852, "Size", RuntimeHelpers.TypeCheck(16));
										renderTreeBuilder.CloseComponent();
										renderTreeBuilder.AddMarkupContent(853, "\n                            ");
										renderTreeBuilder.OpenElement(854, "span");
										renderTreeBuilder.AddMarkupContent(855, "<b>Leave to Play</b>");
										renderTreeBuilder.OpenElement(856, "small");
										renderTreeBuilder.AddContent(857, (GameState?.TutorialId != null) ? "The tutorial is not kept" : "Your game is saved");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
									}
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.OpenComponent<ChatBubble>(858);
								renderTreeBuilder.AddComponentParameter(859, "OnOpenChat", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)OpenChat)));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.OpenComponent<BoardRail>(860);
								renderTreeBuilder.AddComponentParameter(861, "Ledger", RuntimeHelpers.TypeCheck(GameState?.VillainLedger));
								renderTreeBuilder.AddComponentParameter(862, "Players", RuntimeHelpers.TypeCheck(Seats));
								renderTreeBuilder.AddComponentParameter(863, "MyPlayerId", RuntimeHelpers.TypeCheck(MyPlayerId));
								renderTreeBuilder.AddComponentParameter(864, "WatchingPhase", RuntimeHelpers.TypeCheck(CanStepPhase));
								renderTreeBuilder.AddComponentParameter(865, "OnPhaseContinue", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnVillainPhaseContinue)));
								renderTreeBuilder.AddComponentParameter(866, "Class", RuntimeHelpers.TypeCheck(StagedPanel ? "is-inert" : null));
								renderTreeBuilder.AddComponentParameter(867, "RailOpen", RuntimeHelpers.TypeCheck(_railOpen));
								renderTreeBuilder.AddComponentParameter(868, "Turn", RuntimeHelpers.TypeCheck(GameState.TurnNumber));
								renderTreeBuilder.AddComponentParameter(869, "Entries", RuntimeHelpers.TypeCheck(GameState.RecentLog));
								renderTreeBuilder.AddComponentParameter(870, "CanUndo", RuntimeHelpers.TypeCheck(CanUndo));
								renderTreeBuilder.AddComponentParameter(871, "UndoBlockedReason", RuntimeHelpers.TypeCheck(GameState.UndoBlockedReason));
								renderTreeBuilder.AddComponentParameter(872, "UndoDescription", RuntimeHelpers.TypeCheck(GameState.UndoDescription));
								renderTreeBuilder.AddComponentParameter(873, "UndoHistory", RuntimeHelpers.TypeCheck(GameState.UndoHistory));
								renderTreeBuilder.AddComponentParameter(874, "CanEndTurn", RuntimeHelpers.TypeCheck(CanEndTurn));
								renderTreeBuilder.AddComponentParameter(875, "OnUndo", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Undo)));
								renderTreeBuilder.AddComponentParameter(876, "OnRewind", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<int, Task>)Rewind)));
								renderTreeBuilder.AddComponentParameter(877, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
								{
									_railOpen = false;
								})));
								renderTreeBuilder.AddComponentParameter(878, "OnEndTurn", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)EndTurn)));
								renderTreeBuilder.AddComponentParameter(879, "OnSettings", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
								{
									_settings = true;
								})));
								renderTreeBuilder.AddComponentParameter(880, "OnHome", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
								{
									_leaveConfirm = true;
								})));
								renderTreeBuilder.AddComponentParameter(881, "OnFeedback", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)OpenFeedback)));
								renderTreeBuilder.AddComponentParameter(882, "OnRulesLookup", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnRulesLookup)));
								renderTreeBuilder.AddComponentParameter(883, "Peeking", RuntimeHelpers.TypeCheck(_peekLatched));
								renderTreeBuilder.AddComponentParameter(884, "OnTogglePeek", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)TogglePeekLatch)));
								renderTreeBuilder.AddComponentParameter(885, "Zooming", RuntimeHelpers.TypeCheck(_zoomMode));
								renderTreeBuilder.AddComponentParameter(886, "OnToggleZoom", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)ToggleZoomMode)));
								renderTreeBuilder.AddComponentParameter(887, "Tab", RuntimeHelpers.TypeCheck(_railTab));
								renderTreeBuilder.AddComponentParameter(888, "TabChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string t) =>
								{
									_railTab = t;
								})));
								renderTreeBuilder.AddComponentParameter(889, "EndTurnLabel", RuntimeHelpers.TypeCheck(EndTurnLabel));
								DefenderOptionDto takeHitOption = TakeHitOption;
								renderTreeBuilder.AddComponentParameter(890, "TakeHitLabel", RuntimeHelpers.TypeCheck((takeHitOption != null) ? DefendOptionLabel(takeHitOption) : null));
								renderTreeBuilder.AddComponentParameter(891, "OnTakeHit", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)TakeTheHit)));
								renderTreeBuilder.CloseComponent();
								if (PanelMode)
								{
									BeatPlayback playback = Playback;
									BeatPlayback pv = ((playback != null && playback.Active) ? Playback : null);
									renderTreeBuilder.OpenComponent<TablePanel>(892);
									renderTreeBuilder.AddComponentParameter(893, "Class", RuntimeHelpers.TypeCheck(PromptHue));
									renderTreeBuilder.AddComponentParameter(894, "Eyebrow", RuntimeHelpers.TypeCheck(string.IsNullOrEmpty(pv?.Eyebrow) ? PanelEyebrow : pv.Eyebrow));
									renderTreeBuilder.AddComponentParameter(895, "Title", RuntimeHelpers.TypeCheck(string.IsNullOrEmpty(pv?.Title) ? PanelTitle : pv.Title));
									renderTreeBuilder.AddComponentParameter(896, "WhoArt", RuntimeHelpers.TypeCheck((pv == null) ? PanelWho : pv.WhoArt));
									renderTreeBuilder.AddComponentParameter(897, "WhoWide", RuntimeHelpers.TypeCheck(pv == null && PanelWhoWide));
									renderTreeBuilder.AddComponentParameter(898, "Sum", RuntimeHelpers.TypeCheck((pv == null) ? PanelSum.Sum : null));
									renderTreeBuilder.AddComponentParameter(899, "SumLabel", RuntimeHelpers.TypeCheck(PanelSum.Label));
									renderTreeBuilder.AddComponentParameter(900, "Cards", RuntimeHelpers.TypeCheck(pv?.Cards ?? PanelCards));
									RenderTreeBuilder renderTreeBuilder2 = renderTreeBuilder;
									List<string> value = ((pv == null) ? PanelLines : (string.IsNullOrEmpty(pv.Caption) ? new List<string>() : new List<string> { pv.Caption }));
									renderTreeBuilder2.AddComponentParameter(901, "Lines", RuntimeHelpers.TypeCheck(value));
									renderTreeBuilder.AddComponentParameter(902, "Trail", RuntimeHelpers.TypeCheck((VillainPhaseLive || pv != null) ? PanelTrail : null));
									renderTreeBuilder.AddComponentParameter(903, "TrailAt", RuntimeHelpers.TypeCheck(PanelTrailAt));
									renderTreeBuilder.AddComponentParameter(904, "Playing", RuntimeHelpers.TypeCheck(pv != null));
									renderTreeBuilder.AddComponentParameter(905, "OnSkip", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
									{
										pv?.Skip?.Invoke();
									})));
									renderTreeBuilder.AddComponentParameter(906, "SeeBoard", SeeBoardControl());
									renderTreeBuilder.AddAttribute(907, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
									{
										if (PickingOnBoard)
										{
											renderTreeBuilder3.AddContent(908, BoardPickPrompt());
										}
										else if (WatchingPhase)
										{
											if (CanStepPhase)
											{
												if (Spotlight)
												{
													List<string> spotPhaseSoFar = SpotPhaseSoFar;
													if (spotPhaseSoFar != null && spotPhaseSoFar.Count > 1)
													{
														renderTreeBuilder3.OpenElement(909, "ol");
														renderTreeBuilder3.AddAttribute(910, "class", "spot-sofar");
														renderTreeBuilder3.AddAttribute(911, "aria-label", "This villain phase so far");
														foreach (string item3 in spotPhaseSoFar)
														{
															renderTreeBuilder3.OpenElement(912, "li");
															renderTreeBuilder3.AddContent(913, item3);
															renderTreeBuilder3.CloseElement();
														}
														renderTreeBuilder3.CloseElement();
													}
												}
												renderTreeBuilder3.OpenComponent<Button>(914);
												renderTreeBuilder3.AddComponentParameter(915, "Weight", "primary");
												renderTreeBuilder3.AddComponentParameter(916, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnVillainPhaseContinue)));
												renderTreeBuilder3.AddComponentParameter(917, "data-spot-key", Spotlight ? "Enter" : null);
												renderTreeBuilder3.AddAttribute(918, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder4) =>
												{
													renderTreeBuilder4.AddMarkupContent(919, "<span>Continue</span>");
													if (Spotlight)
													{
														renderTreeBuilder4.AddMarkupContent(920, "<kbd class=\"spot-key spot-key--word\">Enter</kbd>");
													}
												}));
												renderTreeBuilder3.CloseComponent();
											}
											else
											{
												PlayerStateDto phaseStepOwner2 = PhaseStepOwner;
												if (phaseStepOwner2 != null)
												{
													renderTreeBuilder3.OpenElement(921, "span");
													renderTreeBuilder3.AddAttribute(922, "class", "tpanel__waiting");
													renderTreeBuilder3.AddContent(923, phaseStepOwner2.PlayerName);
													renderTreeBuilder3.AddContent(924, " (");
													renderTreeBuilder3.AddContent(925, phaseStepOwner2.HeroName);
													renderTreeBuilder3.AddContent(926, ") continues");
													renderTreeBuilder3.CloseElement();
												}
											}
										}
										else
										{
											HandPick panelAsk = ActiveHandPick;
											if (panelAsk != null)
											{
												renderTreeBuilder3.OpenComponent<CaptionBox>(927);
												renderTreeBuilder3.AddComponentParameter(928, "Source", RuntimeHelpers.TypeCheck(panelAsk.Source));
												renderTreeBuilder3.AddComponentParameter(929, "Text", RuntimeHelpers.TypeCheck(panelAsk.Prompt));
												renderTreeBuilder3.AddComponentParameter(930, "Hint", RuntimeHelpers.TypeCheck(panelAsk.Hint));
												renderTreeBuilder3.CloseComponent();
												if (Spotlight)
												{
													renderTreeBuilder3.OpenElement(931, "div");
													renderTreeBuilder3.AddAttribute(932, "class", "spot-handask");
													List<ResourceCount> spent2 = panelAsk.Spent;
													if (spent2 != null)
													{
														renderTreeBuilder3.OpenComponent<ResourceChips>(933);
														renderTreeBuilder3.AddComponentParameter(934, "Items", RuntimeHelpers.TypeCheck(spent2));
														renderTreeBuilder3.AddComponentParameter(935, "Bonus", RuntimeHelpers.TypeCheck(panelAsk.SpentBonus));
														renderTreeBuilder3.CloseComponent();
													}
													if (!string.IsNullOrEmpty(panelAsk.Tally))
													{
														renderTreeBuilder3.OpenElement(936, "span");
														renderTreeBuilder3.AddAttribute(937, "class", "spot-handask__tally");
														renderTreeBuilder3.AddContent(938, panelAsk.Tally);
														renderTreeBuilder3.CloseElement();
													}
													string needs = panelAsk.Needs;
													if (needs != null)
													{
														renderTreeBuilder3.OpenElement(939, "span");
														renderTreeBuilder3.AddAttribute(940, "class", "rchips__needs t-small " + (panelAsk.NeedsMet ? "is-met" : ""));
														renderTreeBuilder3.AddContent(941, needs);
														renderTreeBuilder3.CloseElement();
													}
													renderTreeBuilder3.OpenElement(942, "span");
													renderTreeBuilder3.AddAttribute(943, "class", "spot-handask__acts");
													string backHere = panelAsk.CancelLabel;
													if (backHere != null)
													{
														renderTreeBuilder3.OpenComponent<Button>(944);
														renderTreeBuilder3.AddComponentParameter(945, "Weight", "quiet");
														renderTreeBuilder3.AddComponentParameter(946, "Title", RuntimeHelpers.TypeCheck(panelAsk.CancelTitle));
														renderTreeBuilder3.AddComponentParameter(947, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, panelAsk.OnCancel)));
														renderTreeBuilder3.AddComponentParameter(948, "data-spot-key", "Esc");
														renderTreeBuilder3.AddAttribute(949, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder4) =>
														{
															renderTreeBuilder4.OpenElement(950, "span");
															renderTreeBuilder4.AddContent(951, backHere);
															renderTreeBuilder4.CloseElement();
															renderTreeBuilder4.AddMarkupContent(952, "<kbd class=\"spot-key spot-key--word\">Esc</kbd>");
														}));
														renderTreeBuilder3.CloseComponent();
													}
													renderTreeBuilder3.OpenComponent<Button>(953);
													renderTreeBuilder3.AddComponentParameter(954, "Weight", "primary");
													renderTreeBuilder3.AddComponentParameter(955, "Disabled", RuntimeHelpers.TypeCheck(!panelAsk.CanConfirm));
													renderTreeBuilder3.AddComponentParameter(956, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, panelAsk.OnConfirm)));
													renderTreeBuilder3.AddComponentParameter(957, "data-spot-key", "Enter");
													renderTreeBuilder3.AddAttribute(958, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder4) =>
													{
														renderTreeBuilder4.OpenElement(959, "span");
														renderTreeBuilder4.AddContent(960, SpotConfirmLabel(panelAsk));
														renderTreeBuilder4.CloseElement();
														renderTreeBuilder4.AddMarkupContent(961, "<kbd class=\"spot-key spot-key--word\">Enter</kbd>");
													}));
													renderTreeBuilder3.CloseComponent();
													renderTreeBuilder3.CloseElement();
													renderTreeBuilder3.CloseElement();
												}
											}
											else
											{
												if (Staged)
												{
													PlayerStateDto waitingOnSeat3 = WaitingOnSeat;
													if (waitingOnSeat3 != null)
													{
														renderTreeBuilder3.AddContent(962, WaitingBody(waitingOnSeat3));
														goto IL_069e;
													}
												}
												if (Staged)
												{
													renderTreeBuilder3.AddContent(963, PanelPrompt());
												}
											}
										}
										goto IL_069e;
										IL_069e:
										if (CanUndo && pv == null && !WatchingPhase && WaitingOnSeat == null)
										{
											renderTreeBuilder3.OpenElement(964, "div");
											renderTreeBuilder3.AddAttribute(965, "class", "tpanel__undo");
											renderTreeBuilder3.OpenComponent<UndoControl>(966);
											renderTreeBuilder3.AddComponentParameter(967, "CanUndo", RuntimeHelpers.TypeCheck(value: true));
											renderTreeBuilder3.AddComponentParameter(968, "Description", RuntimeHelpers.TypeCheck(GameState?.UndoDescription));
											renderTreeBuilder3.AddComponentParameter(969, "History", RuntimeHelpers.TypeCheck(new List<UndoStepDto>()));
											renderTreeBuilder3.AddComponentParameter(970, "OnRewind", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<int, Task>)Rewind)));
											renderTreeBuilder3.CloseComponent();
											renderTreeBuilder3.AddMarkupContent(971, "\n                        ");
											renderTreeBuilder3.OpenElement(972, "span");
											renderTreeBuilder3.AddAttribute(973, "class", "t-small t-ink-3");
											string text4 = GameState?.UndoDescription;
											renderTreeBuilder3.AddContent(974, (text4 != null && text4.Length > 0) ? ("Takes back: " + text4) : "Takes back your last action");
											renderTreeBuilder3.CloseElement();
											renderTreeBuilder3.CloseElement();
										}
									}));
									renderTreeBuilder.CloseComponent();
								}
								else
								{
									if (StagedPanel && !HoldingBeat && !ReplayHidesWait)
									{
										PlayerStateDto waitingOnSeat2 = WaitingOnSeat;
										if (waitingOnSeat2 != null)
										{
											renderTreeBuilder.OpenElement(975, "div");
											renderTreeBuilder.AddAttribute(976, "class", "prompt-stage prompt-stage--waiting");
											renderTreeBuilder.AddAttribute(977, "role", "status");
											renderTreeBuilder.AddAttribute(978, "aria-live", "polite");
											renderTreeBuilder.OpenElement(979, "div");
											renderTreeBuilder.AddAttribute(980, "class", "prompt-stage__panel " + PromptHue);
											renderTreeBuilder.OpenComponent<BoostReveal>(981);
											renderTreeBuilder.AddComponentParameter(982, "Cards", RuntimeHelpers.TypeCheck(BoostToShow));
											renderTreeBuilder.AddComponentParameter(983, "Compact", RuntimeHelpers.TypeCheck(value: true));
											renderTreeBuilder.CloseComponent();
											renderTreeBuilder.AddMarkupContent(984, "\n                    ");
											renderTreeBuilder.AddContent(985, WaitingBody(waitingOnSeat2));
											renderTreeBuilder.CloseElement();
											renderTreeBuilder.CloseElement();
											goto IL_68d3;
										}
									}
									if (StagedPanel && !HoldingBeat && !ReplayHidesWait)
									{
										renderTreeBuilder.OpenElement(986, "div");
										renderTreeBuilder.AddAttribute(987, "class", "prompt-stage");
										renderTreeBuilder.AddAttribute(988, "role", "dialog");
										renderTreeBuilder.AddAttribute(989, "aria-modal", "true");
										renderTreeBuilder.AddAttribute(990, "aria-label", "The game is asking");
										renderTreeBuilder.OpenElement(991, "div");
										renderTreeBuilder.AddAttribute(992, "class", "prompt-stage__panel " + PromptHue);
										renderTreeBuilder.OpenComponent<BoostReveal>(993);
										renderTreeBuilder.AddComponentParameter(994, "Cards", RuntimeHelpers.TypeCheck(BoostToShow));
										renderTreeBuilder.CloseComponent();
										renderTreeBuilder.AddMarkupContent(995, "\n                    ");
										renderTreeBuilder.OpenComponent<PromptHost>(996);
										renderTreeBuilder.AddComponentParameter(997, "Decision", RuntimeHelpers.TypeCheck(GameState.PendingDecision));
										renderTreeBuilder.AddComponentParameter(998, "NumberKeys", RuntimeHelpers.TypeCheck(Spotlight));
										renderTreeBuilder.AddComponentParameter(999, "Payment", RuntimeHelpers.TypeCheck(ActivePayment));
										renderTreeBuilder.AddComponentParameter(1000, "Acknowledgment", RuntimeHelpers.TypeCheck(GameState.PendingAcknowledgment));
										renderTreeBuilder.AddComponentParameter(1001, "Ledger", RuntimeHelpers.TypeCheck(GameState.VillainLedger));
										renderTreeBuilder.AddComponentParameter(1002, "GameOver", RuntimeHelpers.TypeCheck(GameState.GameOver));
										renderTreeBuilder.AddComponentParameter(1003, "Victory", RuntimeHelpers.TypeCheck(IsVictory));
										renderTreeBuilder.AddComponentParameter(1004, "ResultMessage", RuntimeHelpers.TypeCheck(GameState.ResultMessage));
										renderTreeBuilder.AddComponentParameter(1005, "Hand", RuntimeHelpers.TypeCheck(Me?.Hand ?? new List<CardDto>()));
										renderTreeBuilder.AddComponentParameter(1006, "AttachedPlayables", RuntimeHelpers.TypeCheck(StoredEvents));
										renderTreeBuilder.AddComponentParameter(1007, "Seats", RuntimeHelpers.TypeCheck(Seats));
										renderTreeBuilder.AddComponentParameter(1008, "ResourceAbilities", RuntimeHelpers.TypeCheck(Me?.AvailableResourceAbilities ?? new List<ResourceAbilityDto>()));
										renderTreeBuilder.AddComponentParameter(1009, "DiscardPhase", RuntimeHelpers.TypeCheck(IsDiscardPhase));
										renderTreeBuilder.AddComponentParameter(1010, "HandSizeLimit", RuntimeHelpers.TypeCheck(HandSizeLimit));
										renderTreeBuilder.AddComponentParameter(1011, "OnDiscard", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<List<string>, Task>)ResolveDiscardPhase)));
										renderTreeBuilder.AddComponentParameter(1012, "OnChoice", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnCardChoiceSelected)));
										renderTreeBuilder.AddComponentParameter(1013, "OnDefender", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnDefenderSelected)));
										renderTreeBuilder.AddComponentParameter(1014, "OnInterrupt", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnInterruptSelected)));
										renderTreeBuilder.AddComponentParameter(1015, "OnContinue", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnVillainPhaseContinue)));
										renderTreeBuilder.AddComponentParameter(1016, "OnAcknowledge", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnAcknowledgmentContinue)));
										renderTreeBuilder.AddComponentParameter(1017, "OnMulligan", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnMulligan)));
										renderTreeBuilder.AddComponentParameter(1018, "OnPay", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<List<string>, Task>)PayForCard)));
										renderTreeBuilder.AddComponentParameter(1019, "OnCancelPayment", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)CancelPayment)));
										renderTreeBuilder.AddComponentParameter(1020, "OnLightCard", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)LightCard)));
										renderTreeBuilder.AddComponentParameter(1021, "EngagedWith", new Func<string, string>(EngagedNote));
										renderTreeBuilder.AddComponentParameter(1022, "CanGoBack", RuntimeHelpers.TypeCheck(CanUndo));
										renderTreeBuilder.AddComponentParameter(1023, "BackTitle", RuntimeHelpers.TypeCheck(BackTitle));
										renderTreeBuilder.AddComponentParameter(1024, "OnBack", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Undo)));
										renderTreeBuilder.CloseComponent();
										renderTreeBuilder.AddMarkupContent(1025, "\n\n                    ");
										renderTreeBuilder.OpenElement(1026, "div");
										renderTreeBuilder.AddAttribute(1027, "class", "peek-hold");
										renderTreeBuilder.OpenElement(1028, "button");
										renderTreeBuilder.AddAttribute(1029, "type", "button");
										renderTreeBuilder.AddAttribute(1030, "class", "btn btn--quiet btn--sm " + (_peekLatched ? "is-peeking" : null));
										renderTreeBuilder.AddAttribute(1031, "onpointerdown", EventCallback.Factory.Create((object)this, (Action<PointerEventArgs>)PeekPress));
										renderTreeBuilder.OpenComponent<Glyph>(1032);
										renderTreeBuilder.AddComponentParameter(1033, "Name", "eye");
										renderTreeBuilder.AddComponentParameter(1034, "Size", RuntimeHelpers.TypeCheck(16));
										renderTreeBuilder.CloseComponent();
										renderTreeBuilder.AddMarkupContent(1035, "\n                            ");
										renderTreeBuilder.AddContent(1036, _peekLatched ? "Hide board" : "See board");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.AddMarkupContent(1037, "\n                        ");
										renderTreeBuilder.AddMarkupContent(1038, "<span class=\"t-tiny peek-hold__key\">or hold <kbd class=\"kbd\">Alt</kbd></span>");
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
										renderTreeBuilder.CloseElement();
									}
								}
								goto IL_68d3;
								IL_144e:
								renderTreeBuilder.OpenElement(207, "div");
								renderTreeBuilder.AddAttribute(208, "class", "row1");
								renderTreeBuilder.OpenComponent<VillainStage>(209);
								renderTreeBuilder.AddComponentParameter(210, "Villain", RuntimeHelpers.TypeCheck(StageVillain));
								renderTreeBuilder.AddComponentParameter(211, "Theme", RuntimeHelpers.TypeCheck(_theme));
								renderTreeBuilder.AddComponentParameter(212, "Acting", RuntimeHelpers.TypeCheck(StageVillainActing));
								renderTreeBuilder.AddComponentParameter(213, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
								renderTreeBuilder.AddComponentParameter(214, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)UseAbility)));
								renderTreeBuilder.AddComponentParameter(215, "UsableAttachmentIds", RuntimeHelpers.TypeCheck(ByRequestUsableIds));
								renderTreeBuilder.AddComponentParameter(216, "BoostCards", RuntimeHelpers.TypeCheck(StageVillain.BoostCardCount + GameState.DealtBoostCardsCount));
								renderTreeBuilder.AddComponentParameter(217, "MultipleVillains", RuntimeHelpers.TypeCheck(GameState.AdditionalVillains.Count > 0));
								renderTreeBuilder.AddComponentParameter(218, "EncounterDeck", RuntimeHelpers.TypeCheck(StageEncounterDeck));
								renderTreeBuilder.AddComponentParameter(219, "EncounterDiscard", RuntimeHelpers.TypeCheck(StageEncounterDiscard));
								renderTreeBuilder.AddComponentParameter(220, "DiscardTop", RuntimeHelpers.TypeCheck(StageEncounterDiscardTop));
								renderTreeBuilder.AddComponentParameter(221, "SetAside", RuntimeHelpers.TypeCheck(GameState.SetAsideCount));
								renderTreeBuilder.AddComponentParameter(222, "CanPeekTop", RuntimeHelpers.TypeCheck(GameState.CanPeekEncounterTop));
								renderTreeBuilder.AddComponentParameter(223, "CanBrowseDeck", RuntimeHelpers.TypeCheck(GameState.Competitive == null));
								renderTreeBuilder.AddComponentParameter(224, "OnOpenPile", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)OpenPile)));
								renderTreeBuilder.CloseComponent();
								if (Arena && GameState.AdditionalVillains.Count > 0)
								{
									int num6 = (GameState.AdditionalVillains.Count + 1) / 2;
									renderTreeBuilder.OpenComponent<EnemyRail>(225);
									renderTreeBuilder.AddComponentParameter(226, "Class", "arena-flank arena-flank--l");
									renderTreeBuilder.AddComponentParameter(227, "Villains", RuntimeHelpers.TypeCheck(GameState.AdditionalVillains.Take(num6).ToList()));
									renderTreeBuilder.AddComponentParameter(228, "ActingId", RuntimeHelpers.TypeCheck(ActingEnemyId));
									renderTreeBuilder.AddComponentParameter(229, "Players", RuntimeHelpers.TypeCheck(Seats));
									renderTreeBuilder.AddComponentParameter(230, "MyPlayerId", RuntimeHelpers.TypeCheck(RailViewerId));
									renderTreeBuilder.AddComponentParameter(231, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
									renderTreeBuilder.AddComponentParameter(232, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)UseAbility)));
									renderTreeBuilder.CloseComponent();
									if (GameState.AdditionalVillains.Count > num6)
									{
										renderTreeBuilder.OpenComponent<EnemyRail>(233);
										renderTreeBuilder.AddComponentParameter(234, "Class", "arena-flank arena-flank--r");
										renderTreeBuilder.AddComponentParameter(235, "Villains", RuntimeHelpers.TypeCheck(GameState.AdditionalVillains.Skip(num6).ToList()));
										renderTreeBuilder.AddComponentParameter(236, "ActingId", RuntimeHelpers.TypeCheck(ActingEnemyId));
										renderTreeBuilder.AddComponentParameter(237, "Players", RuntimeHelpers.TypeCheck(Seats));
										renderTreeBuilder.AddComponentParameter(238, "MyPlayerId", RuntimeHelpers.TypeCheck(RailViewerId));
										renderTreeBuilder.AddComponentParameter(239, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
										renderTreeBuilder.AddComponentParameter(240, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)UseAbility)));
										renderTreeBuilder.CloseComponent();
									}
								}
								renderTreeBuilder.AddContent(241, IconLitStyle());
								renderTreeBuilder.AddMarkupContent(242, "\n                ");
								renderTreeBuilder.OpenElement(243, "div");
								renderTreeBuilder.AddAttribute(244, "class", "tracks");
								if (StageMainSchemes.Count == 0)
								{
									renderTreeBuilder.OpenComponent<ThreatTrack>(245);
									renderTreeBuilder.AddComponentParameter(246, "Scheme", RuntimeHelpers.TypeCheck<SchemeStateDto>(null));
									renderTreeBuilder.AddComponentParameter(247, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
									renderTreeBuilder.CloseComponent();
								}
								foreach (SchemeStateDto stageMainScheme in StageMainSchemes)
								{
									renderTreeBuilder.OpenComponent<ThreatTrack>(248);
									renderTreeBuilder.AddComponentParameter(249, "Scheme", RuntimeHelpers.TypeCheck(stageMainScheme));
									renderTreeBuilder.AddComponentParameter(250, "Acceleration", RuntimeHelpers.TypeCheck(StageAcceleration));
									renderTreeBuilder.AddComponentParameter(251, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
									renderTreeBuilder.AddComponentParameter(252, "UsableIds", RuntimeHelpers.TypeCheck(ByRequestUsableIds));
									renderTreeBuilder.AddComponentParameter(253, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)UseAbility)));
									renderTreeBuilder.AddComponentParameter(254, "OnIconHover", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string icon) =>
									{
										_iconLit = icon;
									})));
									renderTreeBuilder.CloseComponent();
								}
								if (Arena)
								{
									List<string> arenaFeed = ArenaFeed;
									if (arenaFeed != null && arenaFeed.Count > 0)
									{
										renderTreeBuilder.OpenElement(255, "button");
										renderTreeBuilder.AddAttribute(256, "type", "button");
										renderTreeBuilder.AddAttribute(257, "class", "arena-feed");
										renderTreeBuilder.AddAttribute(258, "title", "Open the log");
										renderTreeBuilder.AddAttribute(259, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											_railOpen = true;
										}));
										foreach (string item4 in arenaFeed)
										{
											renderTreeBuilder.OpenElement(260, "span");
											renderTreeBuilder.AddAttribute(261, "class", "arena-feed__line");
											renderTreeBuilder.AddContent(262, item4);
											renderTreeBuilder.CloseElement();
										}
										renderTreeBuilder.CloseElement();
									}
								}
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.AddMarkupContent(263, "\n\n                ");
								renderTreeBuilder.OpenComponent<SideSchemes>(264);
								renderTreeBuilder.AddComponentParameter(265, "Schemes", RuntimeHelpers.TypeCheck(StageSideSchemes));
								renderTreeBuilder.AddComponentParameter(266, "Environments", RuntimeHelpers.TypeCheck(GameState.Environments));
								renderTreeBuilder.AddComponentParameter(267, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
								renderTreeBuilder.AddComponentParameter(268, "UsableIds", RuntimeHelpers.TypeCheck(ByRequestUsableIds));
								renderTreeBuilder.AddComponentParameter(269, "EncounterDeck", RuntimeHelpers.TypeCheck(GameState.EncounterDeckCount));
								renderTreeBuilder.AddComponentParameter(270, "EncounterDiscard", RuntimeHelpers.TypeCheck(GameState.EncounterDiscardCount));
								renderTreeBuilder.AddComponentParameter(271, "DiscardTop", RuntimeHelpers.TypeCheck(GameState.EncounterDiscard?.FirstOrDefault()));
								renderTreeBuilder.AddComponentParameter(272, "SetAside", RuntimeHelpers.TypeCheck(GameState.SetAsideCount));
								renderTreeBuilder.AddComponentParameter(273, "Victory", RuntimeHelpers.TypeCheck(GameState.VictoryDisplayCount));
								renderTreeBuilder.AddComponentParameter(274, "Removed", RuntimeHelpers.TypeCheck(GameState.RemovedFromGameCount));
								renderTreeBuilder.AddComponentParameter(275, "StoneDeck", RuntimeHelpers.TypeCheck(GameState.InfinityStoneDeckCount));
								renderTreeBuilder.AddComponentParameter(276, "StoneDiscard", RuntimeHelpers.TypeCheck(GameState.InfinityStoneDiscardCount));
								renderTreeBuilder.AddComponentParameter(277, "CanPeekTop", RuntimeHelpers.TypeCheck(GameState.CanPeekEncounterTop));
								renderTreeBuilder.AddComponentParameter(278, "CanBrowseDeck", RuntimeHelpers.TypeCheck(GameState.Competitive == null));
								renderTreeBuilder.AddComponentParameter(279, "TopCard", RuntimeHelpers.TypeCheck(GameState.TopEncounterCard));
								renderTreeBuilder.AddComponentParameter(280, "CollectionCount", RuntimeHelpers.TypeCheck(GameState.CollectionCount));
								renderTreeBuilder.AddComponentParameter(281, "CollectionLimit", RuntimeHelpers.TypeCheck(5 * Math.Max(1, GameState.PlayerCount)));
								renderTreeBuilder.AddComponentParameter(282, "HoldingCells", RuntimeHelpers.TypeCheck(GameState.HoldingCellDeckCount));
								renderTreeBuilder.AddComponentParameter(283, "PortalDeck", RuntimeHelpers.TypeCheck(GameState.PortalDeckCount));
								renderTreeBuilder.AddComponentParameter(284, "Evidence", RuntimeHelpers.TypeCheck(GameState.Evidence));
								renderTreeBuilder.AddComponentParameter(285, "Mission", RuntimeHelpers.TypeCheck(GameState.Mission));
								renderTreeBuilder.AddComponentParameter(286, "OnOpenPile", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)OpenPile)));
								renderTreeBuilder.AddComponentParameter(287, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)UseAbility)));
								renderTreeBuilder.CloseComponent();
								if (Arena)
								{
									renderTreeBuilder.OpenComponent<EnemyRail>(288);
									renderTreeBuilder.AddComponentParameter(289, "Class", "arena-minions");
									renderTreeBuilder.AddComponentParameter(290, "Minions", RuntimeHelpers.TypeCheck(VisibleMinions));
									renderTreeBuilder.AddComponentParameter(291, "ActingId", RuntimeHelpers.TypeCheck(ActingEnemyId));
									renderTreeBuilder.AddComponentParameter(292, "Players", RuntimeHelpers.TypeCheck(Seats));
									renderTreeBuilder.AddComponentParameter(293, "MyPlayerId", RuntimeHelpers.TypeCheck(RailViewerId));
									renderTreeBuilder.AddComponentParameter(294, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
									renderTreeBuilder.AddComponentParameter(295, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)UseAbility)));
									renderTreeBuilder.CloseComponent();
								}
								if (Arena)
								{
									renderTreeBuilder.OpenComponent<CityMap>(296);
									renderTreeBuilder.AddComponentParameter(297, "Map", RuntimeHelpers.TypeCheck(GameState.CityMap));
									renderTreeBuilder.AddComponentParameter(298, "Players", RuntimeHelpers.TypeCheck(Seats));
									renderTreeBuilder.AddComponentParameter(299, "MyPlayerNumber", RuntimeHelpers.TypeCheck(CityMapSeat));
									renderTreeBuilder.AddComponentParameter(300, "ActingPlayerNumber", RuntimeHelpers.TypeCheck(GameState.CurrentPlayerNumber));
									renderTreeBuilder.AddComponentParameter(301, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
									renderTreeBuilder.AddComponentParameter(302, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)UseAbility)));
									renderTreeBuilder.CloseComponent();
									renderTreeBuilder.OpenComponent<GalactusStrip>(303);
									renderTreeBuilder.AddComponentParameter(304, "Map", RuntimeHelpers.TypeCheck(GameState.GalactusMap));
									renderTreeBuilder.AddComponentParameter(305, "Players", RuntimeHelpers.TypeCheck(Seats));
									renderTreeBuilder.AddComponentParameter(306, "MyPlayerNumber", RuntimeHelpers.TypeCheck(CityMapSeat));
									renderTreeBuilder.AddComponentParameter(307, "ActingPlayerNumber", RuntimeHelpers.TypeCheck(GameState.CurrentPlayerNumber));
									renderTreeBuilder.AddComponentParameter(308, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
									renderTreeBuilder.AddComponentParameter(309, "CanAct", RuntimeHelpers.TypeCheck(CanUseBoots));
									renderTreeBuilder.AddComponentParameter(310, "OnUseBoots", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<(string, int), Task>)UseBoots)));
									renderTreeBuilder.CloseComponent();
								}
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.AddMarkupContent(311, "\n\n            ");
								renderTreeBuilder.OpenComponent<EnemyRail>(312);
								renderTreeBuilder.AddComponentParameter(313, "Minions", RuntimeHelpers.TypeCheck(VisibleMinions));
								renderTreeBuilder.AddComponentParameter(314, "ActingId", RuntimeHelpers.TypeCheck(ActingEnemyId));
								renderTreeBuilder.AddComponentParameter(315, "Villains", RuntimeHelpers.TypeCheck(GameState.AdditionalVillains));
								renderTreeBuilder.AddComponentParameter(316, "Players", RuntimeHelpers.TypeCheck(Seats));
								renderTreeBuilder.AddComponentParameter(317, "MyPlayerId", RuntimeHelpers.TypeCheck(RailViewerId));
								renderTreeBuilder.AddComponentParameter(318, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
								renderTreeBuilder.AddComponentParameter(319, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)UseAbility)));
								renderTreeBuilder.AddAttribute(320, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
								{
									if (!Arena)
									{
										renderTreeBuilder3.OpenComponent<CityMap>(321);
										renderTreeBuilder3.AddComponentParameter(322, "Map", RuntimeHelpers.TypeCheck(GameState.CityMap));
										renderTreeBuilder3.AddComponentParameter(323, "Players", RuntimeHelpers.TypeCheck(Seats));
										renderTreeBuilder3.AddComponentParameter(324, "MyPlayerNumber", RuntimeHelpers.TypeCheck(CityMapSeat));
										renderTreeBuilder3.AddComponentParameter(325, "ActingPlayerNumber", RuntimeHelpers.TypeCheck(GameState.CurrentPlayerNumber));
										renderTreeBuilder3.AddComponentParameter(326, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
										renderTreeBuilder3.AddComponentParameter(327, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)UseAbility)));
										renderTreeBuilder3.CloseComponent();
										renderTreeBuilder3.AddMarkupContent(328, "\n                    ");
										renderTreeBuilder3.OpenComponent<GalactusStrip>(329);
										renderTreeBuilder3.AddComponentParameter(330, "Map", RuntimeHelpers.TypeCheck(GameState.GalactusMap));
										renderTreeBuilder3.AddComponentParameter(331, "Players", RuntimeHelpers.TypeCheck(Seats));
										renderTreeBuilder3.AddComponentParameter(332, "MyPlayerNumber", RuntimeHelpers.TypeCheck(CityMapSeat));
										renderTreeBuilder3.AddComponentParameter(333, "ActingPlayerNumber", RuntimeHelpers.TypeCheck(GameState.CurrentPlayerNumber));
										renderTreeBuilder3.AddComponentParameter(334, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
										renderTreeBuilder3.AddComponentParameter(335, "CanAct", RuntimeHelpers.TypeCheck(CanUseBoots));
										renderTreeBuilder3.AddComponentParameter(336, "OnUseBoots", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<(string, int), Task>)UseBoots)));
										renderTreeBuilder3.CloseComponent();
									}
									if (Viewing != null)
									{
										renderTreeBuilder3.OpenElement(337, "div");
										renderTreeBuilder3.AddAttribute(338, "class", "identity-wrap identity-wrap--desk");
										renderTreeBuilder3.OpenComponent<IdentityBlock>(339);
										renderTreeBuilder3.AddComponentParameter(340, "Player", RuntimeHelpers.TypeCheck(Viewing));
										renderTreeBuilder3.AddComponentParameter(341, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
										renderTreeBuilder3.AddComponentParameter(342, "Actionable", RuntimeHelpers.TypeCheck(CanActOnViewedBoard && Powers.Any()));
										renderTreeBuilder3.CloseComponent();
										if (CanActOnViewedBoard && Powers.Any())
										{
											renderTreeBuilder3.OpenElement(343, "div");
											renderTreeBuilder3.AddAttribute(344, "class", "powers");
											foreach (Power p2 in Powers)
											{
												renderTreeBuilder3.OpenElement(345, "button");
												renderTreeBuilder3.AddAttribute(346, "type", "button");
												renderTreeBuilder3.AddAttribute(347, "class", "powers__btn " + (IsArmed(p2) ? "is-armed" : ""));
												renderTreeBuilder3.AddAttribute(348, "title", p2.Hint);
												renderTreeBuilder3.AddAttribute(349, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => RunPower(p2)));
												renderTreeBuilder3.OpenComponent<Glyph>(350);
												renderTreeBuilder3.AddComponentParameter(351, "Name", RuntimeHelpers.TypeCheck(p2.Icon));
												renderTreeBuilder3.AddComponentParameter(352, "Size", RuntimeHelpers.TypeCheck(14));
												renderTreeBuilder3.CloseComponent();
												renderTreeBuilder3.AddMarkupContent(353, "\n                                        ");
												renderTreeBuilder3.AddContent(354, p2.Label);
												renderTreeBuilder3.CloseElement();
											}
											renderTreeBuilder3.CloseElement();
										}
										renderTreeBuilder3.CloseElement();
									}
								}));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.AddMarkupContent(355, "\n\n            ");
								renderTreeBuilder.OpenComponent<SeatBar>(356);
								renderTreeBuilder.AddComponentParameter(357, "Players", RuntimeHelpers.TypeCheck(Seats));
								renderTreeBuilder.AddComponentParameter(358, "Online", RuntimeHelpers.TypeCheck(Online));
								renderTreeBuilder.AddComponentParameter(359, "WaitForAbsent", RuntimeHelpers.TypeCheck(GameState?.WaitForAbsentPlayers ?? false));
								renderTreeBuilder.AddComponentParameter(360, "MyPlayerId", RuntimeHelpers.TypeCheck(IsSpectator ? null : MyPlayerId));
								renderTreeBuilder.AddComponentParameter(361, "ViewingId", RuntimeHelpers.TypeCheck(Viewing?.PlayerId));
								renderTreeBuilder.AddComponentParameter(362, "OnView", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)ViewSeat)));
								renderTreeBuilder.AddComponentParameter(363, "Areas", RuntimeHelpers.TypeCheck(GameState.GameAreas));
								renderTreeBuilder.AddComponentParameter(364, "ShowAreaChips", RuntimeHelpers.TypeCheck(GameState?.GalactusMap == null));
								renderTreeBuilder.AddComponentParameter(365, "FirstPlayerNumber", RuntimeHelpers.TypeCheck(GameState?.FirstPlayerNumber ?? 1));
								renderTreeBuilder.AddComponentParameter(366, "PlayerPhase", RuntimeHelpers.TypeCheck(!IsVillainPhase(GameState?.CurrentPhase)));
								renderTreeBuilder.AddComponentParameter(367, "CanActByRequest", RuntimeHelpers.TypeCheck(ByRequestSeats));
								renderTreeBuilder.AddComponentParameter(368, "AttackedSeat", RuntimeHelpers.TypeCheck(AttackedSeat));
								renderTreeBuilder.AddComponentParameter(369, "AskedSeat", RuntimeHelpers.TypeCheck(AskedSeat));
								renderTreeBuilder.CloseComponent();
								object value2;
								if (Viewing != null)
								{
									renderTreeBuilder.OpenComponent<PermanentZones>(370);
									renderTreeBuilder.AddComponentParameter(371, "Player", RuntimeHelpers.TypeCheck(Viewing));
									renderTreeBuilder.AddComponentParameter(372, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
									HandPick activeHandPick2 = ActiveHandPick;
									if (activeHandPick2 != null)
									{
										List<SpendableSource> pool = activeHandPick2.Pool;
										if (pool != null && pool.Count > 0)
										{
											value2 = new Func<CardDto, SpendableSource>(PoolEntryFor);
											goto IL_2581;
										}
									}
									value2 = null;
									goto IL_2581;
								}
								goto IL_2ccc;
								IL_69df:
								renderTreeBuilder.OpenComponent<PileSheet>(1047);
								renderTreeBuilder.AddComponentParameter(1048, "Title", RuntimeHelpers.TypeCheck(_pileTitle));
								renderTreeBuilder.AddComponentParameter(1049, "Groups", RuntimeHelpers.TypeCheck(_pile));
								renderTreeBuilder.AddComponentParameter(1050, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
								{
									_pile = new List<PileSheet.Group>();
								})));
								renderTreeBuilder.AddComponentParameter(1051, "Actions", RuntimeHelpers.TypeCheck(PileActions));
								renderTreeBuilder.AddComponentParameter(1052, "OnUse", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<AvailableActionDto, Task>)UseAbilityAction)));
								renderTreeBuilder.CloseComponent();
								CardDto actsCard = _allyActs;
								if (actsCard != null)
								{
									renderTreeBuilder.OpenElement(1053, "div");
									renderTreeBuilder.AddAttribute(1054, "class", "zone__sheet");
									renderTreeBuilder.OpenComponent<Sheet>(1055);
									renderTreeBuilder.AddComponentParameter(1056, "Open", RuntimeHelpers.TypeCheck(value: true));
									renderTreeBuilder.AddComponentParameter(1057, "Title", RuntimeHelpers.TypeCheck(actsCard.Name));
									renderTreeBuilder.AddComponentParameter(1058, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)CloseAllyActs)));
									renderTreeBuilder.AddAttribute(1059, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
									{
										if (!string.IsNullOrEmpty(actsCard.ImageUrl))
										{
											renderTreeBuilder3.OpenElement(1060, "div");
											renderTreeBuilder3.AddAttribute(1061, "class", "zone__sheet-card");
											renderTreeBuilder3.OpenElement(1062, "img");
											renderTreeBuilder3.AddAttribute(1063, "class", "zone__sheet-img " + (CardShape.IsWide(actsCard.Type) ? "zone__sheet-img--wide" : ""));
											renderTreeBuilder3.AddAttribute(1064, "src", actsCard.ImageUrl);
											renderTreeBuilder3.AddAttribute(1065, "alt", actsCard.Name);
											renderTreeBuilder3.CloseElement();
											renderTreeBuilder3.CloseElement();
										}
										int? maxHealth;
										if (!actsCard.Thwart.HasValue && !actsCard.Attack.HasValue)
										{
											maxHealth = actsCard.MaxHealth;
											if (!maxHealth.HasValue || maxHealth.GetValueOrDefault() <= 0)
											{
												goto IL_0271;
											}
										}
										renderTreeBuilder3.OpenElement(1066, "div");
										renderTreeBuilder3.AddAttribute(1067, "class", "zone__sheet-stats t-small");
										maxHealth = actsCard.Thwart;
										if (maxHealth.HasValue)
										{
											int valueOrDefault2 = maxHealth.GetValueOrDefault();
											renderTreeBuilder3.OpenElement(1068, "span");
											renderTreeBuilder3.AddMarkupContent(1069, "<b class=\"cmenu__stat cmenu__stat--thw\">THW</b> ");
											renderTreeBuilder3.AddContent(1070, valueOrDefault2);
											renderTreeBuilder3.CloseElement();
										}
										maxHealth = actsCard.Attack;
										if (maxHealth.HasValue)
										{
											int valueOrDefault3 = maxHealth.GetValueOrDefault();
											renderTreeBuilder3.OpenElement(1071, "span");
											renderTreeBuilder3.AddMarkupContent(1072, "<b class=\"cmenu__stat cmenu__stat--atk\">ATK</b> ");
											renderTreeBuilder3.AddContent(1073, valueOrDefault3);
											renderTreeBuilder3.CloseElement();
										}
										maxHealth = actsCard.MaxHealth;
										if (maxHealth.HasValue && maxHealth.GetValueOrDefault() > 0)
										{
											renderTreeBuilder3.OpenElement(1074, "span");
											renderTreeBuilder3.AddMarkupContent(1075, "<b class=\"cmenu__stat cmenu__stat--hp\">HP</b> ");
											renderTreeBuilder3.AddContent(1076, actsCard.Health);
											renderTreeBuilder3.AddContent(1077, "/");
											renderTreeBuilder3.AddContent(1078, actsCard.MaxHealth);
											renderTreeBuilder3.CloseElement();
										}
										renderTreeBuilder3.CloseElement();
										goto IL_0271;
										IL_0271:
										renderTreeBuilder3.OpenElement(1079, "div");
										renderTreeBuilder3.AddAttribute(1080, "class", "zone__sheet-grid");
										foreach (AvailableActionDto a in Activations[actsCard.UniqueId.ToString()])
										{
											renderTreeBuilder3.OpenElement(1081, "button");
											renderTreeBuilder3.AddAttribute(1082, "type", "button");
											renderTreeBuilder3.AddAttribute(1083, "class", "zone__sheet-act");
											renderTreeBuilder3.AddAttribute(1084, "aria-label", PermanentZones.ActLabel(a, actsCard));
											renderTreeBuilder3.AddAttribute(1085, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
											{
												CloseAllyActs();
												await StartCardAction(a);
											}));
											renderTreeBuilder3.OpenComponent<Glyph>(1086);
											renderTreeBuilder3.AddComponentParameter(1087, "Name", RuntimeHelpers.TypeCheck((a.ActionType == "AllyAttack") ? "atk" : "thw"));
											renderTreeBuilder3.AddComponentParameter(1088, "Size", RuntimeHelpers.TypeCheck(14));
											renderTreeBuilder3.CloseComponent();
											renderTreeBuilder3.AddMarkupContent(1089, "\n                            ");
											renderTreeBuilder3.OpenElement(1090, "span");
											renderTreeBuilder3.AddContent(1091, (a.ActionType == "AllyAttack") ? $"Attack for {actsCard.Attack.GetValueOrDefault()}" : $"Thwart for {actsCard.Thwart.GetValueOrDefault()}");
											renderTreeBuilder3.CloseElement();
											renderTreeBuilder3.CloseElement();
										}
										List<AvailableActionDto> list2 = Abilities[actsCard.UniqueId.ToString()].ToList();
										if (list2 != null && list2.Count > 1)
										{
											foreach (AvailableActionDto a2 in list2)
											{
												renderTreeBuilder3.OpenElement(1092, "button");
												renderTreeBuilder3.AddAttribute(1093, "type", "button");
												renderTreeBuilder3.AddAttribute(1094, "class", "zone__sheet-act zone__sheet-act--wide");
												renderTreeBuilder3.AddAttribute(1095, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
												{
													CloseAllyActs();
													await UseAbilityAction(a2);
												}));
												renderTreeBuilder3.OpenComponent<Glyph>(1096);
												renderTreeBuilder3.AddComponentParameter(1097, "Name", "ability");
												renderTreeBuilder3.AddComponentParameter(1098, "Size", RuntimeHelpers.TypeCheck(14));
												renderTreeBuilder3.CloseComponent();
												renderTreeBuilder3.AddMarkupContent(1099, "\n                                ");
												renderTreeBuilder3.OpenElement(1100, "span");
												renderTreeBuilder3.AddContent(1101, PermanentZones.AbilityLabel(a2, actsCard));
												renderTreeBuilder3.CloseElement();
												renderTreeBuilder3.CloseElement();
											}
										}
										else if (actsCard.CanUseAbility)
										{
											renderTreeBuilder3.OpenElement(1102, "button");
											renderTreeBuilder3.AddAttribute(1103, "type", "button");
											renderTreeBuilder3.AddAttribute(1104, "class", "zone__sheet-act zone__sheet-act--wide");
											renderTreeBuilder3.AddAttribute(1105, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
											{
												CloseAllyActs();
												await UseAbility(actsCard);
											}));
											renderTreeBuilder3.OpenComponent<Glyph>(1106);
											renderTreeBuilder3.AddComponentParameter(1107, "Name", "ability");
											renderTreeBuilder3.AddComponentParameter(1108, "Size", RuntimeHelpers.TypeCheck(14));
											renderTreeBuilder3.CloseComponent();
											renderTreeBuilder3.AddMarkupContent(1109, "\n                            ");
											renderTreeBuilder3.OpenElement(1110, "span");
											renderTreeBuilder3.AddContent(1111, "Use ");
											renderTreeBuilder3.AddContent(1112, actsCard.Name);
											renderTreeBuilder3.AddContent(1113, "'s ability");
											renderTreeBuilder3.CloseElement();
											renderTreeBuilder3.CloseElement();
										}
										if (SheetCanFlip(actsCard))
										{
											renderTreeBuilder3.OpenElement(1114, "button");
											renderTreeBuilder3.AddAttribute(1115, "type", "button");
											renderTreeBuilder3.AddAttribute(1116, "class", "zone__sheet-act zone__sheet-act--wide zone__sheet-act--quiet");
											renderTreeBuilder3.AddAttribute(1117, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
											{
												SheetOtherSide(actsCard);
											}));
											renderTreeBuilder3.AddMarkupContent(1118, "<span>Show other side</span>");
											renderTreeBuilder3.CloseElement();
										}
										renderTreeBuilder3.CloseElement();
									}));
									renderTreeBuilder.CloseComponent();
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.OpenComponent<GameSettings>(1119);
								renderTreeBuilder.AddComponentParameter(1120, "Open", RuntimeHelpers.TypeCheck(_settings));
								renderTreeBuilder.AddComponentParameter(1121, "GameId", RuntimeHelpers.TypeCheck(GameId));
								renderTreeBuilder.AddComponentParameter(1122, "SignedIn", RuntimeHelpers.TypeCheck(_signedIn));
								renderTreeBuilder.AddComponentParameter(1123, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
								{
									_settings = false;
								})));
								renderTreeBuilder.AddComponentParameter(1124, "BoardTheme", RuntimeHelpers.TypeCheck(_boardTheme));
								renderTreeBuilder.AddComponentParameter(1125, "BoardThemeChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string t) =>
								{
									_boardTheme = t;
								})));
								renderTreeBuilder.AddComponentParameter(1126, "IsAdmin", RuntimeHelpers.TypeCheck(_isAdmin));
								renderTreeBuilder.AddComponentParameter(1127, "OnSimulateTurn", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnSimulateTurn)));
								renderTreeBuilder.AddComponentParameter(1128, "IsSimulating", RuntimeHelpers.TypeCheck(IsSimulating));
								renderTreeBuilder.AddComponentParameter(1129, "IsTableHost", RuntimeHelpers.TypeCheck(Online && !IsSpectator && !string.IsNullOrEmpty(MyPlayerId) && string.Equals(GameState?.HostPlayerId, MyPlayerId, StringComparison.OrdinalIgnoreCase)));
								renderTreeBuilder.AddComponentParameter(1130, "WaitForAbsent", RuntimeHelpers.TypeCheck(GameState?.WaitForAbsentPlayers ?? false));
								renderTreeBuilder.AddComponentParameter(1131, "ShowFollowActive", RuntimeHelpers.TypeCheck(Online && !IsSpectator));
								renderTreeBuilder.AddComponentParameter(1132, "FollowActiveChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<bool>)FollowActiveChanged)));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.AddMarkupContent(1133, "\n    ");
								renderTreeBuilder.OpenComponent<Sheet>(1134);
								renderTreeBuilder.AddComponentParameter(1135, "Open", RuntimeHelpers.TypeCheck(_leaveConfirm));
								renderTreeBuilder.AddComponentParameter(1136, "Title", "Leave this game?");
								renderTreeBuilder.AddComponentParameter(1137, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)CloseLeaveConfirm)));
								renderTreeBuilder.AddAttribute(1138, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
								{
									renderTreeBuilder3.OpenElement(1139, "p");
									renderTreeBuilder3.AddAttribute(1140, "class", "t-prose t-ink-2");
									renderTreeBuilder3.AddContent(1141, IsSpectator ? "You will stop watching. You can come back from the Play page while the game is on." : ((GameState?.TutorialId != null) ? "The tutorial does not wait on the Play page. This page's link brings you back to it while it is running, or start it again from Learn to play." : (_signedIn ? "The game stays where it is. You can pick it up again from the Play page." : "The game stays where it is, but you're not signed in, so only this page's link brings you back to it. Bookmark it, or sign in so unfinished games wait for you on the Play page.")));
									renderTreeBuilder3.CloseElement();
									if (CanConcedeFromLeave)
									{
										renderTreeBuilder3.OpenElement(1142, "p");
										renderTreeBuilder3.AddAttribute(1143, "class", "t-small t-ink-2");
										renderTreeBuilder3.AddContent(1144, _leaveConcedeArmed ? "Press Concede again to end the game now. It counts as a defeat." : "Or concede if the loss is certain. It counts as a defeat.");
										renderTreeBuilder3.CloseElement();
									}
									renderTreeBuilder3.OpenElement(1145, "div");
									renderTreeBuilder3.AddAttribute(1146, "class", "leave__actions");
									if (CanConcedeFromLeave)
									{
										renderTreeBuilder3.OpenComponent<Button>(1147);
										renderTreeBuilder3.AddComponentParameter(1148, "Weight", RuntimeHelpers.TypeCheck(_leaveConcedeArmed ? "danger" : "quiet"));
										renderTreeBuilder3.AddComponentParameter(1149, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ConcedeFromLeave)));
										renderTreeBuilder3.AddAttribute(1150, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder4) =>
										{
											renderTreeBuilder4.AddContent(1151, _leaveConcedeArmed ? "Concede? Press again" : "Concede");
										}));
										renderTreeBuilder3.CloseComponent();
									}
									renderTreeBuilder3.OpenComponent<Button>(1152);
									renderTreeBuilder3.AddComponentParameter(1153, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)CloseLeaveConfirm)));
									renderTreeBuilder3.AddAttribute(1154, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder4) =>
									{
										renderTreeBuilder4.AddContent(1155, "Stay");
									}));
									renderTreeBuilder3.CloseComponent();
									renderTreeBuilder3.AddMarkupContent(1156, "\n            ");
									renderTreeBuilder3.OpenComponent<Button>(1157);
									renderTreeBuilder3.AddComponentParameter(1158, "Weight", "primary");
									renderTreeBuilder3.AddComponentParameter(1159, "Icon", "home");
									renderTreeBuilder3.AddComponentParameter(1160, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)LeaveToHome)));
									renderTreeBuilder3.AddAttribute(1161, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder4) =>
									{
										renderTreeBuilder4.AddContent(1162, "Go to Play");
									}));
									renderTreeBuilder3.CloseComponent();
									renderTreeBuilder3.CloseElement();
								}));
								renderTreeBuilder.CloseComponent();
								if (_isAdmin)
								{
									renderTreeBuilder.OpenComponent<DebugSheet>(1163);
									renderTreeBuilder.AddComponentParameter(1164, "Open", RuntimeHelpers.TypeCheck(_debug));
									renderTreeBuilder.AddComponentParameter(1165, "GameState", RuntimeHelpers.TypeCheck(GameState));
									renderTreeBuilder.AddComponentParameter(1166, "Me", RuntimeHelpers.TypeCheck(Me));
									renderTreeBuilder.AddComponentParameter(1167, "OnCommand", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<DebugSheet.Cmd, Task>)RunDebug)));
									renderTreeBuilder.AddComponentParameter(1168, "OnReset", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ResetGame)));
									renderTreeBuilder.AddComponentParameter(1169, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
									{
										_debug = false;
									})));
									renderTreeBuilder.CloseComponent();
								}
								renderTreeBuilder.OpenComponent<FeedbackSheet>(1170);
								renderTreeBuilder.AddComponentParameter(1171, "Open", RuntimeHelpers.TypeCheck(_feedback));
								renderTreeBuilder.AddComponentParameter(1172, "GameId", RuntimeHelpers.TypeCheck(GameId));
								renderTreeBuilder.AddComponentParameter(1173, "GameState", RuntimeHelpers.TypeCheck(GameState));
								renderTreeBuilder.AddComponentParameter(1174, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
								{
									_feedback = false;
								})));
								renderTreeBuilder.CloseComponent();
								if (!Online && !IsSpectator)
								{
									GameStateSnapshot gameState2 = GameState;
									if (gameState2 != null && gameState2.Competitive == null)
									{
										renderTreeBuilder.OpenComponent<OpenTableNotice>(1175);
										renderTreeBuilder.AddComponentParameter(1176, "Placement", "board");
										renderTreeBuilder.AddComponentParameter(1177, "Quiet", RuntimeHelpers.TypeCheck(TableNoticeQuiet));
										renderTreeBuilder.CloseComponent();
									}
								}
								GameStateSnapshot? gameState3 = GameState;
								if (gameState3 != null && gameState3.GameOver && Me != null && _overPeeking)
								{
									renderTreeBuilder.OpenElement(1178, "div");
									renderTreeBuilder.AddAttribute(1179, "class", "over-return");
									renderTreeBuilder.OpenComponent<Button>(1180);
									renderTreeBuilder.AddComponentParameter(1181, "Weight", "primary");
									renderTreeBuilder.AddComponentParameter(1182, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
									{
										_overPeeking = false;
									})));
									renderTreeBuilder.AddAttribute(1183, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
									{
										renderTreeBuilder3.AddContent(1184, "Back to the result");
									}));
									renderTreeBuilder.CloseComponent();
									renderTreeBuilder.CloseElement();
								}
								GameStateSnapshot? gameState4 = GameState;
								if (gameState4 != null && gameState4.GameOver && Me != null && !_overPeeking && GameState.Competitive != null)
								{
									renderTreeBuilder.OpenComponent<CivilWarResult>(1185);
									renderTreeBuilder.AddComponentParameter(1186, "State", RuntimeHelpers.TypeCheck(GameState.Competitive));
									renderTreeBuilder.AddComponentParameter(1187, "Seats", RuntimeHelpers.TypeCheck(Seats));
									renderTreeBuilder.AddComponentParameter(1188, "MySide", RuntimeHelpers.TypeCheck(Me.Side));
									renderTreeBuilder.AddComponentParameter(1189, "Turns", RuntimeHelpers.TypeCheck(GameState.TurnNumber));
									renderTreeBuilder.AddComponentParameter(1190, "OnPeekBoard", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
									{
										_overPeeking = true;
									})));
									renderTreeBuilder.CloseComponent();
								}
								else
								{
									GameStateSnapshot? gameState5 = GameState;
									if (gameState5 != null && gameState5.GameOver && Me != null && !_overPeeking)
									{
										renderTreeBuilder.OpenComponent<PostGameRouter>(1191);
										renderTreeBuilder.AddComponentParameter(1192, "GameSessionId", RuntimeHelpers.TypeCheck(GameId));
										renderTreeBuilder.AddComponentParameter(1193, "ResultMessage", RuntimeHelpers.TypeCheck(GameState.ResultMessage));
										renderTreeBuilder.AddComponentParameter(1194, "RecentLog", RuntimeHelpers.TypeCheck(GameState.RecentLog));
										renderTreeBuilder.AddComponentParameter(1195, "Ledger", RuntimeHelpers.TypeCheck(GameState.VillainLedger));
										renderTreeBuilder.AddComponentParameter(1196, "OnPeekBoard", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
										{
											_overPeeking = true;
										})));
										renderTreeBuilder.AddComponentParameter(1197, "IsVictory", RuntimeHelpers.TypeCheck(IsVictory));
										renderTreeBuilder.AddComponentParameter(1198, "HeroName", RuntimeHelpers.TypeCheck((Seats.Count > 1) ? string.Join(" & ", Seats.Select((PlayerStateDto s) => s.HeroName)) : (Me.HeroName ?? "Hero")));
										renderTreeBuilder.AddComponentParameter(1199, "VillainName", RuntimeHelpers.TypeCheck(GameState.Villain?.Name ?? "Villain"));
										renderTreeBuilder.AddComponentParameter(1200, "Difficulty", "");
										renderTreeBuilder.AddComponentParameter(1201, "Turns", RuntimeHelpers.TypeCheck(GameState.TurnNumber));
										renderTreeBuilder.AddComponentParameter(1202, "HeroHealthRemaining", RuntimeHelpers.TypeCheck(Me.Health));
										renderTreeBuilder.AddComponentParameter(1203, "MaxHeroHealth", RuntimeHelpers.TypeCheck(Me.MaxHealth));
										renderTreeBuilder.AddComponentParameter(1204, "VillainHealthPercent", RuntimeHelpers.TypeCheck(VillainHpPct));
										renderTreeBuilder.AddComponentParameter(1205, "HasDetailedStats", RuntimeHelpers.TypeCheck(GameState.GameStats != null));
										renderTreeBuilder.AddComponentParameter(1206, "Stats", RuntimeHelpers.TypeCheck(GameState.GameStats));
										renderTreeBuilder.AddComponentParameter(1207, "AltArt", RuntimeHelpers.TypeCheck(GameState.AltArt));
										renderTreeBuilder.AddComponentParameter(1208, "Nameplates", RuntimeHelpers.TypeCheck(GameState.Nameplates));
										renderTreeBuilder.AddComponentParameter(1209, "OnViewDetailedStats", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
										{
										})));
										renderTreeBuilder.CloseComponent();
									}
								}
								if (ShowTurnBanner)
								{
									renderTreeBuilder.OpenElement(1210, "div");
									renderTreeBuilder.AddAttribute(1211, "class", "turn-banner");
									renderTreeBuilder.AddAttribute(1212, "role", "status");
									renderTreeBuilder.OpenElement(1213, "button");
									renderTreeBuilder.AddAttribute(1214, "type", "button");
									renderTreeBuilder.AddAttribute(1215, "class", "turn-banner__btn m-cut-in");
									renderTreeBuilder.AddAttribute(1216, "title", "Close");
									renderTreeBuilder.AddAttribute(1217, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)DismissTurnBanner));
									renderTreeBuilder.AddMarkupContent(1218, "<span class=\"turn-banner__title\">Your turn</span>\n                ");
									renderTreeBuilder.OpenElement(1219, "span");
									renderTreeBuilder.AddAttribute(1220, "class", "turn-banner__hero t-tiny");
									renderTreeBuilder.AddContent(1221, Me?.HeroName);
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.OpenComponent<CardMenu>(1222);
								renderTreeBuilder.AddComponentParameter(1223, "Host", RuntimeHelpers.TypeCheck(_cardMenu));
								renderTreeBuilder.AddComponentParameter(1224, "Peek", RuntimeHelpers.TypeCheck(_peek));
								renderTreeBuilder.AddComponentParameter(1225, "NumberKeys", RuntimeHelpers.TypeCheck(Spotlight));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.AddMarkupContent(1226, "\n    ");
								renderTreeBuilder.OpenComponent<Peek>(1227);
								renderTreeBuilder.AddComponentParameter(1228, "State", RuntimeHelpers.TypeCheck(_peek));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.CloseElement();
								return;
								IL_2581:
								renderTreeBuilder.AddComponentParameter(373, "PaySource", value2);
								renderTreeBuilder.AddComponentParameter(374, "OnPaySource", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (SpendableSource s) => ActiveHandPick?.TogglePool.InvokeAsync(s) ?? Task.CompletedTask)));
								renderTreeBuilder.AddComponentParameter(375, "Activations", RuntimeHelpers.TypeCheck(CanActOnViewedBoard ? Activations : null));
								renderTreeBuilder.AddComponentParameter(376, "Abilities", RuntimeHelpers.TypeCheck(CanActOnViewedBoard ? Abilities : CrossSeatAbilities));
								renderTreeBuilder.AddComponentParameter(377, "CanAct", RuntimeHelpers.TypeCheck(CanActOnViewedBoard));
								renderTreeBuilder.AddComponentParameter(378, "OnActivate", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<AvailableActionDto, Task>)StartCardAction)));
								renderTreeBuilder.AddComponentParameter(379, "Strips", RuntimeHelpers.TypeCheck(Spotlight));
								renderTreeBuilder.AddComponentParameter(380, "OnOpenActions", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (CardDto c) =>
								{
									_allyActs = c;
								})));
								renderTreeBuilder.AddComponentParameter(381, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)UseAbility)));
								renderTreeBuilder.AddComponentParameter(382, "OnUseAbilityAction", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<AvailableActionDto, Task>)UseAbilityAction)));
								renderTreeBuilder.AddComponentParameter(383, "OnOpenPile", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)OpenPile)));
								renderTreeBuilder.AddComponentParameter(384, "OnPlayTopCard", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)PlayTopCard)));
								int value3;
								if (CanActOnViewedBoard)
								{
									PlayerStateDto? viewing2 = Viewing;
									if (viewing2 != null && viewing2.IsHeroForm && Viewing.SenseDeckCount > 0)
									{
										value3 = (IdentityAbilities.Any() ? 1 : 0);
										goto IL_27b1;
									}
								}
								value3 = 0;
								goto IL_27b1;
								IL_68d3:
								renderTreeBuilder.OpenComponent<PhaseBeat>(1039);
								renderTreeBuilder.AddComponentParameter(1040, "Phase", RuntimeHelpers.TypeCheck(GameState.CurrentPhase));
								renderTreeBuilder.AddComponentParameter(1041, "Turn", RuntimeHelpers.TypeCheck(GameState.TurnNumber));
								renderTreeBuilder.AddComponentParameter(1042, "Suppressed", RuntimeHelpers.TypeCheck((HasPrompt && !HoldingBeat) || PanelMode));
								renderTreeBuilder.AddComponentParameter(1043, "Acting", RuntimeHelpers.TypeCheck(GameState.ActivePlayerId));
								renderTreeBuilder.AddComponentParameter(1044, "ActingLabel", RuntimeHelpers.TypeCheck(ActingBeatLabel));
								renderTreeBuilder.AddComponentParameter(1045, "ActingIsYou", RuntimeHelpers.TypeCheck(IsActingSeat));
								renderTreeBuilder.AddComponentParameter(1046, "Multi", RuntimeHelpers.TypeCheck(GameState.PlayerCount > 1));
								renderTreeBuilder.CloseComponent();
								goto IL_69df;
								IL_27b1:
								renderTreeBuilder.AddComponentParameter(385, "SensePlayable", RuntimeHelpers.TypeCheck((byte)value3 != 0));
								renderTreeBuilder.AddAttribute(386, "Identity", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
								{
									renderTreeBuilder3.OpenElement(387, "div");
									renderTreeBuilder3.AddAttribute(388, "class", "identity-wrap identity-wrap--mob");
									renderTreeBuilder3.OpenComponent<IdentityBlock>(389);
									renderTreeBuilder3.AddComponentParameter(390, "Player", RuntimeHelpers.TypeCheck(Viewing));
									renderTreeBuilder3.AddComponentParameter(391, "Targeting", RuntimeHelpers.TypeCheck(ActiveTargeting));
									renderTreeBuilder3.AddComponentParameter(392, "Actionable", RuntimeHelpers.TypeCheck(CanActOnViewedBoard && Powers.Any()));
									renderTreeBuilder3.CloseComponent();
									if (CanActOnViewedBoard && Powers.Any())
									{
										renderTreeBuilder3.OpenElement(393, "div");
										renderTreeBuilder3.AddAttribute(394, "class", "powers");
										foreach (Power p2 in Powers)
										{
											renderTreeBuilder3.OpenElement(395, "button");
											renderTreeBuilder3.AddAttribute(396, "type", "button");
											renderTreeBuilder3.AddAttribute(397, "class", "powers__btn " + (IsArmed(p2) ? "is-armed" : ""));
											renderTreeBuilder3.AddAttribute(398, "title", p2.Hint);
											renderTreeBuilder3.AddAttribute(399, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => RunPower(p2)));
											renderTreeBuilder3.OpenComponent<Glyph>(400);
											renderTreeBuilder3.AddComponentParameter(401, "Name", RuntimeHelpers.TypeCheck(p2.Icon));
											renderTreeBuilder3.AddComponentParameter(402, "Size", RuntimeHelpers.TypeCheck(14));
											renderTreeBuilder3.CloseComponent();
											renderTreeBuilder3.AddMarkupContent(403, "\n                                            ");
											renderTreeBuilder3.AddContent(404, p2.Label);
											renderTreeBuilder3.CloseElement();
										}
										renderTreeBuilder3.CloseElement();
									}
									renderTreeBuilder3.CloseElement();
								}));
								renderTreeBuilder.AddComponentReferenceCapture(405, (object __value) =>
								{
									_zones = (PermanentZones)__value;
								});
								renderTreeBuilder.CloseComponent();
								if (ViewingMine && Me?.Hand != null)
								{
									if (StripMode && ActiveHandPick != null)
									{
										renderTreeBuilder.OpenElement(406, "div");
										renderTreeBuilder.AddAttribute(407, "class", "hand-strip-row");
										renderTreeBuilder.AddContent(408, HandStrip());
										renderTreeBuilder.CloseElement();
									}
									renderTreeBuilder.OpenComponent<HandFan>(409);
									renderTreeBuilder.AddComponentParameter(410, "Cards", RuntimeHelpers.TypeCheck(Me.Hand));
									renderTreeBuilder.AddComponentParameter(411, "Abilities", RuntimeHelpers.TypeCheck(Me.AvailableResourceAbilities ?? new List<ResourceAbilityDto>()));
									renderTreeBuilder.AddComponentParameter(412, "Pick", RuntimeHelpers.TypeCheck(ActiveHandPick));
									renderTreeBuilder.AddComponentParameter(413, "Strip", (StripMode && ActiveHandPick != null) ? HandStrip() : null);
									renderTreeBuilder.AddComponentParameter(414, "Enabled", RuntimeHelpers.TypeCheck((IsMyTurn || ByRequest) && !IsSpectator && !HasPrompt));
									renderTreeBuilder.AddComponentParameter(415, "Resting", RuntimeHelpers.TypeCheck(!IsMyTurn && !ByRequest));
									renderTreeBuilder.AddComponentParameter(416, "EventsOnly", RuntimeHelpers.TypeCheck(ByRequest && !IsMyTurn));
									renderTreeBuilder.AddComponentParameter(417, "OnPlay", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)PlayCard)));
									renderTreeBuilder.AddComponentParameter(418, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)UseAbility)));
									renderTreeBuilder.AddComponentParameter(419, "OnBlocked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<CardDto>)ExplainBlockedCard)));
									renderTreeBuilder.CloseComponent();
								}
								else
								{
									List<CardDto> deck;
									if (LocalByRequestSeat != null)
									{
										deck = Viewing.Hand;
										if (deck != null && deck.Count > 0)
										{
											renderTreeBuilder.OpenComponent<HandFan>(420);
											renderTreeBuilder.AddComponentParameter(421, "Cards", RuntimeHelpers.TypeCheck(Viewing.Hand));
											renderTreeBuilder.AddComponentParameter(422, "Enabled", RuntimeHelpers.TypeCheck(!IsSpectator && !HasPrompt));
											renderTreeBuilder.AddComponentParameter(423, "EventsOnly", RuntimeHelpers.TypeCheck(value: true));
											renderTreeBuilder.AddComponentParameter(424, "OnPlay", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)PlayCard)));
											renderTreeBuilder.AddComponentParameter(425, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<CardDto, Task>)UseAbility)));
											renderTreeBuilder.AddComponentParameter(426, "OnBlocked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<CardDto>)ExplainBlockedCard)));
											renderTreeBuilder.CloseComponent();
											goto IL_2ccc;
										}
									}
									deck = Viewing.Hand;
									if (deck != null && deck.Count > 0)
									{
										renderTreeBuilder.OpenComponent<HandFan>(427);
										renderTreeBuilder.AddComponentParameter(428, "Cards", RuntimeHelpers.TypeCheck(Viewing.Hand));
										renderTreeBuilder.AddComponentParameter(429, "Enabled", RuntimeHelpers.TypeCheck(value: false));
										renderTreeBuilder.AddComponentParameter(430, "Resting", RuntimeHelpers.TypeCheck(value: true));
										renderTreeBuilder.CloseComponent();
									}
									else
									{
										renderTreeBuilder.OpenElement(431, "div");
										renderTreeBuilder.AddAttribute(432, "class", "hand hand--theirs");
										renderTreeBuilder.OpenComponent<CardBack>(433);
										renderTreeBuilder.AddComponentParameter(434, "Kind", "player");
										renderTreeBuilder.AddComponentParameter(435, "Count", RuntimeHelpers.TypeCheck(Viewing.HandCount));
										renderTreeBuilder.AddComponentParameter(436, "Label", RuntimeHelpers.TypeCheck(Viewing.HeroName + "'s hand"));
										renderTreeBuilder.AddComponentParameter(437, "Size", "hand");
										renderTreeBuilder.AddComponentParameter(438, "ShowLabel", RuntimeHelpers.TypeCheck(value: false));
										renderTreeBuilder.CloseComponent();
										renderTreeBuilder.CloseElement();
									}
								}
								goto IL_2ccc;
							});
						});
					});
				});
			});
		});
	}

	private void OpenChat()
	{
		_railTab = "chat";
		_railOpen = true;
		Chat.SetReading(reading: true);
	}

	private RenderFragment BoardPickPrompt()
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenComponent<CaptionBox>(1229);
			__builder2.AddComponentParameter(1230, "Source", RuntimeHelpers.TypeCheck(TargetingSource));
			__builder2.AddComponentParameter(1231, "Text", RuntimeHelpers.TypeCheck(ActiveTargeting.Prompt ?? "Choose a target"));
			__builder2.AddComponentParameter(1232, "Hint", RuntimeHelpers.TypeCheck(ActiveTargeting.Hint));
			__builder2.AddComponentParameter(1233, "Media", PickSourceArt());
			__builder2.AddAttribute(1234, "Actions", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				if (DefendingOnBoard)
				{
					bool flag = false;
					int num = 0;
					foreach (DefenderOptionDto item in _defendButtons.OrderBy((DefenderOptionDto b) => b.IsOtherPlayer))
					{
						DefenderOptionDto opt = item;
						int optKey = (opt.CanDefend ? (++num) : 0);
						string id = (string.IsNullOrEmpty(opt.Id) ? opt.DefenderId : opt.Id);
						bool flag2 = opt.Type.Equals("None", StringComparison.OrdinalIgnoreCase);
						if (opt.IsOtherPlayer && !flag)
						{
							flag = true;
							renderTreeBuilder.OpenElement(1235, "span");
							renderTreeBuilder.AddAttribute(1236, "class", "pickalt__label t-label");
							renderTreeBuilder.AddContent(1237, Online ? "or ask a team-mate to defend (they become the target)" : "or a team-mate steps in (they become the target)");
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.OpenComponent<Button>(1238);
						renderTreeBuilder.AddComponentParameter(1239, "Weight", RuntimeHelpers.TypeCheck(flag2 ? "primary" : "quiet"));
						renderTreeBuilder.AddComponentParameter(1240, "Disabled", RuntimeHelpers.TypeCheck(!opt.CanDefend));
						renderTreeBuilder.AddComponentParameter(1241, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnDefenderSelected.InvokeAsync(id))));
						renderTreeBuilder.AddComponentParameter(1242, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							LightCard(id);
						}));
						renderTreeBuilder.AddComponentParameter(1243, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							LightCard(null);
						}));
						renderTreeBuilder.AddComponentParameter(1244, "data-spot-key", (Spotlight && optKey > 0 && optKey < 10) ? optKey.ToString() : null);
						renderTreeBuilder.AddAttribute(1245, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
						{
							if (Spotlight && optKey > 0 && optKey < 10)
							{
								renderTreeBuilder2.OpenElement(1246, "kbd");
								renderTreeBuilder2.AddAttribute(1247, "class", "spot-key");
								renderTreeBuilder2.AddContent(1248, optKey);
								renderTreeBuilder2.CloseElement();
							}
							renderTreeBuilder2.AddContent(1249, DefendOptionLabel(opt));
							if (Spotlight)
							{
								string text3 = SpotDefendOutcome(opt);
								if (text3 != null)
								{
									renderTreeBuilder2.OpenElement(1250, "small");
									renderTreeBuilder2.AddAttribute(1251, "class", "spot-def__out");
									renderTreeBuilder2.AddContent(1252, text3);
									renderTreeBuilder2.CloseElement();
								}
							}
						}));
						renderTreeBuilder.CloseComponent();
					}
				}
				bool num2;
				if (!DefendingOnBoard)
				{
					if (_targeting.Active)
					{
						AvailableActionDto? pendingAction = _pendingAction;
						if (pendingAction != null)
						{
							num2 = pendingAction.TargetOptions?.Count > 0;
							goto IL_0340;
						}
					}
					else
					{
						GameStateSnapshot? gameState = GameState;
						if (gameState != null)
						{
							num2 = gameState.PendingDecision?.CardChoiceOptions?.Count > 0;
							goto IL_0340;
						}
					}
				}
				goto IL_08c3;
				IL_0340:
				if (num2)
				{
					renderTreeBuilder.OpenElement(1253, "span");
					renderTreeBuilder.AddAttribute(1254, "class", "pickalt");
					renderTreeBuilder.AddMarkupContent(1255, "<span class=\"pickalt__label t-label\">or choose:</span>");
					int num3 = 0;
					if (!_targeting.Active)
					{
						List<CardChoiceOptionDto> list = GameState?.PendingDecision?.CardChoiceOptions;
						if (list != null && list.Count > 0)
						{
							foreach (CardChoiceOptionDto item2 in list)
							{
								string id2 = item2.ChoiceId;
								Guid? guid = item2.Card?.UniqueId;
								object obj;
								if (guid.HasValue)
								{
									Guid valueOrDefault = guid.GetValueOrDefault();
									if (valueOrDefault != Guid.Empty)
									{
										obj = valueOrDefault.ToString();
										goto IL_044a;
									}
								}
								obj = null;
								goto IL_044a;
								IL_044a:
								string litId = (string)obj;
								string text = EngagedNote(litId);
								int num4 = ((Spotlight && num3 < 9) ? (++num3) : 0);
								renderTreeBuilder.OpenElement(1256, "button");
								renderTreeBuilder.AddAttribute(1257, "type", "button");
								renderTreeBuilder.AddAttribute(1258, "class", "pickalt__opt");
								renderTreeBuilder.AddAttribute(1259, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnCardChoiceSelected.InvokeAsync(id2)));
								renderTreeBuilder.AddAttribute(1260, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									LightCard(litId);
								}));
								renderTreeBuilder.AddAttribute(1261, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									LightCard(null);
								}));
								renderTreeBuilder.AddAttribute(1262, "data-spot-key", (num4 > 0) ? num4.ToString() : null);
								if (num4 > 0)
								{
									renderTreeBuilder.OpenElement(1263, "kbd");
									renderTreeBuilder.AddAttribute(1264, "class", "spot-key");
									renderTreeBuilder.AddContent(1265, num4);
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.AddContent(1266, item2.Card?.Name ?? item2.Description);
								renderTreeBuilder.AddContent(1267, (text == null) ? "" : (" (" + text + ")"));
								renderTreeBuilder.CloseElement();
							}
						}
					}
					if (_targeting.Active)
					{
						List<TargetOptionDto> list2 = _pendingAction?.TargetOptions;
						if (list2 != null && list2.Count > 0)
						{
							foreach (TargetOptionDto item3 in list2)
							{
								string tid = item3.TargetId;
								string litId2 = TableUid(tid);
								string text2 = EngagedNote(litId2);
								int num5 = ((Spotlight && num3 < 9) ? (++num3) : 0);
								renderTreeBuilder.OpenElement(1268, "button");
								renderTreeBuilder.AddAttribute(1269, "type", "button");
								renderTreeBuilder.AddAttribute(1270, "class", "pickalt__opt");
								renderTreeBuilder.AddAttribute(1271, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => _targeting.Pick(tid)));
								renderTreeBuilder.AddAttribute(1272, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									LightCard(litId2);
								}));
								renderTreeBuilder.AddAttribute(1273, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									LightCard(null);
								}));
								renderTreeBuilder.AddAttribute(1274, "data-spot-key", (num5 > 0) ? num5.ToString() : null);
								if (num5 > 0)
								{
									renderTreeBuilder.OpenElement(1275, "kbd");
									renderTreeBuilder.AddAttribute(1276, "class", "spot-key");
									renderTreeBuilder.AddContent(1277, num5);
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.AddContent(1278, item3.TargetName);
								renderTreeBuilder.AddContent(1279, (text2 == null) ? "" : (", " + text2));
								int? threat = item3.Threat;
								string textContent;
								if (threat.HasValue)
								{
									int valueOrDefault2 = threat.GetValueOrDefault();
									textContent = $" ({valueOrDefault2})";
								}
								else
								{
									threat = item3.Health;
									if (threat.HasValue)
									{
										int valueOrDefault3 = threat.GetValueOrDefault();
										textContent = $" ({valueOrDefault3})";
									}
									else
									{
										textContent = "";
									}
								}
								renderTreeBuilder.AddContent(1280, textContent);
								renderTreeBuilder.CloseElement();
							}
						}
					}
					renderTreeBuilder.CloseElement();
				}
				goto IL_08c3;
				IL_08c3:
				if (_targeting.Active)
				{
					renderTreeBuilder.OpenComponent<Button>(1281);
					renderTreeBuilder.AddComponentParameter(1282, "Weight", "quiet");
					renderTreeBuilder.AddComponentParameter(1283, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)CancelTargeting)));
					renderTreeBuilder.AddComponentParameter(1284, "data-spot-key", Spotlight ? "Esc" : null);
					renderTreeBuilder.AddAttribute(1285, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddMarkupContent(1286, "<span>Cancel</span>");
						if (Spotlight)
						{
							renderTreeBuilder2.AddMarkupContent(1287, "<kbd class=\"spot-key spot-key--word\">Esc</kbd>");
						}
					}));
					renderTreeBuilder.CloseComponent();
				}
				else
				{
					GameStateSnapshot? gameState2 = GameState;
					if (gameState2 != null && gameState2.PendingDecision?.AllowPass == true)
					{
						renderTreeBuilder.OpenComponent<Button>(1288);
						renderTreeBuilder.AddComponentParameter(1289, "Weight", "quiet");
						renderTreeBuilder.AddComponentParameter(1290, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnCardChoiceSelected.InvokeAsync("pass"))));
						renderTreeBuilder.AddComponentParameter(1291, "data-spot-key", Spotlight ? "Esc" : null);
						renderTreeBuilder.AddAttribute(1292, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
						{
							renderTreeBuilder2.AddMarkupContent(1293, "<span>Pass</span>");
							if (Spotlight)
							{
								renderTreeBuilder2.AddMarkupContent(1294, "<kbd class=\"spot-key spot-key--word\">Esc</kbd>");
							}
						}));
						renderTreeBuilder.CloseComponent();
					}
					else
					{
						GameStateSnapshot? gameState3 = GameState;
						if (gameState3 != null && gameState3.PendingDecision?.AllowCancel == true)
						{
							renderTreeBuilder.OpenComponent<Button>(1295);
							renderTreeBuilder.AddComponentParameter(1296, "Weight", "quiet");
							renderTreeBuilder.AddComponentParameter(1297, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnCardChoiceSelected.InvokeAsync("cancel"))));
							renderTreeBuilder.AddComponentParameter(1298, "data-spot-key", Spotlight ? "Esc" : null);
							renderTreeBuilder.AddAttribute(1299, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
							{
								renderTreeBuilder2.AddMarkupContent(1300, "<span>Cancel</span>");
								if (Spotlight)
								{
									renderTreeBuilder2.AddMarkupContent(1301, "<kbd class=\"spot-key spot-key--word\">Esc</kbd>");
								}
							}));
							renderTreeBuilder.CloseComponent();
						}
					}
				}
			}));
			__builder2.CloseComponent();
		};
	}

	private RenderFragment IconLitStyle()
	{
		return (RenderTreeBuilder b) =>
		{
			if (_iconLit != null)
			{
				Dictionary<string, List<Guid>> dictionary = GameState?.IconSources;
				if (dictionary != null && dictionary.TryGetValue(_iconLit, out var value) && value.Count != 0)
				{
					string value2 = ((_iconLit == "crisis") ? "var(--crisis)" : "var(--acceleration)");
					string value3 = string.Join(",", value.Select((Guid id) => $"[data-uid=\"{id}\"]"));
					b.OpenElement(0, "style");
					b.AddContent(1, $"{value3}{{outline:3px solid {value2};outline-offset:3px;border-radius:var(--r-card);box-shadow:0 0 24px color-mix(in srgb,{value2} 55%,transparent)}}");
					b.CloseElement();
				}
			}
		};
	}

	private void LightCard(string? id)
	{
		_promptLit = TableUid(id);
		_promptLitFor = PromptLitKey;
	}

	private string? TableUid(string? id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return null;
		}
		if (Guid.TryParse(id, out var _))
		{
			return id;
		}
		if (id == "identity")
		{
			Guid? guid = (Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == AttackedSeat) ?? Me)?.IdentityUniqueId;
			if (guid.HasValue)
			{
				Guid valueOrDefault = guid.GetValueOrDefault();
				if (valueOrDefault != Guid.Empty)
				{
					return valueOrDefault.ToString();
				}
			}
			return null;
		}
		if (id.StartsWith("identity:"))
		{
			if (int.TryParse(id.Substring(9, id.Length - 9), out var n))
			{
				Guid guid2 = Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == n)?.IdentityUniqueId ?? Guid.Empty;
				if (!(guid2 != Guid.Empty))
				{
					return null;
				}
				return guid2.ToString();
			}
		}
		if (id == "villain")
		{
			Guid? guid = StageVillain?.UniqueId;
			if (guid.HasValue)
			{
				Guid valueOrDefault2 = guid.GetValueOrDefault();
				if (valueOrDefault2 != Guid.Empty)
				{
					return valueOrDefault2.ToString();
				}
			}
			return null;
		}
		return null;
	}

	private RenderFragment PromptLitStyle()
	{
		return (RenderTreeBuilder b) =>
		{
			if (_promptLit != null && _promptLitFor != null && !(_promptLitFor != PromptLitKey))
			{
				b.OpenElement(0, "style");
				b.AddContent(1, "[data-uid=\"" + _promptLit + "\"]{outline:3px solid var(--accent) !important;outline-offset:4px;border-radius:var(--r-card);box-shadow:0 0 24px color-mix(in srgb,var(--accent) 55%,transparent);animation:none}");
				b.CloseElement();
			}
		};
	}

	private string? EngagedNote(string? uid)
	{
		if (uid == null || Seats.Count < 2 || !Guid.TryParse(uid, out var g))
		{
			return null;
		}
		MinionStateDto m = GameState?.Minions?.FirstOrDefault((MinionStateDto x) => x.UniqueId == g);
		PlayerStateDto seat = ((m == null) ? null : Seats.FirstOrDefault((PlayerStateDto p) => p.PlayerId == m.EngagedWithPlayerId));
		if (seat == null)
		{
			return null;
		}
		string text = ((Seats.Count((PlayerStateDto o) => o.HeroName == seat.HeroName) > 1 && !string.IsNullOrWhiteSpace(seat.HeroTitle)) ? seat.HeroTitle : seat.HeroName);
		if (text == null || text.Length <= 0)
		{
			return null;
		}
		return text;
	}

	private void ViewSeat(string playerId)
	{
		_viewSeat = playerId;
		SyncHandPick();
	}

	private void RevealTargetSeat(BoardTargeting t)
	{
		if (t.Active && GameState?.Players != null && (Viewing == null || !OwnsAny(Viewing, t)))
		{
			PlayerStateDto playerStateDto = Seats.FirstOrDefault((PlayerStateDto p) => OwnsAny(p, t));
			if (playerStateDto != null)
			{
				_viewSeat = playerStateDto.PlayerId;
			}
		}
	}

	private static bool OwnsAny(PlayerStateDto p, BoardTargeting t)
	{
		if (!t.IsTargetable(p.IdentityCardId, (p.IdentityUniqueId == Guid.Empty) ? null : p.IdentityUniqueId.ToString()) && !p.Allies.Concat(p.Upgrades).Concat(p.Supports).Any((CardDto c) => t.IsTargetable(c.CardId, c.UniqueId.ToString()) || c.AttachedCards.Any((CardDto a) => t.IsTargetable(a.CardId, a.UniqueId.ToString()))))
		{
			return p.IdentityAttachments?.Any((CardDto a) => t.IsTargetable(a.CardId, a.UniqueId.ToString())) ?? false;
		}
		return true;
	}

	private void AnnounceDefeats()
	{
		if (GameState == null)
		{
			return;
		}
		List<DefeatNoticeDto> list = GameState.Narration?.DefeatNotices;
		int num;
		if (list == null || list.Count <= 0)
		{
			num = 0;
		}
		else
		{
			num = list[list.Count - 1].Seq;
		}
		int num2 = num;
		if (_lastDefeatSeq < 0 || num2 < _lastDefeatSeq)
		{
			_lastDefeatSeq = num2;
			return;
		}
		foreach (DefeatNoticeDto d in list.Where((DefeatNoticeDto n) => n.Seq > _lastDefeatSeq))
		{
			string text = ((Seats.Count <= 1 || d.IsHero) ? null : Seats.FirstOrDefault((PlayerStateDto p) => p.PlayerNumber == d.PlayerNumber)?.HeroName);
			string title = ((text != null && text.Length > 0) ? (d.Name + " (" + text + ") defeated") : (d.Name + " defeated"));
			string text2 = d.By;
			string message = ((text2 != null && text2.Length > 0) ? ("Defeated by " + d.By + ".") : "The event log has the details.");
			if (d.IsHero)
			{
				Toast.ShowError(message, title);
			}
			else
			{
				Toast.ShowWarning(message, title);
			}
		}
		_lastDefeatSeq = num2;
	}

	private async Task OfferToDefend(List<DefenderOptionDto> mine)
	{
		string text = GameState?.PendingDecision?.DecisionId;
		if (text != null && !(_offeredDefend == text))
		{
			_offeredDefend = text;
			string text2 = string.Join(", ", from o in mine
				select (!string.IsNullOrEmpty(o.Name)) ? o.Name : o.DefenderName into n
				where !string.IsNullOrEmpty(n)
				select n);
			await Chat.SendAsync(string.IsNullOrEmpty(text2) ? "I can step in and block if you want." : ("I can block with " + text2 + " if you want."));
		}
	}

	private static string StepInCost(DefenderOptionDto o)
	{
		if (!(o.Type == "Ally"))
		{
			return $"DEF {o.Defense} · {o.Health} hp";
		}
		return "your ally takes the hit";
	}

	private string? WithChooser(string? source)
	{
		PendingDecisionDto d = GameState?.PendingDecision;
		if (Seats.Count < 2 || d == null)
		{
			return source;
		}
		string text = Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == d.OwnerPlayerNumber)?.HeroName;
		if (string.IsNullOrEmpty(text))
		{
			return source;
		}
		if (!string.IsNullOrEmpty(source))
		{
			return text + " · " + source;
		}
		return text;
	}

	private RenderFragment? PickSourceArt()
	{
		if (_targeting.Active || DefendingOnBoard)
		{
			return null;
		}
		CardDto cardDto = GameState?.PendingDecision?.SourceCard;
		string art = cardDto?.ImageUrl;
		if (string.IsNullOrEmpty(art))
		{
			return null;
		}
		if (IsOwnIdentity(cardDto.CardId))
		{
			return null;
		}
		string name = GameState?.PendingDecision?.SourceCardShortName ?? cardDto.Name;
		bool wide = CardShape.IsWide(cardDto.Type);
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(1302, "button");
			__builder2.AddAttribute(1303, "type", "button");
			__builder2.AddAttribute(1304, "class", "caption__art");
			__builder2.AddAttribute(1305, "data-peek");
			__builder2.AddAttribute(1306, "aria-label", "Read " + name);
			__builder2.AddAttribute(1307, "title", name);
			__builder2.AddAttribute(1308, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				_peek.Pin(art, name, wide);
			}));
			__builder2.AddAttribute(1309, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, art, name, wide)));
			__builder2.AddAttribute(1310, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				_peek.Clear();
			}));
			__builder2.OpenElement(1311, "img");
			__builder2.AddAttribute(1312, "src", art);
			__builder2.AddAttribute(1313, "alt");
			__builder2.CloseElement();
			__builder2.CloseElement();
		};
	}

	private bool IsOwnIdentity(string? cardId)
	{
		string text = Stem(Me?.IdentityCardId);
		if (text.Length > 0)
		{
			return Stem(cardId) == text;
		}
		return false;
		static string Stem(string? id)
		{
			return (id ?? "").Trim().TrimEnd(new char[6] { 'a', 'b', 'c', 'A', 'B', 'C' }).ToUpperInvariant();
		}
	}

	private async Task ResolveDiscardPhase(List<string> uniqueIds)
	{
		foreach (string uniqueId in uniqueIds)
		{
			await Submit(new PlayerAction
			{
				ActionType = "DiscardCard",
				SourceCardId = uniqueId
			});
		}
		await Submit(new PlayerAction
		{
			ActionType = "ConfirmDiscard"
		});
	}

	private IEnumerable<EncounterCardDto> EncounterCardsToShow()
	{
		List<EncounterCardDto> list = GameState?.PendingDecision?.RevealedEncounterCards ?? new List<EncounterCardDto>();
		if (list.Count == 0)
		{
			return list;
		}
		VillainLedgerEntryDto? phaseBeat = PhaseBeat;
		if (phaseBeat != null && phaseBeat.Title?.StartsWith("Encounter Phase Complete", StringComparison.Ordinal) == true)
		{
			return list;
		}
		int? num = GameState?.PendingDecision?.EncounterRevealIndex;
		if (num.HasValue)
		{
			int valueOrDefault = num.GetValueOrDefault();
			if (valueOrDefault > list.Count)
			{
				return Array.Empty<EncounterCardDto>();
			}
		}
		EncounterCardDto[] array = new EncounterCardDto[1];
		array[0] = list[list.Count - 1];
		return array;
	}

	private static string RevealShapeClass(int count)
	{
		if (count <= 3)
		{
			if (count == 0)
			{
				return "reveal--words";
			}
			return "";
		}
		return "reveal--many";
	}

	private static bool IsSurging(VillainLedgerCardDto c)
	{
		if (c.Role == "encounter" && c.Surge)
		{
			return !c.Cancelled;
		}
		return false;
	}

	private static string RevealNote(VillainLedgerCardDto c)
	{
		List<string> list = new List<string>();
		if (c.Role == "boost")
		{
			List<string> list2 = list;
			list2.Add(c.BoostIcons switch
			{
				0 => "no boost icons",
				1 => "1 boost icon",
				_ => $"{c.BoostIcons} boost icons",
			});
		}
		if (c.Surge)
		{
			list.Add("surge");
		}
		if (c.Cancelled)
		{
			list.Add("cancelled");
		}
		if (!string.IsNullOrEmpty(c.Source))
		{
			list.Add(c.Source);
		}
		return string.Join(" · ", list);
	}

	protected override async Task OnInitializedAsync()
	{
		_cardMenu.Blocked = () => PickingOnBoard || ActiveHandPick != null;
		Prefs.Changed += OnPrefsChanged;
		Prefs.LoadAsync();
		Chat.Open(GameId);
		try
		{
			AuthenticationState authenticationState = await AuthState.GetAuthenticationStateAsync();
			_isAdmin = authenticationState.User?.IsInRole("Admin") ?? false;
			BoardV2 boardV = this;
			ClaimsPrincipal user = authenticationState.User;
			boardV._signedIn = user != null && user.Identity?.IsAuthenticated == true;
		}
		catch
		{
			_isAdmin = false;
		}
		try
		{
			bool flag = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-arena" }) == "on";
			_boardTheme = (flag ? "arena" : "classic");
			bool flag2 = _isAdmin;
			if (flag2)
			{
				flag2 = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-board-theme" }) == "spotlight";
			}
			if (flag2)
			{
				_boardTheme = "spotlight";
			}
		}
		catch
		{
		}
		try
		{
			_followActive = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc.followActive" }) == "true";
		}
		catch
		{
		}
	}

	private async Task ResetGame()
	{
		_debug = false;
		await OnResetGame.InvokeAsync();
	}

	private async Task RunDebug(DebugSheet.Cmd c)
	{
		GameStateSnapshot gameStateSnapshot = await GameApi.ExecuteDebugCommandAsync(GameId, new { c.CommandType, c.SourceDeck, c.SourceIndex, c.TargetPosition, c.CardName, c.Reveal, c.CardUniqueId });
		if (gameStateSnapshot == null)
		{
			Toast.ShowWarning("That debug command did not run.", "Debug");
			return;
		}
		await OnStateReplaced.InvokeAsync(gameStateSnapshot);
		Toast.ShowInfo(c.CommandType + ((c.CardName == null) ? "" : (": " + c.CardName)), "Debug");
	}

	private void CloseAllyActs()
	{
		_allyActs = null;
		_zones?.CloseActions();
	}

	private static bool SheetCanFlip(CardDto c)
	{
		CardPeek cardPeek = new CardPeek();
		cardPeek.SetFace(c.ImageUrl, hideFlip: false, null, thirdSide: false);
		return cardPeek.CanFlip;
	}

	private void SheetOtherSide(CardDto c)
	{
		CloseAllyActs();
		_peek.SetFace(c.ImageUrl, hideFlip: false, null, thirdSide: false);
		_peek.Pin(c.ImageUrl, c.Name, CardShape.IsWide(c.Type));
		_peek.Flip();
	}

	protected override void OnParametersSet()
	{
		_villainKey = VillainThemes.KeyFor(GameState?.Villain?.VillainId, GameState?.Villain?.Name);
		_theme = VillainThemes.For(_villainKey);
		RecordDeltas();
		GameStateSnapshot? gameState = GameState;
		if (gameState == null || gameState.VillainLedger?.Live != true)
		{
			_trailAt = 0;
		}
		_deltas.Hold = WatchingPhase;
		HoldForPhaseBeat();
		FaceOwnHandIfAsked();
		SyncHandPick();
		AvailableActionDto armed = _pendingAction;
		if (armed != null)
		{
			GameStateSnapshot? gameState2 = GameState;
			if (gameState2 == null || gameState2.AvailableActions?.Any((AvailableActionDto a) => a.IsEnabled && a.ActionType == armed.ActionType && a.SourceCardId == armed.SourceCardId) != true)
			{
				CancelTargeting();
			}
		}
		GameStateSnapshot? gameState3 = GameState;
		if (gameState3 != null && gameState3.GameOver)
		{
			_allyActs = null;
		}
		AnnounceDefeats();
		GameStateSnapshot? gameState4 = GameState;
		if (gameState4 != null && gameState4.GameOver)
		{
			_peek.Unpin();
			_peek.Clear();
		}
		string acting = GameState?.ActivePlayerId;
		if (acting != _lastActing)
		{
			bool flag = _lastActing != null;
			_lastActing = acting;
			if (!IsSpectator && acting != null && acting == Me?.PlayerId)
			{
				_viewSeat = null;
				if (Online & flag)
				{
					JS.InvokeVoidAsync("mcTurn.notify", "Your turn · " + Me?.HeroName);
					RaiseTurnBanner();
				}
			}
			else if ((Online & flag) && acting != null && Seats.Count > 1)
			{
				PlayerStateDto playerStateDto = Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerId == acting);
				if (playerStateDto != null)
				{
					string text = ((!string.IsNullOrEmpty(playerStateDto.PlayerName) && playerStateDto.PlayerName != playerStateDto.HeroName) ? (playerStateDto.HeroName + " (" + playerStateDto.PlayerName + ")") : playerStateDto.HeroName);
					Toast.ShowInfo(text + " is up.", "Turn passed");
				}
			}
		}
		if (Online && !IsSpectator)
		{
			PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
			if (pendingDecisionDto != null && pendingDecisionDto.OwnerPlayerNumber > 0 && pendingDecisionDto.OwnerPlayerNumber == Me?.PlayerNumber && pendingDecisionDto.DecisionId != _lastDecisionNotified && !IsActingSeat)
			{
				_lastDecisionNotified = pendingDecisionDto.DecisionId;
				JS.InvokeVoidAsync("mcTurn.notify", Me?.HeroName + ": " + pendingDecisionDto.Prompt);
			}
		}
		SettleTurnBanner();
		FollowActivePlayer();
		PendingDecisionDto pendingDecisionDto2 = GameState?.PendingDecision;
		object obj;
		if (pendingDecisionDto2 == null)
		{
			obj = null;
		}
		else
		{
			_003C_003Ey__InlineArray5<object> buffer = default;
			buffer[0] = GameState.PendingAcknowledgment?.AcknowledgmentId;
			buffer[1] = pendingDecisionDto2.DecisionId;
			buffer[2] = pendingDecisionDto2.DefenderSelected;
			buffer[3] = string.Join(",", pendingDecisionDto2.CardChoiceOptions?.Select((CardChoiceOptionDto o) => o.ChoiceId) ?? Array.Empty<string>());
			buffer[4] = string.Join(",", pendingDecisionDto2.Options?.Select((DefenderOptionDto o) => $"{o.Id}{o.DefenderId}:{o.CanDefend}") ?? Array.Empty<string>());
			obj = string.Join("|", (ReadOnlySpan<object?>)buffer);
		}
		string text2 = (string)obj;
		if (text2 != _promptKey)
		{
			_promptKey = text2;
			_promptTargeting = BuildPromptTargeting();
			RevealTargetSeat(_promptTargeting);
		}
		bool pickingOnBoard = PickingOnBoard;
		if (pickingOnBoard && !_wasPicking && !PanelMode && !StripMode)
		{
			string prompt = ActiveTargeting.Prompt;
			if (prompt != null)
			{
				Toast.ShowInfo(prompt, "Your move: pick it on the board");
			}
		}
		_wasPicking = pickingOnBoard;
		if (_peekLatched && HasPrompt && !_hadPrompt)
		{
			SetPeekLatch(on: false);
		}
		if (_zoomMode && HasPrompt && !_hadPrompt)
		{
			SetZoomMode(on: false);
		}
		string text3 = GameState?.PendingDecision?.DecisionId;
		if ((HasPrompt && (!_hadPrompt || text3 != _peekPromptKey)) || (!HasPrompt && _hadPrompt))
		{
			_peek.Clear();
		}
		_peekPromptKey = text3;
		_hadPrompt = HasPrompt;
	}

	private SpendableSource? PoolEntryFor(CardDto c)
	{
		string id = c.UniqueId.ToString();
		return ActiveHandPick?.Pool.FirstOrDefault((SpendableSource s) => s.Key == id || s.Key.StartsWith(id + "_"));
	}

	private HandPick WithUndo(HandPick pick)
	{
		if (pick.CancelLabel == null && CanUndo && !WatchingPhase && WaitingOnSeat == null)
		{
			pick.CancelLabel = "Undo";
			pick.CancelTitle = BackTitle;
			pick.OnCancel = EventCallback.Factory.Create((object)this, (Func<Task>)Undo);
		}
		return pick;
	}

	private void SyncHandPick()
	{
		string handKey = HandKey;
		if (handKey != _handKey)
		{
			bool num = handKey != null && _handKey == null;
			_handKey = handKey;
			_handPicked.Clear();
			_pay = null;
			_demand = null;
			if (num)
			{
				ScrollToHand();
			}
		}
		if (handKey == null || Me == null)
		{
			_pay = null;
			_demand = null;
			return;
		}
		if (handKey.StartsWith("res:"))
		{
			PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
			if (pendingDecisionDto != null)
			{
				if (_demand == null)
				{
					_demand = new ResourceDemand
					{
						Key = handKey
					};
				}
				_demand.Sync(pendingDecisionDto.ResourceRequirements ?? new ResourceRequirementsDto(), pendingDecisionDto.CardChoiceOptions ?? new List<CardChoiceOptionDto>());
			}
		}
		PendingCardPaymentDto pay = ActivePayment;
		if (pay == null)
		{
			return;
		}
		bool flag = handKey.StartsWith("ally:");
		CardDto target = Me.Hand.FirstOrDefault((CardDto c) => c.UniqueId.ToString() == pay.CardUniqueId) ?? (flag ? null : Me.Hand.FirstOrDefault((CardDto c) => c.CardId == pay.CardId)) ?? Seats.SelectMany((PlayerStateDto s) => s.Hand ?? new List<CardDto>()).FirstOrDefault((CardDto c) => c.UniqueId.ToString() == pay.CardUniqueId);
		List<PlayerStateDto> source = (flag ? new List<PlayerStateDto>() : AllianceTeamMates);
		if (_pay == null)
		{
			_pay = new HandPayment
			{
				Key = handKey
			};
		}
		List<ResourceAbilityDto> list = Me.AvailableResourceAbilities ?? new List<ResourceAbilityDto>();
		HashSet<Guid> ownSources = list.Select((ResourceAbilityDto a) => a.SourceCardUniqueId).ToHashSet();
		List<string> only = pay.AllianceCardIds;
		IEnumerable<CardDto> second = source.SelectMany((PlayerStateDto m) => m.Hand ?? new List<CardDto>()).Where(Allowed);
		IEnumerable<ResourceAbilityDto> enumerable2;
		if (only != null)
		{
			IEnumerable<ResourceAbilityDto> enumerable = Enumerable.Empty<ResourceAbilityDto>();
			enumerable2 = enumerable;
		}
		else
		{
			enumerable2 = source.SelectMany((PlayerStateDto m) => m.AvailableResourceAbilities ?? new List<ResourceAbilityDto>());
		}
		IEnumerable<ResourceAbilityDto> source2 = enumerable2;
		HandPayment? pay2 = _pay;
		IEnumerable<CardDto> first;
		if (!flag)
		{
			IEnumerable<CardDto> hand = Me.Hand;
			first = hand;
		}
		else
		{
			first = Me.Hand.Where(Allowed);
		}
		List<CardDto> hand2 = first.Concat(second).ToList();
		IEnumerable<ResourceAbilityDto> first2;
		if (!flag || only == null)
		{
			IEnumerable<ResourceAbilityDto> enumerable = list;
			first2 = enumerable;
		}
		else
		{
			first2 = Enumerable.Empty<ResourceAbilityDto>();
		}
		pay2.Sync(hand2, first2.Concat(source2.Where((ResourceAbilityDto a) => !ownSources.Contains(a.SourceCardUniqueId))).ToList(), target, pay);
		bool Allowed(CardDto c)
		{
			if (only != null)
			{
				return only.Contains(c.UniqueId.ToString());
			}
			return true;
		}
	}

	private void FaceOwnHandIfAsked()
	{
		if (IsSpectator || Me == null || _viewSeat == null || _viewSeat == Me.PlayerId || GameState == null || GameState.IsLocalMultiplayer || (WaitingOnSeat != null && AllianceAsk == null))
		{
			return;
		}
		if (ActivePayment == null && !IsDiscardPhase)
		{
			PendingDecisionDto pendingDecision = GameState.PendingDecision;
			if (pendingDecision == null || !(pendingDecision.DecisionType == "Mulligan"))
			{
				return;
			}
		}
		string text = $"{GameState.PendingDecision?.DecisionId}|{ActivePayment != null}|{IsDiscardPhase}";
		if (!(text == _facedFor))
		{
			_facedFor = text;
			_viewSeat = null;
		}
	}

	private void RaiseTurnBanner()
	{
		if (!IsSpectator)
		{
			_turnBanner = true;
			_turnBannerAt = DateTime.UtcNow;
			_turnBannerLog = LogMark;
			Sounds.TurnStartSound();
			_turnBannerCts?.Cancel();
			HideTurnBannerLater((_turnBannerCts = new CancellationTokenSource()).Token);
		}
	}

	private async Task HideTurnBannerLater(CancellationToken token)
	{
		try
		{
			await Task.Delay(5000, token);
		}
		catch (TaskCanceledException)
		{
			return;
		}
		_turnBanner = false;
		await InvokeAsync((Action)StateHasChanged);
	}

	private void SettleTurnBanner()
	{
		if (!_turnBanner)
		{
			return;
		}
		if (IsActingSeat)
		{
			GameStateSnapshot? gameState = GameState;
			if ((gameState == null || !gameState.GameOver) && (!(LogMark != _turnBannerLog) || !(DateTime.UtcNow - _turnBannerAt > TimeSpan.FromSeconds(1L))))
			{
				return;
			}
		}
		DismissTurnBanner();
	}

	private void DismissTurnBanner()
	{
		_turnBanner = false;
		_turnBannerCts?.Cancel();
	}

	private void FollowActivePlayer()
	{
		if (!_followActive || !Online || IsSpectator || Me == null || GameState?.Players == null)
		{
			return;
		}
		string activePlayerId = GameState.ActivePlayerId;
		bool flag = IsActingSeat || MineToAnswer;
		if (activePlayerId == _followActing && flag == _followWasMine)
		{
			return;
		}
		_followActing = activePlayerId;
		_followWasMine = flag;
		if (flag)
		{
			_viewSeat = null;
		}
		else
		{
			if (activePlayerId == null || !GameState.Players.ContainsKey(activePlayerId))
			{
				return;
			}
			_viewSeat = activePlayerId;
		}
		SyncHandPick();
	}

	private void FollowActiveChanged(bool on)
	{
		_followActive = on;
		_followWasMine = null;
		FollowActivePlayer();
	}

	private void NoteLanded(GameStateSnapshot before)
	{
		if (GameState == null || GameState.TurnNumber < before.TurnNumber)
		{
			return;
		}
		HashSet<Guid> hashSet = new HashSet<Guid>();
		foreach (var (key, p) in GameState.Players)
		{
			if (!before.Players.TryGetValue(key, out PlayerStateDto value))
			{
				continue;
			}
			HashSet<Guid> old = Permanents(value).SelectMany((CardDto c) => c.AttachedCards.Select((CardDto a) => a.UniqueId).Prepend(c.UniqueId)).ToHashSet();
			foreach (CardDto item in Permanents(p))
			{
				if (!old.Contains(item.UniqueId) || item.AttachedCards.Any((CardDto a) =>
				{
					string type = a.Type;
					return ((type == "Upgrade" || type == "Support") ? true : false) && !old.Contains(a.UniqueId);
				}))
				{
					hashSet.Add(item.UniqueId);
				}
			}
		}
		if (hashSet.Count != 0 && hashSet.Count <= 4)
		{
			_justPlayed = _justPlayed.Concat(hashSet).ToHashSet();
			Sounds.PlayCardSound();
			_justPlayedCts?.Cancel();
			ClearJustPlayedLater((_justPlayedCts = new CancellationTokenSource()).Token);
		}
		static IEnumerable<CardDto> Permanents(PlayerStateDto playerStateDto2)
		{
			return playerStateDto2.Allies.Concat(playerStateDto2.Supports).Concat(playerStateDto2.Upgrades);
		}
	}

	private async Task ClearJustPlayedLater(CancellationToken token)
	{
		try
		{
			await Task.Delay(1200, token);
		}
		catch (TaskCanceledException)
		{
			return;
		}
		_justPlayed = new HashSet<Guid>();
		await InvokeAsync((Action)StateHasChanged);
	}

	private void ToggleHandPick(CardDto c)
	{
		if (!_handPicked.Remove(c.UniqueId))
		{
			_handPicked.Add(c.UniqueId);
		}
	}

	private void ExplainBlockedPick(CardDto card)
	{
		string text = ActiveHandPick?.Why(card);
		if (text != null && text.Length > 0)
		{
			Toast.ShowInfo(text, card.Name);
		}
	}

	private HandPick MulliganPick()
	{
		return new HandPick
		{
			Source = "Setup",
			Prompt = "Keep your opening hand, or pick cards to mulligan",
			Hint = "Most hands are worth keeping. Click a card to swap it out. It is discarded and replaced from your deck, once.",
			Tally = ((_handPicked.Count > 0) ? $"{_handPicked.Count} to mulligan" : null),
			ConfirmLabel = ((_handPicked.Count == 0) ? "Keep this hand" : $"Mulligan {_handPicked.Count}"),
			CanConfirm = true,
			OnConfirm = EventCallback.Factory.Create((object)this, (Func<Task>)ConfirmHandMulligan),
			Picked = (CardDto c) => _handPicked.Contains(c.UniqueId),
			Why = NotInHand,
			Toggle = EventCallback.Factory.Create((object)this, (Action<CardDto>)ToggleHandPick),
			OnBlocked = EventCallback.Factory.Create((object)this, (Action<CardDto>)ExplainBlockedPick)
		};
	}

	private HandPick CardChoiceHandPick()
	{
		PendingDecisionDto d = GameState.PendingDecision;
		List<CardChoiceOptionDto> opts = d.CardChoiceOptions ?? new List<CardChoiceOptionDto>();
		bool single = d.MaxSelections <= 1;
		int max = Math.Max(1, d.MaxSelections);
		return new HandPick
		{
			Source = WithChooser(d.SourceCardShortName ?? d.SourceCard?.Name),
			Prompt = (string.IsNullOrWhiteSpace(d.Prompt) ? "Choose a card" : d.Prompt),
			Hint = (single ? "Click the card in your hand." : ((d.MinSelections == max) ? $"Click {max} cards in your hand." : $"Click {d.MinSelections} to {max} cards in your hand.")),
			Tally = (single ? null : $"{_handPicked.Count} of {max} picked"),
			ConfirmLabel = ((_handPicked.Count > 0) ? $"Confirm {_handPicked.Count}" : "Confirm"),
			CanConfirm = (!single && _handPicked.Count >= d.MinSelections),
			OnConfirm = EventCallback.Factory.Create((object)this, (Func<Task>)ConfirmHandCardChoice),
			CancelLabel = ((!d.AllowCancel) ? (d.AllowPass ? "Pass" : null) : ((opts.Count > 0 && opts.All((CardChoiceOptionDto o) =>
			{
				Dictionary<string, int> resourceValues = o.ResourceValues;
				return resourceValues != null && resourceValues.Count > 0;
			})) ? "Spend none" : "Cancel")),
			OnCancel = EventCallback.Factory.Create(this, () => OnCardChoiceSelected.InvokeAsync(d.AllowCancel ? "cancel" : "pass")),
			Picked = (CardDto c) => _handPicked.Contains(c.UniqueId),
			Why = (CardDto c) => (ChoiceFor(c) != null) ? null : "not one of the choices",
			Toggle = EventCallback.Factory.Create(this, async (CardDto c) =>
			{
				string text = ChoiceFor(c);
				if (text != null)
				{
					if (single)
					{
						await OnCardChoiceSelected.InvokeAsync(text);
					}
					else if (!_handPicked.Remove(c.UniqueId) && _handPicked.Count < max)
					{
						_handPicked.Add(c.UniqueId);
					}
				}
			}),
			OnBlocked = EventCallback.Factory.Create((object)this, (Action<CardDto>)ExplainBlockedPick)
		};
		string? ChoiceFor(CardDto c)
		{
			return opts.FirstOrDefault((CardChoiceOptionDto o) =>
			{
				CardDto card = o.Card;
				return card != null && card.UniqueId == c.UniqueId;
			})?.ChoiceId;
		}
	}

	private Task ConfirmHandCardChoice()
	{
		List<CardChoiceOptionDto> opts = GameState?.PendingDecision?.CardChoiceOptions ?? new List<CardChoiceOptionDto>();
		List<string> values = (from id in _handPicked
			select opts.FirstOrDefault((CardChoiceOptionDto o) =>
			{
				CardDto card = o.Card;
				return card != null && card.UniqueId == id;
			})?.ChoiceId into id
			where !string.IsNullOrEmpty(id)
			select id).ToList();
		return OnCardChoiceSelected.InvokeAsync(string.Join(",", values));
	}

	public static string DiscardOptionalHint(int held, int limit)
	{
		if (held < limit)
		{
			return $"You have {held} {((held == 1) ? "card" : "cards")}. Click any you want to discard first, or draw now.";
		}
		return $"Your hand is at its size of {limit}. Click any card you want to discard first, or draw now.";
	}

	private HandPick DiscardPick()
	{
		int num = Me.Hand.Count((CardDto c) => !c.IsPhantom && !c.IgnoreForHandSize);
		int num2 = Math.Max(0, num - HandSizeLimit);
		return new HandPick
		{
			Source = "End of turn",
			Prompt = ((num2 > 0) ? $"Discard down to {HandSizeLimit}" : ((num < HandSizeLimit) ? $"Draw {HandSizeLimit - num} back up to {HandSizeLimit}" : "Nothing to discard")),
			Hint = ((num2 > 0) ? $"{num} in hand, {HandSizeLimit} allowed. Pick {num2} to discard, then draw back up." : DiscardOptionalHint(num, HandSizeLimit)),
			Tally = ((num2 > 0) ? $"{_handPicked.Count} of {num2} picked" : null),
			ConfirmLabel = ((_handPicked.Count == 0) ? "Draw back up" : $"Discard {_handPicked.Count} and draw up"),
			CanConfirm = (_handPicked.Count >= num2),
			OnConfirm = EventCallback.Factory.Create((object)this, (Func<Task>)ConfirmHandDiscard),
			Picked = (CardDto c) => _handPicked.Contains(c.UniqueId),
			Why = NotInHand,
			Toggle = EventCallback.Factory.Create((object)this, (Action<CardDto>)ToggleHandPick),
			OnBlocked = EventCallback.Factory.Create((object)this, (Action<CardDto>)ExplainBlockedPick)
		};
	}

	private static string? NotInHand(CardDto c)
	{
		if (!c.IsPhantom)
		{
			return null;
		}
		return "in your discard pile, not your hand";
	}

	private HandPick PaymentPick()
	{
		HandPayment p = _pay;
		PendingCardPaymentDto activePayment = ActivePayment;
		return new HandPick
		{
			Source = activePayment.CardName,
			Prompt = ((activePayment.Contributed > 0) ? $"Pay {p.Need} more to play {activePayment.CardName}" : $"Pay {activePayment.CurrentCost} to play {activePayment.CardName}"),
			Hint = PayHint(activePayment, p) + AllianceNote(activePayment),
			Tally = p.Tally,
			Meter = (p.Paid, p.Need),
			Spent = p.PaidByType,
			SpentBonus = p.PaidBonus,
			Needs = p.RequirementNote,
			NeedsMet = p.RequirementMet,
			ConfirmLabel = "Play " + activePayment.CardName,
			CanConfirm = p.Ready,
			OnConfirm = EventCallback.Factory.Create(this, () => PayForCard(p.Answer())),
			CancelLabel = "Cancel",
			OnCancel = EventCallback.Factory.Create((object)this, (Func<Task>)CancelPayment),
			Subject = p.Target?.UniqueId,
			Picked = (CardDto c) => p.IsPicked(c.UniqueId),
			Why = (CardDto c) => p.Why(c),
			Worth = (CardDto c) => p.Value(c),
			Boosted = (CardDto c) => p.IsBoosted(c),
			Toggle = EventCallback.Factory.Create(this, (CardDto c) =>
			{
				p.Toggle(c.UniqueId);
			}),
			OnBlocked = EventCallback.Factory.Create((object)this, (Action<CardDto>)ExplainBlockedPick),
			Pool = PaymentPool(p),
			TogglePool = EventCallback.Factory.Create(this, (SpendableSource s) =>
			{
				TogglePaymentPool(p, s);
			})
		};
	}

	private List<SpendableSource> PaymentPool(HandPayment p)
	{
		HashSet<Guid> mine = new HashSet<Guid>(Me?.Hand?.Select((CardDto c) => c.UniqueId) ?? Enumerable.Empty<Guid>());
		HashSet<string> myAbilities = new HashSet<string>((Me?.AvailableResourceAbilities ?? new List<ResourceAbilityDto>()).Select((ResourceAbilityDto a) => a.Key));
		List<SpendableSource> list = (from a in p.Abilities
			where myAbilities.Contains(a.Key)
			select FromAbility(a, null)).ToList();
		if (p.Hand.Any((CardDto c) => !mine.Contains(c.UniqueId)) || p.Abilities.Any((ResourceAbilityDto a) => !myAbilities.Contains(a.Key)))
		{
			foreach (PlayerStateDto mate in AllianceTeamMates)
			{
				string group = mate.PlayerName + " · " + mate.HeroName;
				list.AddRange(from c in mate.Hand ?? new List<CardDto>()
					where !c.IsPhantom && p.Hand.Any((CardDto h) => h.UniqueId == c.UniqueId)
					select new SpendableSource
					{
						Key = c.UniqueId.ToString(),
						Name = c.Name,
						ImageUrl = c.ImageUrl,
						Detail = (p.Why(c) ?? ("from " + mate.HeroName + "'s hand")),
						Worth = p.Value(c),
						Boosted = p.IsBoosted(c),
						Usable = p.CanPick(c),
						Picked = p.IsPicked(c.UniqueId),
						Group = @group
					});
				list.AddRange(from a in mate.AvailableResourceAbilities ?? new List<ResourceAbilityDto>()
					where p.Abilities.Any((ResourceAbilityDto pa) => pa.Key == a.Key)
					select FromAbility(a, @group));
			}
		}
		return list;
		SpendableSource FromAbility(ResourceAbilityDto a, string? text)
		{
			return new SpendableSource
			{
				Key = a.Key,
				Name = a.SourceCardName,
				ImageUrl = a.ImageUrl,
				Detail = HandPayment.Detail(a),
				Worth = p.Value(a),
				Boosted = p.IsBoosted(a),
				Usable = p.CanUse(a),
				Picked = p.IsPicked(a),
				Group = text
			};
		}
	}

	private static void TogglePaymentPool(HandPayment p, SpendableSource s)
	{
		if (Guid.TryParse(s.Key, out var cardId) && p.Hand.Any((CardDto c) => c.UniqueId == cardId))
		{
			p.Toggle(cardId);
			return;
		}
		ResourceAbilityDto resourceAbilityDto = p.Abilities.FirstOrDefault((ResourceAbilityDto a) => a.Key == s.Key);
		if (resourceAbilityDto != null)
		{
			p.Toggle(resourceAbilityDto);
		}
	}

	private string AllianceNote(PendingCardPaymentDto pay)
	{
		if (!pay.Alliance)
		{
			return "";
		}
		if (pay.AllianceCardIds != null)
		{
			GameStateSnapshot? gameState = GameState;
			if (gameState != null && gameState.IsLocalMultiplayer)
			{
				return " A team-mate's The Defenders can help pay. It's beside your hand.";
			}
		}
		GameStateSnapshot? gameState2 = GameState;
		if (gameState2 != null && gameState2.IsLocalMultiplayer)
		{
			return " Alliance: your team-mates' cards and abilities can help pay - they are beside your hand.";
		}
		if (pay.AllianceCardIds != null)
		{
			return " The Defenders: " + string.Join(" · ", pay.AllianceSeats.Select((AllianceSeatDto s) =>
			{
				string result = (s.Answered ? ((s.Amount > 0) ? $"{s.HeroName} offered {s.Amount}" : (s.HeroName + " passed")) : (s.HeroName + " is deciding"));
				return result;
			})) + ".";
		}
		IEnumerable<string> values = pay.AllianceSeats.Select((AllianceSeatDto s) =>
		{
			string result = (s.Answered ? ((s.Amount > 0) ? $"{s.HeroName} offered {s.Amount}" : (s.HeroName + " passed")) : (s.HeroName + " is deciding"));
			return result;
		});
		return " Alliance: " + string.Join(" · ", values) + ".";
	}

	private HandPick AllianceOfferPick()
	{
		HandPayment p = _pay;
		PendingCardPaymentDto pay = ActivePayment;
		PlayerStateDto playerStateDto = Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == pay.PayerPlayerNumber);
		string value = ((playerStateDto == null) ? "A team-mate" : (playerStateDto.PlayerName + " (" + playerStateDto.HeroName + ")"));
		string value2 = ((pay.Contributed > 0) ? $", {pay.Contributed} already offered" : "");
		return new HandPick
		{
			Source = pay.CardName,
			Prompt = ((pay.AllianceCardIds == null) ? ("Alliance: help pay for " + pay.CardName + "?") : ("Spend The Defenders on " + pay.CardName + "?")),
			Hint = ((pay.AllianceCardIds == null) ? $"{value} is paying {pay.CurrentCost}{value2}. Click cards in your hand to offer them, or pass. Nothing is spent unless they play it." : $"{value} is paying {pay.CurrentCost}{value2}. The Defenders can pay for a Defender team-mate. Click it to offer it, or pass. Nothing is spent unless they play the card."),
			Tally = (p.AnyPicked ? $"{p.Paid} offered" : null),
			Spent = (p.AnyPicked ? p.PaidByType : null),
			ConfirmLabel = (p.AnyPicked ? $"Offer {p.Paid}" : "Offer"),
			CanConfirm = p.AnyPicked,
			OnConfirm = EventCallback.Factory.Create(this, () => SendAllianceOffer(p.Answer())),
			CancelLabel = "Pass",
			OnCancel = EventCallback.Factory.Create(this, () => SendAllianceOffer(new List<string>())),
			Picked = (CardDto c) => p.IsPicked(c.UniqueId),
			Why = (CardDto c) => p.Why(c),
			Worth = (CardDto c) => p.Value(c),
			Boosted = (CardDto c) => p.IsBoosted(c),
			Toggle = EventCallback.Factory.Create(this, (CardDto c) =>
			{
				p.Toggle(c.UniqueId);
			}),
			OnBlocked = EventCallback.Factory.Create((object)this, (Action<CardDto>)ExplainBlockedPick),
			Pool = PaymentPool(p),
			TogglePool = EventCallback.Factory.Create(this, (SpendableSource s) =>
			{
				TogglePaymentPool(p, s);
			})
		};
	}

	private Task SendAllianceOffer(List<string> ids)
	{
		return Submit(new PlayerAction
		{
			ActionType = "AllianceContribute",
			ResourceCardIds = ids
		});
	}

	private HandPick ResourcePick()
	{
		ResourceDemand demand = _demand;
		PendingDecisionDto d = GameState.PendingDecision;
		HashSet<Guid> inHand = new HashSet<Guid>(Me.Hand.Select((CardDto c) => c.UniqueId));
		return new HandPick
		{
			Source = WithChooser(d.SourceCardShortName ?? d.SourceCard?.Name ?? "Cost"),
			Prompt = (string.IsNullOrWhiteSpace(d.Prompt) ? "Spend resources" : d.Prompt),
			Hint = demand.Owed(),
			Tally = $"{demand.PickedValue} of {demand.Requirements.Total} picked",
			ConfirmLabel = ((demand.PickedValue > 0) ? $"Spend {demand.PickedValue}" : (d.AllowCancel ? "Pay nothing" : "Spend")),
			CanConfirm = demand.Covered,
			OnConfirm = EventCallback.Factory.Create(this, () => OnCardChoiceSelected.InvokeAsync((demand.Picked.Count == 0 && d.AllowCancel) ? "cancel" : demand.Answer())),
			CancelLabel = (d.AllowCancel ? "Cancel" : (d.AllowPass ? "Pass" : null)),
			OnCancel = EventCallback.Factory.Create(this, () => OnCardChoiceSelected.InvokeAsync(d.AllowCancel ? "cancel" : "pass")),
			Picked = (CardDto c) =>
			{
				CardChoiceOptionDto cardChoiceOptionDto = OptionFor(c);
				return cardChoiceOptionDto != null && demand.IsPicked(cardChoiceOptionDto.ChoiceId);
			},
			Why = (CardDto c) =>
			{
				CardChoiceOptionDto cardChoiceOptionDto = OptionFor(c);
				return (cardChoiceOptionDto == null) ? "cannot pay this cost" : demand.Blocked(cardChoiceOptionDto.ChoiceId);
			},
			Worth = (CardDto c) =>
			{
				CardChoiceOptionDto cardChoiceOptionDto = OptionFor(c);
				return (cardChoiceOptionDto == null) ? ((int?)null) : new int?(demand.Total(cardChoiceOptionDto));
			},
			Toggle = EventCallback.Factory.Create(this, (CardDto c) =>
			{
				CardChoiceOptionDto cardChoiceOptionDto = OptionFor(c);
				if (cardChoiceOptionDto != null)
				{
					demand.Toggle(cardChoiceOptionDto.ChoiceId);
				}
			}),
			OnBlocked = EventCallback.Factory.Create((object)this, (Action<CardDto>)ExplainBlockedPick),
			Pool = demand.Options.Where((CardChoiceOptionDto o) => o.Card == null || !inHand.Contains(o.Card.UniqueId)).Select((CardChoiceOptionDto o) =>
			{





				CardDto card = o.Card;
				bool flag = card != null;
				if (flag)
				{
					bool flag2;
					switch (card.Type)
					{
					case "Hero":
					case "AlterEgo":
					case "Identity":
						flag2 = true;
						break;
					default:
						flag2 = false;
						break;
					}
					flag = flag2;
				}
return new SpendableSource { Key = o.ChoiceId,
Name = (flag ? o.Description : (o.Card?.Name ?? o.Description)),
ImageUrl = o.Card?.ImageUrl,
Detail = o.Description,
Worth = demand.Total(o),
Usable = demand.Blocked(o.ChoiceId) == null,
Picked = demand.IsPicked(o.ChoiceId),
};
			}).ToList(),
			TogglePool = EventCallback.Factory.Create(this, (SpendableSource s) =>
			{
				demand.Toggle(s.Key);
			})
		};
		CardChoiceOptionDto? OptionFor(CardDto c)
		{
			return demand.Options.FirstOrDefault((CardChoiceOptionDto o) =>
			{
				CardDto card = o.Card;
				return card != null && card.UniqueId == c.UniqueId;
			});
		}
	}

	private static string PayHint(PendingCardPaymentDto pay, HandPayment p)
	{
		string text;
		if (pay.OriginalCost > pay.CurrentCost)
		{
			text = $" Reduced from {pay.OriginalCost}.";
		}
		else
		{
			text = ((pay.OriginalCost < pay.CurrentCost) ? $" Increased from {pay.OriginalCost}." : "");
		}
		CardDto cardDto = ((p.Target == null) ? null : p.Hand.FirstOrDefault((CardDto c) => !string.IsNullOrEmpty(c.ForOther) && c.OtherAmount > 0 && ResourceValue.Matches(p.Target, c.ForOther)));
		string text2 = ((cardDto == null) ? "" : $" {cardDto.Name} is worth {cardDto.OtherAmount} here.");
		List<string> list = (from a in p.Abilities.Where(p.CanUse)
			select a.SourceCardName into n
			where !string.IsNullOrEmpty(n)
			select n).Distinct().ToList();
		string? text3;
		if (list.Count != 0)
		{
			text3 = ((list.Count <= 2) ? ("Click the cards in your hand, or " + string.Join(" or ", list) + " in play, to spend them.") : "Click the cards in your hand, or a card in play that makes resources, to spend them.");
		}
		else
		{
			text3 = "Click the cards in your hand to spend them.";
		}
		return text3 + text + text2;
	}

	private Task ConfirmHandMulligan()
	{
		return OnMulligan.InvokeAsync(_handPicked.Select((Guid g) => g.ToString()).ToList());
	}

	private Task ConfirmHandDiscard()
	{
		return ResolveDiscardPhase(_handPicked.Select((Guid g) => g.ToString()).ToList());
	}

	private static bool IsVillainPhase(string? phase)
	{
		return phase?.Contains("Villain", StringComparison.OrdinalIgnoreCase) ?? false;
	}

	private void HoldForPhaseBeat()
	{
		string text = GameState?.CurrentPhase;
		if (string.IsNullOrEmpty(text) || text == _beatPhase)
		{
			return;
		}
		bool flag = _beatPhase == null;
		string beatPhase = _beatPhase;
		_beatPhase = text;
		if (!flag)
		{
			GameStateSnapshot? gameState = GameState;
			if ((gameState == null || !gameState.GameOver) && IsVillainPhase(text) && !IsVillainPhase(beatPhase) && _motionOn)
			{
				_beatHold?.Cancel();
				_beatHold = new CancellationTokenSource();
				_holdingBeat = true;
				ReleaseBeatHold(_beatHold.Token);
			}
		}
	}

	private async Task ReleaseBeatHold(CancellationToken token)
	{
		try
		{
			await Task.Delay(750, token);
		}
		catch (TaskCanceledException)
		{
			return;
		}
		_holdingBeat = false;
		StateHasChanged();
	}

	private void TogglePeekLatch()
	{
		SetPeekLatch(!_peekLatched);
	}

	private void SetPeekLatch(bool on)
	{
		_peekLatched = on;
		Js("mcPeek.latch", on);
	}

	private void SetPeekHold(bool on)
	{
		Js("mcPeek.hold", on);
	}

	private void ToggleZoomMode()
	{
		SetZoomMode(!_zoomMode);
	}

	private void SetZoomMode(bool on)
	{
		_zoomMode = on;
		if (_peekRef == null)
		{
			_peekRef = DotNetObjectReference.Create(_peek);
		}
		Js("mcZoom.set", on, _peekRef);
	}

	private void ScrollToHand()
	{
		Js("eval", "(()=>{const h=document.querySelector('.hand');if(!h)return;const b=document.querySelector('.board__table > .board__bar');h.style.scrollMarginBottom=(b&&getComputedStyle(b).position==='sticky'?b.offsetHeight:0)+'px';h.scrollIntoView({block:'end',behavior:'smooth'});})()");
	}

	private RenderFragment SeeBoardControl()
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(1314, "span");
			__builder2.AddAttribute(1315, "class", "tpanel__peekrow");
			__builder2.OpenElement(1316, "button");
			__builder2.AddAttribute(1317, "type", "button");
			__builder2.AddAttribute(1318, "class", "btn btn--quiet btn--sm " + (_peekLatched ? "is-peeking" : null));
			__builder2.AddAttribute(1319, "onpointerdown", EventCallback.Factory.Create((object)this, (Action<PointerEventArgs>)PeekPress));
			__builder2.AddEventStopPropagationAttribute(1320, "onpointerdown", value: true);
			__builder2.OpenComponent<Glyph>(1321);
			__builder2.AddComponentParameter(1322, "Name", "eye");
			__builder2.AddComponentParameter(1323, "Size", RuntimeHelpers.TypeCheck(16));
			__builder2.CloseComponent();
			__builder2.AddMarkupContent(1324, "\n                ");
			RenderTreeBuilder renderTreeBuilder = __builder2;
			string textContent = ((!_peekLatched) ? "See board" : ((!Spotlight) ? "Show panel" : (WatchingPhase ? "Back to the villain phase" : "Back to the question")));
			renderTreeBuilder.AddContent(1325, textContent);
			__builder2.CloseElement();
			if (!_peekLatched)
			{
				__builder2.AddMarkupContent(1326, "<span class=\"t-tiny peek-hold__key\">or hold <kbd class=\"kbd\">Alt</kbd></span>");
			}
			__builder2.CloseElement();
		};
	}

	private void PeekPress(PointerEventArgs e)
	{
		if (e.PointerType == "touch" || Spotlight)
		{
			TogglePeekLatch();
		}
		else
		{
			SetPeekHold(on: true);
		}
	}

	private void Js(string fn, params object?[] args)
	{
		try
		{
			JS.InvokeVoidAsync(fn, args);
		}
		catch
		{
		}
	}

	private BoardTargeting BuildPromptTargeting()
	{
		_defendButtons = new List<DefenderOptionDto>();
		_defendingOnBoard = false;
		PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
		if (pendingDecisionDto == null)
		{
			return BoardTargeting.None;
		}
		if (GameState.PendingAcknowledgment != null)
		{
			return BoardTargeting.None;
		}
		if (pendingDecisionDto.DecisionType == "DefendDecision")
		{
			return BuildDefendTargeting(pendingDecisionDto);
		}
		if (pendingDecisionDto.DecisionType != "CardChoice")
		{
			return BoardTargeting.None;
		}
		if (pendingDecisionDto.MaxSelections > 1)
		{
			return BoardTargeting.None;
		}
		if ((pendingDecisionDto.ResourceRequirements?.Total ?? 0) > 1)
		{
			return BoardTargeting.None;
		}
		List<CardChoiceOptionDto> cardChoiceOptions = pendingDecisionDto.CardChoiceOptions;
		if (cardChoiceOptions == null || cardChoiceOptions.Count == 0)
		{
			return BoardTargeting.None;
		}
		if (cardChoiceOptions.Any((CardChoiceOptionDto o) => o.Card == null))
		{
			return BoardTargeting.None;
		}
		HashSet<string> hashSet = BoardIds();
		List<(string, string)> list = new List<(string, string)>();
		foreach (CardChoiceOptionDto item in cardChoiceOptions)
		{
			List<string> list2 = IdsOf(item.Card).Where(hashSet.Contains).ToList();
			if (list2.Count == 0)
			{
				return BoardTargeting.None;
			}
			foreach (string item2 in list2)
			{
				list.Add((item2, item.ChoiceId));
			}
		}
		return BoardTargeting.FromMap(list, pendingDecisionDto.Prompt, "Click the highlighted card on the table.", async (string choiceId) =>
		{
			await OnCardChoiceSelected.InvokeAsync(choiceId);
		}, pendingDecisionDto.AllowCancel || pendingDecisionDto.AllowPass);
	}

	private BoardTargeting BuildDefendTargeting(PendingDecisionDto d)
	{
		if (d.DefenderSelected || IsSpectator || Me == null)
		{
			return BoardTargeting.None;
		}
		if (Online && d.OwnerPlayerNumber > 0 && d.OwnerPlayerNumber != Me.PlayerNumber)
		{
			return BoardTargeting.None;
		}
		PlayerStateDto playerStateDto = ((d.OwnerPlayerNumber > 0) ? Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == d.OwnerPlayerNumber) : null) ?? Me;
		HashSet<string> hashSet = BoardIds();
		List<(string, string)> list = new List<(string, string)>();
		List<DefenderOptionDto> list2 = new List<DefenderOptionDto>();
		foreach (DefenderOptionDto option in d.Options)
		{
			string text = (string.IsNullOrEmpty(option.Id) ? option.DefenderId : option.Id);
			if (string.IsNullOrEmpty(text))
			{
				continue;
			}
			bool flag = option.Type.Equals("Identity", StringComparison.OrdinalIgnoreCase) || option.Type.Equals("Hero", StringComparison.OrdinalIgnoreCase);
			bool flag2 = option.Type.Equals("Ally", StringComparison.OrdinalIgnoreCase);
			if (option.IsOtherPlayer || !(flag | flag2))
			{
				list2.Add(option);
			}
			else
			{
				if (!option.CanDefend)
				{
					continue;
				}
				if (flag)
				{
					if (!string.IsNullOrEmpty(playerStateDto.IdentityCardId))
					{
						list.Add((playerStateDto.IdentityCardId, text));
					}
					if (playerStateDto.IdentityUniqueId != Guid.Empty)
					{
						list.Add((playerStateDto.IdentityUniqueId.ToString(), text));
					}
					list2.Add(option);
				}
				else if (hashSet.Contains(text))
				{
					list.Add((text, text));
					list2.Add(option);
				}
				else
				{
					list2.Add(option);
				}
			}
		}
		if (list.Count == 0)
		{
			return BoardTargeting.None;
		}
		_defendButtons = list2;
		_defendingOnBoard = true;
		return BoardTargeting.FromMap(list, DefendCaption(d), DefendBoardHint(d), async (string id) =>
		{
			await OnDefenderSelected.InvokeAsync(id);
		}, canCancel: false);
	}

	private async Task TakeTheHit()
	{
		DefenderOptionDto takeHitOption = TakeHitOption;
		if (takeHitOption != null)
		{
			await OnDefenderSelected.InvokeAsync(string.IsNullOrEmpty(takeHitOption.Id) ? takeHitOption.DefenderId : takeHitOption.Id);
		}
	}

	private string DefendOptionLabel(DefenderOptionDto o)
	{
		PlayerStateDto playerStateDto = ((Seats.Count > 1) ? Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == AttackedSeat) : null);
		if (o.Type.Equals("None", StringComparison.OrdinalIgnoreCase) && playerStateDto != null)
		{
			string text = GameState?.PendingDecision?.TargetName;
			return (string.IsNullOrEmpty(text) ? playerStateDto.HeroName : text) + " takes the hit";
		}
		if (Spotlight && o.Type.Equals("None", StringComparison.OrdinalIgnoreCase))
		{
			return "Take the damage";
		}
		string text2;
		if (string.IsNullOrEmpty(o.Name))
		{
			text2 = ((!string.IsNullOrEmpty(o.DefenderName)) ? o.DefenderName : "Take the hit");
		}
		else
		{
			text2 = o.Name;
		}
		if (!o.IsOtherPlayer && (o.Type.Equals("Identity", StringComparison.OrdinalIgnoreCase) || o.Type.Equals("Hero", StringComparison.OrdinalIgnoreCase)))
		{
			return "Defend with " + text2;
		}
		if (!o.IsOtherPlayer && o.Type.Equals("Ally", StringComparison.OrdinalIgnoreCase))
		{
			return "Defend with " + text2;
		}
		if (!o.IsOtherPlayer || string.IsNullOrEmpty(o.OwnerName))
		{
			return text2;
		}
		bool flag = o.Type.Equals("Identity", StringComparison.OrdinalIgnoreCase) || text2 == o.OwnerName;
		if (Online)
		{
			if (o.CannotDefendReason == "declined")
			{
				return o.OwnerName + " declined";
			}
			if (!flag)
			{
				return "Ask " + o.OwnerName + " to defend with " + text2;
			}
			return "Ask " + o.OwnerName + " to defend";
		}
		if (!flag)
		{
			return text2 + " (" + o.OwnerName + ") steps in";
		}
		return o.OwnerName + " steps in";
	}

	private void OnPrefsChanged()
	{
		InvokeAsync(async () =>
		{
			StateHasChanged();
			await AnswerFromPrefs();
		});
	}

	private async Task AnswerFromPrefs()
	{
		PendingDecisionDto myResponseWindow = MyResponseWindow;
		if (myResponseWindow == null || (Playback?.Active ?? false) || _autoAnswered == myResponseWindow.DecisionId)
		{
			return;
		}
		List<InterruptOptionDto> list = myResponseWindow.InterruptOptions.Where((InterruptOptionDto o) => !o.IsForced).ToList();
		if (list.Count == 0)
		{
			return;
		}
		InterruptOptionDto interruptOptionDto = list.FirstOrDefault((InterruptOptionDto o) => ResponsePrefs.Rememberable(o) && Prefs.Get(o) == "always");
		if (interruptOptionDto != null)
		{
			_autoAnswered = myResponseWindow.DecisionId;
			Toast.ShowInfo(interruptOptionDto.SourceCardName + ": used, as you set it to Always. Change it in Settings.", "Remembered answer");
			await OnInterruptSelected.InvokeAsync(new InterruptDecision
			{
				InterruptId = interruptOptionDto.InterruptId,
				SourceCardId = interruptOptionDto.SourceCardId,
				ResourceCardIds = new List<string>(),
				ResourceAbilityIds = new List<string>()
			});
		}
		else if (myResponseWindow.InterruptOptions.All((InterruptOptionDto o) => !o.IsForced && Prefs.Get(o) == "never"))
		{
			_autoAnswered = myResponseWindow.DecisionId;
			Toast.ShowInfo("Skipped " + string.Join(", ", list.Select((InterruptOptionDto o) => o.SourceCardName)) + ", as you set it to Never. Change it in Settings.", "Remembered answer");
			await OnInterruptSelected.InvokeAsync(new InterruptDecision());
		}
	}

	private string? SpotDefendOutcome(DefenderOptionDto o)
	{
		if (o.CanDefend)
		{
			PendingDecisionDto panelDecision = PanelDecision;
			if (panelDecision != null && panelDecision.DecisionType == "DefendDecision")
			{
				int? incomingDamage = panelDecision.IncomingDamage;
				if (incomingDamage.HasValue)
				{
					int valueOrDefault = incomingDamage.GetValueOrDefault();
					bool flag = o.Type.Equals("None", StringComparison.OrdinalIgnoreCase);
					int num = ((!flag) ? Math.Max(o.DefenseValue, o.Defense) : 0);
					if (o.HasTough)
					{
						return "tough takes the damage";
					}
					if (PanelDecision.PendingBoostCount <= 0)
					{
						int num2 = ((o.CurrentHealth > 0) ? o.CurrentHealth : o.Health);
						int num3 = Math.Max(0, valueOrDefault - num);
						if (num2 <= 0)
						{
							if (flag)
							{
								return $"{num3} damage";
							}
							return $"DEF {num}, {num3} damage";
						}
						int num4 = num2 - num3;
						if (num4 <= 0)
						{
							return $"health {num2} → defeated";
						}
						return $"health {num2} → {num4}";
					}
					return $"takes {Math.Max(0, valueOrDefault - num)} + boost";
				}
			}
		}
		return null;
	}

	private static bool IsCharacterOnBoard(string? type)
	{
		if (type != null)
		{
			if (!type.Equals("Villain", StringComparison.OrdinalIgnoreCase) && !type.Equals("Minion", StringComparison.OrdinalIgnoreCase) && !type.Equals("Hero", StringComparison.OrdinalIgnoreCase))
			{
				return type.Equals("AlterEgo", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
		return false;
	}

	private static int StepTrailIndex(string? step)
	{
		if (step == null)
		{
			return 0;
		}
		if (step.Contains("Threat", StringComparison.OrdinalIgnoreCase))
		{
			return 0;
		}
		if (step.Contains("Minion", StringComparison.OrdinalIgnoreCase))
		{
			return 2;
		}
		if (step.Contains("Encounter", StringComparison.OrdinalIgnoreCase))
		{
			return 3;
		}
		if (step.Contains("Complete", StringComparison.OrdinalIgnoreCase))
		{
			return 4;
		}
		return 1;
	}

	private RenderFragment HandStrip()
	{
		HandPick pick = ActiveHandPick;
		if (pick == null)
		{
			return (RenderTreeBuilder _) =>
			{
			};
		}
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenComponent<TablePanel>(1327);
			__builder2.AddComponentParameter(1328, "Strip", RuntimeHelpers.TypeCheck(value: true));
			__builder2.AddComponentParameter(1329, "Class", RuntimeHelpers.TypeCheck(PromptHue));
			__builder2.AddComponentParameter(1330, "Eyebrow", RuntimeHelpers.TypeCheck(pick.Source ?? PanelPhase));
			__builder2.AddComponentParameter(1331, "Title", RuntimeHelpers.TypeCheck(pick.Prompt));
			__builder2.AddComponentParameter(1332, "Lines", RuntimeHelpers.TypeCheck(string.IsNullOrEmpty(pick.Hint) ? new List<string>() : new List<string> { pick.Hint }));
			__builder2.AddAttribute(1333, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				if (Spotlight)
				{
					(int, int)? meter = pick.Meter;
					if (meter.HasValue)
					{
						(int, int) valueOrDefault = meter.GetValueOrDefault();
						if (valueOrDefault.Item2 > 0)
						{
							renderTreeBuilder.OpenElement(1334, "span");
							renderTreeBuilder.AddAttribute(1335, "class", "spot-meter");
							renderTreeBuilder.AddAttribute(1336, "role", "meter");
							renderTreeBuilder.AddAttribute(1337, "aria-valuemin", "0");
							renderTreeBuilder.AddAttribute(1338, "aria-valuemax", valueOrDefault.Item2);
							renderTreeBuilder.AddAttribute(1339, "aria-valuenow", Math.Min(valueOrDefault.Item1, valueOrDefault.Item2));
							renderTreeBuilder.AddAttribute(1340, "aria-label", $"{valueOrDefault.Item1} of {valueOrDefault.Item2} paid");
							for (int i = 0; i < Math.Min(valueOrDefault.Item2, 12); i++)
							{
								renderTreeBuilder.OpenElement(1341, "i");
								renderTreeBuilder.AddAttribute(1342, "class", (i < valueOrDefault.Item1) ? "is-paid" : null);
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.CloseElement();
							CardDto cardDto = Me?.Hand?.FirstOrDefault((CardDto c) =>
							{
								Guid uniqueId = c.UniqueId;
								Guid? subject = pick.Subject;
								return uniqueId == subject;
							});
							if (cardDto != null)
							{
								string text = (string.IsNullOrWhiteSpace(cardDto.AbilityText) ? cardDto.Text : cardDto.AbilityText);
								if (text != null && text.Length > 0)
								{
									renderTreeBuilder.OpenElement(1343, "span");
									renderTreeBuilder.AddAttribute(1344, "class", "spot-bill__does");
									renderTreeBuilder.OpenComponent<RulesText>(1345);
									renderTreeBuilder.AddComponentParameter(1346, "Text", RuntimeHelpers.TypeCheck(text));
									renderTreeBuilder.CloseComponent();
									renderTreeBuilder.CloseElement();
								}
							}
						}
					}
				}
				List<ResourceCount> spent = pick.Spent;
				if (spent != null)
				{
					renderTreeBuilder.OpenComponent<ResourceChips>(1347);
					renderTreeBuilder.AddComponentParameter(1348, "Items", RuntimeHelpers.TypeCheck(spent));
					renderTreeBuilder.AddComponentParameter(1349, "Bonus", RuntimeHelpers.TypeCheck(pick.SpentBonus));
					renderTreeBuilder.CloseComponent();
				}
				if (!string.IsNullOrEmpty(pick.Tally))
				{
					renderTreeBuilder.OpenElement(1350, "span");
					renderTreeBuilder.AddAttribute(1351, "class", "hand__tally t-label");
					renderTreeBuilder.AddContent(1352, pick.Tally);
					renderTreeBuilder.CloseElement();
				}
				string needs = pick.Needs;
				if (needs != null)
				{
					renderTreeBuilder.OpenElement(1353, "span");
					renderTreeBuilder.AddAttribute(1354, "class", "rchips__needs t-small " + (pick.NeedsMet ? "is-met" : ""));
					renderTreeBuilder.AddContent(1355, needs);
					renderTreeBuilder.CloseElement();
				}
				string backout = pick.CancelLabel;
				if (backout != null)
				{
					renderTreeBuilder.OpenComponent<Button>(1356);
					renderTreeBuilder.AddComponentParameter(1357, "Weight", "quiet");
					renderTreeBuilder.AddComponentParameter(1358, "Title", RuntimeHelpers.TypeCheck(pick.CancelTitle));
					renderTreeBuilder.AddComponentParameter(1359, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, pick.OnCancel)));
					renderTreeBuilder.AddComponentParameter(1360, "data-spot-key", Spotlight ? "Esc" : null);
					renderTreeBuilder.AddAttribute(1361, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(1362, backout);
					}));
					renderTreeBuilder.CloseComponent();
				}
				if (Spotlight && pick.Pool.Count > 0)
				{
					renderTreeBuilder.OpenElement(1363, "div");
					renderTreeBuilder.AddAttribute(1364, "class", "spot-paywith");
					foreach (IGrouping<string, SpendableSource> item in from p in pick.Pool
						group p by p.Group)
					{
						renderTreeBuilder.OpenElement(1365, "span");
						renderTreeBuilder.AddAttribute(1366, "class", "spot-paywith__label t-label");
						renderTreeBuilder.AddContent(1367, item.Key ?? "From play");
						renderTreeBuilder.CloseElement();
						foreach (SpendableSource item2 in item)
						{
							SpendableSource s = item2;
							bool flag = s.Usable || s.Picked;
							renderTreeBuilder.OpenElement(1368, "button");
							renderTreeBuilder.AddAttribute(1369, "type", "button");
							renderTreeBuilder.AddAttribute(1370, "class", "spot-paysrc " + (s.Picked ? "is-picked" : "") + " " + (flag ? "" : "is-off"));
							renderTreeBuilder.AddAttribute(1371, "disabled", !flag);
							renderTreeBuilder.AddAttribute(1372, "title", s.Detail);
							renderTreeBuilder.AddAttribute(1373, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => pick.TogglePool.InvokeAsync(s)));
							if (!string.IsNullOrEmpty(s.ImageUrl))
							{
								renderTreeBuilder.OpenElement(1374, "img");
								renderTreeBuilder.AddAttribute(1375, "class", "spot-paysrc__art");
								renderTreeBuilder.AddAttribute(1376, "src", s.ImageUrl);
								renderTreeBuilder.AddAttribute(1377, "alt");
								renderTreeBuilder.AddAttribute(1378, "loading", "lazy");
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.OpenElement(1379, "span");
							renderTreeBuilder.AddAttribute(1380, "class", "spot-paysrc__body");
							renderTreeBuilder.OpenElement(1381, "b");
							renderTreeBuilder.AddContent(1382, s.Name);
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(1383, "\n                                    ");
							renderTreeBuilder.OpenElement(1384, "small");
							renderTreeBuilder.AddContent(1385, s.Detail);
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(1386, "\n                                ");
							renderTreeBuilder.OpenElement(1387, "span");
							renderTreeBuilder.AddAttribute(1388, "class", "spot-paysrc__worth " + (s.Boosted ? "is-boosted" : ""));
							renderTreeBuilder.AddContent(1389, s.Picked ? "✓" : s.Worth.ToString());
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
						}
					}
					renderTreeBuilder.AddMarkupContent(1390, "<span class=\"spot-paywith__label t-label\">From your hand</span>\n                    ");
					renderTreeBuilder.AddMarkupContent(1391, "<span class=\"spot-paywith__hand t-small\">Click cards in your hand below.</span>");
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.OpenComponent<Button>(1392);
				renderTreeBuilder.AddComponentParameter(1393, "Weight", "primary");
				renderTreeBuilder.AddComponentParameter(1394, "Disabled", RuntimeHelpers.TypeCheck(!pick.CanConfirm));
				renderTreeBuilder.AddComponentParameter(1395, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, pick.OnConfirm)));
				renderTreeBuilder.AddComponentParameter(1396, "data-spot-key", Spotlight ? "Enter" : null);
				renderTreeBuilder.AddAttribute(1397, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(1398, SpotConfirmLabel(pick));
				}));
				renderTreeBuilder.CloseComponent();
			}));
			__builder2.CloseComponent();
		};
	}

	private string SpotConfirmLabel(HandPick pick)
	{
		if (Spotlight && !pick.CanConfirm)
		{
			(int, int)? meter = pick.Meter;
			if (meter.HasValue)
			{
				(int, int) valueOrDefault = meter.GetValueOrDefault();
				if (valueOrDefault.Item2 > 0 && valueOrDefault.Item1 < valueOrDefault.Item2)
				{
					return $"Pick {valueOrDefault.Item2 - valueOrDefault.Item1} more";
				}
			}
		}
		return pick.ConfirmLabel;
	}

	private RenderFragment PanelPrompt()
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenComponent<PromptHost>(1399);
			__builder2.AddComponentParameter(1400, "Decision", RuntimeHelpers.TypeCheck(GameState.PendingDecision));
			__builder2.AddComponentParameter(1401, "NumberKeys", RuntimeHelpers.TypeCheck(Spotlight));
			__builder2.AddComponentParameter(1402, "Payment", RuntimeHelpers.TypeCheck(ActivePayment));
			__builder2.AddComponentParameter(1403, "Acknowledgment", RuntimeHelpers.TypeCheck(GameState.PendingAcknowledgment));
			__builder2.AddComponentParameter(1404, "GameOver", RuntimeHelpers.TypeCheck(GameState.GameOver));
			__builder2.AddComponentParameter(1405, "Victory", RuntimeHelpers.TypeCheck(IsVictory));
			__builder2.AddComponentParameter(1406, "ResultMessage", RuntimeHelpers.TypeCheck(GameState.ResultMessage));
			__builder2.AddComponentParameter(1407, "Hand", RuntimeHelpers.TypeCheck(Me?.Hand ?? new List<CardDto>()));
			__builder2.AddComponentParameter(1408, "AttachedPlayables", RuntimeHelpers.TypeCheck(StoredEvents));
			__builder2.AddComponentParameter(1409, "Seats", RuntimeHelpers.TypeCheck(Seats));
			__builder2.AddComponentParameter(1410, "ResourceAbilities", RuntimeHelpers.TypeCheck(Me?.AvailableResourceAbilities ?? new List<ResourceAbilityDto>()));
			__builder2.AddComponentParameter(1411, "DiscardPhase", RuntimeHelpers.TypeCheck(IsDiscardPhase));
			__builder2.AddComponentParameter(1412, "HandSizeLimit", RuntimeHelpers.TypeCheck(HandSizeLimit));
			__builder2.AddComponentParameter(1413, "OnDiscard", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<List<string>, Task>)ResolveDiscardPhase)));
			__builder2.AddComponentParameter(1414, "OnChoice", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnCardChoiceSelected)));
			__builder2.AddComponentParameter(1415, "OnDefender", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnDefenderSelected)));
			__builder2.AddComponentParameter(1416, "OnInterrupt", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnInterruptSelected)));
			__builder2.AddComponentParameter(1417, "OnContinue", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnVillainPhaseContinue)));
			__builder2.AddComponentParameter(1418, "OnAcknowledge", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnAcknowledgmentContinue)));
			__builder2.AddComponentParameter(1419, "OnMulligan", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnMulligan)));
			__builder2.AddComponentParameter(1420, "OnPay", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<List<string>, Task>)PayForCard)));
			__builder2.AddComponentParameter(1421, "OnCancelPayment", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)CancelPayment)));
			__builder2.AddComponentParameter(1422, "OnLightCard", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)LightCard)));
			__builder2.AddComponentParameter(1423, "EngagedWith", new Func<string, string>(EngagedNote));
			__builder2.AddComponentParameter(1424, "CanGoBack", RuntimeHelpers.TypeCheck(CanUndo && WatchingPhase));
			__builder2.AddComponentParameter(1425, "BackTitle", RuntimeHelpers.TypeCheck(BackTitle));
			__builder2.AddComponentParameter(1426, "OnBack", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Undo)));
			__builder2.CloseComponent();
		};
	}

	private RenderFragment WaitingBody(PlayerStateDto waitingOn)
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(1427, "div");
			__builder2.AddAttribute(1428, "class", "waiting");
			__builder2.OpenElement(1429, "span");
			__builder2.AddAttribute(1430, "class", "waiting__dot " + (waitingOn.IsConnected ? "" : "is-off"));
			__builder2.CloseElement();
			__builder2.AddMarkupContent(1431, "\n                        ");
			__builder2.OpenElement(1432, "div");
			PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
			if (pendingDecisionDto != null && pendingDecisionDto.DecisionType == "DefendDecision")
			{
				__builder2.OpenElement(1433, "div");
				__builder2.AddAttribute(1434, "class", "waiting__who");
				__builder2.AddContent(1435, pendingDecisionDto.AttackerName);
				__builder2.AddContent(1436, " attacks ");
				__builder2.AddContent(1437, waitingOn.HeroName);
				__builder2.CloseElement();
				__builder2.AddMarkupContent(1438, "\n                                ");
				__builder2.OpenElement(1439, "div");
				__builder2.AddAttribute(1440, "class", "t-small t-ink-3");
				__builder2.AddContent(1441, "Waiting for ");
				__builder2.AddContent(1442, waitingOn.PlayerName);
				__builder2.AddContent(1443, " to declare a defender or take the hit.");
				__builder2.CloseElement();
			}
			else
			{
				PendingDecisionDto offerOn = GameState?.PendingDecision;
				if (offerOn != null && offerOn.DecisionType == "DefendRequest" && offerOn.DefendRequestIsOffer)
				{
					PlayerStateDto playerStateDto = Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == offerOn.DefendRequestFromPlayerNumber);
					string text = offerOn.Options.FirstOrDefault()?.Name;
					__builder2.OpenElement(1444, "div");
					__builder2.AddAttribute(1445, "class", "waiting__who");
					__builder2.AddContent(1446, offerOn.AttackerName);
					__builder2.AddContent(1447, " attacks ");
					__builder2.AddContent(1448, waitingOn.HeroName);
					__builder2.CloseElement();
					if (!IsSpectator && Me?.PlayerNumber == offerOn.DefendRequestFromPlayerNumber)
					{
						__builder2.OpenElement(1449, "div");
						__builder2.AddAttribute(1450, "class", "t-small t-ink-3");
						__builder2.AddContent(1451, "You offered to defend with ");
						__builder2.AddContent(1452, text ?? "your character");
						__builder2.AddContent(1453, ". Waiting for ");
						__builder2.AddContent(1454, waitingOn.PlayerName);
						__builder2.AddContent(1455, " to accept.");
						__builder2.CloseElement();
						__builder2.AddMarkupContent(1456, "\n                                    ");
						__builder2.OpenComponent<Button>(1457);
						__builder2.AddComponentParameter(1458, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnDefenderSelected.InvokeAsync("request:withdraw"))));
						__builder2.AddAttribute(1459, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(1460, "Withdraw");
						}));
						__builder2.CloseComponent();
					}
					else
					{
						__builder2.OpenElement(1461, "div");
						__builder2.AddAttribute(1462, "class", "t-small t-ink-3");
						__builder2.AddContent(1463, playerStateDto?.HeroName ?? "A team-mate");
						__builder2.AddContent(1464, " offered to defend with ");
						__builder2.AddContent(1465, text ?? "a character");
						__builder2.AddContent(1466, ". Waiting for ");
						__builder2.AddContent(1467, waitingOn.PlayerName);
						__builder2.AddContent(1468, " to answer.");
						__builder2.CloseElement();
					}
				}
				else
				{
					PendingDecisionDto askOn = GameState?.PendingDecision;
					if (askOn != null && askOn.DecisionType == "DefendRequest")
					{
						PlayerStateDto playerStateDto2 = Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == askOn.DefendRequestFromPlayerNumber);
						__builder2.OpenElement(1469, "div");
						__builder2.AddAttribute(1470, "class", "waiting__who");
						__builder2.AddContent(1471, askOn.AttackerName);
						__builder2.AddContent(1472, " attacks ");
						__builder2.AddContent(1473, playerStateDto2?.HeroName ?? "a team-mate");
						__builder2.CloseElement();
						__builder2.AddMarkupContent(1474, "\n                                ");
						__builder2.OpenElement(1475, "div");
						__builder2.AddAttribute(1476, "class", "t-small t-ink-3");
						__builder2.AddContent(1477, "Asked ");
						__builder2.AddContent(1478, waitingOn.PlayerName);
						__builder2.AddContent(1479, " (");
						__builder2.AddContent(1480, waitingOn.HeroName);
						__builder2.AddContent(1481, ") to defend. Waiting for an answer.");
						__builder2.CloseElement();
						if (!IsSpectator && Me?.PlayerNumber == askOn.DefendRequestFromPlayerNumber)
						{
							__builder2.OpenComponent<Button>(1482);
							__builder2.AddComponentParameter(1483, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnDefenderSelected.InvokeAsync("request:withdraw"))));
							__builder2.AddAttribute(1484, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
							{
								renderTreeBuilder.AddContent(1485, "Withdraw the ask");
							}));
							__builder2.CloseComponent();
						}
					}
					else
					{
						__builder2.OpenElement(1486, "div");
						__builder2.AddAttribute(1487, "class", "waiting__who");
						__builder2.AddContent(1488, "Waiting for ");
						__builder2.AddContent(1489, waitingOn.PlayerName);
						__builder2.AddContent(1490, " (");
						__builder2.AddContent(1491, waitingOn.HeroName);
						__builder2.AddContent(1492, ")");
						__builder2.CloseElement();
						if (!string.IsNullOrEmpty(GameState?.PendingDecision?.Prompt))
						{
							__builder2.OpenElement(1493, "div");
							__builder2.AddAttribute(1494, "class", "t-small t-ink-3");
							__builder2.AddContent(1495, waitingOn.HeroName);
							__builder2.AddContent(1496, " is choosing: ");
							__builder2.AddContent(1497, GameState.PendingDecision.Prompt);
							__builder2.CloseElement();
						}
						else if (ActivePayment != null)
						{
							__builder2.AddMarkupContent(1498, "<div class=\"t-small t-ink-3\">Paying for a card</div>");
						}
						else if (IsDiscardPhase)
						{
							__builder2.AddMarkupContent(1499, "<div class=\"t-small t-ink-3\">Discarding down and drawing up. Your turn to draw comes next.</div>");
						}
					}
				}
			}
			if (!waitingOn.IsConnected)
			{
				__builder2.AddMarkupContent(1500, "<div class=\"t-small t-danger\">Lost connection. Their turn passes automatically if they do not return.</div>");
			}
			List<DefenderOptionDto> myDefendOptions = MyDefendOptions;
			if (myDefendOptions != null && myDefendOptions.Count > 0 && GameState.PendingDecision.DefendOfferDeclinedSeats.Contains(Me.PlayerNumber))
			{
				__builder2.OpenElement(1501, "div");
				__builder2.AddAttribute(1502, "class", "t-small t-ink-3");
				__builder2.AddContent(1503, waitingOn.HeroName);
				__builder2.AddContent(1504, " declined your offer to defend.");
				__builder2.CloseElement();
			}
			else
			{
				List<DefenderOptionDto> stepIn = MyDefendOptions;
				if (stepIn != null && stepIn.Count > 0 && _declinedDefend != GameState.PendingDecision.DecisionId)
				{
					__builder2.OpenElement(1505, "div");
					__builder2.AddAttribute(1506, "class", "waiting__stepin");
					__builder2.OpenElement(1507, "div");
					__builder2.AddAttribute(1508, "class", "t-small");
					__builder2.AddContent(1509, "Offer to defend? If ");
					__builder2.AddContent(1510, waitingOn.PlayerName);
					__builder2.AddContent(1511, " accepts, whoever defends becomes the target.");
					__builder2.CloseElement();
					__builder2.AddMarkupContent(1512, "\n                                    ");
					__builder2.OpenElement(1513, "div");
					__builder2.AddAttribute(1514, "class", "prompt__options");
					foreach (DefenderOptionDto item in stepIn)
					{
						DefenderOptionDto opt = item;
						__builder2.OpenElement(1515, "button");
						__builder2.AddAttribute(1516, "type", "button");
						__builder2.AddAttribute(1517, "class", "prompt__option " + ((opt.ImageUrl == null) ? "" : "prompt__option--art"));
						__builder2.AddAttribute(1518, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDefenderSelected.InvokeAsync(opt.Id)));
						__builder2.AddAttribute(1519, "data-peek");
						__builder2.AddAttribute(1520, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, opt.ImageUrl, opt.Name, wide: false)));
						__builder2.AddAttribute(1521, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							_peek.Clear();
						}));
						__builder2.AddAttribute(1522, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(opt.ImageUrl, opt.Name, wide: false, e.PointerType)));
						__builder2.AddAttribute(1523, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
						{
							_peek.EndPress();
						}));
						__builder2.AddAttribute(1524, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
						{
							_peek.EndPress();
						}));
						if (opt.ImageUrl != null)
						{
							__builder2.OpenElement(1525, "img");
							__builder2.AddAttribute(1526, "class", "prompt__option-art");
							__builder2.AddAttribute(1527, "src", opt.ImageUrl);
							__builder2.AddAttribute(1528, "alt");
							__builder2.AddAttribute(1529, "loading", "lazy");
							__builder2.CloseElement();
						}
						__builder2.OpenElement(1530, "span");
						__builder2.AddAttribute(1531, "class", "prompt__option-body");
						__builder2.OpenElement(1532, "span");
						__builder2.AddContent(1533, opt.Name);
						__builder2.CloseElement();
						__builder2.AddMarkupContent(1534, "\n                                                    ");
						__builder2.OpenElement(1535, "small");
						__builder2.AddContent(1536, StepInCost(opt));
						__builder2.CloseElement();
						__builder2.CloseElement();
						__builder2.CloseElement();
					}
					__builder2.OpenElement(1537, "button");
					__builder2.AddAttribute(1538, "type", "button");
					__builder2.AddAttribute(1539, "class", "prompt__option");
					__builder2.AddAttribute(1540, "disabled", _offeredDefend == GameState.PendingDecision.DecisionId);
					__builder2.AddAttribute(1541, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OfferToDefend(stepIn)));
					__builder2.OpenElement(1542, "span");
					__builder2.AddContent(1543, (_offeredDefend == GameState.PendingDecision.DecisionId) ? "Offered in chat" : "Offer in chat");
					__builder2.CloseElement();
					__builder2.CloseElement();
					__builder2.AddMarkupContent(1544, "\n                                        ");
					__builder2.OpenElement(1545, "button");
					__builder2.AddAttribute(1546, "type", "button");
					__builder2.AddAttribute(1547, "class", "prompt__option");
					__builder2.AddAttribute(1548, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_declinedDefend = GameState.PendingDecision.DecisionId;
					}));
					__builder2.OpenElement(1549, "span");
					__builder2.AddContent(1550, "Leave it to ");
					__builder2.AddContent(1551, waitingOn.HeroName);
					__builder2.CloseElement();
					__builder2.CloseElement();
					__builder2.CloseElement();
					__builder2.CloseElement();
				}
			}
			__builder2.CloseElement();
			__builder2.CloseElement();
		};
	}

	private string DefendCaption(PendingDecisionDto d)
	{
		if (Seats.Count <= 1 || d.AttackAlreadyDefended)
		{
			return d.Prompt;
		}
		PlayerStateDto playerStateDto = Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == d.OwnerPlayerNumber);
		if (playerStateDto == null || string.IsNullOrEmpty(d.AttackerName))
		{
			return d.Prompt;
		}
		string text = ((Online && !string.IsNullOrEmpty(playerStateDto.PlayerName) && playerStateDto.PlayerName != playerStateDto.HeroName) ? (playerStateDto.HeroName + " (" + playerStateDto.PlayerName + ")") : $"{playerStateDto.HeroName} (Player {playerStateDto.PlayerNumber})");
		if (!string.IsNullOrEmpty(d.TargetName) && d.TargetName != playerStateDto.HeroName)
		{
			return $"{d.AttackerName} attacks {d.TargetName}, a character of {text} - choose a defender";
		}
		return d.AttackerName + " attacks " + text + " - choose a defender";
	}

	private static string DefendBoardHint(PendingDecisionDto d)
	{
		List<string> list = new List<string>();
		if (!string.IsNullOrEmpty(d.AttackSourceName))
		{
			list.Add(d.AttackSourceName + " made this attack happen.");
		}
		int? incomingDamage = d.IncomingDamage;
		if (incomingDamage.HasValue && incomingDamage.GetValueOrDefault() > 0)
		{
			string value = ((d.PendingBoostCount > 0) ? (" plus " + ((d.PendingBoostCount == 1) ? "1 boost card" : $"{d.PendingBoostCount} boost cards") + " still face down") : "");
			list.Add($"{d.AttackerName} attacks for {d.IncomingDamage}{value}.");
		}
		list.Add("Click the character who defends, or take the hit.");
		return string.Join(" ", list);
	}

	private static IEnumerable<string> IdsOf(CardDto c)
	{
		if (c.UniqueId != Guid.Empty)
		{
			yield return c.UniqueId.ToString();
		}
		else if (!string.IsNullOrEmpty(c.CardId))
		{
			yield return c.CardId;
		}
	}

	private HashSet<string> BoardIds()
	{
		HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (GameState == null)
		{
			return set;
		}
		Add(new string[3]
		{
			"villain",
			GameState.Villain.VillainId,
			GameState.Villain.UniqueId.ToString()
		});
		foreach (CardDto attachment in GameState.Villain.Attachments)
		{
			Add(new string[2]
			{
				attachment.CardId,
				attachment.UniqueId.ToString()
			});
		}
		foreach (VillainStateDto additionalVillain in GameState.AdditionalVillains)
		{
			Add(new string[2]
			{
				additionalVillain.VillainId,
				additionalVillain.UniqueId.ToString()
			});
			foreach (CardDto attachment2 in additionalVillain.Attachments)
			{
				Add(new string[2]
				{
					attachment2.CardId,
					attachment2.UniqueId.ToString()
				});
			}
		}
		foreach (MinionStateDto minion in GameState.Minions)
		{
			Add(new string[2]
			{
				minion.MinionId,
				minion.UniqueId.ToString()
			});
			foreach (CardDto attachment3 in minion.Attachments)
			{
				Add(new string[2]
				{
					attachment3.CardId,
					attachment3.UniqueId.ToString()
				});
			}
		}
		foreach (SchemeStateDto item in GameState.MainSchemes.Concat(GameState.SideSchemes))
		{
			Add(new string[2]
			{
				item.SchemeId,
				item.UniqueId.ToString()
			});
			foreach (CardDto attachedCard in item.AttachedCards)
			{
				Add(new string[2]
				{
					attachedCard.CardId,
					attachedCard.UniqueId.ToString()
				});
			}
		}
		foreach (PlayerStateDto value in GameState.Players.Values)
		{
			Add(new string[1] { value.IdentityCardId });
			if (value.IdentityUniqueId != Guid.Empty)
			{
				Add(new string[1] { value.IdentityUniqueId.ToString() });
			}
			foreach (CardDto item2 in value.Allies.Concat(value.Upgrades).Concat(value.Supports))
			{
				Add(new string[2]
				{
					item2.CardId,
					item2.UniqueId.ToString()
				});
				foreach (CardDto attachedCard2 in item2.AttachedCards)
				{
					Add(new string[2]
					{
						attachedCard2.CardId,
						attachedCard2.UniqueId.ToString()
					});
				}
			}
		}
		return set;
		void Add(string?[] ids)
		{
			foreach (string text in ids)
			{
				if (!string.IsNullOrEmpty(text))
				{
					set.Add(text);
				}
			}
		}
	}

	private void RecordDeltas()
	{
		if (GameState == null || GameState == _deltaBaseline)
		{
			return;
		}
		GameStateSnapshot deltaBaseline = _deltaBaseline;
		_deltaBaseline = GameState;
		if (deltaBaseline == null || deltaBaseline.GameId != GameState.GameId)
		{
			return;
		}
		_deltas.Prune();
		Dictionary<Guid, int> dictionary = (from v in (deltaBaseline.AdditionalVillains ?? new List<VillainStateDto>()).Prepend(deltaBaseline.Villain)
			where v != null
			select v).ToDictionary((VillainStateDto v) => v.UniqueId, (VillainStateDto v) => v.Health);
		foreach (VillainStateDto item in from v in (GameState.AdditionalVillains ?? new List<VillainStateDto>()).Prepend(GameState.Villain)
			where v != null
			select v)
		{
			if (dictionary.TryGetValue(item.UniqueId, out var value))
			{
				Hp(item.UniqueId.ToString(), value, item.Health);
			}
		}
		Dictionary<Guid, int> dictionary2 = deltaBaseline.Minions.ToDictionary((MinionStateDto m) => m.UniqueId, (MinionStateDto m) => m.Health);
		foreach (MinionStateDto minion in GameState.Minions)
		{
			if (dictionary2.TryGetValue(minion.UniqueId, out var value2))
			{
				Hp(minion.UniqueId.ToString(), value2, minion.Health);
			}
		}
		Dictionary<Guid, int> dictionary3 = deltaBaseline.MainSchemes.Concat(deltaBaseline.SideSchemes).ToDictionary((SchemeStateDto s) => s.UniqueId, (SchemeStateDto s) => s.Threat);
		foreach (SchemeStateDto item2 in GameState.MainSchemes.Concat(GameState.SideSchemes))
		{
			if (dictionary3.TryGetValue(item2.UniqueId, out var value3))
			{
				Threat(item2.UniqueId.ToString(), value3, item2.Threat);
			}
		}
		foreach (var (key, playerStateDto2) in GameState.Players)
		{
			if (!deltaBaseline.Players.TryGetValue(key, out PlayerStateDto value4))
			{
				continue;
			}
			if (value4.IsHeroForm == playerStateDto2.IsHeroForm)
			{
				Hp("identity:" + playerStateDto2.PlayerId, value4.Health, playerStateDto2.Health);
			}
			Dictionary<Guid, int?> dictionary4 = value4.Allies.ToDictionary((CardDto a) => a.UniqueId, (CardDto a) => a.Health);
			foreach (CardDto ally in playerStateDto2.Allies)
			{
				if (dictionary4.TryGetValue(ally.UniqueId, out var value5) && value5.HasValue)
				{
					int valueOrDefault = value5.GetValueOrDefault();
					int? health = ally.Health;
					if (health.HasValue)
					{
						int valueOrDefault2 = health.GetValueOrDefault();
						Hp(ally.UniqueId.ToString(), valueOrDefault, valueOrDefault2);
					}
				}
			}
		}
		NoteLanded(deltaBaseline);
		void Hp(string id, int was, int now)
		{
			if (now < was)
			{
				_deltas.Set(id, now - was, "damage");
			}
			else if (now > was)
			{
				_deltas.Set(id, now - was, "heal");
			}
		}
		void Threat(string id, int was, int now)
		{
			if (now > was)
			{
				_deltas.Set(id, now - was, "threat");
			}
			else if (now < was)
			{
				_deltas.Set(id, now - was, "thwart");
			}
		}
	}

	protected override void OnAfterRender(bool first)
	{
		string text = ((!WatchingPhase) ? null : GameState?.PendingDecision?.DecisionId);
		if (text != null && text != _revealShown)
		{
			_revealShown = text;
			Js("eval", "if (window.innerWidth < 900) document.querySelector('.board__table > .reveal')?.scrollIntoView({block:'center',behavior:'smooth'})");
		}
		else if (text == null)
		{
			_revealShown = null;
		}
		object obj;
		if (WatchingPhase)
		{
			VillainLedgerEntryDto? phaseBeat = PhaseBeat;
			if (phaseBeat == null || phaseBeat.Title?.StartsWith("Encounter Phase Complete", StringComparison.Ordinal) != true)
			{
				VillainLedgerCardDto villainLedgerCardDto = PhaseRevealCards?.LastOrDefault((VillainLedgerCardDto c) => c.Role == "encounter");
				if (villainLedgerCardDto != null)
				{
					obj = GameState?.PendingDecision?.DecisionId + "|" + villainLedgerCardDto.Role + ":" + (string.IsNullOrEmpty(villainLedgerCardDto.UniqueId) ? villainLedgerCardDto.Name : villainLedgerCardDto.UniqueId) + ":" + PhaseRevealCards.LastIndexOf(villainLedgerCardDto);
					goto IL_016d;
				}
			}
		}
		obj = null;
		goto IL_016d;
		IL_016d:
		string text2 = (string)obj;
		if (text2 != null && text2 != _drawnFromDeck)
		{
			_drawnFromDeck = text2;
			Js("mcMotion.drawFromDeck", text2);
		}
		if (JS is IJSInProcessRuntime iJSInProcessRuntime)
		{
			try
			{
				_peek.Viewport = iJSInProcessRuntime.Invoke<double>("mcUi.viewportWidth", Array.Empty<object>());
			}
			catch
			{
			}
			try
			{
				_motionOn = iJSInProcessRuntime.Invoke<string>("mcMotion.get", Array.Empty<object>()) != "off";
			}
			catch
			{
			}
		}
	}

	private bool IsArmed(Power p)
	{
		if (p.Action != null)
		{
			if (_pendingAction?.SourceCardId == p.Action.SourceCardId)
			{
				return _pendingAction?.ActionType == p.Action.ActionType;
			}
			return false;
		}
		return _pendingAction?.ActionType == p.Type;
	}

	private Task RunPower(Power p)
	{
		if (p.Action != null)
		{
			if (!VictoryAbilities.Contains(p.Action))
			{
				return StartCardAction(p.Action);
			}
			return UseAbilityAction(p.Action);
		}
		return StartAction(p.Type);
	}

	private async Task StartAction(string actionType)
	{
		if (IsSpectator)
		{
			return;
		}
		if (_pendingAction?.ActionType == actionType)
		{
			CancelTargeting();
			return;
		}
		AvailableActionDto availableActionDto = BoardActions.FirstOrDefault((AvailableActionDto a) => a.ActionType == actionType && a.IsEnabled);
		if (availableActionDto == null)
		{
			return;
		}
		List<string> list = availableActionDto.ValidTargets ?? availableActionDto.TargetOptions?.Select((TargetOptionDto t) => t.TargetId).ToList() ?? new List<string>();
		if (list.Count == 1 || (!availableActionDto.RequiresTarget && list.Count == 0))
		{
			await Submit(new PlayerAction
			{
				ActionType = actionType,
				TargetCardId = list.FirstOrDefault()
			});
		}
		else if (list.Count != 0)
		{
			_pendingAction = availableActionDto;
			ref BoardTargeting targeting = ref _targeting;
			List<string> ids = list;
			string prompt = TargetPrompt(actionType, availableActionDto);
			Func<string, Task> onPick = async (string id) =>
			{
				CancelTargeting();
				await Submit(new PlayerAction
				{
					ActionType = actionType,
					TargetCardId = id
				});
			};
			int amount = BasicAmount(actionType);
			string? effect;
			if (actionType == "Attack")
			{
				effect = "damage";
			}
			else
			{
				effect = ((actionType == "Thwart") ? "thwart" : null);
			}
			targeting = BoardTargeting.FromIds(ids, prompt, "Click a highlighted target on the table.", onPick, canCancel: true, amount, effect, (actionType == "Thwart") ? ((Viewing ?? Me)?.Attack ?? 0) : 0);
			RevealTargetSeat(_targeting);
		}
	}

	private int BasicAmount(string type)
	{
		if (!(type == "Attack"))
		{
			if (type == "Thwart")
			{
				return (Viewing ?? Me)?.Thwart ?? 0;
			}
			return 0;
		}
		return (Viewing ?? Me)?.Attack ?? 0;
	}

	private string TargetPrompt(string type, AvailableActionDto a)
	{
		return type switch
		{
			"Attack" => $"Choose an enemy to deal {(Viewing ?? Me)?.Attack} damage",
			"Thwart" => $"Choose a scheme to remove {(Viewing ?? Me)?.Thwart} threat from",
			"Defend" => "Choose who to defend",
			_ => a.Description ?? "Choose a target",
		};
	}

	private void CancelTargeting()
	{
		_pendingAction = null;
		_targeting = BoardTargeting.None;
	}

	private void ExplainBlockedCard(CardDto card)
	{
		if (((ByRequest && !IsMyTurn) || LocalByRequestSeat != null) && card.Type != "Event" && !card.OnCall)
		{
			Toast.ShowInfo("On another player's turn you may trigger action abilities and play events. A " + (card.Type?.ToLowerInvariant() ?? "card") + " has to wait for your turn.", "Not yet - " + card.Name);
			return;
		}
		string cannotPlayReason = card.CannotPlayReason;
		if (cannotPlayReason != null && cannotPlayReason.Length > 0)
		{
			Toast.ShowInfo(cannotPlayReason, "Cannot play " + card.Name);
		}
	}

	private async Task PlayCard(CardDto card)
	{
		if (!IsSpectator && card.CanPlay)
		{
			int? cost = card.Cost;
			if ((cost.HasValue && cost.GetValueOrDefault() > 0) || card.VariableCost || card.CanOverpay || card.HasRequirement)
			{
				_cardAwaitingPayment = card;
				await Submit(new PlayerAction
				{
					ActionType = "InitiatePlayCard",
					SourceCardId = card.UniqueId.ToString()
				});
			}
			else
			{
				await Submit(new PlayerAction
				{
					ActionType = "PlayCard",
					SourceCardId = card.UniqueId.ToString(),
					ResourceCardIds = new List<string>()
				});
			}
		}
	}

	private async Task PayForCard(List<string> resourceUniqueIds)
	{
		string text = ActivePayment?.CardUniqueId ?? _cardAwaitingPayment?.UniqueId.ToString();
		if (text != null)
		{
			_cardAwaitingPayment = null;
			await Submit(new PlayerAction
			{
				ActionType = "PlayCard",
				SourceCardId = text,
				TargetCardId = ActivePayment?.TargetCardId,
				ResourceCardIds = resourceUniqueIds
			});
		}
	}

	private async Task CancelPayment()
	{
		_cardAwaitingPayment = null;
		await Submit(new PlayerAction
		{
			ActionType = "CancelPayment"
		});
	}

	private IEnumerable<(string Seat, AvailableActionDto Action)> OtherSeatAnyPlayerOffers()
	{
		if (IsSpectator)
		{
			yield break;
		}
		GameStateSnapshot gameState = GameState;
		if (gameState == null || !gameState.IsLocalMultiplayer || gameState.PlayerCount <= 1)
		{
			yield break;
		}
		string boardSeat = LocalByRequestSeat ?? Me?.PlayerId;
		foreach (var (seat, list2) in GameState.ByRequestActionsBySeat)
		{
			if (seat == boardSeat || list2 == null)
			{
				continue;
			}
			foreach (AvailableActionDto item in list2)
			{
				if (item.AnyPlayerMayTrigger && item.IsEnabled && item.SourceCardId != null)
				{
					yield return (Seat: seat, Action: item);
				}
			}
		}
		string activeSeat = GameState.Players.Values.FirstOrDefault((PlayerStateDto p) => p.IsActivePlayer)?.PlayerId;
		if (activeSeat == null || !(activeSeat != boardSeat))
		{
			yield break;
		}
		foreach (AvailableActionDto item2 in GameState.AvailableActions ?? new List<AvailableActionDto>())
		{
			if (item2.AnyPlayerMayTrigger && item2.IsEnabled && item2.SourceCardId != null)
			{
				yield return (Seat: activeSeat, Action: item2);
			}
		}
	}

	private async Task StartCardAction(AvailableActionDto action)
	{
		if (IsSpectator)
		{
			return;
		}
		(string, AvailableActionDto) tuple = OtherSeatAnyPlayerOffers().FirstOrDefault(((string Seat, AvailableActionDto Action) o) => o.Action == action);
		BoardV2 boardV = this;
		var (text, _) = tuple;
		(string, string)? actAs;
		if (text != null)
		{
			string sourceCardId = action.SourceCardId;
			if (sourceCardId != null)
			{
				actAs = (sourceCardId, text);
				goto IL_008f;
			}
		}
		actAs = null;
		goto IL_008f;
		IL_008f:
		boardV._actAs = actAs;
		List<string> list = action.ValidTargets ?? action.TargetOptions?.Select((TargetOptionDto t) => t.TargetId).ToList() ?? new List<string>();
		if (list.Count == 1 || (!action.RequiresTarget && list.Count == 0))
		{
			await Submit(new PlayerAction
			{
				ActionType = action.ActionType,
				SourceCardId = action.SourceCardId,
				TargetCardId = list.FirstOrDefault()
			});
		}
		else
		{
			if (list.Count == 0)
			{
				return;
			}
			_pendingAction = action;
			IEnumerable<string> ids = list;
			string actionType = action.ActionType;
			string prompt;
			if (!(actionType == "AllyAttack"))
			{
				if (actionType == "AllyThwart")
				{
					prompt = "Choose a scheme for " + action.SourceCardName + " to thwart";
				}
				else
				{
					string description = action.Description;
					prompt = ((description != null && description.Length > 0) ? (description + ": choose a target") : ("Choose a target for " + action.SourceCardName));
				}
			}
			else
			{
				prompt = "Choose an enemy for " + action.SourceCardName + " to attack";
			}
			_targeting = BoardTargeting.FromIds(ids, prompt, "Click a highlighted target on the table.", async (string id) =>
			{
				CancelTargeting();
				await Submit(new PlayerAction
				{
					ActionType = action.ActionType,
					SourceCardId = action.SourceCardId,
					TargetCardId = id
				});
			}, canCancel: true, AllyAmount(action), (action.ActionType == "AllyAttack") ? "damage" : "thwart");
			RevealTargetSeat(_targeting);
		}
	}

	private int AllyAmount(AvailableActionDto action)
	{
		CardDto cardDto = Me?.Allies?.FirstOrDefault((CardDto a) => a.UniqueId.ToString() == action.SourceCardId);
		if (cardDto == null)
		{
			return 0;
		}
		if (!(action.ActionType == "AllyAttack"))
		{
			return cardDto.Thwart.GetValueOrDefault();
		}
		return cardDto.Attack.GetValueOrDefault();
	}

	private Task UseAbility(CardDto card)
	{
		return Submit(new PlayerAction
		{
			ActionType = "UseAbility",
			SourceCardId = card.UniqueId.ToString()
		});
	}

	private Task UseBoots((string CardId, int AbilityIndex) a)
	{
		return Submit(new PlayerAction
		{
			ActionType = "UseAbility",
			SourceCardId = a.CardId,
			AbilityIndex = a.AbilityIndex
		});
	}

	private Task UseAbilityAction(AvailableActionDto a)
	{
		var (text, _) = OtherSeatAnyPlayerOffers().FirstOrDefault(((string Seat, AvailableActionDto Action) o) => o.Action == a);
		(string, string)? actAs;
		if (text != null)
		{
			string sourceCardId = a.SourceCardId;
			if (sourceCardId != null)
			{
				actAs = (sourceCardId, text);
				goto IL_0057;
			}
		}
		actAs = null;
		goto IL_0057;
		IL_0057:
		_actAs = actAs;
		return Submit(new PlayerAction
		{
			ActionType = "UseAbility",
			SourceCardId = a.SourceCardId,
			AbilityIndex = a.AbilityIndex
		});
	}

	private Task PlayTopCard()
	{
		if (Me?.IdentityCardId != null)
		{
			return Submit(new PlayerAction
			{
				ActionType = "UseAbility",
				SourceCardId = Me.IdentityCardId
			});
		}
		return Task.CompletedTask;
	}

	private Task EndTurn()
	{
		if (TurnUnfinished && !_endArmed)
		{
			_endArmed = true;
			return Task.CompletedTask;
		}
		_endArmed = false;
		return Submit(new PlayerAction
		{
			ActionType = "Pass"
		});
	}

	private Task Undo()
	{
		if (!IsSpectator)
		{
			return OnUndo.InvokeAsync();
		}
		return Task.CompletedTask;
	}

	private Task Rewind(int steps)
	{
		if (!IsSpectator)
		{
			if (steps > 1 && OnRewind.HasDelegate)
			{
				return OnRewind.InvokeAsync(steps);
			}
			return OnUndo.InvokeAsync();
		}
		return Task.CompletedTask;
	}

	private async Task Submit(PlayerAction action)
	{
		if (IsSpectator)
		{
			return;
		}
		if (action.ActionType != "Pass")
		{
			_endArmed = false;
		}
		action.PlayerId = MyPlayerId;
		string localByRequestSeat = LocalByRequestSeat;
		bool flag = localByRequestSeat != null && GameState.ByRequestActionsBySeat[localByRequestSeat].Any((AvailableActionDto a) => a.SourceCardId == action.SourceCardId);
		int num;
		if (!string.IsNullOrEmpty(action.SourceCardId))
		{
			GameStateSnapshot? gameState = GameState;
			num = ((gameState != null && gameState.AvailableActions?.Any((AvailableActionDto a) => a.ActionType == action.ActionType && a.SourceCardId == action.SourceCardId) == true) ? 1 : 0);
		}
		else
		{
			num = 0;
		}
		bool flag2 = (byte)num != 0;
		PlayerAction playerAction = action;
		(string, string)? actAs = _actAs;
		object actAsPlayerId;
		if (actAs.HasValue)
		{
			(string, string) valueOrDefault = actAs.GetValueOrDefault();
			if (valueOrDefault.Item1 == action.SourceCardId)
			{
				actAsPlayerId = valueOrDefault.Item2;
				goto IL_013f;
			}
		}
		actAsPlayerId = ((flag2 && !flag) ? null : LocalByRequestSeat);
		goto IL_013f;
		IL_013f:
		playerAction.ActAsPlayerId = (string?)actAsPlayerId;
		_actAs = null;
		if (OnAction.HasDelegate)
		{
			await OnAction.InvokeAsync(action);
		}
	}

	private void LeaveToHome()
	{
		_leaveConfirm = false;
		_leaveConcedeArmed = false;
		LeaveNav.NavigateTo("/");
	}

	private void CloseLeaveConfirm()
	{
		_leaveConfirm = false;
		_leaveConcedeArmed = false;
	}

	private async Task ConcedeFromLeave()
	{
		if (!_leaveConcedeArmed)
		{
			_leaveConcedeArmed = true;
			return;
		}
		CloseLeaveConfirm();
		if (!string.IsNullOrEmpty(GameId))
		{
			await GameApi.ConcedeAsync(GameId);
		}
	}

	private void OpenFeedback()
	{
		_peek.Unpin();
		_feedback = true;
	}

	private string SpotVerbLabel(Power p, PlayerStateDto who)
	{
		if (p.Type == "ChangeForm")
		{
			if (who.IdentityHasThirdForm)
			{
				return "Change form";
			}
			return who.IsHeroForm ? "Flip to alter-ego" : "Flip to hero";
		}
		if (p.Action != null)
		{
			return (p.Label == "Ability") ? "Use your ability" : p.Label;
		}
		return p.Label;
	}

	private string SpotOutcome(Power p, PlayerStateDto who)
	{
		if (GameState == null || p.Action != null)
		{
			return "";
		}
		switch (p.Type)
		{
		case "Attack":
		{
			if (who.Stunned)
			{
				return "removes stunned";
			}
			VillainStateDto stageVillain = StageVillain;
			bool flag = VisibleMinions.Count == 0 && GameState.AdditionalVillains.Count == 0 && stageVillain != null && stageVillain.MaxHealth > 0 && stageVillain.MaxHealth != int.MaxValue;
			if (flag && stageVillain.Tough)
			{
				return ArenaHeroName(stageVillain.Name) + " loses tough";
			}
			if (flag)
			{
				return $"{ArenaHeroName(stageVillain.Name)} {stageVillain.Health} → {Math.Max(0, stageVillain.Health - who.Attack)}";
			}
			return $"{who.Attack} damage";
		}
		case "Thwart":
			if (who.Confused)
			{
				return "removes confused";
			}
			if (StageSideSchemes.Count == 0 && StageMainSchemes.Count == 1)
			{
				SchemeStateDto schemeStateDto = StageMainSchemes[0];
				return $"Main {schemeStateDto.Threat} → {Math.Max(0, schemeStateDto.Threat - who.Thwart)}";
			}
			return $"{who.Thwart} threat";
		case "Recover":
			if (who.MaxHealth == int.MaxValue)
			{
				return $"heal {who.Recovery}";
			}
			return $"health {who.Health} → {Math.Min(who.MaxHealth, who.Health + who.Recovery)}";
		case "ChangeForm":
			return "once a turn";
		default:
			return "";
		}
	}

	private List<SpotCardAct> SpotCardActs(PlayerStateDto who)
	{
		List<SpotCardAct> list = new List<SpotCardAct>();
		if (!CanActOnViewedBoard || !MayAct || HasPrompt)
		{
			return list;
		}
		ILookup<string, AvailableActionDto> activations = Activations;
		ILookup<string, AvailableActionDto> abilities = Abilities;
		foreach (CardDto c in from cardDto in who.Allies.Concat(who.Upgrades).Concat(who.Supports).Concat(who.Obligations)
			group cardDto by cardDto.UniqueId into g
			select g.First())
		{
			string key = c.UniqueId.ToString();
			foreach (AvailableActionDto a in activations[key])
			{
				bool flag = a.ActionType == "AllyAttack";
				int? value = (flag ? c.Attack : c.Thwart);
				int? value2 = (flag ? c.AttackConsequential : c.ThwartConsequential);
				string text;
				if (value.HasValue)
				{
					text = (flag ? $"{value} damage" : $"{value} threat");
				}
				else
				{
					text = null;
				}
				if (value2.HasValue && value2.GetValueOrDefault() > 0)
				{
					text = $"{text}, takes {value2}";
				}
				list.Add(new SpotCardAct(c, flag ? "Attack" : "Thwart", flag ? "atk" : "thw", text, a.Description, () => StartCardAction(a)));
			}
			List<AvailableActionDto> named = abilities[key].ToList();
			if (named.Count > 1)
			{
				foreach (AvailableActionDto a2 in named)
				{
					list.Add(new SpotCardAct(c, PermanentZones.AbilityLabel(a2, c), "ability", null, a2.Description, () => UseAbilityAction(a2)));
				}
			}
			else if (c.CanUseAbility || named.Count == 1)
			{
				list.Add(new SpotCardAct(c, "Use ability", "ability", null, named.FirstOrDefault()?.Description ?? ("Use " + c.Name + "'s ability"), (named.Count == 1) ? ((Func<Task>)(() => UseAbilityAction(named[0]))) : ((Func<Task>)(() => UseAbility(c)))));
			}
		}
		return list;
	}

	private string SpotIdleLine(PlayerStateDto who)
	{
		GameStateSnapshot? gameState = GameState;
		if (gameState == null || !gameState.GameOver)
		{
			if (!IsSpectator)
			{
				if (!(who.PlayerId != Me?.PlayerId))
				{
					if (!HasPrompt && !PickingOnBoard && !PickingInHand)
					{
						if (!IsVillainPhase(GameState?.CurrentPhase))
						{
							if (IsMyTurn)
							{
								if (!who.Ready)
								{
									return "Your hero is exhausted.";
								}
								return "Nothing to do with your hero right now.";
							}
							return "Not your turn.";
						}
						return "The villain phase is on.";
					}
					return "Answer the question first.";
				}
				return ArenaHeroName(who.HeroName) + "'s board. Their actions are theirs to take.";
			}
			return "You are watching.";
		}
		return "The game is over.";
	}

	private static string ArenaHeroName(string? name)
	{
		return Regex.Replace(name ?? "", "\\s*\\((Hero|Alter-?Ego)\\)$", "", RegexOptions.IgnoreCase);
	}

	private void ToggleArenaLog()
	{
		if (_railOpen && _railTab == "log")
		{
			_railOpen = false;
			return;
		}
		_railTab = "log";
		_railOpen = true;
	}

	private void ToggleArenaChat()
	{
		if (_railOpen && _railTab == "chat")
		{
			_railOpen = false;
		}
		else
		{
			OpenChat();
		}
	}

	private void OpenPile(string which)
	{
		if (GameState == null)
		{
			return;
		}
		(string, List<PileSheet.Group>) tuple;
		List<PileSheet.Group> list;
		List<CardDto> list2;
		switch (which)
		{
		case "encounter-discard":
			tuple = ("Encounter discard, top card first", One(GameState.EncounterDiscard, true));
			break;
		case "player-discard":
			tuple = ((ViewingMine ? "Your discard pile" : (Viewing?.HeroName + "'s discard pile")) + ", top card first", One((Viewing?.DiscardPile)?.AsEnumerable().Reverse().ToList(), true));
			break;
		case "player-deck":
			tuple = ("Left in your deck, in name order (not draw order)", One(Viewing?.Deck));
			break;
		case "encounter-deck":
			tuple = ("Left in the encounter deck, by type (not draw order)", EncounterDeckByType(GameState.EncounterDeck));
			break;
		case "victory":
			tuple = ("Victory display", One(GameState.VictoryDisplay));
			break;
		case "removed":
			tuple = ("Removed from the game", One(GameState.RemovedFromGame));
			break;
		case "sense":
			tuple = ("Sense deck, top card first", One(Viewing?.SenseDeck, true));
			break;
		case "weather":
			tuple = ("Weather deck", One(Viewing?.WeatherDeck));
			break;
		case "ninja":
			tuple = ($"Ninja set, {Viewing?.NinjaDeckCount ?? 0} cards still in the Ninja deck", One(Viewing?.NinjaSet));
			break;
		case "mad-titan-stones":
			tuple = ("Left in the Infinity Stone deck, in name order (not draw order)", One(Viewing?.MadTitanStoneDeck));
			break;
		case "neo-space-discard":
			tuple = ($"Neo-Space discard pile, {Viewing?.NeoSpaceDeckCount ?? 0} left in the Neo-Space deck", One(Viewing?.NeoSpaceDiscard));
			break;
		case "invocation":
		{
			// Only the top spell is faceup (rulesheet, "The Invocation Deck"); the rest of the deck is
			// hidden information, so it shows as facedown card backs, never as its cards. The projection
			// puts the top card at index 0 and sorts the remainder by name, so their order stays hidden.
			list = new List<PileSheet.Group>();
			List<CardDto> invocation = Viewing?.InvocationDeck ?? new List<CardDto>();
			list.Add(new PileSheet.Group("Next spell", invocation.Take(1).ToList()));
			if (invocation.Count > 1)
			{
				list.Add(new PileSheet.Group("Facedown under it", invocation.Skip(1).ToList(), Hidden: true));
			}
			list2 = Viewing?.InvocationDiscards;
			list.Add(new PileSheet.Group("Discarded, most recent first", (list2 != null) ? Enumerable.Reverse(list2).ToList() : new List<CardDto>()));
			tuple = ("Invocation", list);
			break;
		}
		case "encounter-top":
		{
			CardDto topEncounterCard = GameState.TopEncounterCard;
			tuple = ("Top of the encounter deck", One((topEncounterCard != null) ? new List<CardDto> { topEncounterCard } : null));
			break;
		}
		case "collection":
			tuple = ("The Collection", One(GameState.Collection));
			break;
		case "stones":
			tuple = ("Infinity Stones", new List<PileSheet.Group>
			{
				new PileSheet.Group("Still in the deck", GameState.InfinityStoneDeck ?? new List<CardDto>()),
				new PileSheet.Group("Resolved", GameState.InfinityStoneDiscard ?? new List<CardDto>())
			});
			break;
		case "set-aside":
			tuple = ("Set aside", GameState.SetAside.Select((SetAsideGroupDto g) => new PileSheet.Group(g.Label, g.Cards, g.IsSpoiler)).ToList());
			break;
		default:
			{
				tuple = ("", new List<PileSheet.Group>());
				break;
			}
		}
		(_pileTitle, _pile) = tuple;
	}

	private static List<PileSheet.Group> One(List<CardDto>? cards, bool? topFirst = null)
	{
		return new List<PileSheet.Group>
		{
			new PileSheet.Group("", cards ?? new List<CardDto>(), Hidden: false, topFirst)
		};
	}

	private static List<PileSheet.Group> EncounterDeckByType(List<CardDto>? deck)
	{
		List<CardDto> cards = deck ?? new List<CardDto>();
		List<PileSheet.Group> list = EncounterTypeOrder.Select(((string Type, string Label) t) => new PileSheet.Group(t.Label, Sorted(cards.Where((CardDto c) => Key(c) == t.Type)))).ToList();
		HashSet<string> known = EncounterTypeOrder.Select(((string Type, string Label) t) => t.Type).ToHashSet();
		List<CardDto> list2 = cards.Where((CardDto c) => !known.Contains(Key(c))).ToList();
		if (list2.Count > 0)
		{
			list.Add(new PileSheet.Group("Other", Sorted(list2)));
		}
		return list;
		static string Key(CardDto c)
		{
			return (c.Type ?? "").Replace(" ", "");
		}
		static List<CardDto> Sorted(IEnumerable<CardDto> cs)
		{
			return cs.OrderBy((CardDto c) => c.Name, StringComparer.OrdinalIgnoreCase).ThenBy((CardDto c) => c.CardId, StringComparer.Ordinal).ToList();
		}
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		await AnswerFromPrefs();
		await SyncTargetArrow();
	}

	private async Task SyncTargetArrow()
	{
		BoardTargeting activeTargeting = ActiveTargeting;
		string[] array = null;
		string text = "player";
		if (activeTargeting.Active)
		{
			(array, text) = ArrowSources();
		}
		string text2 = ((array == null) ? null : $"{text}|{activeTargeting.Prompt}|{string.Join(",", array)}");
		if (text2 == _arrowKey)
		{
			return;
		}
		_arrowKey = text2;
		try
		{
			if (text2 == null)
			{
				await JS.InvokeVoidAsync("mcArrow.disarm");
				return;
			}
			await JS.InvokeVoidAsync("mcArrow.arm", array, text);
		}
		catch
		{
		}
	}

	private (string[] Sources, string Tone) ArrowSources()
	{
		List<string> list = new List<string>();
		if (_targeting.Active)
		{
			Uid(_pendingAction?.SourceCardId);
			Uid(Me?.IdentityUniqueId.ToString());
			return (Sources: list.ToArray(), Tone: "player");
		}
		PendingDecisionDto pendingDecisionDto = GameState?.PendingDecision;
		if (pendingDecisionDto?.DecisionType == "DefendDecision")
		{
			Uid(pendingDecisionDto.AttackerUniqueId?.ToString() ?? GameState?.Villain?.UniqueId.ToString());
			list.Add(".is-acting");
			list.Add(".caption__from");
			return (Sources: list.ToArray(), Tone: "villain");
		}
		CardDto cardDto = pendingDecisionDto?.SourceCard;
		if (cardDto != null)
		{
			Uid(cardDto.UniqueId.ToString());
		}
		list.Add(".caption__media");
		list.Add(".caption__from");
		return (Sources: list.ToArray(), Tone: "player");
		void Uid(string? id)
		{
			if (!string.IsNullOrEmpty(id) && !(id == Guid.Empty.ToString()) && id.IndexOfAny(new char[3] { '"', '\\', ']' }) < 0)
			{
				list.Add("[data-uid=\"" + id + "\"]");
			}
		}
	}

	public void Dispose()
	{
		Prefs.Changed -= OnPrefsChanged;
		_beatHold?.Cancel();
		_turnBannerCts?.Cancel();
		_justPlayedCts?.Cancel();
		Js("mcPeek.clear");
		Js("mcZoom.set", false);
		Js("mcArrow.disarm");
		_peekRef?.Dispose();
	}
}
