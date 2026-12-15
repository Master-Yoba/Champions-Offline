using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class SpectatorService
{
	private readonly GameHubService _hubService;

	private readonly IJSRuntime _jsRuntime;

	private bool _isSpectating;

	private string? _spectatingGameId;

	private List<SpectatorInfo> _spectators = new List<SpectatorInfo>();

	public bool IsSpectating => _isSpectating;

	public string? SpectatingGameId => _spectatingGameId;

	public List<SpectatorInfo> Spectators => _spectators;

	public int SpectatorCount => _spectators.Count;

	public event Action? OnSpectatorStateChanged;

	public event Action<string>? OnSpectatorMessage;

	public SpectatorService(GameHubService hubService, IJSRuntime jsRuntime)
	{
		_hubService = hubService;
		_jsRuntime = jsRuntime;
		_hubService.OnSpectatorJoined += HandleSpectatorJoined;
		_hubService.OnSpectatorLeft += HandleSpectatorLeft;
		_hubService.OnSpectatorRoster += HandleRoster;
		_hubService.OnSpectatorMessage += HandleSpectatorMessage;
	}

	private void HandleRoster(List<SpectatorInfo> roster)
	{
		_spectators = roster ?? new List<SpectatorInfo>();
		OnSpectatorStateChanged?.Invoke();
	}

	public async Task<bool> JoinAsSpectator(string gameId, string spectatorName)
	{
		_ = 1;
		try
		{
			_spectatingGameId = gameId;
			_isSpectating = true;
			await _hubService.JoinAsSpectatorAsync(gameId, spectatorName);
			await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "spectatorName", spectatorName);
			OnSpectatorStateChanged?.Invoke();
			return true;
		}
		catch (Exception ex)
		{
			Console.WriteLine("Failed to join as spectator: " + ex.Message);
			_isSpectating = false;
			_spectatingGameId = null;
			return false;
		}
	}

	public async Task LeaveSpectatorMode()
	{
		if (!_isSpectating)
		{
			return;
		}
		try
		{
			await _hubService.LeaveSpectatorModeAsync(_spectatingGameId);
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error leaving spectator mode: " + ex.Message);
		}
		finally
		{
			_isSpectating = false;
			_spectatingGameId = null;
			_spectators.Clear();
			OnSpectatorStateChanged?.Invoke();
		}
	}

	public async Task SendSpectatorMessage(string message)
	{
		if (_isSpectating && !string.IsNullOrEmpty(_spectatingGameId))
		{
			await _hubService.SendSpectatorMessageAsync(_spectatingGameId, message);
		}
	}

	public async Task<string?> GetSpectatorName()
	{
		try
		{
			return await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { "spectatorName" });
		}
		catch
		{
			return null;
		}
	}

	public async Task InitializeAsync(string gameId)
	{
		if (_isSpectating && _spectatingGameId == gameId)
		{
			string text = await GetSpectatorName();
			if (!string.IsNullOrEmpty(text))
			{
				await JoinAsSpectator(gameId, text);
			}
		}
	}

	public async Task UpdateGameState(GameStateSnapshot gameState)
	{
		await Task.CompletedTask;
		OnSpectatorStateChanged?.Invoke();
	}

	private void HandleSpectatorJoined(SpectatorInfo spectator)
	{
		if (!_spectators.Any((SpectatorInfo s) => s.Id == spectator.Id))
		{
			_spectators.Add(spectator);
			OnSpectatorStateChanged?.Invoke();
			OnSpectatorMessage?.Invoke(spectator.Name + " is watching");
		}
	}

	private void HandleSpectatorLeft(string spectatorId)
	{
		SpectatorInfo spectatorInfo = _spectators.FirstOrDefault((SpectatorInfo s) => s.Id == spectatorId);
		if (spectatorInfo != null)
		{
			_spectators.Remove(spectatorInfo);
			OnSpectatorStateChanged?.Invoke();
			OnSpectatorMessage?.Invoke(spectatorInfo.Name + " stopped watching");
		}
	}

	private void HandleSpectatorMessage(string spectatorName, string message)
	{
		OnSpectatorMessage?.Invoke(spectatorName + ": " + message);
	}

	public SpectatorViewOptions GetViewOptions()
	{
		return new SpectatorViewOptions
		{
			ShowPlayerHands = false,
			ShowPlayerDeck = false,
			ShowChat = true,
			ShowGameLog = true,
			ShowStats = true,
			CanSendMessages = true,
			HighlightCurrentAction = true,
			ShowTurnTimer = true
		};
	}
}
