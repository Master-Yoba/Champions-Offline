using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Services;

public class GameApiService : IGameApiService
{
	private readonly HttpClient _httpClient;

	private readonly IToastService _toastService;

	private readonly ApiRetryService _retryService;

	public GameApiService(HttpClient httpClient, IToastService toastService, ApiRetryService retryService)
	{
		_httpClient = httpClient;
		_toastService = toastService;
		_retryService = retryService;
	}

	public async Task<List<GameSessionDto>> GetAvailableGamesAsync()
	{
		try
		{
			return (await _httpClient.GetFromJsonAsync<List<GameSessionDto>>("api/game/available")) ?? new List<GameSessionDto>();
		}
		catch (HttpRequestException ex)
		{
			_toastService.ShowError("Unable to connect to game server. Please try again.", "Connection Error");
			Console.WriteLine("API Error: " + ex.Message);
			return new List<GameSessionDto>();
		}
		catch (Exception ex2)
		{
			_toastService.ShowError("Failed to load available games.", "Error");
			Console.WriteLine("API Error: " + ex2.Message);
			return new List<GameSessionDto>();
		}
	}

	public async Task<GameSessionDto?> GetGameAsync(string gameId)
	{
		try
		{
			Console.WriteLine("[GameApiService] Getting game " + gameId + "...");
			GameSessionDto gameSessionDto = await _httpClient.GetFromJsonAsync<GameSessionDto>("api/game/" + gameId);
			Console.WriteLine($"[GameApiService] Got game: {gameSessionDto?.Name} (status: {gameSessionDto?.Status})");
			return gameSessionDto;
		}
		catch (HttpRequestException ex)
		{
			Console.WriteLine("[GameApiService] HttpRequestException getting game: " + ex.Message);
			_toastService.ShowError("Unable to connect to game server.", "Connection Error");
			return null;
		}
		catch (Exception value)
		{
			Console.WriteLine($"[GameApiService] Exception getting game: {value}");
			return null;
		}
	}

	public async Task<GameSessionDto?> CreateGameAsync(CreateGameRequest request)
	{
		_ = 1;
		try
		{
			Console.WriteLine("[GameApiService] Sending CreateGame request: " + JsonSerializer.Serialize(request));
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsJsonAsync("api/game", request);
			Console.WriteLine($"[GameApiService] Response status: {httpResponseMessage.StatusCode}");
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				string text = await httpResponseMessage.Content.ReadAsStringAsync();
				Console.WriteLine("[GameApiService] Response content: " + text);
				GameSessionDto gameSessionDto = JsonSerializer.Deserialize<GameSessionDto>(text, new JsonSerializerOptions
				{
					PropertyNameCaseInsensitive = true
				});
				Console.WriteLine("[GameApiService] Parsed game: Id=" + gameSessionDto?.Id + ", Name=" + gameSessionDto?.Name);
				_toastService.ShowSuccess("Game created successfully!");
				return gameSessionDto;
			}
			_toastService.ShowError("Failed to create game. Please try again.", "Create Failed");
			return null;
		}
		catch (HttpRequestException ex)
		{
			Console.WriteLine("[GameApiService] HttpRequestException: " + ex.Message);
			_toastService.ShowError("Unable to connect to game server.", "Connection Error");
			return null;
		}
		catch (Exception value)
		{
			Console.WriteLine($"[GameApiService] Exception: {value}");
			_toastService.ShowError("An unexpected error occurred.", "Error");
			return null;
		}
	}

	public async Task<bool> JoinGameAsync(string gameId, JoinGameRequest request)
	{
		try
		{
			if ((await _httpClient.PostAsJsonAsync("api/game/" + gameId + "/join", request)).IsSuccessStatusCode)
			{
				_toastService.ShowSuccess("Joined game successfully!");
				return true;
			}
			_toastService.ShowError("Failed to join game. It may be full or already started.", "Join Failed");
			return false;
		}
		catch (HttpRequestException)
		{
			_toastService.ShowError("Unable to connect to game server.", "Connection Error");
			return false;
		}
		catch
		{
			return false;
		}
	}

	public async Task<bool> ConcedeAsync(string gameId)
	{
		try
		{
			return (await _httpClient.PostAsync("api/game/" + gameId + "/concede", null)).IsSuccessStatusCode;
		}
		catch
		{
			return false;
		}
	}

	public async Task<bool> LeaveGameAsync(string gameId)
	{
		try
		{
			return (await _httpClient.PostAsync("api/game/" + gameId + "/leave", null)).IsSuccessStatusCode;
		}
		catch
		{
			return false;
		}
	}

	public async Task<string?> PostLfgAsync(string gameId, string wants)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsJsonAsync("api/game/" + gameId + "/lfg", new { wants });
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return null;
			}
			string text = await httpResponseMessage.Content.ReadAsStringAsync();
			return string.IsNullOrWhiteSpace(text) ? "The post did not go through." : text.Trim('"');
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
	}

	public async Task<bool> RemoveLfgAsync(string gameId)
	{
		try
		{
			return (await _httpClient.DeleteAsync("api/game/" + gameId + "/lfg")).IsSuccessStatusCode;
		}
		catch
		{
			return false;
		}
	}

	public async Task<List<string>> GetGamePlayerNamesAsync(string gameId)
	{
		try
		{
			return (await _httpClient.GetFromJsonAsync<List<string>>("api/live-games/" + Uri.EscapeDataString(gameId) + "/players")) ?? new List<string>();
		}
		catch
		{
			return new List<string>();
		}
	}

	public async Task<List<PublicGameDto>> GetPublicGamesAsync()
	{
		try
		{
			return (await _httpClient.GetFromJsonAsync<List<PublicGameDto>>("api/live-games/public")) ?? new List<PublicGameDto>();
		}
		catch
		{
			return new List<PublicGameDto>();
		}
	}

	public async Task<bool> SetWaitForAbsentAsync(string gameId, bool wait)
	{
		try
		{
			return (await _httpClient.PostAsJsonAsync("api/game/" + gameId + "/settings/wait-for-absent", new SetWaitForAbsentRequest
			{
				Wait = wait
			})).IsSuccessStatusCode;
		}
		catch
		{
			return false;
		}
	}

	public async Task<bool?> SetGameVisibilityAsync(string gameId, bool isPublic)
	{
		try
		{
			if (!(await _httpClient.PostAsJsonAsync("api/game/" + gameId + "/visibility", new SetGameVisibilityRequest
			{
				IsPublic = isPublic
			})).IsSuccessStatusCode)
			{
				return null;
			}
			return isPublic;
		}
		catch
		{
			return null;
		}
	}

	public async Task<List<OpenTableDto>> GetOpenTablesAsync()
	{
		try
		{
			return (await _httpClient.GetFromJsonAsync<List<OpenTableDto>>("api/game/open")) ?? new List<OpenTableDto>();
		}
		catch
		{
			return new List<OpenTableDto>();
		}
	}

	public async Task<bool> UpdateHeroAsync(string gameId, string heroId, string aspect = "aggression", long? deckId = null)
	{
		try
		{
			if ((await _httpClient.PostAsJsonAsync("api/game/" + gameId + "/hero", new UpdateHeroRequest
			{
				HeroId = heroId,
				Aspect = aspect,
				DeckId = deckId
			})).IsSuccessStatusCode)
			{
				string message = (deckId.HasValue ? $"Hero selected: {heroId} (MarvelCDB deck #{deckId})" : $"Hero selected: {heroId} ({aspect})");
				_toastService.ShowInfo(message);
				return true;
			}
			_toastService.ShowWarning("Failed to select hero. Please try again.", "Selection Failed");
			return false;
		}
		catch
		{
			return false;
		}
	}

	public async Task<bool> UpdateReadyAsync(string gameId, bool isReady)
	{
		try
		{
			return (await _httpClient.PostAsJsonAsync("api/game/" + gameId + "/ready", new UpdateReadyRequest
			{
				IsReady = isReady
			})).IsSuccessStatusCode;
		}
		catch
		{
			return false;
		}
	}

	public async Task<bool> StartGameAsync(string gameId)
	{
		try
		{
			if ((await _httpClient.PostAsync("api/game/" + gameId + "/start", null)).IsSuccessStatusCode)
			{
				_toastService.ShowSuccess("Game is starting!");
				return true;
			}
			_toastService.ShowError("Failed to start game. Make sure all players are ready.", "Start Failed");
			return false;
		}
		catch (HttpRequestException)
		{
			_toastService.ShowError("Unable to connect to game server.", "Connection Error");
			return false;
		}
		catch
		{
			return false;
		}
	}

	public async Task<GameStateSnapshot?> GetGameStateAsync(string gameId, bool spectate = false)
	{
		string endpoint = "api/game/" + gameId + "/state" + (spectate ? "?spectate=true" : "");
		return await _retryService.GetWithRetryAsync<GameStateSnapshot>(endpoint);
	}

	public async Task<GameStateSnapshot?> SubmitActionAsync(string gameId, PlayerAction action)
	{
		return await _retryService.PostWithRetryAsync<PlayerAction, GameStateSnapshot>("api/game/" + gameId + "/action", action);
	}

	public async Task<GameStateSnapshot?> SubmitDefenderDecisionAsync(string gameId, string defenderId)
	{
		return await _retryService.PostWithRetryAsync<object, GameStateSnapshot>("api/game/" + gameId + "/defend", new
		{
			DefenderId = defenderId
		});
	}

	public async Task<GameStateSnapshot?> SubmitInterruptDecisionAsync(string gameId, string? interruptId, List<string>? resourceCardIds = null, List<string>? resourceAbilityIds = null, string? targetId = null)
	{
		return await _retryService.PostWithRetryAsync<object, GameStateSnapshot>("api/game/" + gameId + "/interrupt", new
		{
			InterruptId = interruptId,
			ResourceCardIds = resourceCardIds,
			ResourceAbilityIds = resourceAbilityIds,
			TargetId = targetId
		});
	}

	public async Task<GameStateSnapshot?> SubmitCardChoiceAsync(string gameId, string choiceId, string? playerId = null)
	{
		return await _retryService.PostWithRetryAsync<object, GameStateSnapshot>("api/game/" + gameId + "/choice", new
		{
			ChoiceId = choiceId,
			PlayerId = playerId
		});
	}

	public async Task<GameStateSnapshot?> SubmitIndirectDamageAsync(string gameId, string allocationJson)
	{
		return await _retryService.PostWithRetryAsync<object, GameStateSnapshot>("api/game/" + gameId + "/indirect-damage", new
		{
			AllocationJson = allocationJson
		});
	}

	public async Task<GameStateSnapshot?> ContinueVillainPhaseAsync(string gameId)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsync("api/game/" + gameId + "/villain-phase/continue", null);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return await httpResponseMessage.Content.ReadFromJsonAsync<GameStateSnapshot>();
			}
			_toastService.ShowWarning("Failed to continue villain phase.", "Continue Failed");
			return null;
		}
		catch (HttpRequestException)
		{
			_toastService.ShowError("Lost connection to game server.", "Connection Error");
			return null;
		}
		catch
		{
			return null;
		}
	}

	public async Task SetAutoResolveEncountersAsync(string gameId, bool enabled)
	{
		try
		{
			await _httpClient.PostAsJsonAsync("api/game/" + gameId + "/settings/auto-resolve-encounters", new
			{
				Enabled = enabled
			});
		}
		catch
		{
		}
	}

	public async Task<GameStateSnapshot?> SubmitMulliganAsync(string gameId, List<string> cardIdsToMulligan, string? decisionId = null)
	{
		return await _retryService.PostWithRetryAsync<object, GameStateSnapshot>("api/game/" + gameId + "/mulligan", new
		{
			CardIdsToMulligan = cardIdsToMulligan,
			DecisionId = decisionId
		});
	}

	public async Task<GameStateSnapshot?> AcknowledgeNotificationAsync(string gameId)
	{
		return await _retryService.PostWithRetryAsync<object, GameStateSnapshot>("api/game/" + gameId + "/acknowledge", new { });
	}

	public async Task<GameStateSnapshot?> NotifyRuleLookupAsync(string gameId, string? playerId = null)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsJsonAsync("api/game/" + gameId + "/rules-lookup", new { playerId });
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return await httpResponseMessage.Content.ReadFromJsonAsync<GameStateSnapshot>();
			}
			return null;
		}
		catch
		{
			return null;
		}
	}

	public async Task<GameStateSnapshot?> ExecuteDebugCommandAsync(string gameId, object debugCommand)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsJsonAsync("api/game/" + gameId + "/debug", debugCommand);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return await httpResponseMessage.Content.ReadFromJsonAsync<GameStateSnapshot>();
			}
			_toastService.ShowWarning("Failed to execute debug command.", "Debug Command Failed");
			return null;
		}
		catch (HttpRequestException)
		{
			_toastService.ShowError("Lost connection to game server.", "Connection Error");
			return null;
		}
		catch
		{
			return null;
		}
	}

	public async Task<GameStateSnapshot?> CreateLocalMultiplayerGameAsync(CreateLocalGameRequest request)
	{
		_ = 2;
		try
		{
			Console.WriteLine("[GameApiService] Creating local multiplayer game: " + request.GameId);
			HttpResponseMessage response = await _httpClient.PostAsJsonAsync("api/game/local", request);
			if (response.IsSuccessStatusCode)
			{
				GameStateSnapshot result = await response.Content.ReadFromJsonAsync<GameStateSnapshot>();
				_toastService.ShowSuccess("Two-handed game created!");
				return result;
			}
			string value = await response.Content.ReadAsStringAsync();
			Console.WriteLine($"[GameApiService] Failed to create local game: {response.StatusCode} - {value}");
			_toastService.ShowError("Failed to create two-handed game. Please try again.", "Create Failed");
			return null;
		}
		catch (HttpRequestException ex)
		{
			Console.WriteLine("[GameApiService] HttpRequestException: " + ex.Message);
			_toastService.ShowError("Unable to connect to game server.", "Connection Error");
			return null;
		}
		catch (Exception value2)
		{
			Console.WriteLine($"[GameApiService] Exception: {value2}");
			_toastService.ShowError("An unexpected error occurred.", "Error");
			return null;
		}
	}

	public async Task<GameStateSnapshot?> UndoLastActionAsync(string gameId, int steps = 1)
	{
		_ = 2;
		try
		{
			Console.WriteLine("[GameApiService] UndoLastActionAsync called for game " + gameId);
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsync($"api/game/{gameId}/undo?steps={steps}", null);
			Console.WriteLine($"[GameApiService] Undo response status: {httpResponseMessage.StatusCode}");
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				GameStateSnapshot gameStateSnapshot = await httpResponseMessage.Content.ReadFromJsonAsync<GameStateSnapshot>();
				Console.WriteLine($"[GameApiService] Undo state deserialized: turn {gameStateSnapshot?.TurnNumber}, hand count {(gameStateSnapshot?.Players?.Values.FirstOrDefault()?.Hand?.Count).GetValueOrDefault()}");
				if (gameStateSnapshot != null && gameStateSnapshot.UndoneSteps == 0)
				{
					_toastService.ShowWarning(gameStateSnapshot.UndoRefusedReason ?? "Nothing to undo", "Can't undo");
				}
				else
				{
					string text = gameStateSnapshot?.UndoRefusedReason;
					if (text != null)
					{
						_toastService.ShowInfo($"Undid {gameStateSnapshot.UndoneSteps} of {steps}. {text}.");
					}
					else
					{
						_toastService.ShowInfo((gameStateSnapshot != null && gameStateSnapshot.UndoneSteps > 1) ? $"Undid {gameStateSnapshot.UndoneSteps} actions" : "Action undone");
					}
				}
				return gameStateSnapshot;
			}
			string text2 = await httpResponseMessage.Content.ReadAsStringAsync();
			Console.WriteLine("[GameApiService] Undo failed: " + text2);
			_toastService.ShowWarning((text2.Length > 0) ? text2 : "Cannot undo at this time", "Undo Failed");
			return null;
		}
		catch (HttpRequestException ex)
		{
			Console.WriteLine("[GameApiService] Undo HttpRequestException: " + ex.Message);
			_toastService.ShowError("Lost connection to game server.", "Connection Error");
			return null;
		}
		catch (Exception value)
		{
			Console.WriteLine($"[GameApiService] Undo unexpected exception: {value}");
			return null;
		}
	}

	public async Task<GameStateSnapshot?> AnswerGameEndAsync(string gameId, bool keep)
	{
		_ = 2;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsync("api/game/" + gameId + "/game-end/" + (keep ? "keep" : "take-back"), null);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				GameStateSnapshot gameStateSnapshot = await httpResponseMessage.Content.ReadFromJsonAsync<GameStateSnapshot>();
				if (!keep && gameStateSnapshot != null && gameStateSnapshot.UndoneSteps == 0 && gameStateSnapshot.GameEndPending != null)
				{
					_toastService.ShowWarning(gameStateSnapshot.UndoRefusedReason ?? "That move can't be taken back", "Can't take it back");
				}
				return gameStateSnapshot;
			}
			string text = await httpResponseMessage.Content.ReadAsStringAsync();
			_toastService.ShowWarning((text.Length > 0) ? text : "That didn't go through. Try again.", keep ? "Can't end the game" : "Can't take it back");
			return null;
		}
		catch (HttpRequestException)
		{
			_toastService.ShowError("Lost connection to game server.", "Connection Error");
			return null;
		}
		catch (Exception value)
		{
			Console.WriteLine($"[GameApiService] AnswerGameEnd exception: {value}");
			return null;
		}
	}

	public async Task<GameStateSnapshot?> CreatePlaytestGameAsync(CreatePlaytestRequest request)
	{
		_ = 2;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsJsonAsync("api/game/playtest", request);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return await httpResponseMessage.Content.ReadFromJsonAsync<GameStateSnapshot>();
			}
			string text = await httpResponseMessage.Content.ReadAsStringAsync();
			_toastService.ShowError((text.Length > 0) ? text : "Failed to create playtest game.", "Error");
			return null;
		}
		catch (Exception ex)
		{
			_toastService.ShowError("Error: " + ex.Message, "Connection Error");
			return null;
		}
	}

	public async Task<GameStateSnapshot?> CreateCustomGameAsync(CreatePlaytestRequest request)
	{
		_ = 2;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsJsonAsync("api/game/custom", request);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return await httpResponseMessage.Content.ReadFromJsonAsync<GameStateSnapshot>();
			}
			string text = await httpResponseMessage.Content.ReadAsStringAsync();
			_toastService.ShowError((text.Length > 0) ? text : "Failed to create custom game.", "Error");
			return null;
		}
		catch (Exception ex)
		{
			_toastService.ShowError("Error: " + ex.Message, "Connection Error");
			return null;
		}
	}

	public async Task<GameStateSnapshot?> CreateTutorialGameAsync(string tutorialId)
	{
		_ = 2;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsync("api/game/tutorial/" + Uri.EscapeDataString(tutorialId), null);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return await httpResponseMessage.Content.ReadFromJsonAsync<GameStateSnapshot>();
			}
			string text = await httpResponseMessage.Content.ReadAsStringAsync();
			_toastService.ShowError((text.Length > 0) ? text : "Failed to start the tutorial.", "Error");
			return null;
		}
		catch (Exception ex)
		{
			_toastService.ShowError("Error: " + ex.Message, "Connection Error");
			return null;
		}
	}

	public async Task<SimulateTurnResponse?> SimulateTurnAsync(string gameId, int? iterations = null)
	{
		_ = 2;
		try
		{
			SimulateTurnRequest value = new SimulateTurnRequest
			{
				Iterations = iterations
			};
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsJsonAsync("api/game/" + gameId + "/simulate-turn", value);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return await httpResponseMessage.Content.ReadFromJsonAsync<SimulateTurnResponse>();
			}
			string text = await httpResponseMessage.Content.ReadAsStringAsync();
			_toastService.ShowError((text.Length > 0) ? text : "Failed to simulate turn.", "Error");
			return null;
		}
		catch (Exception ex)
		{
			_toastService.ShowError("Error: " + ex.Message, "Connection Error");
			return null;
		}
	}

	public async Task<ApplySimulationResponse?> ApplySimulationAsync(string gameId, string simulationId)
	{
		_ = 2;
		try
		{
			ApplySimulationRequest value = new ApplySimulationRequest
			{
				SimulationId = simulationId
			};
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsJsonAsync("api/game/" + gameId + "/apply-simulation", value);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return await httpResponseMessage.Content.ReadFromJsonAsync<ApplySimulationResponse>();
			}
			string text = await httpResponseMessage.Content.ReadAsStringAsync();
			_toastService.ShowError((text.Length > 0) ? text : "Failed to apply simulation.", "Error");
			return null;
		}
		catch (Exception ex)
		{
			_toastService.ShowError("Error: " + ex.Message, "Connection Error");
			return null;
		}
	}

	public async Task<DiscardSimulationResponse?> DiscardSimulationAsync(string gameId, string simulationId)
	{
		_ = 2;
		try
		{
			DiscardSimulationRequest value = new DiscardSimulationRequest
			{
				SimulationId = simulationId
			};
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsJsonAsync("api/game/" + gameId + "/discard-simulation", value);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return await httpResponseMessage.Content.ReadFromJsonAsync<DiscardSimulationResponse>();
			}
			string text = await httpResponseMessage.Content.ReadAsStringAsync();
			_toastService.ShowError((text.Length > 0) ? text : "Failed to discard simulation.", "Error");
			return null;
		}
		catch (Exception ex)
		{
			_toastService.ShowError("Error: " + ex.Message, "Connection Error");
			return null;
		}
	}
}
