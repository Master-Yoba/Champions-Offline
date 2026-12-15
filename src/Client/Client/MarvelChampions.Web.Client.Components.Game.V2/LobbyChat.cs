using System;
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

public class LobbyChat : ComponentBase, IDisposable
{
	private string _draft = "";

	private ElementReference _list;

	private int _seen = -1;

	[Parameter]
	[EditorRequired]
	public string GameId { get; set; } = "";

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private TableChatService Chat { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "table__chat");
		__builder.AddAttribute(2, "aria-label", "Table chat");
		__builder.AddMarkupContent(3, "<div class=\"t-label table__chat-head\">Table chat</div>\n    ");
		__builder.OpenElement(4, "ul");
		__builder.AddAttribute(5, "class", "chat");
		__builder.AddAttribute(6, "aria-live", "polite");
		__builder.AddAttribute(7, "aria-relevant", "additions");
		__builder.AddElementReferenceCapture(8, (ElementReference __value) =>
		{
			_list = __value;
		});
		foreach (TableChatMessage message in Chat.Messages)
		{
			__builder.OpenElement(9, "li");
			__builder.AddAttribute(10, "class", "chat__row " + (message.IsSystem ? "chat__row--note" : "") + " " + (message.IsSpectator ? "chat__row--watcher" : ""));
			if (message.IsSystem)
			{
				__builder.OpenElement(11, "span");
				__builder.AddAttribute(12, "class", "chat__note");
				__builder.AddContent(13, message.Text);
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(14, "span");
				__builder.AddAttribute(15, "class", "chat__who");
				if (message.IsSpectator)
				{
					__builder.OpenComponent<Glyph>(16);
					__builder.AddComponentParameter(17, "Name", "eye");
					__builder.AddComponentParameter(18, "Size", RuntimeHelpers.TypeCheck(11));
					__builder.AddComponentParameter(19, "Title", "Watching");
					__builder.CloseComponent();
				}
				__builder.AddContent(20, message.Sender);
				__builder.AddMarkupContent(21, "\n                        ");
				__builder.OpenComponent<NameplateTitle>(22);
				__builder.AddComponentParameter(23, "Title", RuntimeHelpers.TypeCheck(message.SenderTitle));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.AddMarkupContent(24, "\n                    ");
				__builder.OpenElement(25, "span");
				__builder.AddAttribute(26, "class", "chat__said");
				__builder.AddContent(27, message.Text);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (Chat.Messages.Count == 0)
		{
			__builder.AddMarkupContent(28, "<li class=\"chat__row chat__row--note\"><span class=\"chat__note\">Nothing said yet. Everyone at this table can talk here while you wait.</span></li>");
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(29, "\n    ");
		__builder.OpenElement(30, "form");
		__builder.AddAttribute(31, "class", "chat__compose");
		__builder.AddAttribute(32, "onsubmit", EventCallback.Factory.Create<EventArgs>((object)this, (Func<Task>)Send));
		__builder.AddEventPreventDefaultAttribute(33, "onsubmit", value: true);
		__builder.OpenElement(34, "input");
		__builder.AddAttribute(35, "class", "chat__input");
		__builder.AddAttribute(36, "placeholder", "Say something…");
		__builder.AddAttribute(37, "maxlength", "500");
		__builder.AddAttribute(38, "aria-label", "Message the table");
		__builder.AddAttribute(39, "value", BindConverter.FormatValue(_draft));
		__builder.AddAttribute(40, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			_draft = __value;
		}, _draft));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.AddMarkupContent(41, "\n        ");
		__builder.OpenComponent<Button>(42);
		__builder.AddComponentParameter(43, "Size", "sm");
		__builder.AddComponentParameter(44, "Weight", "primary");
		__builder.AddComponentParameter(45, "Type", "submit");
		__builder.AddComponentParameter(46, "Icon", "chat");
		__builder.AddComponentParameter(47, "Title", "Send");
		__builder.AddComponentParameter(48, "Disabled", RuntimeHelpers.TypeCheck(string.IsNullOrWhiteSpace(_draft)));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override void OnInitialized()
	{
		Chat.Open(GameId);
		Chat.OnChanged += Refresh;
		Chat.SetReading(reading: true);
	}

	private void Refresh()
	{
		InvokeAsync((Action)StateHasChanged);
	}

	private async Task Send()
	{
		string draft = _draft;
		_draft = "";
		await Chat.SendAsync(draft);
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (Chat.Messages.Count == _seen)
		{
			return;
		}
		_seen = Chat.Messages.Count;
		try
		{
			await JS.InvokeVoidAsync("mcUi.scrollToEnd", _list);
		}
		catch
		{
		}
	}

	public void Dispose()
	{
		Chat.OnChanged -= Refresh;
		Chat.SetReading(reading: false);
	}
}
