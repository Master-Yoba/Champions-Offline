using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class ReplayRecorderService
{
	public const int KeepFrames = 30;

	private readonly IToastService _toastService;

	private readonly HttpClient _httpClient;

	private readonly IJSRuntime _jsRuntime;

	private ReplayData? _currentRecording;

	private bool _isRecording;

	private DateTime _recordingStartTime;

	private string _currentGameId = "";

	private string _currentGameName = "";

	private const int MaxRetries = 3;

	private const int InitialRetryDelayMs = 1000;

	private static readonly TimeSpan UploadTimeout = TimeSpan.FromMinutes(3L);

	public bool IsRecording => _isRecording;

	public IReadOnlyList<GameStateSnapshot> RecentFrames
	{
		get
		{
			IReadOnlyList<GameStateSnapshot> readOnlyList = _currentRecording?.Frames;
			return readOnlyList ?? Array.Empty<GameStateSnapshot>();
		}
	}

	public int FrameCount => _currentRecording?.Frames.Count ?? 0;

	public TimeSpan RecordingDuration
	{
		get
		{
			if (!_isRecording)
			{
				return TimeSpan.Zero;
			}
			return DateTime.UtcNow - _recordingStartTime;
		}
	}

	public event Action? OnRecordingStateChanged;

	public ReplayRecorderService(IToastService toastService, HttpClient httpClient, IJSRuntime jsRuntime)
	{
		_toastService = toastService;
		_httpClient = httpClient;
		_jsRuntime = jsRuntime;
	}

	public void StartRecording(string gameId, string gameName, List<string> playerNames, string villainName, string? challengeLinkId = null, string? attemptId = null)
	{
		Console.WriteLine($"[ReplayRecorder] StartRecording called for game {gameId}, challengeLinkId={challengeLinkId}, attemptId={attemptId}");
		if (_isRecording)
		{
			_toastService.ShowWarning("Already recording a game");
			return;
		}
		_currentGameId = gameId;
		_currentGameName = gameName;
		_recordingStartTime = DateTime.UtcNow;
		_currentRecording = new ReplayData
		{
			Metadata = new ReplayMetadata
			{
				GameId = gameId,
				GameName = gameName,
				RecordedAt = _recordingStartTime,
				Players = playerNames,
				Villain = villainName,
				ChallengeLinkId = challengeLinkId,
				AttemptId = attemptId
			},
			Frames = new List<GameStateSnapshot>(),
			Events = new List<ReplayEvent>()
		};
		_isRecording = true;
		OnRecordingStateChanged?.Invoke();
		Console.WriteLine("[ReplayRecorder] Recording started for " + gameName + " vs " + villainName);
		_toastService.ShowInfo("Recording started");
	}

	public void RecordFrame(GameStateSnapshot gameState)
	{
		if (!_isRecording || _currentRecording == null)
		{
			return;
		}
		GameStateSnapshot gameStateSnapshot = CreateReplayFrame(gameState);
		if (gameStateSnapshot != null)
		{
			_currentRecording.Frames.Add(gameStateSnapshot);
			if (_currentRecording.Frames.Count > 30)
			{
				_currentRecording.Frames.RemoveRange(0, _currentRecording.Frames.Count - 30);
			}
			CheckForEvents(gameStateSnapshot);
			_currentRecording.Metadata.TotalTurns = gameStateSnapshot.TurnNumber;
			if (gameStateSnapshot.GameOver)
			{
				_currentRecording.Metadata.Outcome = "Game Ended";
			}
		}
	}

	private GameStateSnapshot CreateReplayFrame(GameStateSnapshot source)
	{
		GameStateSnapshot gameStateSnapshot = new GameStateSnapshot
		{
			GameId = source.GameId,
			TurnNumber = source.TurnNumber,
			CurrentPhase = source.CurrentPhase,
			ActivePlayerId = source.ActivePlayerId,
			GameOver = source.GameOver,
			Result = source.Result,
			ResultMessage = source.ResultMessage,
			CurrentPlayerNumber = source.CurrentPlayerNumber,
			PlayerCount = source.PlayerCount,
			FirstPlayerNumber = source.FirstPlayerNumber,
			IsLocalMultiplayer = source.IsLocalMultiplayer,
			AccelerationTokens = source.AccelerationTokens,
			EncounterDeckCount = source.EncounterDeckCount,
			EncounterDiscardCount = source.EncounterDiscardCount,
			DealtEncounterCardsCount = source.DealtEncounterCardsCount,
			DealtBoostCardsCount = source.DealtBoostCardsCount,
			CanUndo = source.CanUndo,
			UndoDescription = source.UndoDescription,
			UndoBlockedReason = source.UndoBlockedReason
		};
		if (source.Villain != null)
		{
			gameStateSnapshot.Villain = new VillainStateDto
			{
				VillainId = source.Villain.VillainId,
				Name = source.Villain.Name,
				Stage = source.Villain.Stage,
				Health = source.Villain.Health,
				MaxHealth = source.Villain.MaxHealth,
				Attack = source.Villain.Attack,
				Scheme = source.Villain.Scheme,
				Stunned = source.Villain.Stunned,
				Confused = source.Villain.Confused,
				Tough = source.Villain.Tough,
				ImageUrl = source.Villain.ImageUrl,
				BoostCardCount = source.Villain.BoostCardCount,
				Tokens = (source.Villain.Tokens?.ToList() ?? new List<TokenDto>()),
				Attachments = (source.Villain.Attachments?.ToList() ?? new List<CardDto>())
			};
		}
		gameStateSnapshot.MainSchemes = source.MainSchemes?.Select((SchemeStateDto s) => new SchemeStateDto
		{
			SchemeId = s.SchemeId,
			Name = s.Name,
			Type = s.Type,
			Threat = s.Threat,
			ThreatLimit = s.ThreatLimit,
			CanThwart = s.CanThwart,
			Crisis = s.Crisis,
			AccelerationIcons = s.AccelerationIcons,
			ImageUrl = s.ImageUrl,
			AttachedCards = (s.AttachedCards?.ToList() ?? new List<CardDto>()),
			Tokens = (s.Tokens?.ToList() ?? new List<TokenDto>()),
			Stage = s.Stage,
			TotalStages = s.TotalStages,
			IsFinalStage = s.IsFinalStage
		}).ToList() ?? new List<SchemeStateDto>();
		gameStateSnapshot.SideSchemes = source.SideSchemes?.Select((SchemeStateDto s) => new SchemeStateDto
		{
			SchemeId = s.SchemeId,
			Name = s.Name,
			Type = s.Type,
			Threat = s.Threat,
			ThreatLimit = s.ThreatLimit,
			CanThwart = s.CanThwart,
			Crisis = s.Crisis,
			AccelerationIcons = s.AccelerationIcons,
			ImageUrl = s.ImageUrl,
			AttachedCards = (s.AttachedCards?.ToList() ?? new List<CardDto>()),
			Tokens = (s.Tokens?.ToList() ?? new List<TokenDto>())
		}).ToList() ?? new List<SchemeStateDto>();
		gameStateSnapshot.Minions = source.Minions?.Select((MinionStateDto m) => new MinionStateDto
		{
			UniqueId = m.UniqueId,
			MinionId = m.MinionId,
			Name = m.Name,
			Health = m.Health,
			MaxHealth = m.MaxHealth,
			Attack = m.Attack,
			Scheme = m.Scheme,
			Stunned = m.Stunned,
			Confused = m.Confused,
			Tough = m.Tough,
			EngagedWithPlayerId = m.EngagedWithPlayerId,
			Keywords = (m.Keywords?.ToList() ?? new List<string>()),
			ImageUrl = m.ImageUrl,
			Attachments = (m.Attachments?.ToList() ?? new List<CardDto>()),
			BoostCardCount = m.BoostCardCount,
			AccelerationTokens = m.AccelerationTokens,
			HasActionAbility = m.HasActionAbility
		}).ToList() ?? new List<MinionStateDto>();
		gameStateSnapshot.Environments = source.Environments?.ToList() ?? new List<CardDto>();
		gameStateSnapshot.Obligations = source.Obligations?.ToList() ?? new List<CardDto>();
		gameStateSnapshot.Players = new Dictionary<string, PlayerStateDto>();
		if (source.Players != null)
		{
			foreach (KeyValuePair<string, PlayerStateDto> player in source.Players)
			{
				PlayerStateDto value = player.Value;
				gameStateSnapshot.Players[player.Key] = new PlayerStateDto
				{
					PlayerId = value.PlayerId,
					PlayerName = value.PlayerName,
					HeroName = value.HeroName,
					Aspect = value.Aspect,
					PlayerNumber = value.PlayerNumber,
					IsActivePlayer = value.IsActivePlayer,
					IdentityCardId = value.IdentityCardId,
					IsHeroForm = value.IsHeroForm,
					Health = value.Health,
					MaxHealth = value.MaxHealth,
					Attack = value.Attack,
					Thwart = value.Thwart,
					Defense = value.Defense,
					Recovery = value.Recovery,
					Ready = value.Ready,
					Stunned = value.Stunned,
					Confused = value.Confused,
					Tough = value.Tough,
					IsConnected = value.IsConnected,
					CanChangeForm = value.CanChangeForm,
					HeroImageUrl = value.HeroImageUrl,
					AlterEgoImageUrl = value.AlterEgoImageUrl,
					DeckCount = value.DeckCount,
					DiscardCount = value.DiscardCount,
					HandCount = value.HandCount,
					DealtEncounterCount = value.DealtEncounterCount,
					BoostCardCount = value.BoostCardCount,
					InvocationDeckCount = value.InvocationDeckCount,
					InvocationDiscardCount = value.InvocationDiscardCount,
					Tokens = (value.Tokens?.ToList() ?? new List<TokenDto>()),
					IdentityAttachments = (value.IdentityAttachments?.ToList() ?? new List<CardDto>()),
					Obligations = (value.Obligations?.ToList() ?? new List<CardDto>()),
					Allies = (value.Allies?.ToList() ?? new List<CardDto>()),
					Supports = (value.Supports?.ToList() ?? new List<CardDto>()),
					Upgrades = (value.Upgrades?.ToList() ?? new List<CardDto>()),
					Hand = value.Hand?.ToList(),
					TopOfDiscard = value.TopOfDiscard?.Take(3).ToList(),
					InvocationDeck = value.InvocationDeck?.ToList(),
					InvocationDiscards = value.InvocationDiscards?.ToList(),
					Deck = null,
					DiscardPile = null,
					AvailableResourceAbilities = new List<ResourceAbilityDto>()
				};
			}
		}
		gameStateSnapshot.AvailableActions = source.AvailableActions?.ToList() ?? new List<AvailableActionDto>();
		gameStateSnapshot.RecentLog = source.RecentLog?.TakeLast(20).ToList() ?? new List<GameLogEntryDto>();
		gameStateSnapshot.PendingDecision = source.PendingDecision;
		gameStateSnapshot.RevealedBoostCards = source.RevealedBoostCards?.ToList() ?? new List<BoostCardDto>();
		gameStateSnapshot.GameStats = source.GameStats;
		gameStateSnapshot.DebugSearchResults = new List<DebugCardSearchResult>();
		gameStateSnapshot.Narration = source.Narration;
		gameStateSnapshot.PendingAcknowledgment = source.PendingAcknowledgment;
		gameStateSnapshot.EncounterDeck = null;
		gameStateSnapshot.EncounterDiscard = null;
		gameStateSnapshot.SetAside = new List<SetAsideGroupDto>();
		gameStateSnapshot.SetAsideCount = 0;
		return gameStateSnapshot;
	}

	public void RecordEvent(string eventType, string description)
	{
		if (_isRecording && _currentRecording != null)
		{
			_currentRecording.Events.Add(new ReplayEvent
			{
				FrameIndex = _currentRecording.Frames.Count - 1,
				EventType = eventType,
				Description = description,
				Timestamp = DateTime.UtcNow
			});
		}
	}

	private void CheckForEvents(GameStateSnapshot frame)
	{
		if (_currentRecording == null)
		{
			return;
		}
		int num = _currentRecording.Frames.Count - 1;
		if (num > 0)
		{
			GameStateSnapshot gameStateSnapshot = _currentRecording.Frames[num - 1];
			if (frame.CurrentPhase != gameStateSnapshot.CurrentPhase)
			{
				RecordEvent("PhaseChange", "Phase changed to " + frame.CurrentPhase);
			}
			if (frame.TurnNumber != gameStateSnapshot.TurnNumber)
			{
				RecordEvent("NewTurn", $"Turn {frame.TurnNumber} started");
			}
			if (frame.Villain?.Stage != gameStateSnapshot.Villain?.Stage)
			{
				RecordEvent("VillainStageChange", $"Villain advanced to stage {frame.Villain?.Stage}");
			}
		}
		if (frame.GameOver)
		{
			RecordEvent("GameEnd", "Game Over");
		}
	}

	public async Task<ReplayData?> StopRecording()
	{
		Console.WriteLine($"[ReplayRecorder] StopRecording called. IsRecording: {_isRecording}, Has recording: {_currentRecording != null}");
		if (!_isRecording || _currentRecording == null)
		{
			Console.WriteLine("[ReplayRecorder] Not recording or no current recording");
			return null;
		}
		_isRecording = false;
		_currentRecording.Metadata.Duration = DateTime.UtcNow - _recordingStartTime;
		ReplayData replay = _currentRecording;
		_currentRecording = null;
		OnRecordingStateChanged?.Invoke();
		Console.WriteLine($"[ReplayRecorder] Stopped with {replay.Frames.Count} frames (not persisted)");
		await Task.CompletedTask;
		return replay;
	}

	public void CancelRecording()
	{
		if (_isRecording)
		{
			_isRecording = false;
			_currentRecording = null;
			OnRecordingStateChanged?.Invoke();
			_toastService.ShowInfo("Recording cancelled");
		}
	}

	private static string CompressString(string text)
	{
		using MemoryStream memoryStream = new MemoryStream(Encoding.UTF8.GetBytes(text));
		using MemoryStream memoryStream2 = new MemoryStream();
		using (GZipStream destination = new GZipStream(memoryStream2, CompressionLevel.Optimal))
		{
			memoryStream.CopyTo(destination);
		}
		return Convert.ToBase64String(memoryStream2.ToArray());
	}

	public async Task<ReplayData?> GetCurrentRecording()
	{
		if (!_isRecording || _currentRecording == null)
		{
			return null;
		}
		return await Task.FromResult(CloneReplayData(_currentRecording));
	}

	private ReplayData CloneReplayData(ReplayData source)
	{
		return new ReplayData
		{
			Metadata = new ReplayMetadata
			{
				GameId = source.Metadata.GameId,
				GameName = source.Metadata.GameName,
				RecordedAt = source.Metadata.RecordedAt,
				Duration = source.Metadata.Duration,
				TotalTurns = source.Metadata.TotalTurns,
				Players = source.Metadata.Players.ToList(),
				Villain = source.Metadata.Villain,
				Outcome = source.Metadata.Outcome,
				ChallengeLinkId = source.Metadata.ChallengeLinkId,
				AttemptId = source.Metadata.AttemptId
			},
			Frames = source.Frames.ToList(),
			Events = source.Events.ToList()
		};
	}

	public void PauseRecording()
	{
		if (_isRecording)
		{
			_isRecording = false;
			OnRecordingStateChanged?.Invoke();
		}
	}

	public void ResumeRecording()
	{
		if (!_isRecording && _currentRecording != null)
		{
			_isRecording = true;
			OnRecordingStateChanged?.Invoke();
		}
	}
}
