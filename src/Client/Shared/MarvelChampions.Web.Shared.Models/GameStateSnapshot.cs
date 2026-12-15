using System;
using System.Collections.Generic;
using MarvelChampions.Web.Shared.Contracts;

namespace MarvelChampions.Web.Shared.Models;

public class GameStateSnapshot
{
	public string GameId { get; set; } = string.Empty;

	public long StateSequence { get; set; }

	public int TurnNumber { get; set; }

	public string CurrentPhase { get; set; } = string.Empty;

	public string? ActivePlayerId { get; set; }

	public bool GameOver { get; set; }

	public string? Result { get; set; }

	public string? ResultMessage { get; set; }

	public GameEndPendingDto? GameEndPending { get; set; }

	public string? TutorialId { get; set; }

	public VillainStateDto Villain { get; set; } = new VillainStateDto();

	public List<VillainStateDto> AdditionalVillains { get; set; } = new List<VillainStateDto>();

	public List<SchemeStateDto> MainSchemes { get; set; } = new List<SchemeStateDto>();

	public List<SchemeStateDto> SideSchemes { get; set; } = new List<SchemeStateDto>();

	public List<MinionStateDto> Minions { get; set; } = new List<MinionStateDto>();

	public List<GameAreaDto> GameAreas { get; set; } = new List<GameAreaDto>();

	public CompetitiveStateDto? Competitive { get; set; }

	public List<CardDto> Environments { get; set; } = new List<CardDto>();

	public List<CardDto> Collection { get; set; } = new List<CardDto>();

	public int CollectionCount { get; set; }

	public List<CardDto> InfinityStoneDeck { get; set; } = new List<CardDto>();

	public int InfinityStoneDeckCount { get; set; }

	public List<CardDto> InfinityStoneDiscard { get; set; } = new List<CardDto>();

	public int InfinityStoneDiscardCount { get; set; }

	public int HoldingCellDeckCount { get; set; }

	public int PortalDeckCount { get; set; }

	public EvidenceDossierDto? Evidence { get; set; }

	public MissionAreaDto? Mission { get; set; }

	public CityMapDto? CityMap { get; set; }

	public GalactusMapDto? GalactusMap { get; set; }

	public VillainLedgerDto? VillainLedger { get; set; }

	public int AccelerationTokens { get; set; }

	public int TotalAccelerationThreat { get; set; }

	public Dictionary<string, List<Guid>> IconSources { get; set; } = new Dictionary<string, List<Guid>>();

	public int EncounterDeckCount { get; set; }

	public int EncounterDiscardCount { get; set; }

	public List<CardDto>? EncounterDeck { get; set; }

	public List<CardDto>? EncounterDiscard { get; set; }

	public Dictionary<string, List<CardDto>> VillainEncounterDecks { get; set; } = new Dictionary<string, List<CardDto>>();

	public List<CardDto>? VictoryDisplay { get; set; }

	public int VictoryDisplayCount { get; set; }

	public List<CardDto>? RemovedFromGame { get; set; }

	public int RemovedFromGameCount { get; set; }

	public List<SetAsideGroupDto> SetAside { get; set; } = new List<SetAsideGroupDto>();

	public int SetAsideCount { get; set; }

	public int DealtEncounterCardsCount { get; set; }

	public int DealtBoostCardsCount { get; set; }

	public bool CanPeekEncounterTop { get; set; }

	public CardDto? TopEncounterCard { get; set; }

	public List<CardDto> Obligations { get; set; } = new List<CardDto>();

	public Dictionary<string, PlayerStateDto> Players { get; set; } = new Dictionary<string, PlayerStateDto>();

	public int CurrentPlayerNumber { get; set; } = 1;

	public int PlayerCount { get; set; } = 1;

	public int FirstPlayerNumber { get; set; } = 1;

	public bool IsLocalMultiplayer { get; set; }

	public bool IsPublicGame { get; set; }

	public string? HostPlayerId { get; set; }

	public bool WaitForAbsentPlayers { get; set; }

	public string? ViewerPlayerId { get; set; }

	public List<Guid> TextBlankedCardIds { get; set; } = new List<Guid>();

	public List<AvailableActionDto> AvailableActions { get; set; } = new List<AvailableActionDto>();

	public bool AvailableActionsAreByRequest { get; set; }

	public Dictionary<string, List<AvailableActionDto>> ByRequestActionsBySeat { get; set; } = new Dictionary<string, List<AvailableActionDto>>();

	public List<GameLogEntryDto> RecentLog { get; set; } = new List<GameLogEntryDto>();

	public PendingDecisionDto? PendingDecision { get; set; }

	public List<BoostCardDto> RevealedBoostCards { get; set; } = new List<BoostCardDto>();

	public GameStatsDto? GameStats { get; set; }

	public List<DebugCardSearchResult> DebugSearchResults { get; set; } = new List<DebugCardSearchResult>();

	public PendingUpgradePaymentDto? PendingUpgradePayment { get; set; }

	public PendingCardPaymentDto? PendingCardPayment { get; set; }

	public bool CanUndo { get; set; }

	public string? UndoDescription { get; set; }

	public string? UndoBlockedReason { get; set; }

	public List<UndoStepDto> UndoHistory { get; set; } = new List<UndoStepDto>();

	public int UndoneSteps { get; set; }

	public string? UndoRefusedReason { get; set; }

	public List<BeatDto> Beats { get; set; } = new List<BeatDto>();

	public NarrationStateDto? Narration { get; set; }

	public PendingAcknowledgmentDto? PendingAcknowledgment { get; set; }

	public AltArtGameResultDto? AltArt { get; set; }

	public NameplateGameResultDto? Nameplates { get; set; }

	public static bool IsVictoryResult(string? result)
	{
		string text = result?.Trim();
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		if (!string.Equals(text, "W", StringComparison.OrdinalIgnoreCase) && !text.Contains("Win", StringComparison.OrdinalIgnoreCase))
		{
			return text.Contains("Victory", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}
}
