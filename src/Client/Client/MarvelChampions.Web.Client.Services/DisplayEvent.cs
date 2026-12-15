using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Services;

public class DisplayEvent
{
	public string Text { get; set; } = "";

	public string Icon { get; set; } = "▶\ufe0f";

	public string Type { get; set; } = "info";

	public bool IsMajor { get; set; }

	public string? CardName { get; set; }

	public string? Detail { get; set; }

	public static DisplayEvent FromGameEvent(GameEventDto evt)
	{
		string icon = evt.Type?.ToLower() switch
		{
			"attack" => "⚔\ufe0f",
			"damage" => "\ud83d\udca5",
			"heal" => "\ud83d\udc9a",
			"thwart" => "\ud83c\udfaf",
			"scheme" => "\ud83d\udccb",
			"cardplayed" => "\ud83c\udccf",
			"draw" => "\ud83d\udce4",
			"villain" => "\ud83d\udc7f",
			"boost" => "⬆\ufe0f",
			"status" => "✨",
			_ => "▶\ufe0f",
		};
		return new DisplayEvent
		{
			Text = evt.Description,
			Icon = icon,
			Type = (evt.Type?.ToLower() ?? "info"),
			IsMajor = evt.IsMajor,
			CardName = evt.CardName
		};
	}

	public static DisplayEvent FromLogEntry(GameLogEntryDto log)
	{
		string icon = log.ActionType?.ToLower() switch
		{
			"attack" => "⚔\ufe0f",
			"damage" => "\ud83d\udca5",
			"heal" => "\ud83d\udc9a",
			"thwart" => "\ud83c\udfaf",
			"scheme" => "\ud83d\udccb",
			"play" => "\ud83c\udccf",
			"draw" => "\ud83d\udce4",
			"villain" => "\ud83d\udc7f",
			"boost" => "⬆\ufe0f",
			_ => "▶\ufe0f",
		};
		return new DisplayEvent
		{
			Text = log.Message,
			Icon = icon,
			Type = (log.ActionType?.ToLower() ?? "info"),
			IsMajor = false
		};
	}

	public static DisplayEvent FromNarration(string action, string? detail)
	{
		string text = action;
		if (!string.IsNullOrEmpty(detail))
		{
			text = text + " — " + detail;
		}
		string text2 = action.ToLower();
		string text3;
		if (text2.Contains("attack"))
		{
			text3 = "⚔\ufe0f";
		}
		else if (text2.Contains("damage"))
		{
			text3 = "\ud83d\udca5";
		}
		else if (text2.Contains("heal"))
		{
			text3 = "\ud83d\udc9a";
		}
		else if (text2.Contains("thwart"))
		{
			text3 = "\ud83c\udfaf";
		}
		else if (text2.Contains("scheme"))
		{
			text3 = "\ud83d\udccb";
		}
		else if (text2.Contains("play"))
		{
			text3 = "\ud83c\udccf";
		}
		else if (text2.Contains("draw"))
		{
			text3 = "\ud83d\udce4";
		}
		else
		{
			text3 = ((!text2.Contains("villain")) ? "▶\ufe0f" : "\ud83d\udc7f");
		}
		string icon = text3;
		return new DisplayEvent
		{
			Text = text,
			Icon = icon,
			Type = "narration",
			IsMajor = true
		};
	}
}
