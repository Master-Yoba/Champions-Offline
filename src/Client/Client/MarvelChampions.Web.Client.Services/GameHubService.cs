using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Http.Connections.Client;
using Microsoft.AspNetCore.SignalR.Client;

namespace MarvelChampions.Web.Client.Services;

public class GameHubService : IAsyncDisposable
{
	private HubConnection? _hubConnection;

	private readonly string _hubUrl;

	private readonly JsonSerializerOptions _jsonOptions;

	private (string GameId, string PlayerId, string HeroId)? _lastJoin;

	private readonly HashSet<int> _watchedRuns = new HashSet<int>();

	private (string GameId, string Name)? _lastSpectate;

	public bool IsConnected
	{
		get
		{
			HubConnection? hubConnection = _hubConnection;
			if (hubConnection == null)
			{
				return false;
			}
			return hubConnection.State == HubConnectionState.Connected;
		}
	}

	public HubConnectionState ConnectionState => _hubConnection?.State ?? HubConnectionState.Disconnected;

	public event Action<List<AnnouncementDto>?>? OnAnnouncement;

	public event Action? OnOpenTablesChanged;

	public event Action<GameStateSnapshot>? OnStateUpdated;

	public event Action<DecisionRequest>? OnDecisionRequired;

	public event Action<PlayerJoinedEvent>? OnPlayerJoined;

	public event Action<PlayerLeftEvent>? OnPlayerLeft;

	public event Action<PlayerReadyChangedEvent>? OnPlayerReadyChanged;

	public event Action<PlayerHeroChangedEvent>? OnPlayerHeroChanged;

	public event Action<LobbyInfoEvent>? OnLobbyInfo;

	public event Action<GameStartedEvent>? OnGameStarted;

	public event Action<GameOverEvent>? OnGameOver;

	public event Action<string>? OnPlayerDisconnected;

	public event Action<ChatMessageEvent>? OnChatMessage;

	public event Action<List<AISuggestionDto>>? OnAISuggestions;

	public event Action<ActionFailedEvent>? OnActionFailed;

	public event Action<string>? OnStartGameFailed;

	public event Action<string>? OnGameNotFound;

	public event Action<string>? OnResetGameFailed;

	public event Action<GameResetEvent>? OnGameReset;

	public event Action<int, string>? OnCampaignRunUpdated;

	public event Action? OnConnected;

	public event Action<string?>? OnDisconnected;

	public event Action? OnReconnecting;

	public event Action<string?>? OnReconnected;

	public event Action<SpectatorInfo>? OnSpectatorJoined;

	public event Action<string>? OnSpectatorLeft;

	public event Action<List<SpectatorInfo>>? OnSpectatorRoster;

	public event Action<string, string>? OnSpectatorMessage;

	public GameHubService(string hubUrl)
	{
		_hubUrl = hubUrl;
		_jsonOptions = new JsonSerializerOptions
		{
			PropertyNameCaseInsensitive = true
		};
	}

	public async Task StartAsync(string? accessToken = null)
	{
		if (_hubConnection != null)
		{
			await _hubConnection.DisposeAsync();
		}
		IHubConnectionBuilder hubConnectionBuilder = ((IHubConnectionBuilder)new HubConnectionBuilder()).WithUrl(_hubUrl, (Action<HttpConnectionOptions>)((HttpConnectionOptions options) =>
		{
			if (!string.IsNullOrEmpty(accessToken))
			{
				options.AccessTokenProvider = () => Task.FromResult(accessToken);
			}
		})).WithAutomaticReconnect(new TimeSpan[4]
		{
			TimeSpan.Zero,
			TimeSpan.FromSeconds(2L),
			TimeSpan.FromSeconds(5L),
			TimeSpan.FromSeconds(10L)
		});
		_hubConnection = hubConnectionBuilder.Build();
		_hubConnection.ServerTimeout = TimeSpan.FromSeconds(60L);
		_hubConnection.KeepAliveInterval = TimeSpan.FromSeconds(15L);
		RegisterEventHandlers();
		RegisterConnectionHandlers();
		await _hubConnection.StartAsync();
		OnConnected?.Invoke();
	}

	private void RegisterEventHandlers()
	{
		if (_hubConnection == null)
		{
			return;
		}
		_hubConnection.On("PlayerJoined", (JsonElement data) =>
		{
			try
			{
				PlayerJoinedEvent playerJoinedEvent = JsonSerializer.Deserialize<PlayerJoinedEvent>(data.GetRawText(), _jsonOptions);
				if (playerJoinedEvent != null)
				{
					OnPlayerJoined?.Invoke(playerJoinedEvent);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing PlayerJoined: " + ex.Message);
			}
		});
		_hubConnection.On("PlayerLeft", (JsonElement data) =>
		{
			try
			{
				PlayerLeftEvent playerLeftEvent = JsonSerializer.Deserialize<PlayerLeftEvent>(data.GetRawText(), _jsonOptions);
				if (playerLeftEvent != null)
				{
					OnPlayerLeft?.Invoke(playerLeftEvent);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing PlayerLeft: " + ex.Message);
			}
		});
		_hubConnection.On("PlayerReadyChanged", (JsonElement data) =>
		{
			try
			{
				PlayerReadyChangedEvent playerReadyChangedEvent = JsonSerializer.Deserialize<PlayerReadyChangedEvent>(data.GetRawText(), _jsonOptions);
				if (playerReadyChangedEvent != null)
				{
					OnPlayerReadyChanged?.Invoke(playerReadyChangedEvent);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing PlayerReadyChanged: " + ex.Message);
			}
		});
		_hubConnection.On("PlayerHeroChanged", (JsonElement data) =>
		{
			try
			{
				PlayerHeroChangedEvent playerHeroChangedEvent = JsonSerializer.Deserialize<PlayerHeroChangedEvent>(data.GetRawText(), _jsonOptions);
				if (playerHeroChangedEvent != null)
				{
					OnPlayerHeroChanged?.Invoke(playerHeroChangedEvent);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing PlayerHeroChanged: " + ex.Message);
			}
		});
		_hubConnection.On("LobbyInfo", (JsonElement data) =>
		{
			try
			{
				LobbyInfoEvent lobbyInfoEvent = JsonSerializer.Deserialize<LobbyInfoEvent>(data.GetRawText(), _jsonOptions);
				if (lobbyInfoEvent != null)
				{
					OnLobbyInfo?.Invoke(lobbyInfoEvent);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing LobbyInfo: " + ex.Message);
			}
		});
		_hubConnection.On("GameStarted", (JsonElement data) =>
		{
			try
			{
				GameStartedEvent gameStartedEvent = JsonSerializer.Deserialize<GameStartedEvent>(data.GetRawText(), _jsonOptions);
				if (gameStartedEvent != null)
				{
					OnGameStarted?.Invoke(gameStartedEvent);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing GameStarted: " + ex.Message);
			}
		});
		_hubConnection.On("OpenTablesChanged", () =>
		{
			OnOpenTablesChanged?.Invoke();
		});
		_hubConnection.On("Announcement", (List<AnnouncementDto>? announcements) =>
		{
			OnAnnouncement?.Invoke(announcements);
		});
		_hubConnection.On("StateUpdated", (GameStateSnapshot state) =>
		{
			OnStateUpdated?.Invoke(state);
		});
		_hubConnection.On("DecisionRequired", (DecisionRequest decision) =>
		{
			OnDecisionRequired?.Invoke(decision);
		});
		_hubConnection.On("GameOver", (JsonElement data) =>
		{
			try
			{
				GameOverEvent gameOverEvent = JsonSerializer.Deserialize<GameOverEvent>(data.GetRawText(), _jsonOptions);
				if (gameOverEvent != null)
				{
					OnGameOver?.Invoke(gameOverEvent);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing GameOver: " + ex.Message);
			}
		});
		_hubConnection.On("ChatMessage", (JsonElement data) =>
		{
			try
			{
				ChatMessageEvent chatMessageEvent = JsonSerializer.Deserialize<ChatMessageEvent>(data.GetRawText(), _jsonOptions);
				if (chatMessageEvent != null)
				{
					OnChatMessage?.Invoke(chatMessageEvent);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing ChatMessage: " + ex.Message);
			}
		});
		_hubConnection.On("AISuggestions", (List<AISuggestionDto> suggestions) =>
		{
			OnAISuggestions?.Invoke(suggestions);
		});
		_hubConnection.On("ActionFailed", (JsonElement data) =>
		{
			try
			{
				ActionFailedEvent actionFailedEvent = JsonSerializer.Deserialize<ActionFailedEvent>(data.GetRawText(), _jsonOptions);
				if (actionFailedEvent != null)
				{
					OnActionFailed?.Invoke(actionFailedEvent);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing ActionFailed: " + ex.Message);
			}
		});
		_hubConnection.On("StartGameFailed", (JsonElement data) =>
		{
			try
			{
				string obj = (data.TryGetProperty("errorMessage", out var value) ? value : data.GetProperty("ErrorMessage")).GetString() ?? "Unknown error";
				OnStartGameFailed?.Invoke(obj);
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing StartGameFailed: " + ex.Message);
				OnStartGameFailed?.Invoke("Failed to start game");
			}
		});
		_hubConnection.On("CampaignRunUpdated", (JsonElement data) =>
		{
			try
			{
				int @int = data.GetProperty("runId").GetInt32();
				string arg = (data.TryGetProperty("what", out var value) ? (value.GetString() ?? "") : "");
				OnCampaignRunUpdated?.Invoke(@int, arg);
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing CampaignRunUpdated: " + ex.Message);
			}
		});
		_hubConnection.On("PlayerDisconnected", (JsonElement data) =>
		{
			try
			{
				string obj = data.GetProperty("PlayerId").GetString() ?? "";
				OnPlayerDisconnected?.Invoke(obj);
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing PlayerDisconnected: " + ex.Message);
			}
		});
		_hubConnection.On("GameNotFound", (JsonElement data) =>
		{
			try
			{
				string obj = data.GetProperty("GameId").GetString() ?? "";
				OnGameNotFound?.Invoke(obj);
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing GameNotFound: " + ex.Message);
			}
		});
		_hubConnection.On("GameReset", (JsonElement data) =>
		{
			try
			{
				GameResetEvent gameResetEvent = JsonSerializer.Deserialize<GameResetEvent>(data.GetRawText(), _jsonOptions);
				if (gameResetEvent != null)
				{
					OnGameReset?.Invoke(gameResetEvent);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing GameReset: " + ex.Message);
			}
		});
		_hubConnection.On("ResetGameFailed", (JsonElement data) =>
		{
			try
			{
				string obj = data.GetProperty("ErrorMessage").GetString() ?? "Unknown error";
				OnResetGameFailed?.Invoke(obj);
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing ResetGameFailed: " + ex.Message);
				OnResetGameFailed?.Invoke("Failed to reset game");
			}
		});
		_hubConnection.On("SpectatorJoined", (JsonElement data) =>
		{
			try
			{
				SpectatorInfo spectatorInfo = JsonSerializer.Deserialize<SpectatorInfo>(data.GetRawText(), _jsonOptions);
				if (spectatorInfo != null)
				{
					OnSpectatorJoined?.Invoke(spectatorInfo);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing SpectatorJoined: " + ex.Message);
			}
		});
		_hubConnection.On("SpectatorLeft", (string spectatorId) =>
		{
			OnSpectatorLeft?.Invoke(spectatorId);
		});
		_hubConnection.On("SpectatorRoster", (JsonElement data) =>
		{
			try
			{
				List<SpectatorInfo> list = JsonSerializer.Deserialize<List<SpectatorInfo>>(data.GetRawText(), _jsonOptions);
				OnSpectatorRoster?.Invoke(list ?? new List<SpectatorInfo>());
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error parsing SpectatorRoster: " + ex.Message);
			}
		});
		_hubConnection.On("SpectatorMessage", (string name, string message) =>
		{
			OnSpectatorMessage?.Invoke(name, message);
		});
	}

	private void RegisterConnectionHandlers()
	{
		if (_hubConnection == null)
		{
			return;
		}
		_hubConnection.Closed += async (Exception? error) =>
		{
			OnDisconnected?.Invoke(error?.Message);
			await Task.CompletedTask;
		};
		_hubConnection.Reconnecting += async (Exception? error) =>
		{
			OnReconnecting?.Invoke();
			await Task.CompletedTask;
		};
		_hubConnection.Reconnected += async (string? connectionId) =>
		{
			foreach (int item in _watchedRuns.ToList())
			{
				try
				{
					await _hubConnection.InvokeAsync("WatchCampaignRun", item);
				}
				catch (Exception ex)
				{
					Console.WriteLine("[GameHubService] Re-watch of campaign run failed: " + ex.Message);
				}
			}
			(string, string, string)? lastJoin = _lastJoin;
			if (lastJoin.HasValue)
			{
				(string, string, string) valueOrDefault = lastJoin.GetValueOrDefault();
				try
				{
					await _hubConnection.InvokeAsync("JoinGame", valueOrDefault.Item1, valueOrDefault.Item2, valueOrDefault.Item3);
				}
				catch (Exception ex2)
				{
					Console.WriteLine("[GameHubService] Rejoin after reconnect failed: " + ex2.Message);
				}
			}
			(string, string)? lastSpectate = _lastSpectate;
			if (lastSpectate.HasValue)
			{
				(string, string) valueOrDefault2 = lastSpectate.GetValueOrDefault();
				try
				{
					await _hubConnection.InvokeAsync("JoinAsSpectator", valueOrDefault2.Item1, valueOrDefault2.Item2);
				}
				catch (Exception ex3)
				{
					Console.WriteLine("[GameHubService] Re-watch after reconnect failed: " + ex3.Message);
				}
			}
			OnReconnected?.Invoke(connectionId);
			OnConnected?.Invoke();
		};
	}

	public async Task JoinGameAsync(string gameId, string playerId, string heroId)
	{
		_lastJoin = (gameId, playerId, heroId);
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("JoinGame", gameId, playerId, heroId);
		}
	}

	public async Task WatchCampaignRunAsync(int runId)
	{
		_watchedRuns.Add(runId);
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("WatchCampaignRun", runId);
		}
	}

	public async Task UnwatchCampaignRunAsync(int runId)
	{
		_watchedRuns.Remove(runId);
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("UnwatchCampaignRun", runId);
		}
	}

	public async Task LeaveGameAsync(string gameId)
	{
		_lastJoin = null;
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("LeaveGame", gameId);
		}
	}

	public async Task SetReadyAsync(string gameId, bool isReady, string? heroId = null)
	{
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("SetReady", gameId, isReady, heroId);
		}
	}

	public async Task SelectHeroAsync(string gameId, string heroId)
	{
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("SelectHero", gameId, heroId);
		}
	}

	public async Task GetGameStateAsync(string gameId)
	{
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("GetGameState", gameId);
		}
	}

	public async Task GetLobbyInfoAsync(string gameId)
	{
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("GetLobbyInfo", gameId);
		}
	}

	public async Task ResetGameAsync(string gameId)
	{
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("ResetGame", gameId);
		}
	}

	public async Task SendChatMessageAsync(string gameId, string message)
	{
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("SendChatMessage", gameId, message);
		}
	}

	public async Task RequestAISuggestionAsync(string gameId, string playerId)
	{
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("RequestAISuggestion", gameId, playerId);
		}
	}

	public async Task JoinAsSpectatorAsync(string gameId, string spectatorName)
	{
		_lastSpectate = (gameId, spectatorName);
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("JoinAsSpectator", gameId, spectatorName);
		}
	}

	public async Task LeaveSpectatorModeAsync(string gameId)
	{
		_lastSpectate = null;
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("LeaveSpectatorMode", gameId);
		}
	}

	public async Task SendSpectatorMessageAsync(string gameId, string message)
	{
		if (_hubConnection != null)
		{
			await _hubConnection.InvokeAsync("SendSpectatorMessage", gameId, message);
		}
	}

	public async ValueTask DisposeAsync()
	{
		if (_hubConnection != null)
		{
			await _hubConnection.DisposeAsync();
		}
	}
}
