using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class DefenderSelectionPanel : ComponentBase
{
	private string? selectedDefenderId;

	[Parameter]
	public PendingDecisionDto? PendingDecision { get; set; }

	[Parameter]
	public List<BoostCardDto>? BoostCards { get; set; }

	[Parameter]
	public EventCallback<string> OnDefenderSelected { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (PendingDecision != null && PendingDecision.DecisionType == "DefendDecision")
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "defender-overlay");
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "class", "defender-panel bg-dark border border-danger rounded p-4");
			__builder.OpenElement(4, "div");
			__builder.AddAttribute(5, "class", "attack-header text-center mb-4");
			__builder.AddMarkupContent(6, "<h3 class=\"text-danger mb-2\"><span class=\"attack-icon\">⚔\ufe0f</span> INCOMING ATTACK!\n                </h3>\n                ");
			__builder.OpenElement(7, "div");
			__builder.AddAttribute(8, "class", "attacker-info");
			__builder.OpenElement(9, "span");
			__builder.AddAttribute(10, "class", "attacker-name text-warning fs-4");
			__builder.AddContent(11, PendingDecision.AttackerName);
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(PendingDecision.TargetName))
			{
				__builder.AddMarkupContent(12, "<span class=\"text-muted mx-2\">attacks</span>\n                        ");
				__builder.OpenElement(13, "span");
				__builder.AddAttribute(14, "class", "target-name text-info fs-4 fw-bold");
				__builder.AddContent(15, PendingDecision.TargetName);
				__builder.CloseElement();
				__builder.AddMarkupContent(16, "\n                        ");
				__builder.AddMarkupContent(17, "<span class=\"text-muted mx-2\">for</span>");
			}
			else
			{
				__builder.AddMarkupContent(18, "<span class=\"text-muted mx-2\">attacks for</span>");
			}
			__builder.OpenElement(19, "span");
			__builder.AddAttribute(20, "class", "damage-value text-danger fs-3 fw-bold");
			__builder.AddContent(21, PendingDecision.IncomingDamage);
			__builder.CloseElement();
			__builder.AddMarkupContent(22, "\n                    ");
			__builder.AddMarkupContent(23, "<span class=\"text-muted\">damage</span>");
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(PendingDecision.TargetName) && !PendingDecision.DefenderSelected)
			{
				__builder.OpenElement(24, "div");
				__builder.AddAttribute(25, "class", "target-note text-info small mt-2");
				__builder.AddMarkupContent(26, "\n                        This attack targets ");
				__builder.OpenElement(27, "strong");
				__builder.AddContent(28, PendingDecision.TargetName);
				__builder.CloseElement();
				__builder.AddMarkupContent(29, " — if no one defends,\n                        ");
				__builder.OpenElement(30, "strong");
				__builder.AddContent(31, PendingDecision.TargetName);
				__builder.CloseElement();
				__builder.AddMarkupContent(32, " takes the damage. Another character may defend in their place.\n                    ");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (BoostCards != null && BoostCards.Count > 0)
			{
				__builder.OpenElement(33, "div");
				__builder.AddAttribute(34, "class", "boost-cards-section mb-4");
				__builder.AddMarkupContent(35, "<h6 class=\"text-secondary mb-2\">Boost Cards Revealed:</h6>\n                    ");
				__builder.OpenElement(36, "div");
				__builder.AddAttribute(37, "class", "boost-cards d-flex justify-content-center gap-2");
				foreach (BoostCardDto boostCard in BoostCards)
				{
					__builder.OpenElement(38, "div");
					__builder.AddAttribute(39, "class", "boost-card bg-secondary bg-opacity-25 border border-secondary rounded p-2 text-center");
					__builder.AddAttribute(40, "style", "min-width: 100px;");
					if (!string.IsNullOrEmpty(boostCard.ImageUrl))
					{
						__builder.OpenElement(41, "img");
						__builder.AddAttribute(42, "src", boostCard.ImageUrl);
						__builder.AddAttribute(43, "alt", boostCard.Name);
						__builder.AddAttribute(44, "class", "boost-image mb-1");
						__builder.AddAttribute(45, "onerror", "this.style.display='none'; this.nextElementSibling.style.display='block';");
						__builder.CloseElement();
						__builder.AddMarkupContent(46, "\n                                    ");
						__builder.OpenElement(47, "div");
						__builder.AddAttribute(48, "style", "display: none;");
						__builder.OpenElement(49, "small");
						__builder.AddAttribute(50, "class", "text-truncate d-block");
						__builder.AddContent(51, boostCard.Name);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(52, "small");
						__builder.AddAttribute(53, "class", "text-truncate d-block");
						__builder.AddContent(54, boostCard.Name);
						__builder.CloseElement();
					}
					__builder.OpenElement(55, "div");
					__builder.AddAttribute(56, "class", "boost-icons mt-1");
					for (int i = 0; i < boostCard.BoostIcons; i++)
					{
						__builder.AddMarkupContent(57, "<span class=\"boost-star text-warning\">★</span>");
					}
					if (boostCard.BoostIcons == 0)
					{
						__builder.AddMarkupContent(58, "<span class=\"text-muted small\">No boost</span>");
					}
					__builder.CloseElement();
					if (boostCard.HasBoostAbility)
					{
						__builder.OpenElement(59, "div");
						__builder.AddAttribute(60, "class", "boost-ability mt-1 small text-info border-top border-secondary pt-1");
						__builder.AddMarkupContent(61, "<span class=\"fw-bold\">Boost:</span> ");
						__builder.AddContent(62, boostCard.BoostAbilityText);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (PendingDecision.DefenderSelected)
			{
				__builder.OpenElement(63, "div");
				__builder.AddAttribute(64, "class", "phase2-info text-center mb-3");
				__builder.OpenElement(65, "p");
				__builder.AddAttribute(66, "class", "text-warning fs-5 mb-0");
				__builder.AddContent(67, PendingDecision.Prompt);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(68, "div");
				__builder.AddAttribute(69, "class", "confirm-section mt-4 text-center");
				__builder.OpenElement(70, "button");
				__builder.AddAttribute(71, "class", "btn btn-lg btn-danger px-5");
				__builder.AddAttribute(72, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ConfirmDamage));
				__builder.AddMarkupContent(73, "<span>Apply Damage</span>");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(74, "div");
				__builder.AddAttribute(75, "class", "defender-options");
				__builder.AddMarkupContent(76, "<h5 class=\"text-light mb-3\">Choose a Defender:</h5>\n                    ");
				__builder.OpenElement(77, "div");
				__builder.AddAttribute(78, "class", "options-grid");
				foreach (DefenderOptionDto option in PendingDecision.Options)
				{
					__builder.OpenElement(79, "div");
					__builder.AddAttribute(80, "class", "defender-option " + (option.CanDefend ? "" : "disabled") + " " + ((selectedDefenderId == option.Id) ? "selected" : ""));
					__builder.AddAttribute(81, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						SelectDefender(option);
					}));
					if (!string.IsNullOrEmpty(option.ImageUrl))
					{
						__builder.OpenElement(82, "img");
						__builder.AddAttribute(83, "src", option.ImageUrl);
						__builder.AddAttribute(84, "alt", option.Name);
						__builder.AddAttribute(85, "class", "defender-image");
						__builder.AddAttribute(86, "onerror", "this.style.display='none';");
						__builder.CloseElement();
					}
					__builder.OpenElement(87, "div");
					__builder.AddAttribute(88, "class", "defender-info");
					__builder.OpenElement(89, "span");
					__builder.AddAttribute(90, "class", "defender-name");
					__builder.AddContent(91, option.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(92, "\n                                    ");
					__builder.OpenElement(93, "span");
					__builder.AddAttribute(94, "class", "defender-type badge " + GetTypeBadgeClass(option.Type));
					__builder.AddContent(95, option.Type);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(96, "\n\n                                ");
					__builder.OpenElement(97, "div");
					__builder.AddAttribute(98, "class", "defender-stats");
					if (option.Type != "None")
					{
						__builder.OpenElement(99, "div");
						__builder.AddAttribute(100, "class", "stat");
						__builder.AddMarkupContent(101, "<span class=\"stat-label\">HP:</span>\n                                            ");
						__builder.OpenElement(102, "span");
						__builder.AddAttribute(103, "class", "stat-value " + ((option.Health <= 3) ? "text-danger" : "text-success"));
						__builder.AddContent(104, (option.MaxHealth == int.MaxValue) ? "∞" : $"{option.Health}/{option.MaxHealth}");
						__builder.CloseElement();
						__builder.CloseElement();
						if (option.Defense > 0)
						{
							__builder.OpenElement(105, "div");
							__builder.AddAttribute(106, "class", "stat");
							__builder.AddMarkupContent(107, "<span class=\"stat-label\">DEF:</span>\n                                                ");
							__builder.OpenElement(108, "span");
							__builder.AddAttribute(109, "class", "stat-value text-info");
							__builder.AddContent(110, option.Defense);
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.AddMarkupContent(111, "\n                                            ");
							__builder.OpenElement(112, "div");
							__builder.AddAttribute(113, "class", "damage-preview");
							__builder.OpenElement(114, "small");
							__builder.AddAttribute(115, "class", "text-muted");
							__builder.AddMarkupContent(116, "\n                                                    Takes ");
							__builder.AddContent(117, Math.Max(0, PendingDecision.IncomingDamage.GetValueOrDefault() - option.Defense));
							__builder.AddMarkupContent(118, " damage\n                                                ");
							__builder.CloseElement();
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(119, "div");
							__builder.AddAttribute(120, "class", "damage-preview");
							__builder.OpenElement(121, "small");
							__builder.AddAttribute(122, "class", "text-muted");
							__builder.AddMarkupContent(123, "\n                                                    Takes ");
							__builder.AddContent(124, PendingDecision.IncomingDamage);
							__builder.AddMarkupContent(125, " damage\n                                                ");
							__builder.CloseElement();
							__builder.CloseElement();
						}
					}
					else
					{
						__builder.AddMarkupContent(126, "<div class=\"no-defend-info\"><small class=\"text-warning\">Take full damage to hero</small></div>");
					}
					__builder.CloseElement();
					if (!option.CanDefend && option.Type != "None")
					{
						__builder.AddMarkupContent(127, "<div class=\"exhausted-badge\"><span class=\"badge bg-warning text-dark\">EXHAUSTED</span></div>");
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(128, "div");
				__builder.AddAttribute(129, "class", "confirm-section mt-4 text-center");
				__builder.OpenElement(130, "button");
				__builder.AddAttribute(131, "class", "btn btn-lg btn-danger px-5");
				__builder.AddAttribute(132, "disabled", string.IsNullOrEmpty(selectedDefenderId));
				__builder.AddAttribute(133, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ConfirmDefender));
				if (string.IsNullOrEmpty(selectedDefenderId))
				{
					__builder.AddMarkupContent(134, "<span>Select a Defender</span>");
				}
				else
				{
					__builder.AddMarkupContent(135, "<span>Confirm Defense</span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(136, "<style>\n    .defender-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.6);\n        backdrop-filter: blur(20px);\n        -webkit-backdrop-filter: blur(20px);\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        z-index: 1300;\n        animation: fadeIn 0.25s ease-out;\n    }\n\n    .defender-panel {\n        background: var(--surface-base);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-lg);\n        box-shadow: var(--shadow-panel);\n        font-family: var(--font-system);\n        max-width: 700px;\n        width: 95%;\n        max-height: 90vh;\n        overflow-y: auto;\n        animation: panelIn 0.25s ease-out;\n    }\n\n    .attack-icon {\n        font-size: 2rem;\n    }\n\n    .damage-value {\n    }\n\n    .boost-image {\n        max-width: 80px;\n        max-height: 110px;\n        border-radius: var(--radius-sm);\n    }\n\n    .boost-star {\n        font-size: 1.2rem;\n    }\n\n    .options-grid {\n        display: grid;\n        grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));\n        gap: 15px;\n    }\n\n    .defender-option {\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-md);\n        padding: 15px;\n        cursor: pointer;\n        transition: background 0.15s ease, border-color 0.15s ease;\n        text-align: center;\n    }\n\n    .defender-option:hover:not(.disabled) {\n        background: var(--surface-hover);\n        border-color: var(--border-prominent);\n    }\n\n    .defender-option.selected {\n        background: var(--surface-active);\n        border-color: var(--color-success-border);\n    }\n\n    .defender-option.disabled {\n        opacity: 0.5;\n        cursor: not-allowed;\n    }\n\n    .defender-image {\n        max-width: 100px;\n        max-height: 140px;\n        border-radius: var(--radius-md);\n        margin-bottom: 10px;\n    }\n\n    .defender-name {\n        display: block;\n        font-weight: 600;\n        font-size: 1.1rem;\n        color: var(--text-primary);\n        margin-bottom: 5px;\n    }\n\n    .defender-stats {\n        margin-top: 10px;\n    }\n\n    .stat {\n        display: inline-block;\n        margin: 0 8px;\n    }\n\n    .stat-label {\n        color: var(--text-tertiary);\n        font-size: 0.85rem;\n    }\n\n    .stat-value {\n        font-weight: 600;\n    }\n\n    .damage-preview {\n        margin-top: 8px;\n        padding-top: 8px;\n        border-top: 0.5px solid var(--border-default);\n    }\n\n    .exhausted-badge {\n        margin-top: 10px;\n    }\n\n    .no-defend-info {\n        padding: 10px 0;\n    }\n\n    @keyframes fadeIn {\n        from { opacity: 0; }\n        to { opacity: 1; }\n    }\n\n    @keyframes panelIn {\n        from {\n            opacity: 0;\n            transform: translateY(12px) scale(0.98);\n        }\n        to {\n            opacity: 1;\n            transform: none;\n        }\n    }\n</style>");
	}

	private void SelectDefender(DefenderOptionDto option)
	{
		if (option.CanDefend || option.Type == "None")
		{
			selectedDefenderId = option.Id;
		}
	}

	private async Task ConfirmDefender()
	{
		if (!string.IsNullOrEmpty(selectedDefenderId) && OnDefenderSelected.HasDelegate)
		{
			await OnDefenderSelected.InvokeAsync(selectedDefenderId);
			selectedDefenderId = null;
		}
	}

	private async Task ConfirmDamage()
	{
		if (OnDefenderSelected.HasDelegate)
		{
			await OnDefenderSelected.InvokeAsync("confirm");
		}
	}

	private string GetTypeBadgeClass(string type)
	{
		return type switch
		{
			"Identity" => "bg-danger",
			"Ally" => "bg-warning text-dark",
			"None" => "bg-secondary",
			_ => "bg-secondary",
		};
	}
}
