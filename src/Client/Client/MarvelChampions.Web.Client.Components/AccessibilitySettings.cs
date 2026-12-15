using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components;

public class AccessibilitySettings : ComponentBase
{
	private MarvelChampions.Web.Client.Services.AccessibilitySettings settings = new MarvelChampions.Web.Client.Services.AccessibilitySettings();

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	[Inject]
	private AccessibilityService AccessibilityService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "accessibility-settings-panel");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "settings-header");
		__builder.AddMarkupContent(4, "<h2><i class=\"fas fa-universal-access\"></i>\n            Accessibility Settings\n        </h2>\n        ");
		__builder.OpenElement(5, "button");
		__builder.AddAttribute(6, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
		__builder.AddAttribute(7, "class", "close-btn");
		__builder.AddAttribute(8, "aria-label", "Close settings");
		__builder.AddMarkupContent(9, "<i class=\"fas fa-times\"></i>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(10, "\n\n    ");
		__builder.OpenElement(11, "div");
		__builder.AddAttribute(12, "class", "settings-content");
		__builder.OpenElement(13, "div");
		__builder.AddAttribute(14, "class", "quick-actions");
		__builder.OpenElement(15, "button");
		__builder.AddAttribute(16, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ApplySystemPreferences));
		__builder.AddAttribute(17, "class", "btn btn-secondary");
		__builder.AddMarkupContent(18, "<i class=\"fas fa-sync\"></i>\n                Use System Settings\n            ");
		__builder.CloseElement();
		__builder.AddMarkupContent(19, "\n            ");
		__builder.OpenElement(20, "button");
		__builder.AddAttribute(21, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ResetToDefaults));
		__builder.AddAttribute(22, "class", "btn btn-secondary");
		__builder.AddMarkupContent(23, "<i class=\"fas fa-undo\"></i>\n                Reset to Defaults\n            ");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(24, "\n\n        \n        ");
		__builder.OpenElement(25, "div");
		__builder.AddAttribute(26, "class", "settings-section");
		__builder.AddMarkupContent(27, "<h3>Visual</h3>\n            \n            ");
		__builder.OpenElement(28, "div");
		__builder.AddAttribute(29, "class", "setting-item");
		__builder.OpenElement(30, "label");
		__builder.OpenElement(31, "input");
		__builder.AddAttribute(32, "type", "checkbox");
		__builder.AddAttribute(33, "checked", BindConverter.FormatValue(settings.HighContrastMode));
		__builder.AddAttribute(34, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((bool __value) =>
		{
			settings.HighContrastMode = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)SaveSettings);
		}, settings.HighContrastMode), settings.HighContrastMode));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(35, "\n                    ");
		__builder.AddMarkupContent(36, "<span>High Contrast Mode</span>");
		__builder.CloseElement();
		if (settings.HighContrastMode)
		{
			__builder.OpenElement(37, "div");
			__builder.AddAttribute(38, "class", "sub-setting");
			__builder.AddMarkupContent(39, "<label>Contrast Level:</label>\n                        ");
			__builder.OpenElement(40, "select");
			__builder.AddAttribute(41, "value", BindConverter.FormatValue(settings.ContrastLevel));
			__builder.AddAttribute(42, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((ContrastLevel __value) =>
			{
				settings.ContrastLevel = __value;
				return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)SaveSettings);
			}, settings.ContrastLevel), settings.ContrastLevel));
			__builder.SetUpdatesAttributeName("value");
			ContrastLevel[] values = Enum.GetValues<ContrastLevel>();
			foreach (ContrastLevel contrastLevel in values)
			{
				__builder.OpenElement(43, "option");
				__builder.AddAttribute(44, "value", contrastLevel);
				__builder.AddContent(45, contrastLevel);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(46, "\n\n            ");
		__builder.OpenElement(47, "div");
		__builder.AddAttribute(48, "class", "setting-item");
		__builder.AddMarkupContent(49, "<label>Font Size:</label>\n                ");
		__builder.OpenElement(50, "div");
		__builder.AddAttribute(51, "class", "font-size-controls");
		__builder.OpenElement(52, "button");
		__builder.AddAttribute(53, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)DecreaseFontSize));
		__builder.AddAttribute(54, "disabled", settings.FontSize == FontSize.Small);
		__builder.AddAttribute(55, "aria-label", "Decrease font size");
		__builder.AddMarkupContent(56, "<i class=\"fas fa-minus\"></i>");
		__builder.CloseElement();
		__builder.AddMarkupContent(57, "\n                    ");
		__builder.OpenElement(58, "span");
		__builder.AddAttribute(59, "class", "font-size-display");
		__builder.AddContent(60, settings.FontSize);
		__builder.CloseElement();
		__builder.AddMarkupContent(61, "\n                    ");
		__builder.OpenElement(62, "button");
		__builder.AddAttribute(63, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)IncreaseFontSize));
		__builder.AddAttribute(64, "disabled", settings.FontSize == FontSize.ExtraLarge);
		__builder.AddAttribute(65, "aria-label", "Increase font size");
		__builder.AddMarkupContent(66, "<i class=\"fas fa-plus\"></i>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(67, "\n\n            ");
		__builder.OpenElement(68, "div");
		__builder.AddAttribute(69, "class", "setting-item");
		__builder.AddMarkupContent(70, "<label>Color Blind Mode:</label>\n                ");
		__builder.OpenElement(71, "select");
		__builder.AddAttribute(72, "value", BindConverter.FormatValue(settings.ColorBlindMode));
		__builder.AddAttribute(73, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((ColorBlindMode __value) =>
		{
			settings.ColorBlindMode = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)SaveSettings);
		}, settings.ColorBlindMode), settings.ColorBlindMode));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(74, "option");
		__builder.AddAttribute(75, "value", ColorBlindMode.None);
		__builder.AddContent(76, "None");
		__builder.CloseElement();
		__builder.AddMarkupContent(77, "\n                    ");
		__builder.OpenElement(78, "option");
		__builder.AddAttribute(79, "value", ColorBlindMode.Protanopia);
		__builder.AddContent(80, "Protanopia (Red-blind)");
		__builder.CloseElement();
		__builder.AddMarkupContent(81, "\n                    ");
		__builder.OpenElement(82, "option");
		__builder.AddAttribute(83, "value", ColorBlindMode.Deuteranopia);
		__builder.AddContent(84, "Deuteranopia (Green-blind)");
		__builder.CloseElement();
		__builder.AddMarkupContent(85, "\n                    ");
		__builder.OpenElement(86, "option");
		__builder.AddAttribute(87, "value", ColorBlindMode.Tritanopia);
		__builder.AddContent(88, "Tritanopia (Blue-blind)");
		__builder.CloseElement();
		__builder.AddMarkupContent(89, "\n                    ");
		__builder.OpenElement(90, "option");
		__builder.AddAttribute(91, "value", ColorBlindMode.Achromatopsia);
		__builder.AddContent(92, "Achromatopsia (Complete)");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(93, "\n\n            ");
		__builder.OpenElement(94, "div");
		__builder.AddAttribute(95, "class", "setting-item");
		__builder.OpenElement(96, "label");
		__builder.OpenElement(97, "input");
		__builder.AddAttribute(98, "type", "checkbox");
		__builder.AddAttribute(99, "checked", BindConverter.FormatValue(settings.EnhancedFocusIndicators));
		__builder.AddAttribute(100, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((bool __value) =>
		{
			settings.EnhancedFocusIndicators = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)SaveSettings);
		}, settings.EnhancedFocusIndicators), settings.EnhancedFocusIndicators));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(101, "\n                    ");
		__builder.AddMarkupContent(102, "<span>Enhanced Focus Indicators</span>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(103, "\n\n            ");
		__builder.OpenElement(104, "div");
		__builder.AddAttribute(105, "class", "setting-item");
		__builder.OpenElement(106, "label");
		__builder.OpenElement(107, "input");
		__builder.AddAttribute(108, "type", "checkbox");
		__builder.AddAttribute(109, "checked", BindConverter.FormatValue(settings.LargerClickTargets));
		__builder.AddAttribute(110, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((bool __value) =>
		{
			settings.LargerClickTargets = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)SaveSettings);
		}, settings.LargerClickTargets), settings.LargerClickTargets));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(111, "\n                    ");
		__builder.AddMarkupContent(112, "<span>Larger Click Targets</span>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(113, "\n\n        \n        ");
		__builder.OpenElement(114, "div");
		__builder.AddAttribute(115, "class", "settings-section");
		__builder.AddMarkupContent(116, "<h3>Motion</h3>\n            \n            ");
		__builder.OpenElement(117, "div");
		__builder.AddAttribute(118, "class", "setting-item");
		__builder.OpenElement(119, "label");
		__builder.OpenElement(120, "input");
		__builder.AddAttribute(121, "type", "checkbox");
		__builder.AddAttribute(122, "checked", BindConverter.FormatValue(settings.ReduceMotion));
		__builder.AddAttribute(123, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((bool __value) =>
		{
			settings.ReduceMotion = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)SaveSettings);
		}, settings.ReduceMotion), settings.ReduceMotion));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(124, "\n                    ");
		__builder.AddMarkupContent(125, "<span>Reduce Motion</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(126, "\n                ");
		__builder.AddMarkupContent(127, "<small>Minimizes animations and transitions</small>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(128, "\n\n        \n        ");
		__builder.OpenElement(129, "div");
		__builder.AddAttribute(130, "class", "settings-section");
		__builder.AddMarkupContent(131, "<h3>Audio</h3>\n            \n            ");
		__builder.OpenElement(132, "div");
		__builder.AddAttribute(133, "class", "setting-item");
		__builder.OpenElement(134, "label");
		__builder.OpenElement(135, "input");
		__builder.AddAttribute(136, "type", "checkbox");
		__builder.AddAttribute(137, "checked", BindConverter.FormatValue(settings.ScreenReaderEnabled));
		__builder.AddAttribute(138, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((bool __value) =>
		{
			settings.ScreenReaderEnabled = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)SaveSettings);
		}, settings.ScreenReaderEnabled), settings.ScreenReaderEnabled));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(139, "\n                    ");
		__builder.AddMarkupContent(140, "<span>Screen Reader Support</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(141, "\n                ");
		__builder.AddMarkupContent(142, "<small>Announces game actions and card details</small>");
		__builder.CloseElement();
		__builder.AddMarkupContent(143, "\n\n            ");
		__builder.OpenElement(144, "div");
		__builder.AddAttribute(145, "class", "setting-item");
		__builder.OpenElement(146, "label");
		__builder.OpenElement(147, "input");
		__builder.AddAttribute(148, "type", "checkbox");
		__builder.AddAttribute(149, "checked", BindConverter.FormatValue(settings.SoundCuesEnabled));
		__builder.AddAttribute(150, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((bool __value) =>
		{
			settings.SoundCuesEnabled = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)SaveSettings);
		}, settings.SoundCuesEnabled), settings.SoundCuesEnabled));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(151, "\n                    ");
		__builder.AddMarkupContent(152, "<span>Sound Cues</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(153, "\n                ");
		__builder.AddMarkupContent(154, "<small>Audio feedback for actions</small>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(155, "\n\n        \n        ");
		__builder.OpenElement(156, "div");
		__builder.AddAttribute(157, "class", "settings-section");
		__builder.AddMarkupContent(158, "<h3>Interaction</h3>\n            \n            ");
		__builder.OpenElement(159, "div");
		__builder.AddAttribute(160, "class", "setting-item");
		__builder.OpenElement(161, "label");
		__builder.OpenElement(162, "input");
		__builder.AddAttribute(163, "type", "checkbox");
		__builder.AddAttribute(164, "checked", BindConverter.FormatValue(settings.KeyboardNavigationEnabled));
		__builder.AddAttribute(165, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((bool __value) =>
		{
			settings.KeyboardNavigationEnabled = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)SaveSettings);
		}, settings.KeyboardNavigationEnabled), settings.KeyboardNavigationEnabled));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(166, "\n                    ");
		__builder.AddMarkupContent(167, "<span>Keyboard Navigation</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(168, "\n                ");
		__builder.AddMarkupContent(169, "<small>Navigate using Tab and arrow keys</small>");
		__builder.CloseElement();
		__builder.AddMarkupContent(170, "\n\n            ");
		__builder.OpenElement(171, "div");
		__builder.AddAttribute(172, "class", "setting-item");
		__builder.OpenElement(173, "label");
		__builder.OpenElement(174, "input");
		__builder.AddAttribute(175, "type", "checkbox");
		__builder.AddAttribute(176, "checked", BindConverter.FormatValue(settings.SimplifiedUI));
		__builder.AddAttribute(177, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((bool __value) =>
		{
			settings.SimplifiedUI = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)SaveSettings);
		}, settings.SimplifiedUI), settings.SimplifiedUI));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(178, "\n                    ");
		__builder.AddMarkupContent(179, "<span>Simplified UI</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(180, "\n                ");
		__builder.AddMarkupContent(181, "<small>Reduces visual complexity</small>");
		__builder.CloseElement();
		__builder.AddMarkupContent(182, "\n\n            ");
		__builder.OpenElement(183, "div");
		__builder.AddAttribute(184, "class", "setting-item");
		__builder.OpenElement(185, "label");
		__builder.OpenElement(186, "input");
		__builder.AddAttribute(187, "type", "checkbox");
		__builder.AddAttribute(188, "checked", BindConverter.FormatValue(settings.VisualCuesEnabled));
		__builder.AddAttribute(189, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((bool __value) =>
		{
			settings.VisualCuesEnabled = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)SaveSettings);
		}, settings.VisualCuesEnabled), settings.VisualCuesEnabled));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(190, "\n                    ");
		__builder.AddMarkupContent(191, "<span>Visual Cues</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(192, "\n                ");
		__builder.AddMarkupContent(193, "<small>Highlights important elements</small>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(194, "\n\n        \n        ");
		__builder.AddMarkupContent(195, "<div class=\"settings-section\"><h3>Keyboard Shortcuts</h3>\n            <div class=\"shortcuts-list\"><div class=\"shortcut\"><kbd>Alt</kbd> + <kbd>Shift</kbd> + <kbd>C</kbd>\n                    <span>Toggle high contrast</span></div>\n                <div class=\"shortcut\"><kbd>Alt</kbd> + <kbd>Shift</kbd> + <kbd>+</kbd>\n                    <span>Increase font size</span></div>\n                <div class=\"shortcut\"><kbd>Alt</kbd> + <kbd>Shift</kbd> + <kbd>-</kbd>\n                    <span>Decrease font size</span></div>\n                <div class=\"shortcut\"><kbd>Alt</kbd> + <kbd>Shift</kbd> + <kbd>S</kbd>\n                    <span>Toggle screen reader</span></div>\n                <div class=\"shortcut\"><kbd>Tab</kbd>\n                    <span>Navigate forward</span></div>\n                <div class=\"shortcut\"><kbd>Shift</kbd> + <kbd>Tab</kbd>\n                    <span>Navigate backward</span></div>\n                <div class=\"shortcut\"><kbd>Enter</kbd> or <kbd>Space</kbd>\n                    <span>Activate element</span></div>\n                <div class=\"shortcut\"><kbd>Esc</kbd>\n                    <span>Close dialog</span></div></div></div>");
		__builder.CloseElement();
		__builder.AddMarkupContent(196, "\n\n    ");
		__builder.OpenElement(197, "div");
		__builder.AddAttribute(198, "class", "settings-footer");
		__builder.OpenElement(199, "button");
		__builder.AddAttribute(200, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)TestSettings));
		__builder.AddAttribute(201, "class", "btn btn-secondary");
		__builder.AddMarkupContent(202, "<i class=\"fas fa-vial\"></i>\n            Test Settings\n        ");
		__builder.CloseElement();
		__builder.AddMarkupContent(203, "\n        ");
		__builder.OpenElement(204, "button");
		__builder.AddAttribute(205, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
		__builder.AddAttribute(206, "class", "btn btn-primary");
		__builder.AddMarkupContent(207, "<i class=\"fas fa-check\"></i>\n            Done\n        ");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(208, "\n\n\n");
		__builder.AddMarkupContent(209, "<style>\n    .accessibility-settings-panel {\n        background: white;\n        border-radius: 8px;\n        box-shadow: 0 4px 6px rgba(0, 0, 0, 0.1);\n        max-width: 600px;\n        margin: 0 auto;\n        display: flex;\n        flex-direction: column;\n        max-height: 80vh;\n    }\n    \n    .settings-header {\n        padding: 1rem;\n        border-bottom: 1px solid #e0e0e0;\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n    }\n    \n    .settings-header h2 {\n        margin: 0;\n        display: flex;\n        align-items: center;\n        gap: 0.5rem;\n    }\n    \n    .close-btn {\n        background: none;\n        border: none;\n        font-size: 1.5rem;\n        cursor: pointer;\n        color: #666;\n        padding: 0.25rem;\n    }\n    \n    .close-btn:hover {\n        color: #333;\n    }\n    \n    .settings-content {\n        flex: 1;\n        overflow-y: auto;\n        padding: 1rem;\n    }\n    \n    .quick-actions {\n        display: flex;\n        gap: 1rem;\n        margin-bottom: 1.5rem;\n    }\n    \n    .quick-actions button {\n        flex: 1;\n    }\n    \n    .settings-section {\n        margin-bottom: 2rem;\n    }\n    \n    .settings-section h3 {\n        margin-bottom: 1rem;\n        color: #333;\n        font-size: 1.1rem;\n        font-weight: 600;\n    }\n    \n    .setting-item {\n        margin-bottom: 1rem;\n        padding: 0.5rem;\n    }\n    \n    .setting-item label {\n        display: flex;\n        align-items: center;\n        gap: 0.5rem;\n        cursor: pointer;\n    }\n    \n    .setting-item input[type=\"checkbox\"] {\n        width: 20px;\n        height: 20px;\n        cursor: pointer;\n    }\n    \n    .setting-item small {\n        display: block;\n        margin-top: 0.25rem;\n        color: #666;\n        margin-left: 1.75rem;\n    }\n    \n    .sub-setting {\n        margin-top: 0.5rem;\n        margin-left: 1.75rem;\n        display: flex;\n        align-items: center;\n        gap: 0.5rem;\n    }\n    \n    .font-size-controls {\n        display: flex;\n        align-items: center;\n        gap: 1rem;\n        margin-top: 0.5rem;\n    }\n    \n    .font-size-controls button {\n        width: 32px;\n        height: 32px;\n        border: 1px solid #ccc;\n        background: white;\n        border-radius: 4px;\n        cursor: pointer;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n    }\n    \n    .font-size-controls button:hover:not(:disabled) {\n        background: #f0f0f0;\n    }\n    \n    .font-size-controls button:disabled {\n        opacity: 0.5;\n        cursor: not-allowed;\n    }\n    \n    .font-size-display {\n        min-width: 100px;\n        text-align: center;\n        font-weight: 500;\n    }\n    \n    .shortcuts-list {\n        display: flex;\n        flex-direction: column;\n        gap: 0.5rem;\n    }\n    \n    .shortcut {\n        display: flex;\n        align-items: center;\n        gap: 0.5rem;\n        padding: 0.5rem;\n        background: #f8f8f8;\n        border-radius: 4px;\n    }\n    \n    .shortcut kbd {\n        background: white;\n        border: 1px solid #ccc;\n        border-radius: 3px;\n        padding: 0.2rem 0.4rem;\n        font-family: monospace;\n        font-size: 0.9rem;\n        box-shadow: 0 1px 0 rgba(0,0,0,0.1);\n    }\n    \n    .shortcut span {\n        margin-left: auto;\n        color: #666;\n    }\n    \n    .settings-footer {\n        padding: 1rem;\n        border-top: 1px solid #e0e0e0;\n        display: flex;\n        justify-content: space-between;\n        gap: 1rem;\n    }\n    \n    select {\n        padding: 0.25rem 0.5rem;\n        border: 1px solid #ccc;\n        border-radius: 4px;\n        background: white;\n        cursor: pointer;\n    }\n    \n    /* Dark mode support */\n    @media (prefers-color-scheme: dark) {\n        .accessibility-settings-panel {\n            background: #1e1e1e;\n            color: #e0e0e0;\n        }\n        \n        .settings-header,\n        .settings-footer {\n            border-color: #333;\n        }\n        \n        .close-btn {\n            color: #999;\n        }\n        \n        .close-btn:hover {\n            color: #e0e0e0;\n        }\n        \n        .settings-section h3 {\n            color: #e0e0e0;\n        }\n        \n        .setting-item small,\n        .shortcut span {\n            color: #999;\n        }\n        \n        .shortcut {\n            background: #2a2a2a;\n        }\n        \n        .shortcut kbd {\n            background: #333;\n            border-color: #555;\n        }\n        \n        .font-size-controls button,\n        select {\n            background: #2a2a2a;\n            border-color: #555;\n            color: #e0e0e0;\n        }\n        \n        .font-size-controls button:hover:not(:disabled) {\n            background: #333;\n        }\n    }\n    \n    /* High contrast mode adjustments */\n    [data-contrast=\"high\"] .accessibility-settings-panel,\n    [data-contrast=\"maximum\"] .accessibility-settings-panel {\n        border: 2px solid currentColor;\n    }\n    \n    /* Reduced motion */\n    @media (prefers-reduced-motion: reduce) {\n        .accessibility-settings-panel * {\n            animation: none !important;\n            transition: none !important;\n        }\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		settings = AccessibilityService.Settings;
		AccessibilityService.OnSettingsChanged += OnSettingsChanged;
	}

	private void OnSettingsChanged(MarvelChampions.Web.Client.Services.AccessibilitySettings newSettings)
	{
		settings = newSettings;
		InvokeAsync((Action)StateHasChanged);
	}

	private async Task SaveSettings()
	{
		await AccessibilityService.UpdateSettings(settings);
	}

	private async Task IncreaseFontSize()
	{
		if (settings.FontSize < FontSize.ExtraLarge)
		{
			settings.FontSize++;
			await SaveSettings();
		}
	}

	private async Task DecreaseFontSize()
	{
		if (settings.FontSize > FontSize.Small)
		{
			settings.FontSize--;
			await SaveSettings();
		}
	}

	private async Task ApplySystemPreferences()
	{
		await AccessibilityService.ApplySystemPreferences();
		settings = AccessibilityService.Settings;
	}

	private async Task ResetToDefaults()
	{
		settings = new MarvelChampions.Web.Client.Services.AccessibilitySettings();
		await SaveSettings();
	}

	private async Task TestSettings()
	{
		if (settings.ScreenReaderEnabled)
		{
			await AccessibilityService.Announce("Screen reader is working. Testing accessibility settings.", AnnouncementPriority.Assertive);
		}
		if (settings.VisualCuesEnabled)
		{
			await JSRuntime.InvokeVoidAsync("accessibilityManager.highlightElement", "accessibility-test-target", 2000);
		}
		_ = settings.SoundCuesEnabled;
	}

	private async Task Close()
	{
		await OnClose.InvokeAsync();
	}

	public void Dispose()
	{
		AccessibilityService.OnSettingsChanged -= OnSettingsChanged;
	}
}
