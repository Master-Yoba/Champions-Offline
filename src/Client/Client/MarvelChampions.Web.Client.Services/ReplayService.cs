using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class ReplayService
{
	private readonly IJSRuntime _jsRuntime;

	private readonly IToastService _toastService;

	private readonly HttpClient _httpClient;

	private ReplayData? _currentReplay;

	private int _currentFrameIndex;

	private bool _isPlaying;

	private Timer? _playbackTimer;

	private double _playbackSpeed = 1.0;

	private DisplayEvent? _currentDisplayEvent;

	public ReplayData? CurrentReplay => _currentReplay;

	public int CurrentFrameIndex => _currentFrameIndex;

	public int TotalFrames => _currentReplay?.Frames.Count ?? 0;

	public bool IsPlaying => _isPlaying;

	public double PlaybackSpeed => _playbackSpeed;

	public bool HasReplay => _currentReplay != null;

	public DisplayEvent? CurrentDisplayEvent => _currentDisplayEvent;

	public GameStateSnapshot? CurrentFrame
	{
		get
		{
			if (_currentReplay == null || _currentFrameIndex >= _currentReplay.Frames.Count)
			{
				return null;
			}
			return _currentReplay.Frames[_currentFrameIndex];
		}
	}

	public event Action? OnReplayStateChanged;

	public event Action<GameStateSnapshot>? OnFrameChanged;

	public event Action<ReplayMetadata>? OnReplayLoaded;

	public event Action<DisplayEvent?>? OnDisplayEventChanged;

	public ReplayService(IJSRuntime jsRuntime, IToastService toastService, HttpClient httpClient)
	{
		_jsRuntime = jsRuntime;
		_toastService = toastService;
		_httpClient = httpClient;
	}

	public async Task<bool> LoadReplayFromServer(string replayId)
	{
		_ = 2;
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "api/replay/" + replayId);
			httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
			HttpResponseMessage httpResponseMessage = await _httpClient.SendAsync(httpRequestMessage);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				_toastService.ShowError("Failed to load replay from server");
				return false;
			}
			ReplayData replayData = JsonSerializer.Deserialize<ReplayData>(await httpResponseMessage.Content.ReadAsStringAsync(), new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true
			});
			if (replayData != null)
			{
				return await LoadReplay(replayData);
			}
			return false;
		}
		catch (Exception ex)
		{
			_toastService.ShowError("Error loading replay: " + ex.Message);
			return false;
		}
	}

	public async Task<bool> LoadReplayFromFile(Stream fileStream)
	{
		_ = 2;
		try
		{
			using MemoryStream buffer = new MemoryStream();
			await fileStream.CopyToAsync(buffer);
			buffer.Position = 0L;
			using Stream source = ((buffer.Length > 2 && buffer.GetBuffer()[0] == 31 && buffer.GetBuffer()[1] == 139) ? ((Stream)new GZipStream(buffer, CompressionMode.Decompress)) : ((Stream)buffer));
			ReplayData replayData = await JsonSerializer.DeserializeAsync<ReplayData>(source, new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true
			});
			if (replayData != null)
			{
				return await LoadReplay(replayData);
			}
			return false;
		}
		catch (Exception ex)
		{
			_toastService.ShowError("Invalid replay file: " + ex.Message);
			return false;
		}
	}

	public async Task<bool> LoadReplay(ReplayData replay)
	{
		try
		{
			StopPlayback();
			_currentReplay = replay;
			_currentFrameIndex = 0;
			if (replay.Frames.Count == 0)
			{
				_toastService.ShowError("Replay contains no frames");
				return false;
			}
			await StoreRecentReplay(replay.Metadata);
			OnReplayLoaded?.Invoke(replay.Metadata);
			OnFrameChanged?.Invoke(replay.Frames[0]);
			OnReplayStateChanged?.Invoke();
			return true;
		}
		catch (Exception ex)
		{
			_toastService.ShowError("Failed to load replay: " + ex.Message);
			return false;
		}
	}

	public void Play()
	{
		if (_currentReplay == null || _isPlaying)
		{
			return;
		}
		_isPlaying = true;
		int period = (int)(2000.0 / _playbackSpeed);
		_playbackTimer = new Timer(async (object? _) =>
		{
			await AdvanceFrame();
			if (_currentFrameIndex >= TotalFrames - 1)
			{
				Pause();
			}
		}, null, 0, period);
		OnReplayStateChanged?.Invoke();
	}

	public void Pause()
	{
		if (_isPlaying)
		{
			_isPlaying = false;
			_playbackTimer?.Dispose();
			_playbackTimer = null;
			OnReplayStateChanged?.Invoke();
		}
	}

	public void TogglePlayPause()
	{
		if (_isPlaying)
		{
			Pause();
		}
		else
		{
			Play();
		}
	}

	public async Task JumpToFrame(int frameIndex, bool queueEvents = true)
	{
		if (_currentReplay != null)
		{
			frameIndex = Math.Max(0, Math.Min(frameIndex, TotalFrames - 1));
			if (frameIndex != _currentFrameIndex)
			{
				_currentFrameIndex = frameIndex;
				GameStateSnapshot gameStateSnapshot = _currentReplay.Frames[frameIndex];
				UpdateDisplayFromFrame(gameStateSnapshot);
				OnFrameChanged?.Invoke(gameStateSnapshot);
				OnReplayStateChanged?.Invoke();
			}
			await Task.CompletedTask;
		}
	}

	private void UpdateDisplayFromFrame(GameStateSnapshot frame)
	{
		ReplayEvent replayEvent = _currentReplay?.Events.LastOrDefault((ReplayEvent e) => e.FrameIndex == _currentFrameIndex && e.EventType == "sim-move");
		if (replayEvent != null)
		{
			_currentDisplayEvent = new DisplayEvent
			{
				Text = replayEvent.Description,
				Detail = replayEvent.Detail,
				Type = "info"
			};
			OnDisplayEventChanged?.Invoke(_currentDisplayEvent);
			return;
		}
		if (frame.Narration != null && !string.IsNullOrEmpty(frame.Narration.CurrentAction))
		{
			_currentDisplayEvent = DisplayEvent.FromNarration(frame.Narration.CurrentAction, frame.Narration.CurrentActionDetail);
		}
		else if (frame.PendingDecision != null && !string.IsNullOrEmpty(frame.PendingDecision.Prompt))
		{
			_currentDisplayEvent = new DisplayEvent
			{
				Text = frame.PendingDecision.Prompt,
				Icon = "❓",
				Type = "decision"
			};
		}
		else if (frame.Narration != null && !string.IsNullOrEmpty(frame.Narration.CurrentStep))
		{
			_currentDisplayEvent = new DisplayEvent
			{
				Text = frame.Narration.CurrentStep,
				Icon = "▶\ufe0f",
				Type = "info"
			};
		}
		else if (frame.RecentLog != null && frame.RecentLog.Count > 0)
		{
			GameLogEntryDto gameLogEntryDto = frame.RecentLog.Where((GameLogEntryDto l) => !string.IsNullOrEmpty(l.Message) && !l.Message.StartsWith("[DEBUG", StringComparison.OrdinalIgnoreCase) && !l.Message.StartsWith("[WARNING", StringComparison.OrdinalIgnoreCase) && !l.Message.Contains("[DEBUG")).LastOrDefault();
			if (gameLogEntryDto != null && !string.IsNullOrEmpty(gameLogEntryDto.Message))
			{
				_currentDisplayEvent = DisplayEvent.FromLogEntry(gameLogEntryDto);
			}
			else
			{
				SetFallbackDisplay(frame);
			}
		}
		else
		{
			SetFallbackDisplay(frame);
		}
		OnDisplayEventChanged?.Invoke(_currentDisplayEvent);
	}

	private void SetFallbackDisplay(GameStateSnapshot frame)
	{
		_currentDisplayEvent = new DisplayEvent
		{
			Text = $"Turn {frame.TurnNumber} - {frame.CurrentPhase}",
			Icon = "▶\ufe0f",
			Type = "info"
		};
	}

	public async Task AdvanceFrame()
	{
		if (_currentReplay != null && _currentFrameIndex < TotalFrames - 1)
		{
			await JumpToFrame(_currentFrameIndex + 1);
		}
	}

	public async Task RewindFrame()
	{
		if (_currentReplay != null && _currentFrameIndex > 0)
		{
			await JumpToFrame(_currentFrameIndex - 1);
		}
	}

	public async Task JumpToStart()
	{
		await JumpToFrame(0);
	}

	public async Task JumpToEnd()
	{
		if (_currentReplay != null)
		{
			await JumpToFrame(TotalFrames - 1);
		}
	}

	public void SetPlaybackSpeed(double speed)
	{
		_playbackSpeed = Math.Max(0.25, Math.Min(4.0, speed));
		if (_isPlaying)
		{
			Pause();
			Play();
		}
		OnReplayStateChanged?.Invoke();
	}

	public void StopPlayback()
	{
		Pause();
		_currentDisplayEvent = null;
		_currentReplay = null;
		_currentFrameIndex = 0;
		OnReplayStateChanged?.Invoke();
	}

	public async Task<bool> SaveReplayToFile()
	{
		if (_currentReplay == null)
		{
			return false;
		}
		try
		{
			string text = JsonSerializer.Serialize(_currentReplay, new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true,
				WriteIndented = true
			});
			string text2 = $"replay_{_currentReplay.Metadata.GameId}_{DateTime.Now:yyyyMMdd_HHmmss}.json";
			await _jsRuntime.InvokeVoidAsync("downloadFile", text2, text);
			_toastService.ShowSuccess("Replay saved successfully");
			return true;
		}
		catch (Exception ex)
		{
			_toastService.ShowError("Failed to save replay: " + ex.Message);
			return false;
		}
	}

	public async Task<List<ReplayMetadata>> GetRecentReplays()
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { "recentReplays" });
			if (string.IsNullOrEmpty(text))
			{
				return new List<ReplayMetadata>();
			}
			return JsonSerializer.Deserialize<List<ReplayMetadata>>(text, new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true
			}) ?? new List<ReplayMetadata>();
		}
		catch
		{
			return new List<ReplayMetadata>();
		}
	}

	private async Task StoreRecentReplay(ReplayMetadata metadata)
	{
		try
		{
			List<ReplayMetadata> list = await GetRecentReplays();
			list.RemoveAll((ReplayMetadata r) => r.GameId == metadata.GameId);
			list.Insert(0, metadata);
			if (list.Count > 20)
			{
				list = list.Take(20).ToList();
			}
			string text = JsonSerializer.Serialize(list);
			await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "recentReplays", text);
		}
		catch
		{
		}
	}

	public string GetFrameDescription(int frameIndex)
	{
		if (_currentReplay == null || frameIndex < 0 || frameIndex >= _currentReplay.Frames.Count)
		{
			return "";
		}
		GameStateSnapshot gameStateSnapshot = _currentReplay.Frames[frameIndex];
		if (gameStateSnapshot == null)
		{
			return "";
		}
		if (gameStateSnapshot.Narration != null)
		{
			if (!string.IsNullOrEmpty(gameStateSnapshot.Narration.CurrentAction))
			{
				string text = gameStateSnapshot.Narration.CurrentAction;
				if (!string.IsNullOrEmpty(gameStateSnapshot.Narration.CurrentActionDetail))
				{
					text = text + " — " + gameStateSnapshot.Narration.CurrentActionDetail;
				}
				return text;
			}
			if (!string.IsNullOrEmpty(gameStateSnapshot.Narration.CurrentStep))
			{
				return gameStateSnapshot.Narration.CurrentStep;
			}
		}
		if (gameStateSnapshot.PendingDecision != null && !string.IsNullOrEmpty(gameStateSnapshot.PendingDecision.Prompt))
		{
			return gameStateSnapshot.PendingDecision.Prompt;
		}
		if (gameStateSnapshot.RecentLog != null && gameStateSnapshot.RecentLog.Count > 0)
		{
			GameLogEntryDto gameLogEntryDto = gameStateSnapshot.RecentLog.Where((GameLogEntryDto l) => !string.IsNullOrEmpty(l.Message) && !l.Message.StartsWith("[DEBUG", StringComparison.OrdinalIgnoreCase) && !l.Message.StartsWith("[WARNING", StringComparison.OrdinalIgnoreCase) && !l.Message.Contains("[DEBUG")).LastOrDefault();
			if (gameLogEntryDto != null && !string.IsNullOrEmpty(gameLogEntryDto.Message))
			{
				return gameLogEntryDto.Message;
			}
		}
		string value = gameStateSnapshot.CurrentPhase ?? "Unknown Phase";
		return $"Turn {gameStateSnapshot.TurnNumber} - {value}";
	}

	public List<GameEventDto> GetFrameEvents(int frameIndex)
	{
		if (_currentReplay == null || frameIndex < 0 || frameIndex >= _currentReplay.Frames.Count)
		{
			return new List<GameEventDto>();
		}
		return _currentReplay.Frames[frameIndex]?.Narration?.RecentEvents ?? new List<GameEventDto>();
	}

	public List<GameLogEntryDto> GetFrameLogEntries(int frameIndex, int maxEntries = 5)
	{
		if (_currentReplay == null || frameIndex < 0 || frameIndex >= _currentReplay.Frames.Count)
		{
			return new List<GameLogEntryDto>();
		}
		return _currentReplay.Frames[frameIndex]?.RecentLog?.TakeLast(maxEntries).ToList() ?? new List<GameLogEntryDto>();
	}

	public List<ReplayBookmark> GetBookmarks()
	{
		if (_currentReplay == null)
		{
			return new List<ReplayBookmark>();
		}
		List<ReplayBookmark> list = new List<ReplayBookmark>();
		for (int i = 0; i < _currentReplay.Frames.Count; i++)
		{
			GameStateSnapshot gameStateSnapshot = _currentReplay.Frames[i];
			if (gameStateSnapshot != null)
			{
				if (i > 0 && gameStateSnapshot.CurrentPhase == "Villain" && _currentReplay.Frames[i - 1]?.CurrentPhase != "Villain")
				{
					list.Add(new ReplayBookmark
					{
						FrameIndex = i,
						Name = $"Villain Phase - Turn {gameStateSnapshot.TurnNumber}",
						Type = BookmarkType.VillainPhase
					});
				}
				if (gameStateSnapshot.GameOver)
				{
					list.Add(new ReplayBookmark
					{
						FrameIndex = i,
						Name = "Game Over",
						Type = BookmarkType.GameEnd
					});
				}
			}
		}
		return list;
	}
}
