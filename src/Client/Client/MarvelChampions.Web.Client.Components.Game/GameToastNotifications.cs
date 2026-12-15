using System;
using System.Collections.Generic;
using System.Threading;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game;

public class GameToastNotifications : ComponentBase, IDisposable
{
	private class ToastItem
	{
		public int Id { get; set; }

		public string Message { get; set; } = string.Empty;

		public string Type { get; set; } = string.Empty;

		public bool IsMajor { get; set; }

		public DateTime CreatedAt { get; set; }

		public int Duration { get; set; }

		public bool IsExiting { get; set; }
	}

	private List<ToastItem> _visibleToasts = new List<ToastItem>();

	private HashSet<string> _processedEventIds = new HashSet<string>();

	private int _toastIdCounter;

	private const int MaxVisibleToasts = 4;

	private Timer? _cleanupTimer;

	[Parameter]
	public List<GameEventDto>? Events { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.AddMarkupContent(0, "<style>\n    .toast-container {\n        position: fixed;\n        top: 70px;\n        left: 50%;\n        transform: translateX(-50%);\n        z-index: 1150;\n        display: flex;\n        flex-direction: column;\n        gap: 8px;\n        pointer-events: none;\n        max-width: 500px;\n        width: 90%;\n    }\n\n    .game-toast {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n        padding: 10px 16px;\n        border-radius: 8px;\n        font-size: 0.95rem;\n        font-weight: 500;\n        color: #fff;\n        background: rgba(33, 37, 41, 0.95);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        box-shadow: 0 4px 15px rgba(0, 0, 0, 0.4);\n        backdrop-filter: blur(8px);\n        animation: toastSlideIn 0.3s ease-out forwards;\n        white-space: nowrap;\n        overflow: hidden;\n        text-overflow: ellipsis;\n    }\n\n    .game-toast.exiting {\n        animation: toastSlideOut 0.3s ease-in forwards;\n    }\n\n    @keyframes toastSlideIn {\n        from {\n            opacity: 0;\n            transform: translateY(-20px) scale(0.95);\n        }\n        to {\n            opacity: 1;\n            transform: translateY(0) scale(1);\n        }\n    }\n\n    @keyframes toastSlideOut {\n        from {\n            opacity: 1;\n            transform: translateY(0) scale(1);\n        }\n        to {\n            opacity: 0;\n            transform: translateY(-10px) scale(0.95);\n        }\n    }\n\n    .toast-icon {\n        font-size: 1.1rem;\n        flex-shrink: 0;\n    }\n\n    .toast-message {\n        flex: 1;\n        overflow: hidden;\n        text-overflow: ellipsis;\n    }\n\n    /* Event type styling */\n    .game-toast.toast-damage {\n        background: linear-gradient(135deg, rgba(220, 53, 69, 0.9) 0%, rgba(153, 27, 27, 0.9) 100%);\n        border-color: var(--color-danger);\n    }\n\n    .game-toast.toast-attack {\n        background: linear-gradient(135deg, rgba(183, 28, 28, 0.9) 0%, rgba(211, 47, 47, 0.9) 100%);\n        border-color: #f44336;\n    }\n\n    .game-toast.toast-threat {\n        background: linear-gradient(135deg, rgba(255, 152, 0, 0.9) 0%, rgba(230, 81, 0, 0.9) 100%);\n        border-color: #ff9800;\n    }\n\n    .game-toast.toast-threat-removed {\n        background: linear-gradient(135deg, rgba(46, 125, 50, 0.9) 0%, rgba(27, 94, 32, 0.9) 100%);\n        border-color: #4caf50;\n    }\n\n    .game-toast.toast-card-played {\n        background: linear-gradient(135deg, rgba(30, 136, 229, 0.9) 0%, rgba(21, 101, 192, 0.9) 100%);\n        border-color: #1e88e5;\n    }\n\n    .game-toast.toast-card-revealed {\n        background: linear-gradient(135deg, rgba(156, 39, 176, 0.9) 0%, rgba(123, 31, 162, 0.9) 100%);\n        border-color: #9c27b0;\n    }\n\n    .game-toast.toast-boost {\n        background: linear-gradient(135deg, rgba(255, 193, 7, 0.9) 0%, rgba(255, 160, 0, 0.9) 100%);\n        border-color: var(--color-warning);\n        color: #212529;\n    }\n\n    .game-toast.toast-status {\n        background: linear-gradient(135deg, rgba(103, 58, 183, 0.9) 0%, rgba(81, 45, 168, 0.9) 100%);\n        border-color: #673ab7;\n    }\n\n    .game-toast.toast-defeated {\n        background: linear-gradient(135deg, rgba(55, 71, 79, 0.95) 0%, rgba(38, 50, 56, 0.95) 100%);\n        border-color: #607d8b;\n    }\n\n    .game-toast.toast-phase {\n        background: linear-gradient(135deg, rgba(0, 150, 136, 0.9) 0%, rgba(0, 121, 107, 0.9) 100%);\n        border-color: #009688;\n    }\n\n    .game-toast.toast-major {\n        font-weight: 700;\n        font-size: 1rem;\n        padding: 12px 20px;\n        border-width: 2px;\n    }\n\n    @media (max-width: 768px) {\n        .toast-container {\n            bottom: 80px;\n            width: 95%;\n        }\n\n        .game-toast {\n            font-size: 0.85rem;\n            padding: 8px 12px;\n        }\n    }\n</style>");
	}

	protected override void OnInitialized()
	{
		_cleanupTimer = new Timer(CleanupExpiredToasts, null, 500, 500);
	}

	protected override void OnParametersSet()
	{
		if (Events != null)
		{
			ProcessNewEvents(Events);
		}
	}

	private void ProcessNewEvents(List<GameEventDto> events)
	{
		foreach (GameEventDto @event in events)
		{
			if (ShouldSkipToast(@event))
			{
				continue;
			}
			string item = $"{@event.Turn}_{@event.Type}_{@event.Description}";
			if (_processedEventIds.Contains(item))
			{
				continue;
			}
			_processedEventIds.Add(item);
			AddToast(@event);
			if (_processedEventIds.Count <= 100)
			{
				continue;
			}
			_processedEventIds.Clear();
			foreach (GameEventDto event2 in events)
			{
				_processedEventIds.Add($"{event2.Turn}_{event2.Type}_{event2.Description}");
			}
		}
	}

	private bool ShouldSkipToast(GameEventDto evt)
	{
		if (evt.Type == "PhaseStart" || evt.Type == "PhaseEnd")
		{
			return true;
		}
		if (evt.Description.Contains("phase begins", StringComparison.OrdinalIgnoreCase) || evt.Description.Contains("phase ends", StringComparison.OrdinalIgnoreCase) || evt.Description.Contains("Ending player phase", StringComparison.OrdinalIgnoreCase) || (evt.Description.Contains("Drew") && evt.Description.Contains("card")) || evt.Description.Contains("fills hand", StringComparison.OrdinalIgnoreCase) || evt.Description.Contains("removed stunned", StringComparison.OrdinalIgnoreCase) || evt.Description.Contains("removed confused", StringComparison.OrdinalIgnoreCase) || evt.Description.Contains("is no longer", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		return false;
	}

	private void AddToast(GameEventDto evt)
	{
		int duration = GetDuration(evt);
		ToastItem item = new ToastItem
		{
			Id = ++_toastIdCounter,
			Message = evt.Description,
			Type = evt.Type,
			IsMajor = evt.IsMajor,
			CreatedAt = DateTime.UtcNow,
			Duration = duration
		};
		_visibleToasts.Add(item);
		while (_visibleToasts.Count > 4)
		{
			_visibleToasts[0].IsExiting = true;
			_visibleToasts.RemoveAt(0);
		}
		StateHasChanged();
	}

	private void CleanupExpiredToasts(object? state)
	{
		DateTime utcNow = DateTime.UtcNow;
		bool flag = false;
		for (int num = _visibleToasts.Count - 1; num >= 0; num--)
		{
			ToastItem toastItem = _visibleToasts[num];
			double totalMilliseconds = (utcNow - toastItem.CreatedAt).TotalMilliseconds;
			if (!toastItem.IsExiting && totalMilliseconds > (double)(toastItem.Duration - 300))
			{
				toastItem.IsExiting = true;
				flag = true;
			}
			else if (toastItem.IsExiting && totalMilliseconds > (double)toastItem.Duration)
			{
				_visibleToasts.RemoveAt(num);
				flag = true;
			}
		}
		if (flag)
		{
			InvokeAsync((Action)StateHasChanged);
		}
	}

	private int GetDuration(GameEventDto evt)
	{
		switch (evt.Type)
		{
		case "PhaseEnd":
		case "PhaseStart":
			return 8000;
		case "Defeated":
			return 10000;
		case "VillainAttacks":
		case "MinionAttacks":
			return 8000;
		case "BoostCardRevealed":
			return 6000;
		case "EncounterCardDrawn":
		case "CardRevealed":
			return 8000;
		default:
			return evt.IsMajor ? 8000 : 6000;
		}
	}

	private string GetToastClass(ToastItem toast)
	{
		string text;
		switch (toast.Type)
		{
		case "DamageDealt":
			text = "toast-damage";
			break;
		case "HeroAttacks":
		case "AllyAttacks":
		case "VillainAttacks":
		case "MinionAttacks":
			text = "toast-attack";
			break;
		case "ThreatAdded":
		case "SchemeAdvanced":
			text = "toast-threat";
			break;
		case "ThreatRemoved":
			text = "toast-threat-removed";
			break;
		case "CardPlayed":
			text = "toast-card-played";
			break;
		case "EncounterCardDrawn":
		case "SideSchemeRevealed":
		case "CardRevealed":
			text = "toast-card-revealed";
			break;
		case "BoostCardRevealed":
			text = "toast-boost";
			break;
		case "StatusApplied":
		case "StatusRemoved":
			text = "toast-status";
			break;
		case "Defeated":
			text = "toast-defeated";
			break;
		case "PhaseStart":
		case "PhaseEnd":
			text = "toast-phase";
			break;
		case "DefenderChosen":
			text = "toast-attack";
			break;
		default:
			text = "";
			break;
		}
		string text2 = text;
		if (toast.IsMajor)
		{
			text2 += " toast-major";
		}
		return text2;
	}

	private string GetToastIcon(string eventType)
	{
		switch (eventType)
		{
		case "VillainAttacks":
			return "⚔\ufe0f";
		case "MinionAttacks":
			return "\ud83d\udc4a";
		case "HeroAttacks":
		case "AllyAttacks":
			return "\ud83d\udca5";
		case "DamageDealt":
			return "\ud83d\udca2";
		case "Defeated":
			return "\ud83d\udc80";
		case "SchemeAdvanced":
		case "ThreatAdded":
			return "⚠\ufe0f";
		case "ThreatRemoved":
			return "✓";
		case "CardPlayed":
			return "\ud83c\udccf";
		case "EncounterCardDrawn":
		case "CardRevealed":
			return "\ud83d\udce4";
		case "BoostCardRevealed":
			return "⬆\ufe0f";
		case "StatusApplied":
			return "\ud83d\udd38";
		case "StatusRemoved":
			return "\ud83d\udd39";
		case "DefenderChosen":
			return "\ud83d\udee1\ufe0f";
		case "SideSchemeRevealed":
			return "\ud83d\udccb";
		case "PhaseEnd":
		case "PhaseStart":
			return "\ud83d\udd04";
		default:
			return "•";
		}
	}

	public void Dispose()
	{
		_cleanupTimer?.Dispose();
	}
}
