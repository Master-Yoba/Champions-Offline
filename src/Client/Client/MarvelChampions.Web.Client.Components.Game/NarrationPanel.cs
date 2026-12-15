using System.Linq;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game;

public class NarrationPanel : ComponentBase
{
	[Parameter]
	public NarrationStateDto? Narration { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Narration != null && HasContent())
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "narration-panel " + GetPhaseClass());
			if (!string.IsNullOrEmpty(Narration.CurrentPhase))
			{
				__builder.OpenElement(2, "div");
				__builder.AddAttribute(3, "class", "phase-step-bar");
				__builder.OpenElement(4, "span");
				__builder.AddAttribute(5, "class", "phase-icon");
				__builder.AddContent(6, GetPhaseIcon());
				__builder.CloseElement();
				__builder.AddMarkupContent(7, "\n                ");
				__builder.OpenElement(8, "span");
				__builder.AddAttribute(9, "class", "phase-name");
				__builder.AddContent(10, Narration.CurrentPhase);
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(Narration.CurrentStep))
				{
					__builder.AddMarkupContent(11, "<span class=\"step-divider\">|</span>\n                    ");
					__builder.OpenElement(12, "span");
					__builder.AddAttribute(13, "class", "step-name");
					__builder.AddContent(14, Narration.CurrentStep);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (!string.IsNullOrEmpty(Narration.CurrentAction))
			{
				__builder.OpenElement(15, "div");
				__builder.AddAttribute(16, "class", "current-action");
				__builder.OpenElement(17, "span");
				__builder.AddAttribute(18, "class", "action-text");
				__builder.AddContent(19, Narration.CurrentAction);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (!string.IsNullOrEmpty(Narration.CurrentActionDetail))
			{
				__builder.OpenElement(20, "div");
				__builder.AddAttribute(21, "class", "action-detail");
				__builder.AddContent(22, Narration.CurrentActionDetail);
				__builder.CloseElement();
			}
			if (Narration.RecentEvents != null && Narration.RecentEvents.Any())
			{
				__builder.OpenElement(23, "div");
				__builder.AddAttribute(24, "class", "recent-events");
				foreach (GameEventDto item in Narration.RecentEvents.TakeLast(3))
				{
					__builder.OpenElement(25, "div");
					__builder.AddAttribute(26, "class", "event-item " + (item.IsMajor ? "major" : ""));
					__builder.OpenElement(27, "span");
					__builder.AddAttribute(28, "class", "event-icon");
					__builder.AddContent(29, GetEventIcon(item.Type));
					__builder.CloseElement();
					__builder.AddMarkupContent(30, "\n                        ");
					__builder.OpenElement(31, "span");
					__builder.AddAttribute(32, "class", "event-text");
					__builder.AddContent(33, item.Description);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(34, "<style>\n    .narration-panel {\n        position: fixed;\n        top: 70px;\n        left: 50%;\n        transform: translateX(-50%);\n        z-index: 99; /* Below modals (z-index 1000) so it doesn't block interactions */\n        background: linear-gradient(135deg, rgba(26, 26, 46, 0.95) 0%, rgba(22, 33, 62, 0.95) 100%);\n        border: 2px solid #0f3460;\n        border-radius: 12px;\n        padding: 12px 20px;\n        min-width: 320px;\n        max-width: 500px;\n        box-shadow: 0 4px 25px rgba(0, 0, 0, 0.6);\n        backdrop-filter: blur(8px);\n        animation: slideDown 0.3s ease-out;\n        pointer-events: none; /* Allow clicks to pass through */\n    }\n\n    @keyframes slideDown {\n        from {\n            opacity: 0;\n            transform: translateX(-50%) translateY(-20px);\n        }\n        to {\n            opacity: 1;\n            transform: translateX(-50%) translateY(0);\n        }\n    }\n\n    .narration-panel.villain-phase {\n        border-color: #e53935;\n        background: linear-gradient(135deg, rgba(183, 28, 28, 0.9) 0%, rgba(211, 47, 47, 0.9) 100%);\n        box-shadow: 0 4px 25px rgba(244, 67, 54, 0.4);\n    }\n\n    .narration-panel.hero-phase {\n        border-color: #43a047;\n        background: linear-gradient(135deg, rgba(27, 94, 32, 0.9) 0%, rgba(46, 125, 50, 0.9) 100%);\n        box-shadow: 0 4px 25px rgba(76, 175, 80, 0.4);\n    }\n\n    .phase-step-bar {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n        font-size: 0.85rem;\n        color: rgba(255, 255, 255, 0.8);\n        margin-bottom: 8px;\n        padding-bottom: 8px;\n        border-bottom: 1px solid rgba(255, 255, 255, 0.2);\n    }\n\n    .phase-icon {\n        font-size: 1.1rem;\n    }\n\n    .phase-name {\n        font-weight: 600;\n        text-transform: uppercase;\n        letter-spacing: 0.5px;\n    }\n\n    .step-divider {\n        opacity: 0.5;\n    }\n\n    .step-name {\n        font-style: italic;\n        opacity: 0.9;\n    }\n\n    .current-action {\n        text-align: center;\n        margin: 8px 0;\n    }\n\n    .action-text {\n        font-size: 1.3rem;\n        font-weight: bold;\n        color: #fff;\n        text-shadow: 0 2px 4px rgba(0, 0, 0, 0.3);\n        animation: pulse 2s infinite;\n    }\n\n    @keyframes pulse {\n        0%, 100% { opacity: 1; }\n        50% { opacity: 0.85; }\n    }\n\n    .action-detail {\n        text-align: center;\n        font-size: 0.95rem;\n        color: rgba(255, 255, 255, 0.9);\n        font-style: italic;\n        margin-top: 4px;\n    }\n\n    .recent-events {\n        margin-top: 10px;\n        padding-top: 10px;\n        border-top: 1px solid rgba(255, 255, 255, 0.2);\n        display: flex;\n        flex-direction: column;\n        gap: 4px;\n    }\n\n    .event-item {\n        display: flex;\n        align-items: center;\n        gap: 6px;\n        font-size: 0.8rem;\n        color: rgba(255, 255, 255, 0.7);\n        padding: 2px 0;\n    }\n\n    .event-item.major {\n        color: #ffd54f;\n        font-weight: 500;\n    }\n\n    .event-icon {\n        font-size: 0.9rem;\n        width: 18px;\n        text-align: center;\n    }\n\n    .event-text {\n        flex: 1;\n        overflow: hidden;\n        text-overflow: ellipsis;\n        white-space: nowrap;\n    }\n\n    @media (max-width: 768px) {\n        .narration-panel {\n            top: 60px;\n            min-width: 280px;\n            max-width: 90vw;\n            padding: 10px 15px;\n        }\n\n        .action-text {\n            font-size: 1.1rem;\n        }\n\n        .recent-events {\n            display: none;\n        }\n    }\n</style>");
	}

	private bool HasContent()
	{
		if (Narration == null)
		{
			return false;
		}
		if (string.IsNullOrEmpty(Narration.CurrentAction) && string.IsNullOrEmpty(Narration.CurrentPhase))
		{
			return Narration.RecentEvents?.Any() ?? false;
		}
		return true;
	}

	private string GetPhaseClass()
	{
		string text = Narration?.CurrentPhase?.ToLower() ?? "";
		if (text.Contains("villain"))
		{
			return "villain-phase";
		}
		if (text.Contains("hero") || text.Contains("player"))
		{
			return "hero-phase";
		}
		return "";
	}

	private string GetPhaseIcon()
	{
		string text = Narration?.CurrentPhase?.ToLower() ?? "";
		if (text.Contains("villain"))
		{
			return "⚔\ufe0f";
		}
		if (text.Contains("hero") || text.Contains("player"))
		{
			return "\ud83d\udee1\ufe0f";
		}
		return "⏳";
	}

	private string GetEventIcon(string eventType)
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
		case "SchemeAdvanced":
			return "\ud83d\udcca";
		case "SideSchemeRevealed":
			return "\ud83d\udccb";
		case "PhaseEnd":
		case "PhaseStart":
			return "\ud83d\udd04";
		default:
			return "•";
		}
	}
}
