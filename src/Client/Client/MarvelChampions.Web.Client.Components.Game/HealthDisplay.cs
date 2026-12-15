using System;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game;

public class HealthDisplay : ComponentBase
{
	[Parameter]
	public int CurrentHealth { get; set; }

	[Parameter]
	public int MaxHealth { get; set; }

	[Parameter]
	public string DisplayMode { get; set; } = "numeric";

	[Parameter]
	public string Style { get; set; } = "hero";

	[Parameter]
	public string Size { get; set; } = "normal";

	[Parameter]
	public string? Label { get; set; }

	[Parameter]
	public bool ShowLabel { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "health-display " + GetStyleClass() + " " + GetSizeClass());
		if (DisplayMode == "hearts")
		{
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "class", "health-hearts");
			for (int i = 0; i < MaxHealth; i++)
			{
				__builder.OpenElement(4, "span");
				__builder.AddAttribute(5, "class", "heart " + ((i < CurrentHealth) ? "filled" : "empty"));
				__builder.AddContent(6, (i < CurrentHealth) ? "❤\ufe0f" : "\ud83e\udd0d");
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		else if (DisplayMode == "bar")
		{
			__builder.OpenElement(7, "div");
			__builder.AddAttribute(8, "class", "health-bar-container");
			__builder.OpenElement(9, "div");
			__builder.AddAttribute(10, "class", "health-bar-fill");
			__builder.AddAttribute(11, "style", "width: " + GetHealthPercent() + "%");
			__builder.OpenElement(12, "span");
			__builder.AddAttribute(13, "class", "health-text");
			__builder.AddContent(14, CurrentHealth);
			__builder.AddContent(15, " / ");
			__builder.AddContent(16, MaxHealth);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(17, "div");
			__builder.AddAttribute(18, "class", "health-numeric");
			__builder.OpenElement(19, "div");
			__builder.AddAttribute(20, "class", "health-icon");
			__builder.AddContent(21, GetHealthIcon());
			__builder.CloseElement();
			__builder.AddMarkupContent(22, "\n            ");
			__builder.OpenElement(23, "div");
			__builder.AddAttribute(24, "class", "health-values");
			__builder.OpenElement(25, "span");
			__builder.AddAttribute(26, "class", "current-health");
			__builder.AddContent(27, CurrentHealth);
			__builder.CloseElement();
			__builder.AddMarkupContent(28, "\n                ");
			__builder.AddMarkupContent(29, "<span class=\"health-divider\">/</span>\n                ");
			__builder.OpenElement(30, "span");
			__builder.AddAttribute(31, "class", "max-health");
			__builder.AddContent(32, MaxHealth);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (ShowLabel && !string.IsNullOrEmpty(Label))
		{
			__builder.OpenElement(33, "div");
			__builder.AddAttribute(34, "class", "health-label");
			__builder.AddContent(35, Label);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(36, "\n\n");
		__builder.AddMarkupContent(37, "<style>\n    .health-display {\n        position: relative;\n        display: inline-block;\n        transition: all 0.3s ease;\n    }\n    \n    /* Numeric Display */\n    .health-numeric {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n        background: linear-gradient(135deg, #2e7d32, #4caf50);\n        border: 2px solid #81c784;\n        border-radius: 25px;\n        padding: 5px 15px;\n        box-shadow: 0 2px 10px rgba(0, 0, 0, 0.3);\n    }\n    \n    .health-display.villain .health-numeric {\n        background: linear-gradient(135deg, #c62828, #f44336);\n        border-color: #ef5350;\n    }\n    \n    .health-icon {\n        font-size: 1.5rem;\n    }\n    \n    .health-values {\n        display: flex;\n        align-items: center;\n        font-weight: bold;\n        color: white;\n    }\n    \n    .current-health {\n        font-size: 1.6rem;\n        text-shadow: 0 0 5px rgba(0, 0, 0, 0.5);\n    }\n    \n    .health-divider {\n        margin: 0 5px;\n        color: rgba(255, 255, 255, 0.7);\n        font-size: 1.2rem;\n    }\n    \n    .max-health {\n        font-size: 1.2rem;\n        color: rgba(255, 255, 255, 0.9);\n    }\n    \n    /* Hearts Display */\n    .health-hearts {\n        display: flex;\n        gap: 2px;\n        flex-wrap: wrap;\n        max-width: 200px;\n    }\n    \n    .heart {\n        font-size: 1.2rem;\n        transition: transform 0.2s;\n    }\n    \n    .heart.filled:hover {\n        transform: scale(1.2);\n    }\n    \n    /* Bar Display */\n    .health-bar-container {\n        width: 150px;\n        height: 25px;\n        background: rgba(0, 0, 0, 0.3);\n        border: 2px solid #666;\n        border-radius: 12px;\n        overflow: hidden;\n        position: relative;\n    }\n    \n    .health-bar-fill {\n        height: 100%;\n        background: linear-gradient(90deg, #4caf50, #8bc34a);\n        transition: width 0.5s ease;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n    }\n    \n    .health-display.villain .health-bar-fill {\n        background: linear-gradient(90deg, #f44336, #ff5722);\n    }\n    \n    .health-text {\n        color: white;\n        font-weight: bold;\n        font-size: 0.9rem;\n        text-shadow: 0 0 3px rgba(0, 0, 0, 0.8);\n        position: absolute;\n        left: 50%;\n        transform: translateX(-50%);\n    }\n    \n    /* Size variations */\n    .health-display.small {\n        transform: scale(0.8);\n    }\n    \n    .health-display.large {\n        transform: scale(1.2);\n    }\n    \n    /* Label */\n    .health-label {\n        text-align: center;\n        font-size: 0.8rem;\n        color: rgba(255, 255, 255, 0.8);\n        margin-top: 4px;\n        text-transform: uppercase;\n        letter-spacing: 1px;\n    }\n    \n    /* Low health warning */\n    .health-display.low-health .health-numeric {\n        animation: pulse-danger 1s infinite;\n        background: linear-gradient(135deg, #d32f2f, #ff5252);\n    }\n    \n    @keyframes pulse-danger {\n        0%, 100% {\n            box-shadow: 0 2px 10px rgba(0, 0, 0, 0.3);\n        }\n        50% {\n            box-shadow: 0 2px 20px rgba(255, 0, 0, 0.6);\n        }\n    }\n</style>");
	}

	private string GetStyleClass()
	{
		string text = ((Style.ToLower() == "villain") ? "villain" : "hero");
		if (CurrentHealth > 0 && (double)CurrentHealth <= (double)MaxHealth * 0.25)
		{
			text += " low-health";
		}
		return text;
	}

	private string GetSizeClass()
	{
		string text = Size.ToLower();
		if (!(text == "small"))
		{
			if (text == "large")
			{
				return "large";
			}
			return "";
		}
		return "small";
	}

	private string GetHealthIcon()
	{
		if (!(Style.ToLower() == "villain"))
		{
			return "❤\ufe0f";
		}
		return "\ud83d\udc80";
	}

	private double GetHealthPercent()
	{
		if (MaxHealth == 0)
		{
			return 0.0;
		}
		return Math.Min(100.0, Math.Max(0.0, (double)CurrentHealth / (double)MaxHealth * 100.0));
	}
}
