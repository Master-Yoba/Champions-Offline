using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class Watchers : ComponentBase, IDisposable
{
	public const string ListMyGamesKey = "mc.watch.listMyGames";

	private const string AppliedKeyPrefix = "mc.watch.applied.";

	private static readonly DateTime PromoUntilUtc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

	private const string TipSeenKey = "mc.watch.tipSeen";

	private bool _tipOpen;

	private bool? _publicOverride;

	private bool _savingPublic;

	private bool _preferenceChecked;

	private bool _open;

	private bool _copied;

	private ElementReference _url;

	private ElementReference _chip;

	private string? _panelStyle;

	[Parameter]
	[EditorRequired]
	public string GameId { get; set; } = "";

	[Parameter]
	public bool IsSpectator { get; set; }

	[Parameter]
	public EventCallback OnOpenChat { get; set; }

	[Parameter]
	public bool IsPublic { get; set; }

	private bool PromoWindow
	{
		get
		{
			if (!IsSpectator)
			{
				return DateTime.UtcNow < PromoUntilUtc;
			}
			return false;
		}
	}

	private bool Promo
	{
		get
		{
			if (PromoWindow && !Listed)
			{
				return Count == 0;
			}
			return false;
		}
	}

	private bool Listed => _publicOverride ?? IsPublic;

	[Parameter]
	public bool Busy { get; set; }

	private string Link => Nav.ToAbsoluteUri("/game/" + GameId + "?spectate=true").ToString();

	private int Count => Spectators.SpectatorCount;

	private bool Lit
	{
		get
		{
			if (Count <= 0)
			{
				return Chat.Unread > 0;
			}
			return true;
		}
	}

	private string Label
	{
		get
		{
			if (IsSpectator)
			{
				return (Count > 1) ? $"{Count} watching" : "Watching";
			}
			return Count switch
			{
				0 => Listed ? "Listed · no viewers yet" : (Promo ? "Make this game public" : "Invite viewers"),
				1 => "1 watching",
				_ => $"{Count} watching",
			};
		}
	}

	private string Title
	{
		get
		{
			if (!IsSpectator)
			{
				if (Count != 0)
				{
					return $"{Count} watching. Open the chat or share the link";
				}
				return "Get a link that lets a friend watch this game live";
			}
			return "You are watching this game. Open the chat or share the link";
		}
	}

	[Inject]
	private IGameApiService GameApi { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private NavigationManager Nav { get; set; }

	[Inject]
	private TableChatService Chat { get; set; }

	[Inject]
	private SpectatorService Spectators { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "span");
		__builder.AddAttribute(1, "class", "watch-at");
		__builder.OpenElement(2, "button");
		__builder.AddAttribute(3, "type", "button");
		__builder.AddAttribute(4, "class", "watch " + (Lit ? "is-lit" : "") + " " + (_open ? "is-open" : "") + " " + ((Chat.Unread > 0) ? "has-unread" : "") + " " + (Promo ? "is-promo" : ""));
		__builder.AddAttribute(5, "aria-expanded", _open ? "true" : "false");
		__builder.AddAttribute(6, "title", Title);
		__builder.AddAttribute(7, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Toggle));
		__builder.AddElementReferenceCapture(8, (ElementReference __value) =>
		{
			_chip = __value;
		});
		__builder.OpenComponent<Glyph>(9);
		__builder.AddComponentParameter(10, "Name", "eye");
		__builder.AddComponentParameter(11, "Size", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(14));
		__builder.CloseComponent();
		__builder.AddMarkupContent(12, "\n        ");
		__builder.OpenElement(13, "span");
		__builder.AddAttribute(14, "class", "watch__label");
		__builder.AddContent(15, Label);
		__builder.CloseElement();
		if (Promo)
		{
			__builder.AddMarkupContent(16, "<span class=\"watch__label watch__label--short\" aria-hidden=\"true\">Go public</span>");
		}
		if (Chat.Unread > 0)
		{
			__builder.OpenElement(17, "span");
			__builder.AddAttribute(18, "class", "watch__unread");
			__builder.AddAttribute(19, "aria-label", Chat.Unread + " unread");
			__builder.AddContent(20, Chat.Unread);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (_tipOpen && !_open)
		{
			__builder.OpenElement(21, "div");
			__builder.AddAttribute(22, "class", "callout watch__panel watch__tip");
			__builder.AddAttribute(23, "role", "dialog");
			__builder.AddAttribute(24, "aria-label", "New: let others watch this game");
			__builder.AddAttribute(25, "style", _panelStyle);
			__builder.AddMarkupContent(26, "<div class=\"callout__title t-label\">New: let anyone watch</div>\n            ");
			__builder.AddMarkupContent(27, "<p class=\"callout__body\">\n                List this game under Watch live and anyone on the Play page can watch it,\n                cards in hand included. You can turn it off again from this chip.\n            </p>\n            ");
			__builder.OpenElement(28, "div");
			__builder.AddAttribute(29, "class", "watch__foot");
			__builder.OpenComponent<Button>(30);
			__builder.AddComponentParameter(31, "Size", "sm");
			__builder.AddComponentParameter(32, "Weight", "primary");
			__builder.AddComponentParameter(33, "Icon", "eye");
			__builder.AddComponentParameter(34, "OnClick", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)TipListIt)));
			__builder.AddAttribute(35, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(36, "List this game");
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(37, "\n                ");
			__builder.OpenComponent<Button>(38);
			__builder.AddComponentParameter(39, "Size", "sm");
			__builder.AddComponentParameter(40, "Weight", "quiet");
			__builder.AddComponentParameter(41, "OnClick", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)TipDismiss)));
			__builder.AddAttribute(42, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(43, "Not now");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (_open)
		{
			__builder.OpenElement(44, "div");
			__builder.AddAttribute(45, "class", "callout watch__panel");
			__builder.AddAttribute(46, "role", "dialog");
			__builder.AddAttribute(47, "aria-label", "Watch this game");
			__builder.AddAttribute(48, "style", _panelStyle);
			__builder.OpenElement(49, "div");
			__builder.AddAttribute(50, "class", "callout__title t-label");
			__builder.AddContent(51, IsSpectator ? "You are watching" : "Invite someone to watch");
			__builder.CloseElement();
			__builder.AddMarkupContent(52, "\n\n            ");
			__builder.AddMarkupContent(53, "<p class=\"callout__body\">\n                Anyone with this link watches the board live. They see the whole table,\n                cards in hand included, and they cannot touch the game.\n            </p>");
			if (!IsSpectator)
			{
				__builder.OpenElement(54, "label");
				__builder.AddAttribute(55, "class", "watch__public");
				__builder.OpenElement(56, "input");
				__builder.AddAttribute(57, "type", "checkbox");
				__builder.AddAttribute(58, "checked", Listed);
				__builder.AddAttribute(59, "disabled", _savingPublic);
				__builder.AddAttribute(60, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)PublicToggled));
				__builder.CloseElement();
				__builder.AddMarkupContent(61, "\n                    ");
				__builder.AddMarkupContent(62, "<span>\n                        List this game under Watch live\n                        <span class=\"t-tiny t-ink-3\">Anyone on the Play page can find it and watch. Off unless you turn it on.</span></span>");
				__builder.CloseElement();
			}
			__builder.OpenElement(63, "div");
			__builder.AddAttribute(64, "class", "watch__link");
			__builder.OpenElement(65, "input");
			__builder.AddAttribute(66, "class", "watch__url");
			__builder.AddAttribute(67, "readonly");
			__builder.AddAttribute(68, "value", Link);
			__builder.AddAttribute(69, "onfocus", EventCallback.Factory.Create<FocusEventArgs>((object)this, (Func<Task>)SelectAll));
			__builder.AddElementReferenceCapture(70, (ElementReference __value) =>
			{
				_url = __value;
			});
			__builder.CloseElement();
			__builder.AddMarkupContent(71, "\n                ");
			__builder.OpenComponent<Button>(72);
			__builder.AddComponentParameter(73, "Size", "sm");
			__builder.AddComponentParameter(74, "Weight", "primary");
			__builder.AddComponentParameter(75, "Icon", "copy");
			__builder.AddComponentParameter(76, "OnClick", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Copy)));
			__builder.AddAttribute(77, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(78, _copied ? "Copied" : "Copy link");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
			if (Spectators.SpectatorCount > 0)
			{
				__builder.OpenElement(79, "div");
				__builder.AddAttribute(80, "class", "watch__who");
				__builder.AddMarkupContent(81, "<div class=\"t-label\">Watching now</div>\n                    ");
				__builder.OpenElement(82, "ul");
				__builder.AddAttribute(83, "class", "watch__list");
				foreach (SpectatorInfo spectator in Spectators.Spectators)
				{
					__builder.OpenElement(84, "li");
					__builder.OpenComponent<Glyph>(85);
					__builder.AddComponentParameter(86, "Name", "eye");
					__builder.AddComponentParameter(87, "Size", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(12));
					__builder.CloseComponent();
					__builder.AddContent(88, " ");
					__builder.AddContent(89, spectator.Name);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(90, "div");
			__builder.AddAttribute(91, "class", "watch__foot");
			__builder.OpenComponent<Button>(92);
			__builder.AddComponentParameter(93, "Size", "sm");
			__builder.AddComponentParameter(94, "Icon", "chat");
			__builder.AddComponentParameter(95, "OnClick", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)OpenChat)));
			__builder.AddComponentParameter(96, "Disabled", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(Busy));
			__builder.AddComponentParameter(97, "Title", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(Busy ? "The chat is in the log rail. Answer the prompt first" : null));
			__builder.AddAttribute(98, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(99, (Chat.Unread > 0) ? $"Chat ({Chat.Unread})" : "Chat");
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(100, "\n                ");
			__builder.OpenComponent<Button>(101);
			__builder.AddComponentParameter(102, "Size", "sm");
			__builder.AddComponentParameter(103, "Weight", "quiet");
			__builder.AddComponentParameter(104, "OnClick", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)Close)));
			__builder.AddAttribute(105, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(106, "Done");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}

	protected override void OnInitialized()
	{
		Spectators.OnSpectatorStateChanged += Refresh;
		Chat.OnChanged += Refresh;
	}

	private void Refresh()
	{
		InvokeAsync((Action)StateHasChanged);
	}

	protected override void OnParametersSet()
	{
		if (_publicOverride == IsPublic)
		{
			_publicOverride = null;
		}
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (_preferenceChecked || IsSpectator || string.IsNullOrEmpty(GameId))
		{
			return;
		}
		_preferenceChecked = true;
		await MaybeShowTipAsync();
		try
		{
			if (await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc.watch.applied." + GameId }) == null)
			{
				string pref = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc.watch.listMyGames" });
				await JS.InvokeVoidAsync("localStorage.setItem", "mc.watch.applied." + GameId, "1");
				if (pref == "on" && !IsPublic)
				{
					await SetPublic(on: true);
				}
			}
		}
		catch
		{
		}
	}

	private async Task MaybeShowTipAsync()
	{
		if (!PromoWindow || IsPublic)
		{
			return;
		}
		try
		{
			if (await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc.watch.tipSeen" }) != null || await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc.watch.listMyGames" }) == "on")
			{
				return;
			}
		}
		catch
		{
			return;
		}
		await PositionAsync();
		_tipOpen = true;
		StateHasChanged();
	}

	private async Task TipSeen()
	{
		_tipOpen = false;
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "mc.watch.tipSeen", "1");
		}
		catch
		{
		}
	}

	private async Task TipListIt()
	{
		await TipSeen();
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "mc.watch.applied." + GameId, "1");
		}
		catch
		{
		}
		await SetPublic(on: true);
	}

	private Task TipDismiss()
	{
		return TipSeen();
	}

	private async Task PublicToggled(ChangeEventArgs e)
	{
		object value = e.Value;
		bool flag = default;
		int num;
		if (value is bool)
		{
			flag = (bool)value;
			num = 1;
		}
		else
		{
			num = 0;
		}
		bool on = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "mc.watch.applied." + GameId, "1");
		}
		catch
		{
		}
		await SetPublic(on);
	}

	private async Task SetPublic(bool on)
	{
		_savingPublic = true;
		_publicOverride = on;
		StateHasChanged();
		if (!(await GameApi.SetGameVisibilityAsync(GameId, on)).HasValue)
		{
			_publicOverride = null;
		}
		_savingPublic = false;
		StateHasChanged();
	}

	private async Task Toggle()
	{
		if (_tipOpen)
		{
			await TipSeen();
		}
		_open = !_open;
		_copied = false;
		if (_open)
		{
			await PositionAsync();
		}
	}

	private void Close()
	{
		_open = false;
	}

	private async Task PositionAsync()
	{
		_ = 1;
		try
		{
			PeekRect r = await JSRuntimeExtensions.InvokeAsync<PeekRect>(JS, "mcUi.rectOf", new object[1] { _chip });
			double num = await JSRuntimeExtensions.InvokeAsync<double>(JS, "mcUi.viewportWidth", Array.Empty<object>());
			if (r != null && !(r.W <= 0.0) && !(num <= 0.0))
			{
				double num2 = Math.Min(320.0, num - 16.0);
				double num3 = Math.Min(r.X + r.W - num2, num - num2 - 8.0);
				if (num3 < 8.0)
				{
					num3 = 8.0;
				}
				double value = Math.Clamp(num3 + num2 - (r.X + r.W / 2.0) - 5.0, 8.0, num2 - 18.0);
				Watchers watchers = this;
				IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
				DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(66, 4, invariantCulture);
				handler.AppendLiteral("position:fixed;top:");
				handler.AppendFormatted(r.Y + r.H + 8.0, "0");
				handler.AppendLiteral("px;left:");
				handler.AppendFormatted(num3, "0");
				handler.AppendLiteral("px;right:auto;width:");
				handler.AppendFormatted(num2, "0");
				handler.AppendLiteral("px;--watch-arrow:");
				handler.AppendFormatted(value, "0");
				handler.AppendLiteral("px");
				watchers._panelStyle = string.Create(invariantCulture, ref handler);
			}
		}
		catch
		{
			_panelStyle = null;
		}
	}

	private async Task OpenChat()
	{
		_open = false;
		await OnOpenChat.InvokeAsync();
	}

	private async Task Copy()
	{
		try
		{
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", Link);
			_copied = true;
		}
		catch
		{
			_copied = false;
			try
			{
				await _url.FocusAsync();
			}
			catch
			{
			}
		}
	}

	private async Task SelectAll()
	{
		try
		{
			await JS.InvokeVoidAsync("mcUi.selectAll", _url);
		}
		catch
		{
		}
	}

	public void Dispose()
	{
		Spectators.OnSpectatorStateChanged -= Refresh;
		Chat.OnChanged -= Refresh;
	}
}
