using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game;

public class GameLogViewer : ComponentBase
{
	private class LogEntry
	{
		public DateTime Timestamp { get; set; }

		public string Message { get; set; } = string.Empty;

		public string Type { get; set; } = string.Empty;
	}

	private bool IsExpanded;

	private bool AutoScroll = true;

	private bool ShowDebugLogs = true;

	private int UnreadCount;

	private ElementReference logContentElement;

	private List<LogEntry> AllLogs = new List<LogEntry>();

	[Parameter]
	public List<string> GameLog { get; set; } = new List<string>();

	[Parameter]
	public EventCallback<string> OnLogCommand { get; set; }

	private List<LogEntry> FilteredLogs
	{
		get
		{
			if (!ShowDebugLogs)
			{
				return AllLogs.Where((LogEntry l) => l.Type != "debug").ToList();
			}
			return AllLogs;
		}
	}

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "game-log-viewer " + (IsExpanded ? "expanded" : "collapsed"));
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "log-header");
		__builder.AddAttribute(4, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleExpanded));
		__builder.AddMarkupContent(5, "<span class=\"log-title\"><i class=\"fas fa-scroll\"></i>\n            Game Log\n        </span>\n        ");
		__builder.OpenElement(6, "span");
		__builder.AddAttribute(7, "class", "log-toggle");
		__builder.OpenElement(8, "i");
		__builder.AddAttribute(9, "class", "fas " + (IsExpanded ? "fa-chevron-down" : "fa-chevron-up"));
		__builder.CloseElement();
		__builder.CloseElement();
		if (UnreadCount > 0 && !IsExpanded)
		{
			__builder.OpenElement(10, "span");
			__builder.AddAttribute(11, "class", "unread-badge");
			__builder.AddContent(12, UnreadCount);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (IsExpanded)
		{
			__builder.OpenElement(13, "div");
			__builder.AddAttribute(14, "class", "log-controls");
			__builder.OpenElement(15, "button");
			__builder.AddAttribute(16, "class", "btn-sm btn-secondary");
			__builder.AddAttribute(17, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ClearLog));
			__builder.AddMarkupContent(18, "<i class=\"fas fa-trash\"></i> Clear\n            ");
			__builder.CloseElement();
			__builder.AddMarkupContent(19, "\n            ");
			__builder.OpenElement(20, "button");
			__builder.AddAttribute(21, "class", "btn-sm btn-secondary");
			__builder.AddAttribute(22, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)CopyToClipboard));
			__builder.AddMarkupContent(23, "<i class=\"fas fa-copy\"></i> Copy\n            ");
			__builder.CloseElement();
			__builder.AddMarkupContent(24, "\n            ");
			__builder.OpenElement(25, "label");
			__builder.AddAttribute(26, "class", "auto-scroll-toggle");
			__builder.OpenElement(27, "input");
			__builder.AddAttribute(28, "type", "checkbox");
			__builder.AddAttribute(29, "checked", BindConverter.FormatValue(AutoScroll));
			__builder.AddAttribute(30, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
			{
				AutoScroll = __value;
			}, AutoScroll));
			__builder.SetUpdatesAttributeName("checked");
			__builder.CloseElement();
			__builder.AddMarkupContent(31, "\n                Auto-scroll\n            ");
			__builder.CloseElement();
			__builder.AddMarkupContent(32, "\n            ");
			__builder.OpenElement(33, "label");
			__builder.AddAttribute(34, "class", "debug-toggle");
			__builder.OpenElement(35, "input");
			__builder.AddAttribute(36, "type", "checkbox");
			__builder.AddAttribute(37, "checked", BindConverter.FormatValue(ShowDebugLogs));
			__builder.AddAttribute(38, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
			{
				ShowDebugLogs = __value;
			}, ShowDebugLogs));
			__builder.SetUpdatesAttributeName("checked");
			__builder.CloseElement();
			__builder.AddMarkupContent(39, "\n                Show Debug\n            ");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(40, "div");
			__builder.AddAttribute(41, "class", "log-content");
			__builder.AddElementReferenceCapture(42, (ElementReference __value) =>
			{
				logContentElement = __value;
			});
			if (FilteredLogs.Any())
			{
				foreach (LogEntry filteredLog in FilteredLogs)
				{
					__builder.OpenElement(43, "div");
					__builder.AddAttribute(44, "class", "log-entry " + GetLogClass(filteredLog));
					__builder.OpenElement(45, "span");
					__builder.AddAttribute(46, "class", "log-timestamp");
					__builder.AddContent(47, "[");
					__builder.AddContent(48, filteredLog.Timestamp);
					__builder.AddContent(49, ":HH:mm:ss]");
					__builder.CloseElement();
					__builder.AddMarkupContent(50, "\n                        ");
					__builder.OpenElement(51, "span");
					__builder.AddAttribute(52, "class", "log-message");
					__builder.AddContent(53, filteredLog.Message);
					__builder.CloseElement();
					__builder.CloseElement();
				}
			}
			else
			{
				__builder.AddMarkupContent(54, "<div class=\"log-empty\">No log entries yet...</div>");
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(55, "\n\n");
		__builder.AddMarkupContent(56, "<style>\n    .game-log-viewer {\n        position: fixed;\n        bottom: 60px;  /* Move above the 50px control bar with 10px gap */\n        right: 20px;\n        width: 400px;\n        max-height: 500px;\n        background: rgba(0, 0, 0, 0.95);\n        border: 1px solid #444;\n        border-radius: 8px 8px 0 0;\n        color: #fff;\n        font-family: 'Consolas', 'Monaco', monospace;\n        font-size: 12px;\n        z-index: 950;  /* Above the bottom panel (900) but below modal overlays (1000+) */\n        transition: all 0.3s ease;\n    }\n    \n    .game-log-viewer.collapsed {\n        max-height: 40px;\n    }\n    \n    .log-header {\n        padding: 10px 15px;\n        background: linear-gradient(135deg, #2a2a2a 0%, var(--surface-base) 100%);\n        border-bottom: 1px solid #444;\n        cursor: pointer;\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        user-select: none;\n    }\n    \n    .log-header:hover {\n        background: linear-gradient(135deg, #333 0%, #222 100%);\n    }\n    \n    .log-title {\n        font-weight: bold;\n        font-size: 14px;\n    }\n    \n    .log-title i {\n        margin-right: 8px;\n        color: var(--marvel-gold);\n    }\n    \n    .unread-badge {\n        background: #ff4444;\n        color: white;\n        border-radius: 10px;\n        padding: 2px 8px;\n        font-size: 11px;\n        font-weight: bold;\n        animation: pulse 2s infinite;\n    }\n    \n    @keyframes pulse {\n        0% { transform: scale(1); }\n        50% { transform: scale(1.1); }\n        100% { transform: scale(1); }\n    }\n    \n    .log-controls {\n        padding: 10px;\n        background: var(--surface-base);\n        border-bottom: 1px solid #333;\n        display: flex;\n        gap: 10px;\n        align-items: center;\n    }\n    \n    .btn-sm {\n        padding: 4px 10px;\n        background: #333;\n        border: 1px solid #555;\n        color: #fff;\n        border-radius: 4px;\n        cursor: pointer;\n        font-size: 11px;\n    }\n    \n    .btn-sm:hover {\n        background: #444;\n    }\n    \n    .auto-scroll-toggle,\n    .debug-toggle {\n        margin-left: auto;\n        font-size: 11px;\n        display: flex;\n        align-items: center;\n        gap: 5px;\n    }\n    \n    .log-content {\n        max-height: 350px;\n        overflow-y: auto;\n        padding: 10px;\n        background: #0a0a0a;\n    }\n    \n    .log-entry {\n        margin-bottom: 4px;\n        padding: 4px 8px;\n        border-left: 3px solid #333;\n        background: rgba(255, 255, 255, 0.02);\n    }\n    \n    .log-entry:hover {\n        background: rgba(255, 255, 255, 0.05);\n    }\n    \n    .log-entry.debug {\n        border-left-color: #666;\n        color: #888;\n    }\n    \n    .log-entry.error {\n        border-left-color: #ff4444;\n        color: #ff8888;\n    }\n    \n    .log-entry.action {\n        border-left-color: #44ff44;\n        color: #88ff88;\n    }\n    \n    .log-entry.damage {\n        border-left-color: #ff8844;\n        color: #ffaa66;\n    }\n    \n    .log-entry.heal {\n        border-left-color: #44ffff;\n        color: #88ffff;\n    }\n    \n    .log-timestamp {\n        color: #666;\n        margin-right: 8px;\n        font-size: 10px;\n    }\n    \n    .log-message {\n        word-wrap: break-word;\n    }\n    \n    .log-empty {\n        text-align: center;\n        color: #666;\n        padding: 20px;\n        font-style: italic;\n    }\n    \n    /* Custom scrollbar */\n    .log-content::-webkit-scrollbar {\n        width: 8px;\n    }\n    \n    .log-content::-webkit-scrollbar-track {\n        background: var(--surface-base);\n    }\n    \n    .log-content::-webkit-scrollbar-thumb {\n        background: #444;\n        border-radius: 4px;\n    }\n    \n    .log-content::-webkit-scrollbar-thumb:hover {\n        background: #555;\n    }\n</style>");
	}

	protected override void OnParametersSet()
	{
		if (GameLog != null && GameLog.Any())
		{
			int count = AllLogs.Count;
			AllLogs.Clear();
			AllLogs = GameLog.Select((string msg) => new LogEntry
			{
				Timestamp = DateTime.Now,
				Message = msg,
				Type = GetLogType(msg)
			}).ToList();
			if (!IsExpanded && AllLogs.Count > count)
			{
				int num = AllLogs.Count - count;
				UnreadCount += num;
			}
		}
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (AutoScroll && IsExpanded)
		{
			try
			{
				await ScrollToBottom();
			}
			catch (JSException)
			{
			}
		}
	}

	private void ToggleExpanded()
	{
		IsExpanded = !IsExpanded;
		if (IsExpanded)
		{
			UnreadCount = 0;
		}
	}

	private void ClearLog()
	{
		AllLogs.Clear();
		UnreadCount = 0;
	}

	private async Task CopyToClipboard()
	{
		string text = string.Join("\n", FilteredLogs.Select((LogEntry l) => $"[{l.Timestamp:HH:mm:ss}] {l.Message}"));
		await JSRuntime.InvokeVoidAsync("navigator.clipboard.writeText", text);
	}

	private async Task ScrollToBottom()
	{
		await JSRuntime.InvokeVoidAsync("scrollToBottom", logContentElement);
	}

	private string GetLogType(string message)
	{
		if (message.Contains("[DEBUG]"))
		{
			return "debug";
		}
		if (message.Contains("[ERROR]"))
		{
			return "error";
		}
		if (message.Contains("damage") || message.Contains("Damage"))
		{
			return "damage";
		}
		if (message.Contains("heal") || message.Contains("Heal"))
		{
			return "heal";
		}
		if (message.Contains("played") || message.Contains("Play"))
		{
			return "action";
		}
		return "normal";
	}

	private string GetLogClass(LogEntry entry)
	{
		return "log-entry " + entry.Type;
	}
}
