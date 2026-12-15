using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI;

public class StatusChip : ComponentBase
{
	[Parameter]
	public string Type { get; set; } = "";

	[Parameter]
	public bool Compact { get; set; } = true;

	[Parameter]
	public string? CustomLabel { get; set; }

	[Parameter]
	public int Count { get; set; } = 1;

	[Parameter]
	public bool Active { get; set; } = true;

	private bool AlwaysShowCount => Type.ToLower() == "threat";

	private string IconName => Type.ToLower() switch
	{
		"stunned" => "stars",
		"confused" => "spiral",
		"tough" => "shield-check",
		"weakened" => "trending-down",
		"empowered" => "trending-up",
		"cloaked" => "moon",
		"dazed" => "stars",
		"exhausted" => "pause",
		"retaliate" => "swords",
		"threat" => "flag",
		_ => "alert-triangle",
	};

	private bool IsStatusCard
	{
		get
		{
			switch (Type.ToLower())
			{
			case "stunned":
			case "confused":
			case "tough":
			case "cloaked":
			case "dazed":
				return true;
			default:
				return false;
			}
		}
	}

	private int IconSize
	{
		get
		{
			if (!Compact)
			{
				return 14;
			}
			if (!IsStatusCard)
			{
				return 13;
			}
			return 16;
		}
	}

	private string Label
	{
		get
		{
			string text = CustomLabel;
			if (text == null)
			{
				text = Type.ToLower() switch
				{
					"stunned" => "Stun",
					"confused" => "Conf",
					"tough" => "Tough",
					"weakened" => "Weak",
					"empowered" => "Emp",
					"cloaked" => "Cloak",
					"dazed" => "Daze",
					"exhausted" => "Exh",
					"retaliate" => "Ret",
					"threat" => "Threat",
					_ => Type,
				};
			}
			return text;
		}
	}

	private string Tooltip => Type.ToLower() switch
	{
		"stunned" => Active ? "Stunned: next attack is cancelled" : $"Stun card ×{Count}. Steady: takes another stun card to take effect",
		"confused" => Active ? "Confused: next thwart/scheme is cancelled" : $"Confuse card ×{Count}. Steady: takes another confuse card to take effect",
		"tough" => (Count > 1) ? $"Tough ×{Count}: cancels the next {Count} instances of damage" : "Tough: next damage is cancelled",
		"weakened" => "Weakened",
		"empowered" => "Empowered",
		"cloaked" => (Count > 1) ? $"Cloaked ×{Count}: +{2 * Count} to the next activation, or each prevents 2 of the next damage" : "Cloaked: +2 to the next basic power or activation, or prevent 2 of the next damage",
		"dazed" => "Dazed: -2 to the next basic power or activation, or 2 more damage from the next damage",
		"exhausted" => "Exhausted",
		"retaliate" => (Count > 1) ? $"Retaliate {Count}: deals {Count} damage to attackers" : "Retaliate: deals 1 damage to attackers",
		"threat" => $"{Count} threat on this character. It moves to the main scheme if this character flips or leaves play",
		_ => Type,
	};

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "span");
		__builder.AddAttribute(1, "class", "status-chip status-chip--" + Type.ToLower() + " " + (Compact ? "status-chip--compact" : "") + " " + ((IsStatusCard && Active) ? "status-chip--filled" : "") + " " + (Active ? "" : "status-chip--inactive"));
		__builder.AddAttribute(2, "title", Tooltip);
		__builder.OpenComponent<Icon>(3);
		__builder.AddComponentParameter(4, "Name", RuntimeHelpers.TypeCheck(IconName));
		__builder.AddComponentParameter(5, "Size", RuntimeHelpers.TypeCheck(IconSize));
		__builder.CloseComponent();
		if (!Compact)
		{
			__builder.OpenElement(6, "span");
			__builder.AddAttribute(7, "class", "status-chip__label");
			__builder.AddContent(8, Label);
			__builder.CloseElement();
		}
		if (Count > 1 || AlwaysShowCount)
		{
			__builder.OpenElement(9, "span");
			__builder.AddAttribute(10, "class", "status-chip__count");
			__builder.AddContent(11, AlwaysShowCount ? Count.ToString() : ("×" + Count));
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(12, "\n\n\n");
		__builder.AddMarkupContent(13, "<style>\n    .status-chip {\n        display: inline-flex;\n        align-items: center;\n        gap: 4px;\n        padding: 3px 8px;\n        border-radius: var(--radius-pill);\n        font-size: var(--fs-12);\n        font-weight: var(--fw-semibold);\n        letter-spacing: 0.02em;\n        line-height: 1;\n        white-space: nowrap;\n        background: rgba(0, 0, 0, 0.55);\n        backdrop-filter: blur(6px);\n        -webkit-backdrop-filter: blur(6px);\n        color: var(--text-primary);\n        box-shadow: var(--elev-1);\n        user-select: none;\n    }\n\n    .status-chip--compact {\n        padding: 0;\n        gap: 0;\n        width: 24px;\n        height: 24px;\n        /* Never let a narrow identity column squash the circle — width alone is a flex basis, so\n           the chip compressed toward its icon while height held, rendering as a clipped half.\n           The chip row already wraps, so an unshrinkable chip moves to its own line instead. */\n        flex: 0 0 auto;\n        justify-content: center;\n        border-radius: 50%;\n    }\n\n    .status-chip__label {\n        text-transform: uppercase;\n        font-size: 0.6875rem;\n        letter-spacing: 0.04em;\n    }\n\n    .status-chip__count {\n        position: absolute;\n        bottom: -2px;\n        right: -2px;\n        background: rgba(0, 0, 0, 0.85);\n        color: var(--text-primary);\n        border-radius: 8px;\n        padding: 0 4px;\n        font-size: 0.625rem;\n        font-weight: var(--fw-bold);\n        line-height: 1.2;\n        min-width: 14px;\n        text-align: center;\n    }\n\n    .status-chip--compact {\n        position: relative;\n    }\n\n    /* Modifier tints — dark background, colored icon + matching outer ring. */\n    .status-chip--stunned   { color: var(--status-stunned);   box-shadow: var(--elev-1), 0 0 0 1px var(--status-stunned); }\n    .status-chip--confused  { color: var(--status-confused);  box-shadow: var(--elev-1), 0 0 0 1px var(--status-confused); }\n    .status-chip--tough     { color: var(--status-tough);     box-shadow: var(--elev-1), 0 0 0 1px var(--status-tough); }\n    .status-chip--weakened  { color: var(--status-weakened);  box-shadow: var(--elev-1), 0 0 0 1px var(--status-weakened); }\n    .status-chip--empowered { color: var(--status-empowered); box-shadow: var(--elev-1), 0 0 0 1px var(--status-empowered); }\n    .status-chip--cloaked   { color: var(--status-cloaked);   box-shadow: var(--elev-1), 0 0 0 1px var(--status-cloaked); }\n    .status-chip--dazed     { color: var(--status-dazed);     box-shadow: var(--elev-1), 0 0 0 1px var(--status-dazed); }\n    .status-chip--exhausted { color: var(--status-exhausted); box-shadow: var(--elev-1), 0 0 0 1px var(--status-exhausted); }\n    .status-chip--retaliate { color: #ff8a65;                 box-shadow: var(--elev-1), 0 0 0 1px #ff8a65; }\n    .status-chip--threat    { color: var(--color-warning);    box-shadow: var(--elev-1), 0 0 0 1px var(--color-warning); }\n\n    /* A status card that is on the character but not yet in effect (steady). Still clearly\n       present — just muted, so it doesn't read as an active stun. */\n    .status-chip--inactive { opacity: 0.55; }\n\n    /* True status cards (stunned/confused/tough) must never be missed —\n       player feedback asked for clear, obvious indicators. Filled chip,\n       dark icon on the status color, larger size, soft matching glow. */\n    .status-chip--filled.status-chip--compact { width: 30px; height: 30px; flex: 0 0 auto; }\n    .status-chip--filled.status-chip--stunned {\n        background: var(--status-stunned);\n        color: #14141a;\n        box-shadow: var(--elev-1), 0 0 0 2px rgba(0, 0, 0, 0.45), 0 0 10px var(--status-stunned);\n    }\n    .status-chip--filled.status-chip--confused {\n        background: var(--status-confused);\n        color: #14141a;\n        box-shadow: var(--elev-1), 0 0 0 2px rgba(0, 0, 0, 0.45), 0 0 10px var(--status-confused);\n    }\n    .status-chip--filled.status-chip--tough {\n        background: var(--status-tough);\n        color: #14141a;\n        box-shadow: var(--elev-1), 0 0 0 2px rgba(0, 0, 0, 0.45), 0 0 10px var(--status-tough);\n    }\n    .status-chip--filled.status-chip--cloaked {\n        background: var(--status-cloaked);\n        color: #14141a;\n        box-shadow: var(--elev-1), 0 0 0 2px rgba(0, 0, 0, 0.45), 0 0 10px var(--status-cloaked);\n    }\n    .status-chip--filled.status-chip--dazed {\n        background: var(--status-dazed);\n        color: #14141a;\n        box-shadow: var(--elev-1), 0 0 0 2px rgba(0, 0, 0, 0.45), 0 0 10px var(--status-dazed);\n    }\n</style>");
	}
}
