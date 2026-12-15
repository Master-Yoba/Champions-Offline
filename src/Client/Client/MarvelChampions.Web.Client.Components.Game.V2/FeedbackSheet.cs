using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class FeedbackSheet : ComponentBase
{
	private sealed class SentReport
	{
		public Guid Id { get; set; }
	}

	private static readonly (string Id, string Label)[] Categories = new (string, string)[4]
	{
		("rules", "Rules bug"),
		("ui", "Something looks wrong"),
		("suggestion", "Suggestion"),
		("other", "Other")
	};

	private string _category = "ui";

	private string _text = "";

	private string? _error;

	private bool _sending;

	private Guid? _sentId;

	[Parameter]
	public bool Open { get; set; }

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Parameter]
	public string? GameId { get; set; }

	[Parameter]
	public GameStateSnapshot? GameState { get; set; }

	[Parameter]
	public int? FrameIndex { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private NavigationManager Nav { get; set; }

	[Inject]
	private IToastService Toast { get; set; }

	[Inject]
	private LabsService Labs { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<Sheet>(0);
		__builder.AddComponentParameter(1, "Open", RuntimeHelpers.TypeCheck(Open));
		__builder.AddComponentParameter(2, "Title", "Report something");
		__builder.AddComponentParameter(3, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnClose)));
		__builder.AddAttribute(4, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			Guid? sentId = _sentId;
			if (sentId.HasValue)
			{
				renderTreeBuilder.AddMarkupContent(5, "<p class=\"t-prose\">Sent. Thanks.</p>\n        ");
				renderTreeBuilder.AddMarkupContent(6, "<p class=\"t-small t-ink-2\">Filed it by mistake? You can withdraw it until someone has worked on it.</p>\n        ");
				renderTreeBuilder.AddMarkupContent(7, "<p class=\"t-small t-ink-2\">Where it stands, and any reply, is on <a href=\"/reports\" target=\"_blank\" rel=\"noopener\">My reports</a>.</p>");
				if (!string.IsNullOrEmpty(_error))
				{
					renderTreeBuilder.OpenElement(8, "p");
					renderTreeBuilder.AddAttribute(9, "class", "t-small t-danger");
					renderTreeBuilder.AddContent(10, _error);
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.OpenElement(11, "div");
				renderTreeBuilder.AddAttribute(12, "class", "set__foot");
				renderTreeBuilder.OpenComponent<Button>(13);
				renderTreeBuilder.AddComponentParameter(14, "Weight", "primary");
				renderTreeBuilder.AddComponentParameter(15, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnClose)));
				renderTreeBuilder.AddComponentParameter(16, "Disabled", RuntimeHelpers.TypeCheck(_sending));
				renderTreeBuilder.AddAttribute(17, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(18, "Close");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.AddMarkupContent(19, "\n            ");
				renderTreeBuilder.OpenComponent<Button>(20);
				renderTreeBuilder.AddComponentParameter(21, "Weight", "quiet");
				renderTreeBuilder.AddComponentParameter(22, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Withdraw)));
				renderTreeBuilder.AddComponentParameter(23, "Disabled", RuntimeHelpers.TypeCheck(_sending));
				renderTreeBuilder.AddAttribute(24, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(25, _sending ? "Withdrawing…" : "Withdraw report");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
			}
			else
			{
				renderTreeBuilder.OpenElement(26, "p");
				renderTreeBuilder.AddAttribute(27, "class", "t-small t-ink-2");
				if (GameState != null)
				{
					renderTreeBuilder.AddMarkupContent(28, "\n                Sends the game as it stands: turn ");
					renderTreeBuilder.AddContent(29, GameState.TurnNumber);
					renderTreeBuilder.AddContent(30, ", ");
					renderTreeBuilder.AddContent(31, GameState.CurrentPhase);
					renderTreeBuilder.AddMarkupContent(32, ".\n            ");
				}
				else
				{
					renderTreeBuilder.AddMarkupContent(33, "\n                Sends the page you're on and your screen size.\n            ");
				}
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.OpenElement(34, "div");
				renderTreeBuilder.AddAttribute(35, "class", "fbcat");
				renderTreeBuilder.AddAttribute(36, "role", "group");
				renderTreeBuilder.AddAttribute(37, "aria-label", "What kind of thing");
				(string, string)[] categories = Categories;
				for (int num = 0; num < categories.Length; num++)
				{
					(string, string) tuple = categories[num];
					string item = tuple.Item1;
					string item2 = tuple.Item2;
					string c = item;
					renderTreeBuilder.OpenElement(38, "button");
					renderTreeBuilder.AddAttribute(39, "type", "button");
					renderTreeBuilder.AddAttribute(40, "class", "fbcat__pick " + ((_category == c) ? "is-on" : ""));
					renderTreeBuilder.AddAttribute(41, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_category = c;
					}));
					renderTreeBuilder.AddContent(42, item2);
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.OpenElement(43, "label");
				renderTreeBuilder.AddAttribute(44, "class", "field");
				renderTreeBuilder.AddMarkupContent(45, "<span class=\"t-label\">What happened?</span>\n        ");
				renderTreeBuilder.OpenElement(46, "textarea");
				renderTreeBuilder.AddAttribute(47, "class", "field__input");
				renderTreeBuilder.AddAttribute(48, "rows", "5");
				renderTreeBuilder.AddAttribute(49, "maxlength", "2000");
				renderTreeBuilder.AddAttribute(50, "placeholder", "What happened, and what did you expect?");
				renderTreeBuilder.AddAttribute(51, "disabled", _sending);
				renderTreeBuilder.AddAttribute(52, "value", BindConverter.FormatValue(_text));
				renderTreeBuilder.AddAttribute(53, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					_text = __value;
				}, _text));
				renderTreeBuilder.SetUpdatesAttributeName("value");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				if (!string.IsNullOrEmpty(_error))
				{
					renderTreeBuilder.OpenElement(54, "p");
					renderTreeBuilder.AddAttribute(55, "class", "t-small t-danger");
					renderTreeBuilder.AddContent(56, _error);
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.OpenElement(57, "div");
				renderTreeBuilder.AddAttribute(58, "class", "set__foot");
				renderTreeBuilder.OpenComponent<Button>(59);
				renderTreeBuilder.AddComponentParameter(60, "Weight", "primary");
				renderTreeBuilder.AddComponentParameter(61, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Send)));
				renderTreeBuilder.AddComponentParameter(62, "Disabled", RuntimeHelpers.TypeCheck(_sending || string.IsNullOrWhiteSpace(_text)));
				renderTreeBuilder.AddAttribute(63, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(64, _sending ? "Sending…" : "Send it");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.AddMarkupContent(65, "\n        ");
				renderTreeBuilder.OpenComponent<Button>(66);
				renderTreeBuilder.AddComponentParameter(67, "Weight", "quiet");
				renderTreeBuilder.AddComponentParameter(68, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnClose)));
				renderTreeBuilder.AddComponentParameter(69, "Disabled", RuntimeHelpers.TypeCheck(_sending));
				renderTreeBuilder.AddAttribute(70, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(71, "Cancel");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
			}
		}));
		__builder.CloseComponent();
	}

	protected override void OnParametersSet()
	{
		if (!Open)
		{
			_category = ((GameState != null) ? "rules" : "ui");
		}
		if (!Open)
		{
			_sentId = null;
			_error = null;
		}
	}

	private string BuildContextJson(string where, int width)
	{
		try
		{
			if (GameState != null && JsonSerializer.SerializeToNode(GameState) is JsonObject jsonObject)
			{
				jsonObject["ui"] = "v2";
				jsonObject["page"] = where;
				jsonObject["viewportWidth"] = width;
				return jsonObject.ToJsonString();
			}
		}
		catch
		{
		}
		return JsonSerializer.Serialize(new
		{
			ui = "v2",
			page = where,
			viewportWidth = width
		});
	}

	private async Task Send()
	{
		if (string.IsNullOrWhiteSpace(_text))
		{
			return;
		}
		_sending = true;
		_error = null;
		try
		{
			string where = new Uri(Nav.Uri).PathAndQuery;
			int width = 0;
			try
			{
				width = (int)(await JSRuntimeExtensions.InvokeAsync<double>(JS, "mcUi.viewportWidth", Array.Empty<object>()));
			}
			catch
			{
			}
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/feedback", new
			{
				GameSessionId = (GameId ?? ""),
				FrameIndex = FrameIndex,
				TurnNumber = (GameState?.TurnNumber ?? 0),
				Phase = GameState?.CurrentPhase,
				Category = _category,
				Text = _text,
				HeroName = GameState?.Players?.Values.FirstOrDefault()?.HeroName,
				VillainName = GameState?.Villain?.Name,
				ContextJson = BuildContextJson(where, width)
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				_text = "";
				Guid? id = null;
				try
				{
					id = (await httpResponseMessage.Content.ReadFromJsonAsync<SentReport>())?.Id;
				}
				catch
				{
				}
				if (id.HasValue)
				{
					Guid valueOrDefault = id.GetValueOrDefault();
					if (valueOrDefault != Guid.Empty)
					{
						_sentId = valueOrDefault;
						return;
					}
				}
				Toast.ShowSuccess("Sent. Thanks.");
				await OnClose.InvokeAsync();
			}
			else
			{
				_error = "That didn't send. Try again in a moment.";
			}
		}
		catch (Exception ex)
		{
			_error = "That didn't send: " + ex.Message;
		}
		finally
		{
			_sending = false;
		}
	}

	private async Task Withdraw()
	{
		Guid? sentId = _sentId;
		if (!sentId.HasValue)
		{
			return;
		}
		Guid valueOrDefault = sentId.GetValueOrDefault();
		if (_sending)
		{
			return;
		}
		_sending = true;
		_error = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsync($"api/feedback/{valueOrDefault}/withdraw", null);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				Toast.ShowSuccess("Report withdrawn.");
				await OnClose.InvokeAsync();
			}
			else
			{
				_error = ((httpResponseMessage.StatusCode == HttpStatusCode.Conflict) ? "Someone has already worked on this report, so it can't be withdrawn." : "That didn't go through. Try again in a moment.");
			}
		}
		catch
		{
			_error = "That didn't go through. Try again in a moment.";
		}
		finally
		{
			_sending = false;
		}
	}
}
