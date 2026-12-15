using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class ActionPanel : ComponentBase
{
	[Parameter]
	public int TurnNumber { get; set; }

	[Parameter]
	public string CurrentPhase { get; set; } = "";

	[Parameter]
	public bool IsMyTurn { get; set; }

	[Parameter]
	public List<AvailableActionDto> AvailableActions { get; set; } = new List<AvailableActionDto>();

	[Parameter]
	public List<AISuggestionDto> AISuggestions { get; set; } = new List<AISuggestionDto>();

	[Parameter]
	public List<GameLogEntryDto> GameLog { get; set; } = new List<GameLogEntryDto>();

	[Parameter]
	public EventCallback<PlayerAction> OnActionSubmitted { get; set; }

	[Parameter]
	public EventCallback OnAISuggestionsRequested { get; set; }

	[Parameter]
	public EventCallback OnPassTurn { get; set; }

	private AvailableActionDto? SelectedAction { get; set; }

	private bool ShowAISuggestions { get; set; }

	private bool ShowGameLog { get; set; }

	private bool IsLoadingAISuggestions { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "action-panel bg-dark rounded p-3");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "row");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "col-md-3");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "turn-info text-center");
		__builder.OpenElement(8, "h6");
		__builder.AddAttribute(9, "class", "text-muted mb-1");
		__builder.AddContent(10, "Turn ");
		__builder.AddContent(11, TurnNumber);
		__builder.CloseElement();
		__builder.AddMarkupContent(12, "\n                ");
		__builder.OpenElement(13, "h5");
		__builder.AddAttribute(14, "class", "text-danger mb-2");
		__builder.AddContent(15, CurrentPhase);
		__builder.CloseElement();
		if (IsMyTurn)
		{
			__builder.AddMarkupContent(16, "<span class=\"badge bg-success\">Your Turn</span>");
		}
		else
		{
			__builder.AddMarkupContent(17, "<span class=\"badge bg-secondary\">Waiting...</span>");
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(18, "\n\n        \n        ");
		__builder.OpenElement(19, "div");
		__builder.AddAttribute(20, "class", "col-md-6");
		__builder.AddMarkupContent(21, "<h6 class=\"text-muted mb-2\">Available Actions</h6>\n            ");
		__builder.OpenElement(22, "div");
		__builder.AddAttribute(23, "class", "action-buttons d-flex flex-wrap gap-2");
		foreach (AvailableActionDto action in AvailableActions)
		{
			__builder.OpenElement(24, "button");
			__builder.AddAttribute(25, "class", "btn " + GetActionButtonClass(action.ActionType) + " " + ((SelectedAction == action) ? "active" : ""));
			__builder.AddAttribute(26, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
			{
				await SelectAction(action);
			}));
			__builder.AddAttribute(27, "disabled", !IsMyTurn);
			string actionIcon = GetActionIcon(action.ActionType);
			if (!string.IsNullOrEmpty(actionIcon))
			{
				__builder.OpenComponent<Icon>(28);
				__builder.AddComponentParameter(29, "Name", RuntimeHelpers.TypeCheck(actionIcon));
				__builder.AddComponentParameter(30, "Size", RuntimeHelpers.TypeCheck(14));
				__builder.AddComponentParameter(31, "CssClass", "action-icon");
				__builder.CloseComponent();
			}
			__builder.OpenElement(32, "span");
			__builder.AddAttribute(33, "class", "action-label");
			__builder.AddContent(34, action.Description);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (AvailableActions.Count == 0)
		{
			__builder.AddMarkupContent(35, "<span class=\"text-muted\">No actions available</span>");
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(36, "\n\n        \n        ");
		__builder.OpenElement(37, "div");
		__builder.AddAttribute(38, "class", "col-md-3");
		__builder.OpenElement(39, "div");
		__builder.AddAttribute(40, "class", "quick-actions d-flex flex-column gap-2");
		__builder.OpenElement(41, "button");
		__builder.AddAttribute(42, "class", "btn btn-outline-warning btn-sm");
		__builder.AddAttribute(43, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)RequestAISuggestions));
		__builder.AddAttribute(44, "disabled", !IsMyTurn);
		__builder.AddMarkupContent(45, "\n                    AI Suggestions\n                ");
		__builder.CloseElement();
		__builder.AddMarkupContent(46, "\n                ");
		__builder.OpenElement(47, "button");
		__builder.AddAttribute(48, "class", "btn btn-outline-info btn-sm");
		__builder.AddAttribute(49, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleGameLog));
		__builder.AddContent(50, ShowGameLog ? "Hide" : "Show");
		__builder.AddMarkupContent(51, " Game Log\n                ");
		__builder.CloseElement();
		__builder.AddMarkupContent(52, "\n                ");
		__builder.OpenElement(53, "button");
		__builder.AddAttribute(54, "class", "btn btn-danger btn-sm");
		__builder.AddAttribute(55, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PassTurn));
		__builder.AddAttribute(56, "disabled", !IsMyTurn);
		__builder.AddMarkupContent(57, "\n                    End Turn\n                ");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		if (SelectedAction != null && SelectedAction.RequiresTarget)
		{
			List<TargetOptionDto>? targetOptions = SelectedAction.TargetOptions;
			if (targetOptions != null && targetOptions.Count > 0)
			{
				__builder.OpenElement(58, "div");
				__builder.AddAttribute(59, "class", "target-selection mt-3 p-2 bg-secondary bg-opacity-25 rounded");
				__builder.OpenElement(60, "h6");
				__builder.AddContent(61, "Select Target for ");
				__builder.AddContent(62, SelectedAction.Description);
				__builder.CloseElement();
				__builder.AddMarkupContent(63, "\n            ");
				__builder.OpenElement(64, "div");
				__builder.AddAttribute(65, "class", "d-flex flex-wrap gap-2");
				foreach (TargetOptionDto target in SelectedAction.TargetOptions)
				{
					__builder.OpenElement(66, "button");
					__builder.AddAttribute(67, "class", "btn " + GetTargetButtonClass(target.TargetType) + " btn-sm");
					__builder.AddAttribute(68, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ConfirmActionWithTarget(target.TargetId)));
					__builder.AddContent(69, target.TargetName);
					if (target.Health.HasValue)
					{
						__builder.OpenElement(70, "span");
						__builder.AddAttribute(71, "class", "badge bg-danger ms-1");
						__builder.AddContent(72, target.Health);
						__builder.AddContent(73, " HP");
						__builder.CloseElement();
					}
					if (target.Threat.HasValue)
					{
						__builder.OpenElement(74, "span");
						__builder.AddAttribute(75, "class", "badge bg-warning text-dark ms-1");
						__builder.AddContent(76, target.Threat);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(77, "\n            ");
				__builder.OpenElement(78, "button");
				__builder.AddAttribute(79, "class", "btn btn-secondary btn-sm mt-2");
				__builder.AddAttribute(80, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelAction));
				__builder.AddContent(81, "Cancel");
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		if (ShowAISuggestions)
		{
			__builder.OpenElement(82, "div");
			__builder.AddAttribute(83, "class", "ai-suggestions mt-3 p-2 bg-warning bg-opacity-10 border border-warning rounded");
			__builder.AddMarkupContent(84, "<h6 class=\"text-warning\">AI Suggestions</h6>");
			if (IsLoadingAISuggestions)
			{
				__builder.AddMarkupContent(85, "<div class=\"text-center py-3\"><div class=\"spinner-border spinner-border-sm text-warning\" role=\"status\"><span class=\"visually-hidden\">Analyzing game state...</span></div>\n                    <p class=\"mb-0 mt-2 small text-warning\">Analyzing game state...</p></div>");
			}
			else if (AISuggestions.Count > 0)
			{
				__builder.OpenElement(86, "div");
				__builder.AddAttribute(87, "class", "list-group bg-transparent");
				foreach (AISuggestionDto aISuggestion in AISuggestions)
				{
					__builder.OpenElement(88, "div");
					__builder.AddAttribute(89, "class", "list-group-item bg-transparent border-warning text-light d-flex justify-content-between align-items-center");
					__builder.OpenElement(90, "div");
					__builder.OpenElement(91, "strong");
					__builder.AddContent(92, aISuggestion.ActionType);
					__builder.CloseElement();
					__builder.AddMarkupContent(93, "\n                                ");
					__builder.OpenElement(94, "p");
					__builder.AddAttribute(95, "class", "mb-0 small");
					__builder.AddContent(96, aISuggestion.Description);
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(aISuggestion.Reasoning))
					{
						__builder.OpenElement(97, "p");
						__builder.AddAttribute(98, "class", "mb-0 small text-muted");
						__builder.AddContent(99, aISuggestion.Reasoning);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(100, "\n                            ");
					__builder.OpenElement(101, "span");
					__builder.AddAttribute(102, "class", "badge bg-warning text-dark");
					__builder.AddContent(103, (aISuggestion.ConfidenceScore * 100.0).ToString("F0"));
					__builder.AddContent(104, "%");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(105, "<p class=\"mb-0 text-muted\">No suggestions available for current game state.</p>");
			}
			__builder.OpenElement(106, "button");
			__builder.AddAttribute(107, "class", "btn btn-outline-warning btn-sm mt-2");
			__builder.AddAttribute(108, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseAISuggestions));
			__builder.AddContent(109, "Close");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (ShowGameLog)
		{
			__builder.OpenElement(110, "div");
			__builder.AddAttribute(111, "class", "game-log mt-3 p-2 bg-dark border border-secondary rounded");
			__builder.AddAttribute(112, "style", "max-height: 200px; overflow-y: auto;");
			__builder.AddMarkupContent(113, "<h6 class=\"text-secondary\">Game Log</h6>");
			foreach (GameLogEntryDto item in GameLog.TakeLast(20))
			{
				__builder.OpenElement(114, "div");
				__builder.AddAttribute(115, "class", "log-entry small " + GetLogEntryClass(item.ActionType));
				__builder.OpenElement(116, "span");
				__builder.AddAttribute(117, "class", "text-muted");
				__builder.AddContent(118, "[");
				__builder.AddContent(119, item.TurnNumber);
				__builder.AddContent(120, "]");
				__builder.CloseElement();
				__builder.AddMarkupContent(121, "\n                    ");
				__builder.AddContent(122, item.Message);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(123, "\n\n\n");
		__builder.AddMarkupContent(124, "<style>\n    .action-panel {\n        border: 1px solid rgba(108, 117, 125, 0.3);\n    }\n\n    .action-buttons .btn {\n        transition: all var(--dur-base) var(--ease-out);\n        display: inline-flex;\n        align-items: center;\n        gap: 6px;\n        font-weight: var(--fw-medium);\n    }\n\n    .action-buttons .btn .action-icon {\n        opacity: 0.9;\n    }\n\n    .action-buttons .btn:hover:not(:disabled) {\n        transform: scale(1.05);\n    }\n\n    .action-buttons .btn.active {\n        box-shadow: 0 0 10px currentColor;\n    }\n\n    .log-entry {\n        padding: 2px 0;\n        border-bottom: 1px solid rgba(108, 117, 125, 0.2);\n    }\n\n    .log-entry:last-child {\n        border-bottom: none;\n    }\n</style>");
	}

	private async Task SelectAction(AvailableActionDto action)
	{
		if (action.RequiresTarget)
		{
			List<TargetOptionDto>? targetOptions = action.TargetOptions;
			if (targetOptions != null && targetOptions.Count > 1)
			{
				SelectedAction = action;
				return;
			}
		}
		List<TargetOptionDto>? targetOptions2 = action.TargetOptions;
		if (targetOptions2 != null && targetOptions2.Count == 1)
		{
			await ConfirmActionWithTargetDirect(action, action.TargetOptions[0].TargetId);
		}
		else
		{
			await ConfirmAction(action);
		}
	}

	private async Task ConfirmActionWithTargetDirect(AvailableActionDto action, string targetId)
	{
		PlayerAction arg = new PlayerAction
		{
			ActionType = action.ActionType,
			TargetCardId = targetId,
			PlayerId = "",
			SourceCardId = action.SourceCardId,
			AbilityIndex = action.AbilityIndex
		};
		if (OnActionSubmitted.HasDelegate)
		{
			await OnActionSubmitted.InvokeAsync(arg);
		}
	}

	private async Task ConfirmAction(AvailableActionDto action)
	{
		PlayerAction arg = new PlayerAction
		{
			ActionType = action.ActionType,
			PlayerId = "",
			SourceCardId = action.SourceCardId,
			AbilityIndex = action.AbilityIndex
		};
		if (OnActionSubmitted.HasDelegate)
		{
			await OnActionSubmitted.InvokeAsync(arg);
		}
		SelectedAction = null;
	}

	private async Task ConfirmActionWithTarget(string target)
	{
		if (SelectedAction != null)
		{
			PlayerAction arg = new PlayerAction
			{
				ActionType = SelectedAction.ActionType,
				TargetCardId = target,
				PlayerId = "",
				SourceCardId = SelectedAction.SourceCardId,
				AbilityIndex = SelectedAction.AbilityIndex
			};
			if (OnActionSubmitted.HasDelegate)
			{
				await OnActionSubmitted.InvokeAsync(arg);
			}
			SelectedAction = null;
		}
	}

	private void CancelAction()
	{
		SelectedAction = null;
	}

	private async Task RequestAISuggestions()
	{
		ShowAISuggestions = true;
		IsLoadingAISuggestions = true;
		if (OnAISuggestionsRequested.HasDelegate)
		{
			await OnAISuggestionsRequested.InvokeAsync();
		}
	}

	private void CloseAISuggestions()
	{
		ShowAISuggestions = false;
		IsLoadingAISuggestions = false;
	}

	public void UpdateSuggestions(List<AISuggestionDto> suggestions)
	{
		AISuggestions = suggestions ?? new List<AISuggestionDto>();
		IsLoadingAISuggestions = false;
		StateHasChanged();
	}

	private void ToggleGameLog()
	{
		ShowGameLog = !ShowGameLog;
	}

	private async Task PassTurn()
	{
		if (OnPassTurn.HasDelegate)
		{
			await OnPassTurn.InvokeAsync();
		}
	}

	private string GetActionButtonClass(string actionType)
	{
		return actionType switch
		{
			"Attack" => "btn-outline-danger",
			"Thwart" => "btn-outline-warning",
			"Defend" => "btn-outline-success",
			"PlayCard" => "btn-outline-info",
			"UseAbility" => "btn-outline-primary",
			"AllyAttack" => "btn-outline-danger",
			"AllyThwart" => "btn-outline-warning",
			"ChangeForm" => "btn-outline-secondary",
			"Recover" => "btn-outline-success",
			_ => "btn-outline-light",
		};
	}

	private string GetTargetButtonClass(string targetType)
	{
		return targetType switch
		{
			"Villain" => "btn-outline-danger",
			"Minion" => "btn-outline-danger",
			"MainScheme" => "btn-outline-warning",
			"SideScheme" => "btn-outline-info",
			_ => "btn-outline-light",
		};
	}

	private string GetActionIcon(string actionType)
	{
		return actionType switch
		{
			"Attack" => "swords",
			"Thwart" => "search",
			"Defend" => "shield",
			"PlayCard" => "play",
			"UseAbility" => "sparkles",
			"AllyAttack" => "swords",
			"AllyThwart" => "search",
			"ChangeForm" => "rotate-cw",
			"Recover" => "heart",
			_ => "",
		};
	}

	private string GetLogEntryClass(string actionType)
	{
		return actionType switch
		{
			"Damage" => "text-danger",
			"Heal" => "text-success",
			"Thwart" => "text-warning",
			"CardPlayed" => "text-info",
			_ => "text-light",
		};
	}
}
