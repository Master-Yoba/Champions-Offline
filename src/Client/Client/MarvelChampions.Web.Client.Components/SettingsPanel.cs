using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components;

public class SettingsPanel : ComponentBase
{
	private bool IsOpen;

	private bool soundEnabled = true;

	private int soundVolume = 50;

	private bool animationsEnabled = true;

	private bool handOverlaysEnabled = true;

	private bool autoResolveEncounters;

	private bool askBeforeGameEnd = true;

	[Parameter]
	public string? GameId { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	[Inject]
	private AnimationService AnimationService { get; set; }

	[Inject]
	private SoundService SoundService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "settings-panel " + (IsOpen ? "open" : ""));
		__builder.OpenElement(2, "button");
		__builder.AddAttribute(3, "class", "settings-toggle");
		__builder.AddAttribute(4, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)TogglePanel));
		__builder.AddAttribute(5, "title", "Settings");
		__builder.AddAttribute(6, "aria-label", "Settings");
		__builder.OpenComponent<Icon>(7);
		__builder.AddComponentParameter(8, "Name", "wrench");
		__builder.AddComponentParameter(9, "Size", RuntimeHelpers.TypeCheck(16));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(10, "\n    \n    ");
		__builder.OpenElement(11, "div");
		__builder.AddAttribute(12, "class", "settings-content");
		__builder.AddMarkupContent(13, "<h3 class=\"settings-header\">⚙\ufe0f Game Settings</h3>\n        \n        ");
		__builder.OpenElement(14, "div");
		__builder.AddAttribute(15, "class", "settings-section");
		__builder.AddMarkupContent(16, "<h4>\ud83d\udd0a Sound Effects</h4>\n            ");
		__builder.OpenElement(17, "div");
		__builder.AddAttribute(18, "class", "setting-item");
		__builder.OpenElement(19, "label");
		__builder.AddAttribute(20, "class", "toggle-switch");
		__builder.OpenElement(21, "input");
		__builder.AddAttribute(22, "type", "checkbox");
		__builder.AddAttribute(23, "onchange", EventCallback.Factory.Create<ChangeEventArgs>((object)this, (Func<Task>)OnSoundToggleChanged));
		__builder.AddAttribute(24, "checked", BindConverter.FormatValue(soundEnabled));
		__builder.AddAttribute(25, "oninput", EventCallback.Factory.CreateBinder(this, (bool __value) =>
		{
			soundEnabled = __value;
		}, soundEnabled));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(26, "\n                    <span class=\"slider\"></span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(27, "\n                ");
		__builder.OpenElement(28, "span");
		__builder.AddAttribute(29, "class", "setting-label");
		__builder.AddContent(30, "Sound Effects ");
		__builder.AddContent(31, soundEnabled ? "On" : "Off");
		__builder.CloseElement();
		__builder.CloseElement();
		if (soundEnabled)
		{
			__builder.OpenElement(32, "div");
			__builder.AddAttribute(33, "class", "setting-item volume-control");
			__builder.AddMarkupContent(34, "<label class=\"volume-label\">Volume</label>\n                    ");
			__builder.OpenElement(35, "input");
			__builder.AddAttribute(36, "type", "range");
			__builder.AddAttribute(37, "class", "volume-slider");
			__builder.AddAttribute(38, "min", "0");
			__builder.AddAttribute(39, "max", "100");
			__builder.AddAttribute(40, "onchange", EventCallback.Factory.Create<ChangeEventArgs>((object)this, (Func<Task>)OnVolumeChanged));
			__builder.AddAttribute(41, "value", BindConverter.FormatValue(soundVolume));
			__builder.AddAttribute(42, "oninput", EventCallback.Factory.CreateBinder(this, (int __value) =>
			{
				soundVolume = __value;
			}, soundVolume));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(43, "\n                    ");
			__builder.OpenElement(44, "span");
			__builder.AddAttribute(45, "class", "volume-display");
			__builder.AddContent(46, soundVolume);
			__builder.AddContent(47, "%");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(48, "div");
			__builder.AddAttribute(49, "class", "setting-item");
			__builder.OpenElement(50, "button");
			__builder.AddAttribute(51, "class", "test-sound-btn");
			__builder.AddAttribute(52, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)TestSound));
			__builder.AddMarkupContent(53, "\ud83d\udd0a Test Sound");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(54, "\n        \n        ");
		__builder.OpenElement(55, "div");
		__builder.AddAttribute(56, "class", "settings-section");
		__builder.AddMarkupContent(57, "<h4>✨ Animations</h4>\n            ");
		__builder.OpenElement(58, "div");
		__builder.AddAttribute(59, "class", "setting-item");
		__builder.OpenElement(60, "label");
		__builder.AddAttribute(61, "class", "toggle-switch");
		__builder.OpenElement(62, "input");
		__builder.AddAttribute(63, "type", "checkbox");
		__builder.AddAttribute(64, "onchange", EventCallback.Factory.Create<ChangeEventArgs>((object)this, (Func<Task>)OnAnimationToggleChanged));
		__builder.AddAttribute(65, "checked", BindConverter.FormatValue(animationsEnabled));
		__builder.AddAttribute(66, "oninput", EventCallback.Factory.CreateBinder(this, (bool __value) =>
		{
			animationsEnabled = __value;
		}, animationsEnabled));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(67, "\n                    <span class=\"slider\"></span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(68, "\n                ");
		__builder.OpenElement(69, "span");
		__builder.AddAttribute(70, "class", "setting-label");
		__builder.AddContent(71, "Animations ");
		__builder.AddContent(72, animationsEnabled ? "On" : "Off");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(73, "\n\n        ");
		__builder.OpenElement(74, "div");
		__builder.AddAttribute(75, "class", "settings-section");
		__builder.AddMarkupContent(76, "<h4>\ud83c\udfae Game Options</h4>\n            ");
		__builder.OpenElement(77, "div");
		__builder.AddAttribute(78, "class", "setting-item");
		__builder.OpenElement(79, "label");
		__builder.AddAttribute(80, "class", "toggle-switch");
		__builder.OpenElement(81, "input");
		__builder.AddAttribute(82, "type", "checkbox");
		__builder.AddAttribute(83, "onchange", EventCallback.Factory.Create<ChangeEventArgs>((object)this, (Func<Task>)OnHandOverlaysChanged));
		__builder.AddAttribute(84, "checked", BindConverter.FormatValue(handOverlaysEnabled));
		__builder.AddAttribute(85, "oninput", EventCallback.Factory.CreateBinder(this, (bool __value) =>
		{
			handOverlaysEnabled = __value;
		}, handOverlaysEnabled));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(86, "\n                    <span class=\"slider\"></span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(87, "\n                ");
		__builder.OpenElement(88, "span");
		__builder.AddAttribute(89, "class", "setting-label");
		__builder.AddContent(90, "Hand Cost/Resource Overlays ");
		__builder.AddContent(91, handOverlaysEnabled ? "On" : "Off");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(92, "\n            ");
		__builder.OpenElement(93, "div");
		__builder.AddAttribute(94, "class", "setting-item");
		__builder.OpenElement(95, "label");
		__builder.AddAttribute(96, "class", "toggle-switch");
		__builder.OpenElement(97, "input");
		__builder.AddAttribute(98, "type", "checkbox");
		__builder.AddAttribute(99, "onchange", EventCallback.Factory.Create<ChangeEventArgs>((object)this, (Func<Task>)OnAutoResolveEncountersChanged));
		__builder.AddAttribute(100, "checked", BindConverter.FormatValue(autoResolveEncounters));
		__builder.AddAttribute(101, "oninput", EventCallback.Factory.CreateBinder(this, (bool __value) =>
		{
			autoResolveEncounters = __value;
		}, autoResolveEncounters));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(102, "\n                    <span class=\"slider\"></span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(103, "\n                ");
		__builder.OpenElement(104, "span");
		__builder.AddAttribute(105, "class", "setting-label");
		__builder.AddAttribute(106, "title", "Off: each encounter card is shown before its effect resolves (including surges). On: cards resolve immediately like before.");
		__builder.AddMarkupContent(107, "\n                    Auto-Resolve Encounter Cards ");
		__builder.AddContent(108, autoResolveEncounters ? "On" : "Off");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(109, "\n            ");
		__builder.OpenElement(110, "div");
		__builder.AddAttribute(111, "class", "setting-item");
		__builder.OpenElement(112, "label");
		__builder.AddAttribute(113, "class", "toggle-switch");
		__builder.OpenElement(114, "input");
		__builder.AddAttribute(115, "type", "checkbox");
		__builder.AddAttribute(116, "onchange", EventCallback.Factory.Create<ChangeEventArgs>((object)this, (Func<Task>)OnAskBeforeGameEndChanged));
		__builder.AddAttribute(117, "checked", BindConverter.FormatValue(askBeforeGameEnd));
		__builder.AddAttribute(118, "oninput", EventCallback.Factory.CreateBinder(this, (bool __value) =>
		{
			askBeforeGameEnd = __value;
		}, askBeforeGameEnd));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(119, "\n                    <span class=\"slider\"></span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(120, "\n                ");
		__builder.AddMarkupContent(121, "<span class=\"setting-label\" title=\"When a move of yours ends the game and undo can still take it back, ask first.\">\n                    Ask before a move ends the game\n                </span>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(122, "\n        \n        ");
		__builder.OpenElement(123, "div");
		__builder.AddAttribute(124, "class", "settings-footer");
		__builder.OpenElement(125, "button");
		__builder.AddAttribute(126, "class", "reset-btn");
		__builder.AddAttribute(127, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ResetToDefaults));
		__builder.AddMarkupContent(128, "\ud83d\udd04 Reset to Defaults");
		__builder.CloseElement();
		__builder.AddMarkupContent(129, "\n            ");
		__builder.OpenElement(130, "button");
		__builder.AddAttribute(131, "class", "close-btn");
		__builder.AddAttribute(132, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ClosePanel));
		__builder.AddMarkupContent(133, "✕ Close");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(134, "\n\n");
		__builder.AddMarkupContent(135, "<style>\n    .settings-panel {\n        position: fixed;\n        /* Sit below the AuthMenu (which is at top: 0.85rem right: 0.85rem\n         * with z-index: 200). Stacking them with right-aligned 36px chips\n         * lets them coexist without overlapping. */\n        top: calc(0.85rem + 36px + 8px);\n        right: 0.85rem;\n        z-index: 199; /* below AuthMenu so its dropdown can still cover us */\n    }\n\n    .settings-toggle {\n        position: absolute;\n        top: 0;\n        right: 0;\n        width: 36px;\n        height: 36px;\n        background: rgba(20, 20, 20, 0.85);\n        backdrop-filter: blur(12px) saturate(180%);\n        -webkit-backdrop-filter: blur(12px) saturate(180%);\n        border: 1px solid rgba(255, 255, 255, 0.12);\n        border-radius: 50%;\n        color: var(--text-secondary);\n        cursor: pointer;\n        transition: background var(--dur-fast) var(--ease-out),\n                    color var(--dur-fast) var(--ease-out),\n                    border-color var(--dur-fast) var(--ease-out);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n    }\n\n    .settings-toggle:hover {\n        background: rgba(40, 40, 40, 0.95);\n        border-color: rgba(255, 255, 255, 0.22);\n        color: var(--text-primary);\n    }\n    \n    .settings-content {\n        position: absolute;\n        top: 60px;\n        right: 0;\n        width: 320px;\n        max-height: 600px;\n        background: linear-gradient(135deg, rgba(26, 26, 46, 0.98), rgba(22, 33, 62, 0.98));\n        border: 2px solid var(--marvel-gold);\n        border-radius: 12px;\n        padding: 20px;\n        display: none;\n        overflow-y: auto;\n        box-shadow: 0 10px 40px rgba(0, 0, 0, 0.8);\n    }\n    \n    .settings-panel.open .settings-content {\n        display: block;\n        animation: slideInSettings 0.3s ease-out;\n    }\n    \n    .settings-panel.open .settings-toggle {\n        transform: rotate(45deg);\n    }\n    \n    @keyframes slideInSettings {\n        from {\n            opacity: 0;\n            transform: translateX(20px);\n        }\n        to {\n            opacity: 1;\n            transform: translateX(0);\n        }\n    }\n    \n    .settings-header {\n        color: var(--marvel-gold);\n        margin: 0 0 20px 0;\n        text-align: center;\n        font-size: 1.5rem;\n        border-bottom: 2px solid rgba(255, 215, 0, 0.3);\n        padding-bottom: 10px;\n    }\n    \n    .settings-section {\n        margin-bottom: 25px;\n        padding: 15px;\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 8px;\n    }\n    \n    .settings-section h4 {\n        color: var(--marvel-gold);\n        margin: 0 0 15px 0;\n        font-size: 1.1rem;\n    }\n    \n    .setting-item {\n        display: flex;\n        align-items: center;\n        margin-bottom: 12px;\n        gap: 12px;\n    }\n    \n    .setting-label {\n        color: #ddd;\n        flex: 1;\n        font-size: 0.95rem;\n    }\n    \n    /* Toggle Switch Styles */\n    .toggle-switch {\n        position: relative;\n        display: inline-block;\n        width: 50px;\n        height: 24px;\n    }\n    \n    .toggle-switch input {\n        opacity: 0;\n        width: 0;\n        height: 0;\n    }\n    \n    .slider {\n        position: absolute;\n        cursor: pointer;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background-color: rgba(255, 255, 255, 0.2);\n        border: 1px solid rgba(255, 215, 0, 0.3);\n        transition: 0.3s;\n        border-radius: 24px;\n    }\n    \n    .slider:before {\n        position: absolute;\n        content: \"\";\n        height: 18px;\n        width: 18px;\n        left: 3px;\n        bottom: 2px;\n        background: linear-gradient(135deg, #fff, #ddd);\n        transition: 0.3s;\n        border-radius: 50%;\n    }\n    \n    input:checked + .slider {\n        background: linear-gradient(135deg, var(--marvel-red), var(--marvel-blue));\n        border-color: var(--marvel-gold);\n    }\n    \n    input:checked + .slider:before {\n        transform: translateX(26px);\n        background: var(--marvel-gold);\n    }\n    \n    /* Volume Control */\n    .volume-control {\n        flex-direction: column;\n        align-items: stretch;\n    }\n    \n    .volume-label {\n        color: #ddd;\n        font-size: 0.9rem;\n        margin-bottom: 5px;\n    }\n    \n    .volume-slider {\n        width: 100%;\n        height: 6px;\n        border-radius: 3px;\n        background: rgba(255, 255, 255, 0.2);\n        outline: none;\n        -webkit-appearance: none;\n    }\n    \n    .volume-slider::-webkit-slider-thumb {\n        -webkit-appearance: none;\n        appearance: none;\n        width: 16px;\n        height: 16px;\n        border-radius: 50%;\n        background: var(--marvel-gold);\n        cursor: pointer;\n        transition: transform 0.2s;\n    }\n    \n    .volume-slider::-webkit-slider-thumb:hover {\n        transform: scale(1.2);\n    }\n    \n    .volume-slider::-moz-range-thumb {\n        width: 16px;\n        height: 16px;\n        border-radius: 50%;\n        background: var(--marvel-gold);\n        cursor: pointer;\n    }\n    \n    .volume-display {\n        color: var(--marvel-gold);\n        font-weight: bold;\n        min-width: 40px;\n        text-align: right;\n    }\n    \n    /* Test Sound Button */\n    .test-sound-btn {\n        background: linear-gradient(135deg, var(--marvel-blue), var(--marvel-red));\n        color: white;\n        border: 1px solid var(--marvel-gold);\n        padding: 6px 12px;\n        border-radius: 4px;\n        cursor: pointer;\n        font-size: 0.85rem;\n        transition: all 0.3s;\n    }\n    \n    .test-sound-btn:hover {\n        transform: scale(1.05);\n        box-shadow: 0 3px 10px rgba(255, 215, 0, 0.3);\n    }\n    \n    /* Footer Buttons */\n    .settings-footer {\n        display: flex;\n        justify-content: space-between;\n        margin-top: 20px;\n        padding-top: 15px;\n        border-top: 1px solid rgba(255, 215, 0, 0.2);\n    }\n    \n    .reset-btn, .close-btn {\n        padding: 8px 16px;\n        border-radius: 6px;\n        cursor: pointer;\n        font-size: 0.9rem;\n        transition: all 0.3s;\n        border: 1px solid rgba(255, 215, 0, 0.3);\n    }\n    \n    .reset-btn {\n        background: rgba(255, 215, 0, 0.1);\n        color: var(--marvel-gold);\n    }\n    \n    .reset-btn:hover {\n        background: rgba(255, 215, 0, 0.2);\n        border-color: var(--marvel-gold);\n    }\n    \n    .close-btn {\n        background: rgba(237, 29, 36, 0.2);\n        color: #ff6b6b;\n    }\n    \n    .close-btn:hover {\n        background: rgba(237, 29, 36, 0.3);\n        border-color: var(--marvel-red);\n    }\n    \n    /* Scrollbar Styling */\n    .settings-content::-webkit-scrollbar {\n        width: 8px;\n    }\n    \n    .settings-content::-webkit-scrollbar-track {\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 4px;\n    }\n    \n    .settings-content::-webkit-scrollbar-thumb {\n        background: rgba(255, 215, 0, 0.5);\n        border-radius: 4px;\n    }\n    \n    .settings-content::-webkit-scrollbar-thumb:hover {\n        background: var(--marvel-gold);\n    }\n    \n    @media (max-width: 768px) {\n        .settings-content {\n            width: 280px;\n            max-height: 500px;\n        }\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		soundEnabled = await JSRuntimeExtensions.InvokeAsync<string>(JSRuntime, "localStorage.getItem", new object[1] { "soundEnabled" }) != "false";
		string text = await JSRuntimeExtensions.InvokeAsync<string>(JSRuntime, "localStorage.getItem", new object[1] { "soundVolume" });
		if (!string.IsNullOrEmpty(text) && float.TryParse(text, out var result))
		{
			soundVolume = (int)(result * 100f);
		}
		animationsEnabled = await JSRuntimeExtensions.InvokeAsync<string>(JSRuntime, "localStorage.getItem", new object[1] { "animationsEnabled" }) != "false";
		handOverlaysEnabled = await JSRuntimeExtensions.InvokeAsync<string>(JSRuntime, "localStorage.getItem", new object[1] { "handOverlaysEnabled" }) != "false";
		await ApplyHandOverlaysClass();
		autoResolveEncounters = await JSRuntimeExtensions.InvokeAsync<string>(JSRuntime, "localStorage.getItem", new object[1] { "autoResolveEncounterCards" }) == "true";
		await PushAutoResolveToServer();
		askBeforeGameEnd = await JSRuntimeExtensions.InvokeAsync<string>(JSRuntime, "localStorage.getItem", new object[1] { "askBeforeGameEnd" }) != "false";
	}

	private void TogglePanel()
	{
		IsOpen = !IsOpen;
	}

	private void ClosePanel()
	{
		IsOpen = false;
	}

	private async Task OnSoundToggleChanged()
	{
		SoundService.SoundEnabled = soundEnabled;
		await JSRuntime.InvokeVoidAsync("localStorage.setItem", "soundEnabled", soundEnabled.ToString().ToLower());
		if (soundEnabled)
		{
			await TestSound();
		}
	}

	private async Task OnVolumeChanged()
	{
		SoundService.Volume = (float)soundVolume / 100f;
		await JSRuntime.InvokeVoidAsync("localStorage.setItem", "soundVolume", ((float)soundVolume / 100f).ToString());
	}

	private async Task TestSound()
	{
		await SoundService.PlayCardSound();
	}

	private async Task OnAnimationToggleChanged()
	{
		await AnimationService.SetEnabled(animationsEnabled);
		await JSRuntime.InvokeVoidAsync("localStorage.setItem", "animationsEnabled", animationsEnabled.ToString().ToLower());
	}

	private async Task OnHandOverlaysChanged()
	{
		await JSRuntime.InvokeVoidAsync("localStorage.setItem", "handOverlaysEnabled", handOverlaysEnabled.ToString().ToLower());
		await ApplyHandOverlaysClass();
	}

	private async Task OnAutoResolveEncountersChanged()
	{
		await JSRuntime.InvokeVoidAsync("localStorage.setItem", "autoResolveEncounterCards", autoResolveEncounters.ToString().ToLower());
		await PushAutoResolveToServer();
	}

	private async Task OnAskBeforeGameEndChanged()
	{
		await JSRuntime.InvokeVoidAsync("localStorage.setItem", "askBeforeGameEnd", askBeforeGameEnd.ToString().ToLower());
	}

	private async Task PushAutoResolveToServer()
	{
		if (!string.IsNullOrEmpty(GameId))
		{
			await GameApi.SetAutoResolveEncountersAsync(GameId, autoResolveEncounters);
		}
	}

	private async Task ApplyHandOverlaysClass()
	{
		if (handOverlaysEnabled)
		{
			await JSRuntime.InvokeVoidAsync("document.body.classList.remove", "hide-hand-overlays");
		}
		else
		{
			await JSRuntime.InvokeVoidAsync("document.body.classList.add", "hide-hand-overlays");
		}
	}

	private async Task ResetToDefaults()
	{
		soundEnabled = true;
		soundVolume = 50;
		animationsEnabled = true;
		handOverlaysEnabled = true;
		autoResolveEncounters = false;
		askBeforeGameEnd = true;
		await OnSoundToggleChanged();
		await OnVolumeChanged();
		await OnAnimationToggleChanged();
		await OnHandOverlaysChanged();
		await OnAutoResolveEncountersChanged();
		await OnAskBeforeGameEndChanged();
		StateHasChanged();
	}
}
