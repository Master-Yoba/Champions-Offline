using System;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game;

public class ThreatCounter : ComponentBase
{
	[Parameter]
	public int CurrentThreat { get; set; }

	[Parameter]
	public int? MaxThreat { get; set; }

	[Parameter]
	public int? MaxThreatPerPlayer { get; set; }

	[Parameter]
	public bool ShowPerPlayer { get; set; }

	[Parameter]
	public bool ShowProgressBar { get; set; }

	[Parameter]
	public string Size { get; set; } = "normal";

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "threat-counter " + GetSizeClass());
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "threat-display");
		__builder.OpenElement(4, "span");
		__builder.AddAttribute(5, "class", "current-threat");
		__builder.AddContent(6, CurrentThreat);
		__builder.CloseElement();
		if (MaxThreat.HasValue)
		{
			__builder.AddMarkupContent(7, "<span class=\"threat-divider\">/</span>\n            ");
			__builder.OpenElement(8, "span");
			__builder.AddAttribute(9, "class", "max-threat");
			__builder.AddContent(10, MaxThreat);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (ShowPerPlayer && MaxThreatPerPlayer.HasValue)
		{
			__builder.OpenElement(11, "div");
			__builder.AddAttribute(12, "class", "per-player-info");
			__builder.AddMarkupContent(13, "<span class=\"per-player-icon\">\ud83d\udc64</span>\n            ");
			__builder.OpenElement(14, "span");
			__builder.AddAttribute(15, "class", "per-player-value");
			__builder.AddContent(16, MaxThreatPerPlayer);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (ShowProgressBar && MaxThreat.HasValue)
		{
			__builder.OpenElement(17, "div");
			__builder.AddAttribute(18, "class", "threat-progress");
			__builder.OpenElement(19, "div");
			__builder.AddAttribute(20, "class", "threat-bar");
			__builder.AddAttribute(21, "style", "width: " + GetProgressPercent() + "%");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(22, "\n\n");
		__builder.AddMarkupContent(23, "<style>\n    .threat-counter {\n        position: relative;\n        display: inline-flex;\n        flex-direction: column;\n        align-items: center;\n        background: radial-gradient(circle, #8b0000 0%, #4a0000 100%);\n        border: 2px solid var(--color-danger);\n        border-radius: 50%;\n        padding: 8px;\n        min-width: 60px;\n        min-height: 60px;\n        box-shadow: 0 0 15px rgba(255, 0, 0, 0.5);\n        transition: all 0.3s ease;\n    }\n    \n    .threat-counter.large {\n        min-width: 80px;\n        min-height: 80px;\n        padding: 12px;\n    }\n    \n    .threat-counter.small {\n        min-width: 45px;\n        min-height: 45px;\n        padding: 5px;\n    }\n    \n    .threat-display {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-weight: bold;\n        color: white;\n        text-shadow: 0 0 5px rgba(0, 0, 0, 0.8);\n    }\n    \n    .current-threat {\n        font-size: 1.8rem;\n        color: #ffeb3b;\n    }\n    \n    .threat-counter.large .current-threat {\n        font-size: 2.2rem;\n    }\n    \n    .threat-counter.small .current-threat {\n        font-size: 1.4rem;\n    }\n    \n    .threat-divider {\n        margin: 0 3px;\n        color: rgba(255, 255, 255, 0.6);\n        font-size: 1.2rem;\n    }\n    \n    .max-threat {\n        font-size: 1.2rem;\n        color: rgba(255, 255, 255, 0.9);\n    }\n    \n    .per-player-info {\n        position: absolute;\n        bottom: -8px;\n        right: -8px;\n        background: #2196f3;\n        border: 1px solid white;\n        border-radius: 50%;\n        padding: 2px 6px;\n        display: flex;\n        align-items: center;\n        gap: 2px;\n        font-size: 0.7rem;\n        color: white;\n    }\n    \n    .threat-progress {\n        position: absolute;\n        bottom: -15px;\n        left: 50%;\n        transform: translateX(-50%);\n        width: 100px;\n        height: 4px;\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 2px;\n        overflow: hidden;\n    }\n    \n    .threat-bar {\n        height: 100%;\n        background: linear-gradient(90deg, #ffeb3b, #ff9800);\n        transition: width 0.5s ease;\n        box-shadow: 0 0 5px rgba(255, 152, 0, 0.8);\n    }\n    \n    /* Warning states */\n    .threat-counter.warning {\n        animation: pulse-warning 1s infinite;\n    }\n    \n    @keyframes pulse-warning {\n        0%, 100% { \n            box-shadow: 0 0 15px rgba(255, 0, 0, 0.5);\n        }\n        50% { \n            box-shadow: 0 0 30px rgba(255, 0, 0, 0.9);\n        }\n    }\n</style>");
	}

	private string GetSizeClass()
	{
		string text = Size.ToLower();
		string text2;
		if (text == "large")
		{
			text2 = "large";
		}
		else
		{
			text2 = ((!(text == "small")) ? "" : "small");
		}
		string text3 = text2;
		if (MaxThreat.HasValue && (double)CurrentThreat >= (double)MaxThreat.Value * 0.75)
		{
			text3 += " warning";
		}
		return text3;
	}

	private double GetProgressPercent()
	{
		if (!MaxThreat.HasValue || MaxThreat.Value == 0)
		{
			return 0.0;
		}
		double val = (double)CurrentThreat / (double)MaxThreat.Value * 100.0;
		return Math.Min(100.0, Math.Max(0.0, val));
	}
}
