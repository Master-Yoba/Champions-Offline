using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class GameLog : ComponentBase
{
	public class GameLogEntry
	{
		public DateTime Timestamp { get; set; } = DateTime.Now;

		public string Message { get; set; } = string.Empty;

		public string? PlayerId { get; set; }

		public bool IsImportant { get; set; }

		public string? Category { get; set; }
	}

	[Parameter]
	public List<GameLogEntry> LogEntries { get; set; } = new List<GameLogEntry>();

	[Parameter]
	public int MaxEntries { get; set; } = 100;

	[Parameter]
	public bool ShowOnlyImportant { get; set; }

	private bool IsExpanded { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "game-log-container");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "game-log-header");
		__builder.AddMarkupContent(4, "<span class=\"log-title\">\ud83d\udcdc Game Log</span>\n        ");
		__builder.OpenElement(5, "button");
		__builder.AddAttribute(6, "class", "btn btn-sm btn-outline-secondary");
		__builder.AddAttribute(7, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleExpanded));
		__builder.AddContent(8, IsExpanded ? "Collapse" : "Expand");
		__builder.CloseElement();
		__builder.AddMarkupContent(9, "\n        ");
		__builder.OpenElement(10, "button");
		__builder.AddAttribute(11, "class", "btn btn-sm btn-outline-danger");
		__builder.AddAttribute(12, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ClearLog));
		__builder.AddAttribute(13, "title", "Clear log");
		__builder.AddMarkupContent(14, "\n            \ud83d\uddd1\ufe0f\n        ");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(15, "\n    \n    ");
		__builder.OpenElement(16, "div");
		__builder.AddAttribute(17, "class", "game-log-content " + (IsExpanded ? "expanded" : "collapsed"));
		if (LogEntries.Count == 0)
		{
			__builder.AddMarkupContent(18, "<div class=\"log-entry log-empty\"><span class=\"log-text\">No game events yet...</span></div>");
		}
		else
		{
			foreach (GameLogEntry visibleEntry in GetVisibleEntries())
			{
				__builder.OpenElement(19, "div");
				__builder.AddAttribute(20, "class", "log-entry " + GetLogEntryClass(visibleEntry) + " " + (visibleEntry.IsImportant ? "important" : ""));
				__builder.OpenElement(21, "span");
				__builder.AddAttribute(22, "class", "log-icon");
				__builder.AddContent(23, GetLogIcon(visibleEntry));
				__builder.CloseElement();
				__builder.AddMarkupContent(24, "\n                    ");
				__builder.OpenElement(25, "span");
				__builder.AddAttribute(26, "class", "log-timestamp");
				__builder.AddContent(27, "[");
				__builder.AddContent(28, visibleEntry.Timestamp);
				__builder.AddContent(29, ":HH:mm:ss]");
				__builder.CloseElement();
				__builder.AddMarkupContent(30, "\n                    ");
				__builder.OpenElement(31, "span");
				__builder.AddAttribute(32, "class", "log-text");
				__builder.AddContent(33, (MarkupString)FormatLogText(visibleEntry.Message));
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(34, "\n\n");
		__builder.AddMarkupContent(35, "<style>\n    .game-log-container {\n        background: rgba(26, 26, 46, 0.95);\n        border: 2px solid var(--marvel-gold);\n        border-radius: 8px;\n        margin: 10px;\n        box-shadow: 0 4px 6px rgba(0, 0, 0, 0.3);\n    }\n\n    .game-log-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        padding: 8px 12px;\n        background: linear-gradient(90deg, var(--marvel-red), var(--marvel-blue));\n        border-radius: 6px 6px 0 0;\n    }\n\n    .log-title {\n        font-weight: bold;\n        color: white;\n        font-size: 1.1rem;\n    }\n\n    .game-log-content {\n        max-height: 200px;\n        overflow-y: auto;\n        padding: 8px;\n        transition: max-height 0.3s ease;\n    }\n\n    .game-log-content.expanded {\n        max-height: 400px;\n    }\n\n    .game-log-content.collapsed {\n        max-height: 150px;\n    }\n\n    .log-entry {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n        padding: 4px 8px;\n        margin: 2px 0;\n        border-radius: 4px;\n        font-size: 0.9rem;\n        transition: background-color 0.2s;\n    }\n\n    .log-entry:hover {\n        background: rgba(255, 255, 255, 0.05);\n    }\n\n    .log-entry.important {\n        background: rgba(255, 215, 0, 0.1);\n        border-left: 3px solid var(--marvel-gold);\n    }\n\n    /* Log entry type colors */\n    .log-entry.log-attack {\n        color: var(--color-danger);\n    }\n\n    .log-entry.log-thwart {\n        color: #4dabf7;\n    }\n\n    .log-entry.log-defend {\n        color: #69db7c;\n    }\n\n    .log-entry.log-damage {\n        color: #ff8787;\n    }\n\n    .log-entry.log-heal {\n        color: #51cf66;\n    }\n\n    .log-entry.log-card-play {\n        color: var(--color-warning);\n    }\n\n    .log-entry.log-phase {\n        color: #cc5de8;\n        font-weight: bold;\n    }\n\n    .log-entry.log-villain {\n        color: #f76707;\n    }\n\n    .log-entry.log-scheme {\n        color: #845ef7;\n    }\n\n    .log-entry.log-boost {\n        color: #ff922b;\n    }\n\n    .log-entry.log-victory {\n        color: #51cf66;\n        font-size: 1.1rem;\n        font-weight: bold;\n        animation: victoryPulse 2s infinite;\n    }\n\n    .log-entry.log-defeat {\n        color: var(--color-danger);\n        font-size: 1.1rem;\n        font-weight: bold;\n    }\n\n    .log-icon {\n        font-size: 1.2rem;\n        min-width: 24px;\n        text-align: center;\n    }\n\n    .log-timestamp {\n        color: #868e96;\n        font-size: 0.8rem;\n        font-family: monospace;\n    }\n\n    .log-text {\n        flex: 1;\n    }\n\n    .log-empty {\n        color: #868e96;\n        font-style: italic;\n        justify-content: center;\n    }\n\n    /* Highlight important names */\n    .highlight-hero {\n        color: #4dabf7;\n        font-weight: bold;\n    }\n\n    .highlight-villain {\n        color: var(--color-danger);\n        font-weight: bold;\n    }\n\n    .highlight-card {\n        color: var(--color-warning);\n        font-weight: 600;\n    }\n\n    .highlight-number {\n        color: #51cf66;\n        font-weight: bold;\n    }\n\n    @keyframes victoryPulse {\n        0%, 100% { opacity: 1; }\n        50% { opacity: 0.7; }\n    }\n\n    /* Custom scrollbar */\n    .game-log-content::-webkit-scrollbar {\n        width: 6px;\n    }\n\n    .game-log-content::-webkit-scrollbar-track {\n        background: rgba(0, 0, 0, 0.2);\n        border-radius: 3px;\n    }\n\n    .game-log-content::-webkit-scrollbar-thumb {\n        background: var(--marvel-gold);\n        border-radius: 3px;\n    }\n\n    .game-log-content::-webkit-scrollbar-thumb:hover {\n        background: #ffed4e;\n    }\n</style>");
	}

	private void ToggleExpanded()
	{
		IsExpanded = !IsExpanded;
	}

	private void ClearLog()
	{
		LogEntries.Clear();
	}

	private List<GameLogEntry> GetVisibleEntries()
	{
		return (ShowOnlyImportant ? LogEntries.Where((GameLogEntry e) => e.IsImportant).ToList() : LogEntries).TakeLast(MaxEntries).Reverse().ToList();
	}

	private string GetLogEntryClass(GameLogEntry entry)
	{
		string text = entry.Message.ToLower();
		if (text.Contains("victory") || text.Contains("won"))
		{
			return "log-victory";
		}
		if (text.Contains("defeat") || text.Contains("lost"))
		{
			return "log-defeat";
		}
		if (text.Contains("attack"))
		{
			return "log-attack";
		}
		if (text.Contains("thwart"))
		{
			return "log-thwart";
		}
		if (text.Contains("defend"))
		{
			return "log-defend";
		}
		if (text.Contains("damage"))
		{
			return "log-damage";
		}
		if (text.Contains("heal") || text.Contains("recover"))
		{
			return "log-heal";
		}
		if (text.Contains("played") || text.Contains("play"))
		{
			return "log-card-play";
		}
		if (text.Contains("phase") || text.Contains("turn"))
		{
			return "log-phase";
		}
		if (text.Contains("villain"))
		{
			return "log-villain";
		}
		if (text.Contains("scheme"))
		{
			return "log-scheme";
		}
		if (text.Contains("boost"))
		{
			return "log-boost";
		}
		return "";
	}

	private string GetLogIcon(GameLogEntry entry)
	{
		string text = entry.Message.ToLower();
		if (text.Contains("victory") || text.Contains("won"))
		{
			return "\ud83c\udfc6";
		}
		if (text.Contains("defeat") || text.Contains("lost"))
		{
			return "\ud83d\udc80";
		}
		if (text.Contains("attack"))
		{
			return "⚔\ufe0f";
		}
		if (text.Contains("thwart"))
		{
			return "\ud83d\udee1\ufe0f";
		}
		if (text.Contains("defend"))
		{
			return "\ud83d\udee1\ufe0f";
		}
		if (text.Contains("damage"))
		{
			return "\ud83d\udca5";
		}
		if (text.Contains("heal") || text.Contains("recover"))
		{
			return "\ud83d\udc9a";
		}
		if (text.Contains("played") || text.Contains("play"))
		{
			return "\ud83c\udfb4";
		}
		if (text.Contains("phase"))
		{
			return "\ud83d\udccd";
		}
		if (text.Contains("turn"))
		{
			return "\ud83d\udd04";
		}
		if (text.Contains("villain"))
		{
			return "\ud83d\udc7f";
		}
		if (text.Contains("scheme"))
		{
			return "\ud83d\udccb";
		}
		if (text.Contains("boost"))
		{
			return "⚡";
		}
		if (text.Contains("draw") || text.Contains("drew"))
		{
			return "\ud83c\udfaf";
		}
		if (text.Contains("exhaust"))
		{
			return "\ud83d\ude34";
		}
		if (text.Contains("ready"))
		{
			return "✅";
		}
		if (text.Contains("stun"))
		{
			return "\ud83d\ude35";
		}
		if (text.Contains("confuse"))
		{
			return "❓";
		}
		if (text.Contains("tough"))
		{
			return "\ud83d\udee1\ufe0f";
		}
		return "\ud83d\udcdd";
	}

	private string FormatLogText(string text)
	{
		text = Regex.Replace(text, "\\b(Spider-Man|Iron Man|Captain Marvel|Black Panther|She-Hulk|Captain America|Thor|Hulk|Black Widow|Doctor Strange|Ant-Man|Wasp|Star-Lord|Gamora|Groot|Rocket|Drax)\\b", "<span class='highlight-hero'>$1</span>");
		text = Regex.Replace(text, "\\b(Rhino|Klaw|Ultron|Green Goblin|Taskmaster|Ebony Maw|Thanos|Red Skull|Kang|Magneto|Loki|Hela)\\b", "<span class='highlight-villain'>$1</span>");
		text = Regex.Replace(text, "\\b(\\d+)\\b", "<span class='highlight-number'>$1</span>");
		text = Regex.Replace(text, "[\"'](.*?)[\"']", "<span class='highlight-card'>\"$1\"</span>");
		return text;
	}
}
