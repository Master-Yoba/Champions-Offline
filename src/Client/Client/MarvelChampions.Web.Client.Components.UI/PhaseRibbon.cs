using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI;

public class PhaseRibbon : ComponentBase
{
	[Parameter]
	public string? CurrentPhase { get; set; }

	[Parameter]
	public int TurnNumber { get; set; }

	[Parameter]
	public string? SubPhase { get; set; }

	[Parameter]
	public string? ActivePlayerName { get; set; }

	[Parameter]
	public string? AccentColor { get; set; }

	[Parameter]
	public bool Compact { get; set; }

	[Parameter]
	public RenderFragment? ChildContent { get; set; }

	private string Phase => (CurrentPhase ?? "").ToLowerInvariant();

	private string PhaseLabel
	{
		get
		{
			switch (Phase)
			{
			case "hero":
			case "player":
			case "player phase":
				return "Hero Phase";
			case "villain":
			case "villain phase":
				return "Villain Phase";
			case "setup":
				return "Setup";
			case "mulligan":
				return "Mulligan";
			case "discard":
				return "Discard";
			default:
				if (!string.IsNullOrEmpty(CurrentPhase))
				{
					return CurrentPhase;
				}
				return "Waiting";
			}
		}
	}

	private string PhaseIcon
	{
		get
		{
			switch (Phase)
			{
			case "hero":
			case "player":
			case "player phase":
				return "shield";
			case "villain":
			case "villain phase":
				return "swords";
			case "setup":
				return "play";
			case "mulligan":
				return "rotate-cw";
			case "discard":
				return "layers";
			default:
				return "more-horizontal";
			}
		}
	}

	private string PhaseClass
	{
		get
		{
			switch (Phase)
			{
			case "hero":
			case "player":
			case "player phase":
				return "phase-ribbon--hero";
			case "villain":
			case "villain phase":
				return "phase-ribbon--villain";
			case "setup":
				return "phase-ribbon--setup";
			case "discard":
			case "mulligan":
				return "phase-ribbon--neutral";
			default:
				return "phase-ribbon--neutral";
			}
		}
	}

	private string StripeStyle
	{
		get
		{
			if (!string.IsNullOrEmpty(AccentColor))
			{
				return "--ribbon-accent: " + AccentColor + ";";
			}
			return "";
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "header");
		__builder.AddAttribute(1, "class", "phase-ribbon " + PhaseClass + " " + (Compact ? "phase-ribbon--compact" : ""));
		__builder.AddAttribute(2, "style", StripeStyle);
		__builder.AddAttribute(3, "aria-label", "Game phase");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "phase-ribbon__left");
		if (!string.IsNullOrEmpty(ActivePlayerName))
		{
			__builder.OpenElement(6, "span");
			__builder.AddAttribute(7, "class", "phase-ribbon__player");
			__builder.AddAttribute(8, "title", "Active player");
			__builder.AddContent(9, ActivePlayerName);
			__builder.CloseElement();
			__builder.AddMarkupContent(10, "\n            ");
			__builder.AddMarkupContent(11, "<span class=\"phase-ribbon__divider\" aria-hidden=\"true\">·</span>");
		}
		__builder.OpenElement(12, "span");
		__builder.AddAttribute(13, "class", "phase-ribbon__icon");
		__builder.OpenComponent<Icon>(14);
		__builder.AddComponentParameter(15, "Name", RuntimeHelpers.TypeCheck(PhaseIcon));
		__builder.AddComponentParameter(16, "Size", RuntimeHelpers.TypeCheck(Compact ? 14 : 16));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(17, "\n        ");
		__builder.OpenElement(18, "span");
		__builder.AddAttribute(19, "class", "phase-ribbon__phase");
		__builder.AddContent(20, PhaseLabel);
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(SubPhase))
		{
			__builder.AddMarkupContent(21, "<span class=\"phase-ribbon__divider\" aria-hidden=\"true\">·</span>\n            ");
			__builder.OpenElement(22, "span");
			__builder.AddAttribute(23, "class", "phase-ribbon__sub");
			__builder.AddContent(24, SubPhase);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(25, "\n\n    ");
		__builder.OpenElement(26, "div");
		__builder.AddAttribute(27, "class", "phase-ribbon__right");
		if (TurnNumber > 0)
		{
			__builder.OpenElement(28, "span");
			__builder.AddAttribute(29, "class", "phase-ribbon__turn");
			__builder.AddAttribute(30, "title", "Turn");
			__builder.AddContent(31, "T");
			__builder.AddContent(32, TurnNumber);
			__builder.CloseElement();
		}
		if (ChildContent != null)
		{
			__builder.AddContent(33, ChildContent);
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(34, "\n\n\n");
		__builder.AddMarkupContent(35, "<style>\n    .phase-ribbon {\n        position: sticky;\n        top: 0;\n        z-index: 50;\n        display: flex;\n        align-items: center;\n        justify-content: space-between;\n        gap: 12px;\n        min-height: 44px;\n        padding: 6px 14px 6px calc(14px + var(--safe-left, 0px));\n        padding-right: calc(14px + var(--safe-right, 0px));\n        background: rgba(22, 22, 24, 0.92);\n        backdrop-filter: blur(14px);\n        -webkit-backdrop-filter: blur(14px);\n        border-bottom: var(--hairline);\n        color: var(--text-primary);\n        font-family: var(--font-system);\n        /* Left accent strip — color set by .phase-ribbon--* variants\n         * or by --ribbon-accent inline override. */\n        box-shadow: inset 4px 0 0 0 var(--ribbon-accent, var(--text-quaternary));\n        transition: box-shadow var(--dur-base) var(--ease-out),\n                    background var(--dur-base) var(--ease-out);\n    }\n\n    .phase-ribbon--compact {\n        min-height: 36px;\n        padding-top: 4px;\n        padding-bottom: 4px;\n    }\n\n    .phase-ribbon__left,\n    .phase-ribbon__right {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n        min-width: 0;\n    }\n\n    .phase-ribbon__left {\n        flex: 1;\n        min-width: 0;\n        overflow: hidden;\n    }\n\n    .phase-ribbon__player {\n        font-weight: var(--fw-semibold);\n        font-size: var(--fs-13);\n        color: var(--text-primary);\n        white-space: nowrap;\n        overflow: hidden;\n        text-overflow: ellipsis;\n        max-width: 40vw;\n    }\n\n    .phase-ribbon__icon {\n        display: inline-flex;\n        align-items: center;\n        color: var(--ribbon-accent, var(--text-secondary));\n        flex-shrink: 0;\n    }\n\n    .phase-ribbon__phase {\n        font-weight: var(--fw-semibold);\n        font-size: var(--fs-15);\n        color: var(--text-primary);\n        letter-spacing: -0.01em;\n        white-space: nowrap;\n    }\n\n    .phase-ribbon__sub {\n        font-size: var(--fs-12);\n        color: var(--text-tertiary);\n        white-space: nowrap;\n        overflow: hidden;\n        text-overflow: ellipsis;\n    }\n\n    .phase-ribbon__divider {\n        color: var(--text-quaternary);\n        font-size: var(--fs-13);\n        flex-shrink: 0;\n    }\n\n    .phase-ribbon__turn {\n        font-variant-numeric: tabular-nums;\n        font-weight: var(--fw-bold);\n        font-size: var(--fs-13);\n        color: var(--text-secondary);\n        padding: 3px 9px;\n        border-radius: var(--radius-pill);\n        background: rgba(255, 255, 255, 0.06);\n        border: var(--hairline);\n        white-space: nowrap;\n    }\n\n    /* Phase variants drive the accent strip + icon tint. */\n    .phase-ribbon--hero    { --ribbon-accent: var(--color-success); }\n    .phase-ribbon--villain { --ribbon-accent: var(--color-danger);  }\n    .phase-ribbon--setup   { --ribbon-accent: var(--color-info);    }\n    .phase-ribbon--neutral { --ribbon-accent: var(--text-tertiary); }\n\n    /* Mobile: shrink the phase label, drop the sub-phase, hide turn chip\n     * if name is present — name + phase fits, anything more spills. */\n    @media (max-width: 480px) {\n        .phase-ribbon {\n            gap: 8px;\n            padding-left: calc(12px + var(--safe-left, 0px));\n            padding-right: calc(12px + var(--safe-right, 0px));\n        }\n\n        .phase-ribbon__phase {\n            font-size: var(--fs-13);\n        }\n\n        .phase-ribbon__sub {\n            display: none;\n        }\n\n        .phase-ribbon__player {\n            max-width: 28vw;\n        }\n    }\n</style>");
	}
}
