using System.Collections.Generic;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Services;

public interface IGameApiService
{
	Task<List<GameSessionDto>> GetAvailableGamesAsync();

	Task<GameSessionDto?> GetGameAsync(string gameId);

	Task<GameSessionDto?> CreateGameAsync(CreateGameRequest request);

	Task<bool> JoinGameAsync(string gameId, JoinGameRequest request);

	Task<bool> LeaveGameAsync(string gameId);

	Task<bool> ConcedeAsync(string gameId);

	Task<bool> UpdateHeroAsync(string gameId, string heroId, string aspect = "aggression", long? deckId = null);

	Task<bool> UpdateReadyAsync(string gameId, bool isReady);

	Task<bool> StartGameAsync(string gameId);

	Task<string?> PostLfgAsync(string gameId, string wants);

	Task<bool> RemoveLfgAsync(string gameId);

	Task<List<OpenTableDto>> GetOpenTablesAsync();

	Task<List<PublicGameDto>> GetPublicGamesAsync();

	Task<List<string>> GetGamePlayerNamesAsync(string gameId);

	Task<bool?> SetGameVisibilityAsync(string gameId, bool isPublic);

	Task<bool> SetWaitForAbsentAsync(string gameId, bool wait);

	Task<GameStateSnapshot?> GetGameStateAsync(string gameId, bool spectate = false);

	Task<GameStateSnapshot?> SubmitActionAsync(string gameId, PlayerAction action);

	Task<GameStateSnapshot?> SubmitDefenderDecisionAsync(string gameId, string defenderId);

	Task<GameStateSnapshot?> SubmitInterruptDecisionAsync(string gameId, string? interruptId, List<string>? resourceCardIds = null, List<string>? resourceAbilityIds = null, string? targetId = null);

	Task<GameStateSnapshot?> SubmitCardChoiceAsync(string gameId, string choiceId, string? playerId = null);

	Task<GameStateSnapshot?> SubmitIndirectDamageAsync(string gameId, string allocationJson);

	Task<GameStateSnapshot?> ContinueVillainPhaseAsync(string gameId);

	Task SetAutoResolveEncountersAsync(string gameId, bool enabled);

	Task<GameStateSnapshot?> SubmitMulliganAsync(string gameId, List<string> cardIdsToMulligan, string? decisionId = null);

	Task<GameStateSnapshot?> AcknowledgeNotificationAsync(string gameId);

	Task<GameStateSnapshot?> NotifyRuleLookupAsync(string gameId, string? playerId = null);

	Task<GameStateSnapshot?> ExecuteDebugCommandAsync(string gameId, object debugCommand);

	Task<GameStateSnapshot?> CreateLocalMultiplayerGameAsync(CreateLocalGameRequest request);

	Task<GameStateSnapshot?> UndoLastActionAsync(string gameId, int steps = 1);

	Task<GameStateSnapshot?> AnswerGameEndAsync(string gameId, bool keep);

	Task<GameStateSnapshot?> CreatePlaytestGameAsync(CreatePlaytestRequest request);

	Task<GameStateSnapshot?> CreateCustomGameAsync(CreatePlaytestRequest request);

	Task<GameStateSnapshot?> CreateTutorialGameAsync(string tutorialId);

	Task<SimulateTurnResponse?> SimulateTurnAsync(string gameId, int? iterations = null);

	Task<ApplySimulationResponse?> ApplySimulationAsync(string gameId, string simulationId);

	Task<DiscardSimulationResponse?> DiscardSimulationAsync(string gameId, string simulationId);
}
