using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class CardContextMenu : ComponentBase
{
	[Parameter]
	public CardDto? Card { get; set; }

	[Parameter]
	public List<AvailableActionDto> Actions { get; set; } = new List<AvailableActionDto>();

	[Parameter]
	public bool IsVisible { get; set; }

	[Parameter]
	public double PositionX { get; set; }

	[Parameter]
	public double PositionY { get; set; }

	[Parameter]
	public bool ShowDiscardOption { get; set; }

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Parameter]
	public EventCallback<PlayerAction> OnActionSelected { get; set; }

	[Parameter]
	public EventCallback<CardDto> OnDiscard { get; set; }

	private AvailableActionDto? SelectedAction { get; set; }

	private bool ShowTargetSelection { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (IsVisible && Card != null)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "context-menu-overlay");
			__builder.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
			__builder.CloseElement();
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "context-menu");
			__builder.AddAttribute(5, "style", "left: max(8px, min(" + PositionX + "px, 100vw - 290px));\n                top:  max(60px, min(" + PositionY + "px, 100vh - 280px));");
			__builder.OpenElement(6, "div");
			__builder.AddAttribute(7, "class", "context-menu-header");
			__builder.OpenElement(8, "span");
			__builder.AddAttribute(9, "class", "card-name");
			__builder.AddContent(10, Card.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(11, "\n            ");
			__builder.OpenElement(12, "button");
			__builder.AddAttribute(13, "class", "context-close");
			__builder.AddAttribute(14, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
			__builder.AddAttribute(15, "aria-label", "Close");
			__builder.AddMarkupContent(16, "✕");
			__builder.CloseElement();
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(Card.ImageUrl))
			{
				__builder.OpenElement(17, "div");
				__builder.AddAttribute(18, "class", "context-card-preview");
				__builder.OpenElement(19, "img");
				__builder.AddAttribute(20, "src", Card.ImageUrl);
				__builder.AddAttribute(21, "alt", Card.Name);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(22, "div");
			__builder.AddAttribute(23, "class", "context-menu-actions");
			foreach (AvailableActionDto action in Actions)
			{
				__builder.OpenElement(24, "button");
				__builder.AddAttribute(25, "class", "context-menu-item " + GetActionClass(action.ActionType));
				__builder.AddAttribute(26, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SelectAction(action)));
				__builder.AddAttribute(27, "disabled", !action.IsEnabled);
				__builder.OpenElement(28, "span");
				__builder.AddAttribute(29, "class", "action-icon");
				__builder.AddContent(30, GetActionIcon(action.ActionType));
				__builder.CloseElement();
				__builder.AddMarkupContent(31, "\n                    ");
				__builder.OpenElement(32, "span");
				__builder.AddAttribute(33, "class", "action-text");
				__builder.AddContent(34, action.Description);
				__builder.CloseElement();
				List<TargetOptionDto>? targetOptions = action.TargetOptions;
				if (targetOptions != null && targetOptions.Count > 0)
				{
					__builder.OpenElement(35, "span");
					__builder.AddAttribute(36, "class", "target-count");
					__builder.AddContent(37, "(");
					__builder.AddContent(38, action.TargetOptions.Count);
					__builder.AddContent(39, ")");
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (ShowDiscardOption)
			{
				__builder.OpenElement(40, "button");
				__builder.AddAttribute(41, "class", "context-menu-item discard-action");
				__builder.AddAttribute(42, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)DiscardCard));
				__builder.AddMarkupContent(43, "<span class=\"action-icon\">\ud83d\uddd1\ufe0f</span>\n                    ");
				__builder.AddMarkupContent(44, "<span class=\"action-text\">Discard</span>");
				__builder.CloseElement();
			}
			if (Actions.Count == 0 && !ShowDiscardOption)
			{
				__builder.AddMarkupContent(45, "<div class=\"no-actions\">No actions available</div>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (ShowTargetSelection && SelectedAction != null)
		{
			__builder.OpenElement(46, "div");
			__builder.AddAttribute(47, "class", "target-selection-overlay");
			__builder.AddAttribute(48, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelTargetSelection));
			__builder.OpenElement(49, "div");
			__builder.AddAttribute(50, "class", "target-selection-modal");
			__builder.AddEventStopPropagationAttribute(51, "onclick", value: true);
			__builder.OpenElement(52, "h5");
			__builder.AddContent(53, "Select target for ");
			__builder.AddContent(54, SelectedAction.Description);
			__builder.CloseElement();
			__builder.AddMarkupContent(55, "\n            ");
			__builder.OpenElement(56, "div");
			__builder.AddAttribute(57, "class", "target-list");
			foreach (TargetOptionDto target in SelectedAction.TargetOptions ?? new List<TargetOptionDto>())
			{
				__builder.OpenElement(58, "button");
				__builder.AddAttribute(59, "class", "target-button " + GetTargetClass(target.TargetType));
				__builder.AddAttribute(60, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ConfirmWithTarget(target.TargetId)));
				__builder.OpenElement(61, "span");
				__builder.AddAttribute(62, "class", "target-name");
				__builder.AddContent(63, target.TargetName);
				__builder.CloseElement();
				if (target.Health.HasValue)
				{
					__builder.OpenElement(64, "span");
					__builder.AddAttribute(65, "class", "badge bg-danger");
					__builder.AddContent(66, target.Health);
					__builder.AddContent(67, " HP");
					__builder.CloseElement();
				}
				if (target.Threat.HasValue)
				{
					__builder.OpenElement(68, "span");
					__builder.AddAttribute(69, "class", "badge bg-warning text-dark");
					__builder.AddContent(70, target.Threat);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(71, "\n            ");
			__builder.OpenElement(72, "button");
			__builder.AddAttribute(73, "class", "btn btn-secondary mt-2");
			__builder.AddAttribute(74, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelTargetSelection));
			__builder.AddContent(75, "Cancel");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(76, "<style>\n    .context-menu-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        z-index: 1500;\n    }\n\n    .context-menu {\n        position: fixed;\n        min-width: 200px;\n        max-width: 280px;\n        background: #1a1a2e;\n        border: 1px solid #444;\n        border-radius: 8px;\n        box-shadow: 0 4px 20px rgba(0, 0, 0, 0.5);\n        z-index: 1501;\n        overflow: hidden;\n        animation: fadeIn 0.15s ease-out;\n    }\n\n    /* Desktop keeps the compact anchored menu; the hover preview already\n       shows the card there. */\n    .context-card-preview {\n        display: none;\n    }\n\n    /* Phone: bottom sheet with the full card image — this IS the \"hover\"\n       on the one-screen dashboard. !important beats the inline left/top\n       anchor coordinates. */\n    @media (max-width: 767px) {\n        .context-menu {\n            left: 0 !important;\n            right: 0 !important;\n            top: auto !important;\n            bottom: 0 !important;\n            min-width: 0;\n            max-width: none;\n            border-radius: 16px 16px 0 0;\n            border-left: none;\n            border-right: none;\n            border-bottom: none;\n            max-height: 82vh;\n            display: flex;\n            flex-direction: column;\n            padding-bottom: env(safe-area-inset-bottom, 0px);\n            animation: sheetUp 0.2s ease-out;\n        }\n\n        .context-card-preview {\n            display: flex;\n            justify-content: center;\n            padding: 8px 12px 4px;\n            min-height: 0;\n            overflow: hidden;\n        }\n\n        .context-card-preview img {\n            width: auto;\n            max-width: min(72vw, 300px);\n            max-height: 46vh;\n            border-radius: 10px;\n            object-fit: contain;\n            box-shadow: 0 4px 18px rgba(0, 0, 0, 0.6);\n        }\n\n        .context-menu-actions {\n            overflow-y: auto;\n            -webkit-overflow-scrolling: touch;\n        }\n    }\n\n    @keyframes sheetUp {\n        from { transform: translateY(30%); opacity: 0; }\n        to   { transform: translateY(0);   opacity: 1; }\n    }\n\n    .context-menu-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        padding: 8px 12px;\n        background: #16213e;\n        border-bottom: 1px solid #444;\n    }\n\n    .card-name {\n        font-weight: bold;\n        color: white;\n        font-size: 0.9rem;\n    }\n\n    .context-close {\n        flex: 0 0 auto;\n        width: 32px;\n        height: 32px;\n        min-width: 32px;\n        min-height: 32px;\n        padding: 0;\n        border: none;\n        border-radius: 50%;\n        background: rgba(255, 255, 255, 0.08);\n        color: rgba(255, 255, 255, 0.75);\n        font-size: 0.95rem;\n        line-height: 1;\n        display: inline-flex;\n        align-items: center;\n        justify-content: center;\n        cursor: pointer;\n    }\n\n    .context-close:hover {\n        background: rgba(255, 255, 255, 0.16);\n        color: #fff;\n    }\n\n    .context-menu-actions {\n        padding: 4px;\n    }\n\n    .context-menu-item {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n        width: 100%;\n        padding: 10px 12px;\n        border: none;\n        background: transparent;\n        color: white;\n        text-align: left;\n        cursor: pointer;\n        border-radius: 4px;\n        transition: background 0.15s;\n    }\n\n    .context-menu-item:hover:not(:disabled) {\n        background: rgba(255, 255, 255, 0.1);\n    }\n\n    .context-menu-item:disabled {\n        opacity: 0.5;\n        cursor: not-allowed;\n    }\n\n    .action-icon {\n        font-size: 1.1rem;\n    }\n\n    .attack-action:hover { background: rgba(220, 53, 69, 0.3) !important; }\n    .thwart-action:hover { background: rgba(255, 193, 7, 0.3) !important; }\n    .defend-action:hover { background: rgba(40, 167, 69, 0.3) !important; }\n    .play-action:hover { background: rgba(13, 110, 253, 0.3) !important; }\n    .form-action:hover { background: rgba(108, 117, 125, 0.3) !important; }\n    .recover-action:hover { background: rgba(32, 201, 151, 0.3) !important; }\n    .discard-action:hover { background: rgba(220, 53, 69, 0.2) !important; }\n\n    .target-count {\n        margin-left: auto;\n        color: #888;\n        font-size: 0.8rem;\n    }\n\n    .no-actions {\n        padding: 12px;\n        color: #888;\n        text-align: center;\n        font-style: italic;\n    }\n\n    .target-selection-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.8);\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        z-index: 1600;\n    }\n\n    .target-selection-modal {\n        background: #1a1a2e;\n        border: 1px solid #444;\n        border-radius: 12px;\n        padding: 20px;\n        min-width: 300px;\n        max-width: 400px;\n    }\n\n    .target-selection-modal h5 {\n        color: white;\n        margin-bottom: 15px;\n    }\n\n    .target-list {\n        display: flex;\n        flex-direction: column;\n        gap: 8px;\n    }\n\n    .target-button {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        padding: 12px 15px;\n        background: rgba(255, 255, 255, 0.05);\n        border: 1px solid #444;\n        border-radius: 6px;\n        color: white;\n        cursor: pointer;\n        transition: all 0.15s;\n    }\n\n    .target-button:hover {\n        background: rgba(255, 255, 255, 0.15);\n        border-color: #666;\n    }\n\n    .target-enemy:hover { border-color: var(--color-danger); }\n    .target-scheme:hover { border-color: var(--color-warning); }\n\n    @keyframes fadeIn {\n        from { opacity: 0; transform: scale(0.95); }\n        to { opacity: 1; transform: scale(1); }\n    }\n</style>");
	}

	private async Task Close()
	{
		if (OnClose.HasDelegate)
		{
			await OnClose.InvokeAsync();
		}
	}

	private async Task SelectAction(AvailableActionDto action)
	{
		if (action.RequiresTarget)
		{
			List<TargetOptionDto>? targetOptions = action.TargetOptions;
			if (targetOptions != null && targetOptions.Count > 1)
			{
				SelectedAction = action;
				ShowTargetSelection = true;
				return;
			}
		}
		string targetId = action.TargetOptions?.FirstOrDefault()?.TargetId;
		await ConfirmAction(action, targetId);
	}

	private async Task ConfirmWithTarget(string targetId)
	{
		if (SelectedAction != null)
		{
			await ConfirmAction(SelectedAction, targetId);
		}
		ShowTargetSelection = false;
		SelectedAction = null;
	}

	private async Task ConfirmAction(AvailableActionDto action, string? targetId)
	{
		PlayerAction arg = new PlayerAction
		{
			ActionType = action.ActionType,
			SourceCardId = (action.SourceCardId ?? Card?.CardId),
			TargetCardId = targetId,
			AbilityIndex = action.AbilityIndex
		};
		if (OnActionSelected.HasDelegate)
		{
			await OnActionSelected.InvokeAsync(arg);
		}
		await Close();
	}

	private async Task DiscardCard()
	{
		if (Card != null && OnDiscard.HasDelegate)
		{
			await OnDiscard.InvokeAsync(Card);
		}
		await Close();
	}

	private void CancelTargetSelection()
	{
		ShowTargetSelection = false;
		SelectedAction = null;
	}

	private string GetActionIcon(string actionType)
	{
		return actionType switch
		{
			"Attack" => "⚔\ufe0f",
			"Thwart" => "\ud83d\udd0d",
			"Defend" => "\ud83d\udee1\ufe0f",
			"PlayCard" => "\ud83c\udccf",
			"UseAbility" => "✨",
			"AllyAttack" => "⚔\ufe0f",
			"AllyThwart" => "\ud83d\udd0d",
			"ChangeForm" => "\ud83d\udd04",
			"Recover" => "\ud83d\udc9a",
			_ => "▶\ufe0f",
		};
	}

	private string GetActionClass(string actionType)
	{
		switch (actionType)
		{
		case "Attack":
		case "AllyAttack":
			return "attack-action";
		case "Thwart":
		case "AllyThwart":
			return "thwart-action";
		case "Defend":
			return "defend-action";
		case "PlayCard":
			return "play-action";
		case "ChangeForm":
			return "form-action";
		case "Recover":
			return "recover-action";
		default:
			return "";
		}
	}

	private string GetTargetClass(string targetType)
	{
		switch (targetType)
		{
		case "Villain":
		case "Minion":
			return "target-enemy";
		case "MainScheme":
		case "SideScheme":
			return "target-scheme";
		default:
			return "";
		}
	}
}
