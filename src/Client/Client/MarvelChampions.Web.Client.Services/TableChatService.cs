using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MarvelChampions.Web.Client.Services;

public class TableChatService
{
	private readonly GameHubService _hub;

	private readonly List<TableChatMessage> _messages = new List<TableChatMessage>();

	private const int Keep = 200;

	private string? _gameId;

	private bool _reading;

	private string? _myId;

	private List<string> _myNames = new List<string>();

	public bool IsReading => _reading;

	public IReadOnlyList<TableChatMessage> Messages => _messages;

	public int Unread { get; private set; }

	public bool HasUnread => Unread > 0;

	public int UnreadMentions { get; private set; }

	public event Action? OnChanged;

	public event Action<TableChatMessage>? OnMessage;

	public void SetMe(string? playerId, IEnumerable<string?> names)
	{
		_myId = playerId;
		_myNames = (from n in names
			where !string.IsNullOrWhiteSpace(n)
			select n.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
	}

	private bool MentionsMe(string playerId, string text)
	{
		if (playerId != _myId)
		{
			return _myNames.Any((string n) => text.Contains("@" + n, StringComparison.OrdinalIgnoreCase));
		}
		return false;
	}

	public TableChatService(GameHubService hub)
	{
		_hub = hub;
		_hub.OnChatMessage += HandleChat;
		_hub.OnSpectatorMessage += HandleSpectatorMessage;
	}

	public void Open(string gameId)
	{
		if (!(_gameId == gameId))
		{
			_gameId = gameId;
			_messages.Clear();
			Unread = 0;
			UnreadMentions = 0;
			_reading = false;
			OnChanged?.Invoke();
		}
	}

	public void SetReading(bool reading)
	{
		_reading = reading;
		if (reading && (Unread > 0 || UnreadMentions > 0))
		{
			Unread = 0;
			UnreadMentions = 0;
			OnChanged?.Invoke();
		}
	}

	public async Task SendAsync(string text)
	{
		if (!string.IsNullOrWhiteSpace(text) && !string.IsNullOrEmpty(_gameId))
		{
			await _hub.SendChatMessageAsync(_gameId, text.Trim());
		}
	}

	public void Note(string text)
	{
		Add(new TableChatMessage
		{
			Text = text,
			Timestamp = DateTime.Now,
			IsSystem = true
		});
	}

	private void HandleChat(ChatMessageEvent evt)
	{
		Add(new TableChatMessage
		{
			SenderId = evt.PlayerId,
			Sender = (string.IsNullOrWhiteSpace(evt.SenderName) ? evt.PlayerId : evt.SenderName),
			SenderTitle = evt.SenderTitle,
			Text = evt.Message,
			IsSpectator = evt.IsSpectator,
			MentionsMe = MentionsMe(evt.PlayerId, evt.Message ?? ""),
			Timestamp = evt.Timestamp.ToLocalTime()
		});
	}

	private void HandleSpectatorMessage(string name, string message)
	{
		Add(new TableChatMessage
		{
			Sender = name,
			Text = message,
			IsSpectator = true,
			Timestamp = DateTime.Now
		});
	}

	private void Add(TableChatMessage message)
	{
		_messages.Add(message);
		if (_messages.Count > 200)
		{
			_messages.RemoveRange(0, _messages.Count - 200);
		}
		if (!_reading && !message.IsSystem)
		{
			Unread++;
		}
		if (!_reading && message.MentionsMe)
		{
			UnreadMentions++;
		}
		OnChanged?.Invoke();
		if (!message.IsSystem)
		{
			OnMessage?.Invoke(message);
		}
	}
}
