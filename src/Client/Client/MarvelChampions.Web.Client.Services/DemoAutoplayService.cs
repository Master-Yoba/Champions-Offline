using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class DemoAutoplayService
{
	private class GameAnalysis
	{
		public double ThreatLevel { get; set; }

		public int PlayerHealth { get; set; }

		public int VillainHealth { get; set; }

		public int HandSize { get; set; }

		public int AvailableResources { get; set; }

		public bool IsImportantMoment { get; set; }

		public string CurrentPhase { get; set; } = "";

		public int Turn { get; set; }
	}

	private class AutoplayAction
	{
		public ActionType Type { get; set; }

		public string? CardId { get; set; }

		public string? TargetId { get; set; }

		public string? ActionName { get; set; }

		public int ChoiceIndex { get; set; }

		public string? ElementId { get; set; }
	}

	private enum ActionType
	{
		PlayCard,
		BasicAction,
		MakeChoice,
		EndTurn,
		Wait
	}

	private readonly IJSRuntime _jsRuntime;

	private readonly AnimationService _animationService;

	private bool _isRunning;

	private CancellationTokenSource? _cancellationTokenSource;

	private AutoplaySettings _settings;

	public bool IsRunning => _isRunning;

	public event Action<string>? OnCommentaryUpdate;

	public event Action<AutoplayState>? OnStateChanged;

	public DemoAutoplayService(IJSRuntime jsRuntime, AnimationService animationService)
	{
		_jsRuntime = jsRuntime;
		_animationService = animationService;
		_settings = new AutoplaySettings();
	}

	public async Task StartAutoplay(GameStateSnapshot gameState, AutoplaySettings? settings = null)
	{
		if (_isRunning)
		{
			return;
		}
		_settings = settings ?? new AutoplaySettings();
		_isRunning = true;
		_cancellationTokenSource = new CancellationTokenSource();
		OnStateChanged?.Invoke(AutoplayState.Playing);
		try
		{
			await RunAutoplayLoop(gameState, _cancellationTokenSource.Token);
		}
		catch (OperationCanceledException)
		{
		}
		finally
		{
			_isRunning = false;
			OnStateChanged?.Invoke(AutoplayState.Stopped);
		}
	}

	public void StopAutoplay()
	{
		_cancellationTokenSource?.Cancel();
		_isRunning = false;
		OnStateChanged?.Invoke(AutoplayState.Stopped);
	}

	public void PauseAutoplay()
	{
		if (_isRunning)
		{
			OnStateChanged?.Invoke(AutoplayState.Paused);
		}
	}

	public void ResumeAutoplay()
	{
		if (_isRunning)
		{
			OnStateChanged?.Invoke(AutoplayState.Playing);
		}
	}

	public void UpdateSettings(AutoplaySettings settings)
	{
		_settings = settings;
	}

	private async Task RunAutoplayLoop(GameStateSnapshot gameState, CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			while (OnStateChanged != null && _isRunning && await GetCurrentAutoplayState() == AutoplayState.Paused)
			{
				await Task.Delay(500, cancellationToken);
			}
			GameAnalysis gameAnalysis = AnalyzeGameState(gameState);
			if (_settings.ShowCommentary)
			{
				string obj = GenerateCommentary(gameState, gameAnalysis);
				OnCommentaryUpdate?.Invoke(obj);
			}
			AutoplayAction action = DetermineNextAction(gameState, gameAnalysis);
			if (gameAnalysis.IsImportantMoment)
			{
				await Task.Delay(_settings.DramaticPauseMs, cancellationToken);
			}
			if (_settings.ShowHighlights && action.ElementId != null)
			{
				await _animationService.GlowPulseAnimation(action.ElementId, enable: true);
				await Task.Delay(500, cancellationToken);
				await _animationService.GlowPulseAnimation(action.ElementId, enable: false);
			}
			await ExecuteAction(action, cancellationToken);
			await Task.Delay(_settings.ActionDelayMs, cancellationToken);
			if (gameState.GameOver)
			{
				break;
			}
		}
	}

	private GameAnalysis AnalyzeGameState(GameStateSnapshot gameState)
	{
		return new GameAnalysis
		{
			ThreatLevel = CalculateThreatLevel(gameState),
			PlayerHealth = (gameState.Players.FirstOrDefault().Value?.Health ?? 0),
			VillainHealth = (gameState.Villain?.Health ?? 0),
			HandSize = (gameState.Players.FirstOrDefault().Value?.Hand?.Count).GetValueOrDefault(),
			AvailableResources = (gameState.Players.FirstOrDefault().Value?.AvailableResourceAbilities?.Count).GetValueOrDefault(),
			IsImportantMoment = CheckForImportantMoment(gameState),
			CurrentPhase = gameState.CurrentPhase,
			Turn = gameState.TurnNumber
		};
	}

	private double CalculateThreatLevel(GameStateSnapshot gameState)
	{
		int valueOrDefault = (gameState.MainSchemes?.FirstOrDefault()?.Threat).GetValueOrDefault();
		int num = gameState.MainSchemes?.FirstOrDefault()?.ThreatLimit ?? 1;
		int num2 = gameState.SideSchemes?.Sum((SchemeStateDto s) => s.Threat) ?? 0;
		return (double)(valueOrDefault + num2) / (double)num;
	}

	private bool CheckForImportantMoment(GameStateSnapshot gameState)
	{
		PlayerStateDto value = gameState.Players.FirstOrDefault().Value;
		if (value == null)
		{
			return false;
		}
		if (value.Health <= 3)
		{
			return true;
		}
		if (CalculateThreatLevel(gameState) > 0.8)
		{
			return true;
		}
		VillainStateDto villain = gameState.Villain;
		if (villain != null && villain.Health <= 5)
		{
			return true;
		}
		if ((gameState.Minions?.Count ?? 0) >= 3)
		{
			return true;
		}
		return false;
	}

	private string GenerateCommentary(GameStateSnapshot gameState, GameAnalysis analysis)
	{
		PlayerStateDto value = gameState.Players.FirstOrDefault().Value;
		if (value == null)
		{
			return "";
		}
		if (analysis.IsImportantMoment)
		{
			if (value.Health <= 3)
			{
				return $"\ud83d\udca5 {value.HeroName} is in critical condition with only {value.Health} health remaining!";
			}
			if (analysis.ThreatLevel > 0.8)
			{
				return "⚠\ufe0f The main scheme is dangerously close to completion!";
			}
			VillainStateDto villain = gameState.Villain;
			if (villain != null && villain.Health <= 5)
			{
				return "\ud83c\udfaf The villain is almost defeated! Just a few more hits!";
			}
		}
		string currentPhase = analysis.CurrentPhase;
		if (!(currentPhase == "player"))
		{
			if (currentPhase == "villain" && (gameState.Minions?.Count ?? 0) > 0)
			{
				return $"\ud83d\udc79 Dealing with {gameState.Minions?.Count ?? 0} minion(s) in play!";
			}
		}
		else
		{
			if (analysis.HandSize >= 5)
			{
				return "\ud83c\udccf " + value.HeroName + " has a full hand - time for some big plays!";
			}
			if (analysis.AvailableResources >= 3)
			{
				return "\ud83d\udcb0 Plenty of resources available for powerful cards!";
			}
		}
		string[] array = new string[5]
		{
			$"Turn {analysis.Turn}: {value.HeroName} continues the battle!",
			value.HeroName + " faces off against " + gameState.Villain?.Name + "!",
			"The battle for justice continues!",
			"Every decision counts in this epic showdown!",
			"Heroes never give up, no matter the odds!"
		};
		return array[new Random().Next(array.Length)];
	}

	private AutoplayAction DetermineNextAction(GameStateSnapshot gameState, GameAnalysis analysis)
	{
		KeyValuePair<string, PlayerStateDto> keyValuePair = gameState.Players.FirstOrDefault();
		if (keyValuePair.Value == null)
		{
			return new AutoplayAction
			{
				Type = ActionType.Wait
			};
		}
		PlayerStateDto value = keyValuePair.Value;
		if (gameState.PendingDecision != null)
		{
			return new AutoplayAction
			{
				Type = ActionType.MakeChoice,
				ChoiceIndex = DetermineBestChoice(gameState.PendingDecision, analysis)
			};
		}
		if (analysis.ThreatLevel > 0.7)
		{
			List<CardDto>? hand = value.Hand;
			if (hand != null && hand.Any((CardDto c) => c.CardType == "event"))
			{
				CardDto cardDto = value.Hand.FirstOrDefault((CardDto c) => c.Tags?.Contains("thwart") ?? false);
				if (cardDto != null)
				{
					return new AutoplayAction
					{
						Type = ActionType.PlayCard,
						CardId = cardDto.Id,
						ElementId = "card-" + cardDto.Id
					};
				}
			}
		}
		List<MinionStateDto> minions = gameState.Minions;
		if (minions != null && minions.Any())
		{
			List<CardDto>? hand2 = value.Hand;
			if (hand2 != null && hand2.Any((CardDto c) => c.Tags?.Contains("attack") ?? false))
			{
				CardDto cardDto2 = value.Hand.FirstOrDefault((CardDto c) => c.Tags?.Contains("attack") ?? false);
				if (cardDto2 != null)
				{
					return new AutoplayAction
					{
						Type = ActionType.PlayCard,
						CardId = cardDto2.Id,
						TargetId = gameState.Minions.First().UniqueId.ToString(),
						ElementId = "card-" + cardDto2.Id
					};
				}
			}
		}
		if (analysis.AvailableResources >= 2)
		{
			CardDto cardDto3 = value.Hand?.FirstOrDefault((CardDto c) => c.CardType == "ally");
			if (cardDto3 != null && (value.Allies?.Count ?? 0) < 3)
			{
				return new AutoplayAction
				{
					Type = ActionType.PlayCard,
					CardId = cardDto3.Id,
					ElementId = "card-" + cardDto3.Id
				};
			}
			CardDto cardDto4 = value.Hand?.FirstOrDefault((CardDto c) => c.CardType == "upgrade");
			if (cardDto4 != null)
			{
				return new AutoplayAction
				{
					Type = ActionType.PlayCard,
					CardId = cardDto4.Id,
					ElementId = "card-" + cardDto4.Id
				};
			}
		}
		if (value.Ready)
		{
			if (analysis.ThreatLevel > 0.5)
			{
				return new AutoplayAction
				{
					Type = ActionType.BasicAction,
					ActionName = "thwart",
					ElementId = "basic-thwart-btn"
				};
			}
			return new AutoplayAction
			{
				Type = ActionType.BasicAction,
				ActionName = "attack",
				TargetId = gameState.Villain?.VillainId,
				ElementId = "basic-attack-btn"
			};
		}
		return new AutoplayAction
		{
			Type = ActionType.EndTurn,
			ElementId = "end-turn-btn"
		};
	}

	private int DetermineBestChoice(PendingDecisionDto choice, GameAnalysis analysis)
	{
		if (choice.DecisionType == "DefenderSelection")
		{
			List<DefenderOptionDto> options = choice.Options;
			if (options != null && options.Any())
			{
				if (analysis.PlayerHealth <= 5)
				{
					int num = choice.Options.FindIndex((DefenderOptionDto o) => o.Name.ToLower().Contains("defend") || o.Name.ToLower().Contains("heal"));
					if (num >= 0)
					{
						return num;
					}
				}
				return 0;
			}
		}
		if (choice.DecisionType == "CardChoice")
		{
			List<CardChoiceOptionDto> cardChoiceOptions = choice.CardChoiceOptions;
			if (cardChoiceOptions != null && cardChoiceOptions.Any())
			{
				if (analysis.PlayerHealth <= 5)
				{
					int num2 = choice.CardChoiceOptions.FindIndex((CardChoiceOptionDto o) => o.Description.ToLower().Contains("heal") || o.EffectType.ToLower() == "heal");
					if (num2 >= 0)
					{
						return num2;
					}
				}
				if (analysis.ThreatLevel > 0.6)
				{
					int num3 = choice.CardChoiceOptions.FindIndex((CardChoiceOptionDto o) => o.Description.ToLower().Contains("thwart") || o.EffectType.ToLower() == "thwart");
					if (num3 >= 0)
					{
						return num3;
					}
				}
				return 0;
			}
		}
		return 0;
	}

	private async Task ExecuteAction(AutoplayAction action, CancellationToken cancellationToken)
	{
		switch (action.Type)
		{
		case ActionType.PlayCard:
			await _jsRuntime.InvokeVoidAsync("autoplayHelpers.simulateCardPlay", action.CardId, action.TargetId, cancellationToken);
			break;
		case ActionType.BasicAction:
			await _jsRuntime.InvokeVoidAsync("autoplayHelpers.simulateButtonClick", action.ElementId, cancellationToken);
			break;
		case ActionType.MakeChoice:
			await _jsRuntime.InvokeVoidAsync("autoplayHelpers.simulateChoice", action.ChoiceIndex, cancellationToken);
			break;
		case ActionType.EndTurn:
			await _jsRuntime.InvokeVoidAsync("autoplayHelpers.simulateButtonClick", "end-turn-btn", cancellationToken);
			break;
		case ActionType.Wait:
			await Task.Delay(1000, cancellationToken);
			break;
		}
	}

	private async Task<AutoplayState> GetCurrentAutoplayState()
	{
		try
		{
			AutoplayState result;
			return Enum.TryParse<AutoplayState>(await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { "autoplayState" }), out result) ? result : AutoplayState.Stopped;
		}
		catch
		{
			return AutoplayState.Stopped;
		}
	}
}
