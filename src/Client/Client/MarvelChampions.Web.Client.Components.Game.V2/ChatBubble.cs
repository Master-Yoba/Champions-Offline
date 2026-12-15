using System;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class ChatBubble : ComponentBase, IDisposable
{
	private static readonly TimeSpan Linger = TimeSpan.FromSeconds(10L);

	private TableChatMessage? _current;

	private int _more;

	private DateTime _shownAt;

	private CancellationTokenSource? _hide;

	[Parameter]
	public EventCallback OnOpenChat { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private TableChatService Chat { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (_current != null)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "chat-bubble " + (_current.MentionsMe ? "chat-bubble--mention" : ""));
			__builder.AddAttribute(2, "role", "status");
			__builder.AddAttribute(3, "aria-live", "polite");
			__builder.AddAttribute(4, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Open));
			__builder.SetKey(_shownAt);
			__builder.OpenElement(5, "div");
			__builder.AddAttribute(6, "class", "chat-bubble__who");
			__builder.OpenComponent<Glyph>(7);
			__builder.AddComponentParameter(8, "Name", "chat");
			__builder.AddComponentParameter(9, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.CloseComponent();
			__builder.AddMarkupContent(10, "\n            ");
			__builder.OpenElement(11, "span");
			__builder.AddAttribute(12, "class", "chat-bubble__name");
			__builder.AddContent(13, _current.Sender);
			__builder.CloseElement();
			__builder.AddMarkupContent(14, "\n            ");
			__builder.OpenComponent<NameplateTitle>(15);
			__builder.AddComponentParameter(16, "Title", RuntimeHelpers.TypeCheck(_current.SenderTitle));
			__builder.CloseComponent();
			if (_current.IsSpectator)
			{
				__builder.AddMarkupContent(17, "<span class=\"chat-bubble__tag\">watching</span>");
			}
			if (_more > 0)
			{
				__builder.OpenElement(18, "span");
				__builder.AddAttribute(19, "class", "chat-bubble__tag");
				__builder.AddContent(20, "+");
				__builder.AddContent(21, _more);
				__builder.AddContent(22, " more");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(23, "\n        ");
			__builder.OpenElement(24, "div");
			__builder.AddAttribute(25, "class", "chat-bubble__text");
			__builder.AddContent(26, _current.Text);
			__builder.CloseElement();
			__builder.AddMarkupContent(27, "\n        ");
			__builder.OpenElement(28, "div");
			__builder.AddAttribute(29, "class", "chat-bubble__acts");
			__builder.OpenComponent<Button>(30);
			__builder.AddComponentParameter(31, "Size", "sm");
			__builder.AddComponentParameter(32, "Weight", "primary");
			__builder.AddComponentParameter(33, "Icon", "chat");
			__builder.AddComponentParameter(34, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Open)));
			__builder.AddAttribute(35, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(36, "Reply");
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(37, "\n            ");
			__builder.OpenComponent<Button>(38);
			__builder.AddComponentParameter(39, "Size", "sm");
			__builder.AddComponentParameter(40, "Weight", "quiet");
			__builder.AddComponentParameter(41, "Icon", "close");
			__builder.AddComponentParameter(42, "Title", "Dismiss");
			__builder.AddComponentParameter(43, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)Dismiss)));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
		}
	}

	protected override void OnInitialized()
	{
		Chat.OnMessage += Arrived;
		Chat.OnChanged += Refresh;
	}

	private void Arrived(TableChatMessage message)
	{
		if (!message.IsSystem && !Chat.IsReading)
		{
			_more = ((_current != null) ? (_more + 1) : 0);
			_current = message;
			_shownAt = DateTime.Now;
			RestartHideTimer();
			Chime();
			InvokeAsync((Action)StateHasChanged);
		}
	}

	private void Refresh()
	{
		if (_current != null && Chat.IsReading)
		{
			Clear();
		}
		InvokeAsync((Action)StateHasChanged);
	}

	private void RestartHideTimer()
	{
		_hide?.Cancel();
		Task.Delay(cancellationToken: (_hide = new CancellationTokenSource()).Token, delay: Linger).ContinueWith((Task t) =>
		{
			if (!t.IsCanceled)
			{
				Clear();
				InvokeAsync((Action)StateHasChanged);
			}
		}, TaskScheduler.Default);
	}

	private async Task Chime()
	{
		try
		{
			await JS.InvokeVoidAsync("soundManager.play", "alert");
		}
		catch
		{
		}
	}

	private async Task Open()
	{
		Clear();
		await OnOpenChat.InvokeAsync();
	}

	private void Dismiss()
	{
		Clear();
	}

	private void Clear()
	{
		_hide?.Cancel();
		_hide = null;
		_current = null;
		_more = 0;
	}

	public void Dispose()
	{
		_hide?.Cancel();
		Chat.OnMessage -= Arrived;
		Chat.OnChanged -= Refresh;
	}
}
