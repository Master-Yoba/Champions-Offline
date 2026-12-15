using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components;

public class ChatPanel : ComponentBase, IDisposable
{
	private class ChatMessage
	{
		public string SenderName { get; set; } = "";

		public NameplateDto? SenderTitle { get; set; }

		public string Text { get; set; } = "";

		public DateTime Timestamp { get; set; }

		public bool IsSystem { get; set; }
	}

	private ElementReference _messagesContainer;

	private string _newMessage = "";

	private List<ChatMessage> _messages = new List<ChatMessage>();

	[Parameter]
	public string GameId { get; set; } = "";

	[Parameter]
	public string CurrentPlayerId { get; set; } = "";

	private bool IsConnected => HubService.IsConnected;

	private bool CanSend
	{
		get
		{
			if (IsConnected)
			{
				return !string.IsNullOrWhiteSpace(_newMessage);
			}
			return false;
		}
	}

	[Inject]
	private GameHubService HubService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "chat-panel d-flex flex-column h-100");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "chat-messages flex-grow-1 overflow-auto p-2");
		__builder.AddElementReferenceCapture(4, (ElementReference __value) =>
		{
			_messagesContainer = __value;
		});
		if (_messages.Count == 0)
		{
			__builder.AddMarkupContent(5, "<p class=\"text-muted text-center my-3\"><em>No messages yet</em></p>");
		}
		else
		{
			foreach (ChatMessage message in _messages)
			{
				__builder.OpenElement(6, "div");
				__builder.AddAttribute(7, "class", "chat-message mb-2 " + (message.IsSystem ? "text-warning fst-italic" : ""));
				if (!message.IsSystem)
				{
					__builder.OpenElement(8, "span");
					__builder.AddAttribute(9, "class", "chat-sender fw-bold text-info");
					__builder.AddContent(10, message.SenderName);
					__builder.CloseElement();
					__builder.AddMarkupContent(11, "\n                        ");
					__builder.OpenComponent<NameplateTitle>(12);
					__builder.AddComponentParameter(13, "Title", RuntimeHelpers.TypeCheck(message.SenderTitle));
					__builder.AddComponentParameter(14, "Class", "ms-1");
					__builder.CloseComponent();
					__builder.AddMarkupContent(15, "<span class=\"text-info\">:</span>");
				}
				__builder.OpenElement(16, "span");
				__builder.AddAttribute(17, "class", "chat-text " + (message.IsSystem ? "" : "text-light"));
				__builder.AddContent(18, message.Text);
				__builder.CloseElement();
				__builder.AddMarkupContent(19, "\n                    ");
				__builder.OpenElement(20, "span");
				__builder.AddAttribute(21, "class", "chat-time text-muted small ms-2");
				__builder.AddContent(22, message.Timestamp.ToString("HH:mm"));
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(23, "\n    ");
		__builder.OpenElement(24, "div");
		__builder.AddAttribute(25, "class", "chat-input border-top border-secondary pt-2");
		__builder.OpenElement(26, "div");
		__builder.AddAttribute(27, "class", "input-group");
		__builder.OpenElement(28, "input");
		__builder.AddAttribute(29, "type", "text");
		__builder.AddAttribute(30, "class", "form-control bg-secondary text-light border-0");
		__builder.AddAttribute(31, "placeholder", "Type a message...");
		__builder.AddAttribute(32, "onkeypress", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)HandleKeyPress));
		__builder.AddAttribute(33, "disabled", !IsConnected);
		__builder.AddAttribute(34, "value", BindConverter.FormatValue(_newMessage));
		__builder.AddAttribute(35, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			_newMessage = __value;
		}, _newMessage));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.AddMarkupContent(36, "\n            ");
		__builder.OpenElement(37, "button");
		__builder.AddAttribute(38, "class", "btn btn-outline-danger");
		__builder.AddAttribute(39, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SendMessage));
		__builder.AddAttribute(40, "disabled", !CanSend);
		__builder.AddMarkupContent(41, "\n                Send\n            ");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(42, "\n\n");
		__builder.AddMarkupContent(43, "<style>\n    .chat-panel {\n        min-height: 200px;\n    }\n\n    .chat-messages {\n        max-height: 250px;\n        font-size: 0.9rem;\n    }\n\n    .chat-message {\n        word-wrap: break-word;\n    }\n\n    .chat-sender {\n        margin-right: 0.25rem;\n    }\n\n    .chat-time {\n        font-size: 0.7rem;\n    }\n</style>");
	}

	protected override void OnInitialized()
	{
		HubService.OnChatMessage += HandleChatMessage;
		HubService.OnPlayerJoined += HandlePlayerJoined;
		HubService.OnPlayerLeft += HandlePlayerLeft;
		HubService.OnGameStarted += HandleGameStarted;
	}

	private void HandleChatMessage(ChatMessageEvent evt)
	{
		_messages.Add(new ChatMessage
		{
			SenderName = ((evt.PlayerId == CurrentPlayerId) ? "You" : (string.IsNullOrWhiteSpace(evt.SenderName) ? evt.PlayerId : evt.SenderName)),
			SenderTitle = evt.SenderTitle,
			Text = evt.Message,
			Timestamp = evt.Timestamp,
			IsSystem = false
		});
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandlePlayerJoined(PlayerJoinedEvent evt)
	{
		_messages.Add(new ChatMessage
		{
			SenderName = "System",
			Text = evt.PlayerId + " joined the game",
			Timestamp = evt.Timestamp,
			IsSystem = true
		});
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandlePlayerLeft(PlayerLeftEvent evt)
	{
		_messages.Add(new ChatMessage
		{
			SenderName = "System",
			Text = evt.PlayerId + " left the game",
			Timestamp = evt.Timestamp,
			IsSystem = true
		});
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandleGameStarted(GameStartedEvent evt)
	{
		_messages.Add(new ChatMessage
		{
			SenderName = "System",
			Text = "Game started!",
			Timestamp = evt.Timestamp,
			IsSystem = true
		});
		InvokeAsync((Action)StateHasChanged);
	}

	private async Task HandleKeyPress(KeyboardEventArgs e)
	{
		if (e.Key == "Enter" && CanSend)
		{
			await SendMessage();
		}
	}

	private async Task SendMessage()
	{
		if (!CanSend)
		{
			return;
		}
		try
		{
			await HubService.SendChatMessageAsync(GameId, _newMessage);
			_newMessage = "";
		}
		catch (Exception)
		{
		}
	}

	public void Dispose()
	{
		HubService.OnChatMessage -= HandleChatMessage;
		HubService.OnPlayerJoined -= HandlePlayerJoined;
		HubService.OnPlayerLeft -= HandlePlayerLeft;
		HubService.OnGameStarted -= HandleGameStarted;
	}
}
