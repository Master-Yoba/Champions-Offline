using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Services;

public class GameStateService
{
	private GameSessionDto? _currentSession;

	private GameStateSnapshot? _currentState;

	private DecisionRequest? _pendingDecision;

	private string? _myPlayerId;

	public GameSessionDto? CurrentSession => _currentSession;

	public GameStateSnapshot? CurrentState => _currentState;

	public DecisionRequest? PendingDecision => _pendingDecision;

	public string? MyPlayerId => _myPlayerId;

	public bool IsMyTurn => _currentState?.ActivePlayerId == _myPlayerId;

	public bool HasPendingDecision => _pendingDecision != null;

	public bool IsInGame => _currentSession != null;

	public event Action? OnStateChanged;

	public event Action<DecisionRequest>? OnDecisionRequired;

	public event Action<string>? OnError;

	public void SetPlayerId(string playerId)
	{
		_myPlayerId = playerId;
		NotifyStateChanged();
	}

	public void SetCurrentSession(GameSessionDto? session)
	{
		_currentSession = session;
		NotifyStateChanged();
	}

	public void UpdateGameState(GameStateSnapshot state)
	{
		_currentState = state;
		NotifyStateChanged();
	}

	public void SetPendingDecision(DecisionRequest? decision)
	{
		_pendingDecision = decision;
		if (decision != null)
		{
			OnDecisionRequired?.Invoke(decision);
		}
		NotifyStateChanged();
	}

	public void ClearPendingDecision()
	{
		_pendingDecision = null;
		NotifyStateChanged();
	}

	public void ClearSession()
	{
		_currentSession = null;
		_currentState = null;
		_pendingDecision = null;
		NotifyStateChanged();
	}

	public void RaiseError(string message)
	{
		OnError?.Invoke(message);
	}

	public PlayerStateDto? GetMyPlayerState()
	{
		if (_currentState == null || string.IsNullOrEmpty(_myPlayerId))
		{
			return null;
		}
		_currentState.Players.TryGetValue(_myPlayerId, out PlayerStateDto value);
		return value;
	}

	public List<PlayerStateDto> GetOtherPlayerStates()
	{
		if (_currentState == null || string.IsNullOrEmpty(_myPlayerId))
		{
			return new List<PlayerStateDto>();
		}
		return (from kvp in _currentState.Players
			where kvp.Key != _myPlayerId
			select kvp.Value).ToList();
	}

	public List<AvailableActionDto> GetMyAvailableActions()
	{
		if (_currentState == null || string.IsNullOrEmpty(_myPlayerId))
		{
			return new List<AvailableActionDto>();
		}
		return _currentState.AvailableActions.ToList();
	}

	private void NotifyStateChanged()
	{
		OnStateChanged?.Invoke();
	}
}
