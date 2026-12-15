using System;
using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI;

public class StatRing : ComponentBase
{
	private const double R = 44.0;

	[Parameter]
	public int Value { get; set; }

	[Parameter]
	public int? Max { get; set; }

	[Parameter]
	public string Size { get; set; } = "md";

	[Parameter]
	public string Variant { get; set; } = "generic";

	[Parameter]
	public string? Icon { get; set; }

	[Parameter]
	public string? Label { get; set; }

	[Parameter]
	public string? Tooltip { get; set; }

	[Parameter]
	public string? DisplayOverride { get; set; }

	[Parameter]
	public bool AutoPulseCritical { get; set; } = true;

	private string Circumference => (Math.PI * 88.0).ToString("F2", CultureInfo.InvariantCulture);

	private string DashOffset
	{
		get
		{
			if (!Max.HasValue || Max.Value <= 0)
			{
				return "0";
			}
			double num = Math.Clamp((double)Value / (double)Max.Value, 0.0, 1.0);
			return (Math.PI * 88.0 * (1.0 - num)).ToString("F2", CultureInfo.InvariantCulture);
		}
	}

	private double Percent
	{
		get
		{
			if (!Max.HasValue || Max.Value <= 0)
			{
				return 1.0;
			}
			return Math.Clamp((double)Value / (double)Max.Value, 0.0, 1.0);
		}
	}

	private string DisplayValue
	{
		get
		{
			string text = DisplayOverride;
			if (text == null)
			{
				if (!Max.HasValue || Max.Value != int.MaxValue)
				{
					return Value.ToString();
				}
				text = "∞";
			}
			return text;
		}
	}

	private string ResolvedVariant
	{
		get
		{
			if (Variant == "health" && Max.HasValue && Max.Value > 0)
			{
				if (Percent <= 0.3)
				{
					return "health-critical";
				}
				if (Percent <= 0.6)
				{
					return "health-low";
				}
			}
			return Variant;
		}
	}

	private bool Pulse
	{
		get
		{
			if (AutoPulseCritical && Max.HasValue && Max.Value > 0 && Max.Value != int.MaxValue)
			{
				return Percent <= 0.2;
			}
			return false;
		}
	}

	private int IconSize => Size switch
	{
		"sm" => 11,
		"md" => 13,
		"lg" => 15,
		"xl" => 18,
		_ => 13,
	};

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "stat-ring stat-ring--" + ResolvedVariant + " stat-ring--" + Size + " " + (Pulse ? "stat-ring--pulse" : ""));
		__builder.AddAttribute(2, "title", Tooltip);
		__builder.OpenElement(3, "svg");
		__builder.AddAttribute(4, "viewBox", "0 0 100 100");
		__builder.AddAttribute(5, "class", "stat-ring__svg");
		__builder.AddAttribute(6, "aria-hidden", "true");
		__builder.AddMarkupContent(7, "<circle cx=\"50\" cy=\"50\" r=\"44\" fill=\"none\" class=\"stat-ring__track\"></circle>");
		if (Max.HasValue && Max.Value > 0)
		{
			__builder.OpenElement(8, "circle");
			__builder.AddAttribute(9, "cx", "50");
			__builder.AddAttribute(10, "cy", "50");
			__builder.AddAttribute(11, "r", "44");
			__builder.AddAttribute(12, "fill", "none");
			__builder.AddAttribute(13, "class", "stat-ring__fill");
			__builder.AddAttribute(14, "stroke-dasharray", Circumference);
			__builder.AddAttribute(15, "stroke-dashoffset", DashOffset);
			__builder.AddAttribute(16, "transform", "rotate(-90 50 50)");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(17, "\n    ");
		__builder.OpenElement(18, "div");
		__builder.AddAttribute(19, "class", "stat-ring__inner");
		if (!string.IsNullOrEmpty(Icon))
		{
			__builder.OpenElement(20, "span");
			__builder.AddAttribute(21, "class", "stat-ring__icon");
			__builder.OpenComponent<Icon>(22);
			__builder.AddComponentParameter(23, "Name", RuntimeHelpers.TypeCheck(Icon));
			__builder.AddComponentParameter(24, "Size", RuntimeHelpers.TypeCheck(IconSize));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.OpenElement(25, "span");
		__builder.AddAttribute(26, "class", "stat-ring__value");
		__builder.AddContent(27, DisplayValue);
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(Label))
		{
			__builder.OpenElement(28, "span");
			__builder.AddAttribute(29, "class", "stat-ring__label");
			__builder.AddContent(30, Label);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(31, "\n\n\n");
		__builder.AddMarkupContent(32, "<style>\n    .stat-ring {\n        position: relative;\n        display: inline-flex;\n        align-items: center;\n        justify-content: center;\n        line-height: 1;\n        flex-shrink: 0;\n    }\n\n    .stat-ring--sm { width: 44px; height: 44px; --ring-stroke: 4px;   --value-fs: 13px; --label-fs: 9px; }\n    .stat-ring--md { width: 56px; height: 56px; --ring-stroke: 5px;   --value-fs: 17px; --label-fs: 10px; }\n    .stat-ring--lg { width: 72px; height: 72px; --ring-stroke: 6px;   --value-fs: 22px; --label-fs: 11px; }\n    .stat-ring--xl { width: 96px; height: 96px; --ring-stroke: 7px;   --value-fs: 30px; --label-fs: 12px; }\n\n    .stat-ring__svg {\n        position: absolute;\n        inset: 0;\n        width: 100%;\n        height: 100%;\n        overflow: visible;\n    }\n\n    .stat-ring__track {\n        stroke: rgba(255, 255, 255, 0.10);\n        stroke-width: var(--ring-stroke);\n    }\n\n    .stat-ring__fill {\n        stroke: var(--ring-color, var(--text-secondary));\n        stroke-width: var(--ring-stroke);\n        stroke-linecap: round;\n        transition: stroke-dashoffset var(--dur-slow) var(--ease-out),\n                    stroke var(--dur-base) var(--ease-out);\n        filter: drop-shadow(0 0 6px var(--ring-glow, transparent));\n    }\n\n    .stat-ring__inner {\n        position: relative;\n        z-index: 1;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        justify-content: center;\n        gap: 1px;\n        color: var(--text-primary);\n        text-align: center;\n        pointer-events: none;\n    }\n\n    .stat-ring__value {\n        font-size: var(--value-fs);\n        font-weight: var(--fw-bold);\n        line-height: 1;\n        font-variant-numeric: tabular-nums;\n        letter-spacing: -0.02em;\n        color: var(--ring-color, var(--text-primary));\n        text-shadow: 0 1px 2px rgba(0, 0, 0, 0.5);\n    }\n\n    .stat-ring__label {\n        font-size: var(--label-fs);\n        color: var(--text-tertiary);\n        text-transform: uppercase;\n        letter-spacing: 0.06em;\n        margin-top: 1px;\n    }\n\n    .stat-ring__icon {\n        display: inline-flex;\n        color: var(--ring-color, var(--text-secondary));\n        opacity: 0.85;\n        margin-bottom: 1px;\n    }\n\n    /* Variants */\n    .stat-ring--health           { --ring-color: var(--health-hero);     --ring-glow: rgba(63, 207, 122, 0.35); }\n    .stat-ring--health-low       { --ring-color: var(--color-warning);   --ring-glow: rgba(245, 193, 74, 0.35); }\n    .stat-ring--health-critical  { --ring-color: var(--color-danger);    --ring-glow: rgba(232, 90, 74, 0.45); }\n    .stat-ring--villain-health   { --ring-color: var(--health-villain);  --ring-glow: rgba(232, 90, 74, 0.45); }\n    .stat-ring--threat           { --ring-color: var(--threat);          --ring-glow: var(--threat-glow); }\n    .stat-ring--attack           { --ring-color: var(--color-danger);    --ring-glow: rgba(232, 90, 74, 0.25); }\n    .stat-ring--thwart           { --ring-color: var(--color-info);      --ring-glow: rgba(74, 158, 255, 0.25); }\n    .stat-ring--defense          { --ring-color: var(--color-success);   --ring-glow: rgba(63, 207, 122, 0.25); }\n    .stat-ring--acceleration     { --ring-color: var(--acceleration);    --ring-glow: rgba(245, 193, 74, 0.35); }\n    .stat-ring--generic          { --ring-color: var(--text-secondary);  --ring-glow: transparent; }\n\n    /* Below-20% pulse */\n    .stat-ring--pulse .stat-ring__fill {\n        animation: stat-ring-pulse 1.6s ease-in-out infinite;\n    }\n\n    @keyframes stat-ring-pulse {\n        0%, 100% { filter: drop-shadow(0 0 6px var(--ring-glow, transparent)); }\n        50%      { filter: drop-shadow(0 0 14px var(--ring-glow, transparent)); }\n    }\n</style>");
	}
}
