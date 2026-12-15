using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components;

public class LoadingSpinner : ComponentBase
{
	[Parameter]
	public bool IsVisible { get; set; } = true;

	[Parameter]
	public bool FullScreen { get; set; }

	[Parameter]
	public string? Message { get; set; }

	[Parameter]
	public List<string>? Messages { get; set; }

	[Parameter]
	public bool ShowProgress { get; set; }

	[Parameter]
	public int? Progress { get; set; }

	[Parameter]
	public bool ShowLogo { get; set; } = true;

	[Parameter]
	public string? Theme { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (IsVisible)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "loading-container " + (FullScreen ? "fullscreen" : "") + " " + (Theme ?? "default"));
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "class", "loading-content");
			if (ShowLogo)
			{
				__builder.AddMarkupContent(4, "<div class=\"marvel-logo\"><span class=\"marvel-text\">MARVEL</span>\n                    <span class=\"champions-text\">CHAMPIONS</span></div>");
			}
			__builder.AddMarkupContent(5, "<div class=\"loading-spinner-wrapper\"><div class=\"arc-reactor\"><div class=\"arc-core\"></div>\n                    <div class=\"arc-ring arc-ring-1\"></div>\n                    <div class=\"arc-ring arc-ring-2\"></div>\n                    <div class=\"arc-ring arc-ring-3\"></div>\n                    <div class=\"energy-pulse\"></div></div></div>");
			if (!string.IsNullOrEmpty(Message))
			{
				__builder.OpenElement(6, "div");
				__builder.AddAttribute(7, "class", "loading-message");
				__builder.AddContent(8, Message);
				__builder.CloseElement();
			}
			if (ShowProgress && Progress.HasValue)
			{
				__builder.OpenElement(9, "div");
				__builder.AddAttribute(10, "class", "loading-progress-bar");
				__builder.OpenElement(11, "div");
				__builder.AddAttribute(12, "class", "progress-fill");
				__builder.AddAttribute(13, "style", "width: " + Progress.Value + "%");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(14, "\n                ");
				__builder.OpenElement(15, "div");
				__builder.AddAttribute(16, "class", "loading-progress-text");
				__builder.AddContent(17, Progress.Value);
				__builder.AddContent(18, "%");
				__builder.CloseElement();
			}
			if (Messages != null && Messages.Any())
			{
				__builder.OpenElement(19, "div");
				__builder.AddAttribute(20, "class", "loading-status");
				foreach (string item in Messages.TakeLast(3))
				{
					__builder.OpenElement(21, "div");
					__builder.AddAttribute(22, "class", "status-message");
					__builder.AddContent(23, item);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(24, "<style>\n    .loading-container {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        padding: 40px;\n        background: linear-gradient(135deg, rgba(26, 26, 46, 0.95), rgba(22, 33, 62, 0.95));\n        border-radius: 12px;\n        min-height: 200px;\n    }\n    \n    .loading-container.fullscreen {\n        position: fixed;\n        top: 0;\n        left: 0;\n        width: 100%;\n        height: 100%;\n        z-index: 9999;\n        border-radius: 0;\n        background: linear-gradient(135deg, #1a1a2e, #16213e);\n    }\n    \n    .loading-content {\n        text-align: center;\n    }\n    \n    /* Marvel Logo */\n    .marvel-logo {\n        margin-bottom: 30px;\n        animation: logoGlow 2s ease-in-out infinite;\n    }\n    \n    .marvel-text {\n        display: block;\n        font-size: 3rem;\n        font-weight: 900;\n        color: var(--marvel-red);\n        letter-spacing: -2px;\n        text-shadow: 3px 3px 6px rgba(0, 0, 0, 0.7);\n        margin-bottom: -10px;\n    }\n    \n    .champions-text {\n        display: block;\n        font-size: 1.5rem;\n        font-weight: 700;\n        color: var(--marvel-gold);\n        letter-spacing: 3px;\n        text-shadow: 2px 2px 4px rgba(0, 0, 0, 0.7);\n    }\n    \n    @keyframes logoGlow {\n        0%, 100% { filter: brightness(1); }\n        50% { filter: brightness(1.2); }\n    }\n    \n    /* Arc Reactor Spinner */\n    .loading-spinner-wrapper {\n        position: relative;\n        width: 120px;\n        height: 120px;\n        margin: 0 auto 30px;\n    }\n    \n    .arc-reactor {\n        position: relative;\n        width: 100%;\n        height: 100%;\n    }\n    \n    .arc-core {\n        position: absolute;\n        top: 50%;\n        left: 50%;\n        width: 30px;\n        height: 30px;\n        background: radial-gradient(circle, #4dabf7, #1a5ca8);\n        border-radius: 50%;\n        transform: translate(-50%, -50%);\n        box-shadow: 0 0 30px #4dabf7, inset 0 0 15px rgba(255, 255, 255, 0.5);\n        animation: corePulse 1.5s ease-in-out infinite;\n    }\n    \n    @keyframes corePulse {\n        0%, 100% { \n            box-shadow: 0 0 30px #4dabf7, inset 0 0 15px rgba(255, 255, 255, 0.5);\n            transform: translate(-50%, -50%) scale(1);\n        }\n        50% { \n            box-shadow: 0 0 50px #4dabf7, inset 0 0 25px rgba(255, 255, 255, 0.7);\n            transform: translate(-50%, -50%) scale(1.1);\n        }\n    }\n    \n    .arc-ring {\n        position: absolute;\n        border: 3px solid;\n        border-radius: 50%;\n        top: 50%;\n        left: 50%;\n        transform: translate(-50%, -50%);\n    }\n    \n    .arc-ring-1 {\n        width: 60px;\n        height: 60px;\n        border-color: transparent var(--marvel-gold) transparent var(--marvel-gold);\n        animation: rotate 2s linear infinite;\n    }\n    \n    .arc-ring-2 {\n        width: 80px;\n        height: 80px;\n        border-color: var(--marvel-red) transparent var(--marvel-red) transparent;\n        animation: rotate 3s linear infinite reverse;\n    }\n    \n    .arc-ring-3 {\n        width: 100px;\n        height: 100px;\n        border-color: transparent #4dabf7 transparent #4dabf7;\n        animation: rotate 4s linear infinite;\n    }\n    \n    @keyframes rotate {\n        from { transform: translate(-50%, -50%) rotate(0deg); }\n        to { transform: translate(-50%, -50%) rotate(360deg); }\n    }\n    \n    .energy-pulse {\n        position: absolute;\n        top: 50%;\n        left: 50%;\n        width: 150px;\n        height: 150px;\n        transform: translate(-50%, -50%);\n        border-radius: 50%;\n        background: radial-gradient(circle, transparent 40%, rgba(77, 171, 247, 0.2) 70%, transparent);\n        animation: energyPulse 2s ease-in-out infinite;\n    }\n    \n    @keyframes energyPulse {\n        0%, 100% { \n            transform: translate(-50%, -50%) scale(0.8);\n            opacity: 0;\n        }\n        50% { \n            transform: translate(-50%, -50%) scale(1.5);\n            opacity: 1;\n        }\n    }\n    \n    /* Messages and Progress */\n    .loading-message {\n        color: var(--marvel-gold);\n        font-size: 1.2rem;\n        font-weight: 600;\n        margin-bottom: 20px;\n        animation: fadeInOut 2s ease-in-out infinite;\n    }\n    \n    @keyframes fadeInOut {\n        0%, 100% { opacity: 0.7; }\n        50% { opacity: 1; }\n    }\n    \n    .loading-progress-bar {\n        width: 200px;\n        height: 6px;\n        background: rgba(255, 255, 255, 0.1);\n        border-radius: 3px;\n        margin: 0 auto 10px;\n        overflow: hidden;\n        border: 1px solid rgba(255, 215, 0, 0.3);\n    }\n    \n    .progress-fill {\n        height: 100%;\n        background: linear-gradient(90deg, var(--marvel-red), var(--marvel-gold));\n        transition: width 0.3s ease;\n        box-shadow: 0 0 10px rgba(255, 215, 0, 0.5);\n    }\n    \n    .loading-progress-text {\n        color: var(--marvel-gold);\n        font-size: 0.9rem;\n        font-weight: bold;\n        margin-bottom: 20px;\n    }\n    \n    .loading-status {\n        margin-top: 20px;\n    }\n    \n    .status-message {\n        color: rgba(255, 255, 255, 0.7);\n        font-size: 0.85rem;\n        margin: 5px 0;\n        animation: slideIn 0.5s ease-out;\n    }\n    \n    @keyframes slideIn {\n        from {\n            opacity: 0;\n            transform: translateY(10px);\n        }\n        to {\n            opacity: 1;\n            transform: translateY(0);\n        }\n    }\n    \n    /* Theme Variations */\n    .loading-container.villain {\n        background: linear-gradient(135deg, rgba(237, 29, 36, 0.1), rgba(26, 26, 46, 0.95));\n    }\n    \n    .loading-container.villain .arc-core {\n        background: radial-gradient(circle, var(--marvel-red), #8b0000);\n    }\n    \n    .loading-container.hero {\n        background: linear-gradient(135deg, rgba(26, 26, 46, 0.95), rgba(77, 171, 247, 0.2));\n    }\n    \n    .loading-container.victory {\n        background: linear-gradient(135deg, rgba(255, 215, 0, 0.1), rgba(26, 26, 46, 0.95));\n    }\n    \n    .loading-container.victory .arc-core {\n        background: radial-gradient(circle, var(--marvel-gold), #ffaa00);\n    }\n    \n    /* Responsive */\n    @media (max-width: 768px) {\n        .marvel-text {\n            font-size: 2rem;\n        }\n        \n        .champions-text {\n            font-size: 1rem;\n        }\n        \n        .loading-spinner-wrapper {\n            width: 80px;\n            height: 80px;\n        }\n        \n        .arc-ring-1 { width: 40px; height: 40px; }\n        .arc-ring-2 { width: 55px; height: 55px; }\n        .arc-ring-3 { width: 70px; height: 70px; }\n        .arc-core { width: 20px; height: 20px; }\n    }\n</style>");
	}

	public void UpdateMessage(string message)
	{
		Message = message;
		StateHasChanged();
	}

	public void AddStatusMessage(string message)
	{
		if (Messages == null)
		{
			List<string> list = (Messages = new List<string>());
		}
		Messages.Add(message);
		StateHasChanged();
	}

	public void UpdateProgress(int progress)
	{
		Progress = progress;
		StateHasChanged();
	}
}
