using System;
using System.Linq;
using System.Net.Http;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class FirstGameModal : ComponentBase
{
	private const string Key = "mc-first-game";

	private static readonly string[] Fan = new string[3] { "01001B", "01001A", "01094" };

	private bool _show;

	private bool _starting;

	private string? _error;

	[Parameter]
	public EventCallback<bool> OnDecided { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (!_show)
		{
			return;
		}
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relmodal");
		__builder.AddAttribute(2, "role", "dialog");
		__builder.AddAttribute(3, "aria-modal", "true");
		__builder.AddAttribute(4, "aria-label", "Learn with Spider-Man against Rhino");
		__builder.AddAttribute(5, "tabindex", "-1");
		__builder.AddAttribute(6, "onkeydown", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)OnKey));
		__builder.OpenElement(7, "div");
		__builder.AddAttribute(8, "class", "relmodal__scrim");
		__builder.AddAttribute(9, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Dismiss));
		__builder.CloseElement();
		__builder.AddMarkupContent(10, "\n        ");
		__builder.OpenElement(11, "div");
		__builder.AddAttribute(12, "class", "relmodal__panel");
		__builder.OpenElement(13, "button");
		__builder.AddAttribute(14, "type", "button");
		__builder.AddAttribute(15, "class", "relmodal__x");
		__builder.AddAttribute(16, "aria-label", "Close");
		__builder.AddAttribute(17, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Dismiss));
		__builder.OpenComponent<Glyph>(18);
		__builder.AddComponentParameter(19, "Name", "close");
		__builder.AddComponentParameter(20, "Size", RuntimeHelpers.TypeCheck(20));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(21, "\n            ");
		__builder.OpenElement(22, "div");
		__builder.AddAttribute(23, "class", "relspot relspot--first");
		__builder.AddMarkupContent(24, "<div class=\"relspot__glow\" aria-hidden=\"true\"></div>\n                ");
		__builder.OpenElement(25, "div");
		__builder.AddAttribute(26, "class", "relspot__fan");
		__builder.AddAttribute(27, "aria-hidden", "true");
		foreach (var (text, num) in Fan.Select((string c, int i) => (c: c, i: i)))
		{
			__builder.OpenElement(28, "img");
			__builder.AddAttribute(29, "class", "relspot__card");
			__builder.AddAttribute(30, "style", "--i:" + num + "; --n:" + Fan.Length);
			__builder.AddAttribute(31, "src", "/images/cards/" + text + ".webp");
			__builder.AddAttribute(32, "alt");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(33, "\n                ");
		__builder.OpenElement(34, "div");
		__builder.AddAttribute(35, "class", "relspot__copy");
		__builder.AddMarkupContent(36, "<div class=\"relspot__eyebrow\">First time here</div>\n                    ");
		__builder.AddMarkupContent(37, "<h2 class=\"relspot__title\">Learn with Spider-Man against Rhino</h2>\n                    ");
		__builder.AddMarkupContent(38, "<p class=\"relspot__lede\">In Marvel Champions you play a hero and try to defeat the villain before their main scheme fills up with threat.</p>\n                    ");
		__builder.AddMarkupContent(39, "<p class=\"relspot__lede relspot__lede--more\">The tutorial is one full game from the Core Set. A coach explains each step the first time it comes up, from paying for a card to the villain's turn.</p>\n                    ");
		__builder.AddMarkupContent(40, "<p class=\"relspot__note\">About 20 minutes. You can hide the coach at any time.</p>");
		if (_error != null)
		{
			__builder.OpenElement(41, "p");
			__builder.AddAttribute(42, "class", "relspot__note");
			__builder.AddAttribute(43, "role", "alert");
			__builder.AddContent(44, _error);
			__builder.CloseElement();
		}
		__builder.OpenElement(45, "div");
		__builder.AddAttribute(46, "class", "relspot__cta");
		__builder.OpenComponent<Button>(47);
		__builder.AddComponentParameter(48, "Weight", "primary");
		__builder.AddComponentParameter(49, "Size", "lg");
		__builder.AddComponentParameter(50, "Class", "relspot__go");
		__builder.AddComponentParameter(51, "Disabled", RuntimeHelpers.TypeCheck(_starting));
		__builder.AddComponentParameter(52, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Start)));
		__builder.AddAttribute(53, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(54, _starting ? "Dealing the cards…" : "Play the tutorial");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(55, "\n                        ");
		__builder.OpenComponent<Button>(56);
		__builder.AddComponentParameter(57, "Size", "lg");
		__builder.AddComponentParameter(58, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Dismiss)));
		__builder.AddAttribute(59, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(60, "I've played before");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			bool show = (_show = await IsNewToGames());
			await OnDecided.InvokeAsync(show);
			if (show)
			{
				StateHasChanged();
			}
		}
	}

	private async Task<bool> IsNewToGames()
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-first-game" });
			if (text != null && text.Length > 0)
			{
				return false;
			}
		}
		catch
		{
			return false;
		}
		try
		{
			ClaimsPrincipal user = (await AuthState.GetAuthenticationStateAsync()).User;
			if (user != null && user.Identity?.IsAuthenticated == true)
			{
				using JsonDocument doc = JsonDocument.Parse(await Http.GetStringAsync("api/games/stats?scope=mine"));
				if (doc.RootElement.TryGetProperty("totalGames", out var value) && value.GetInt32() > 0)
				{
					await Remember();
					return false;
				}
			}
		}
		catch
		{
		}
		return true;
	}

	private async Task Remember()
	{
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "mc-first-game", "done");
		}
		catch
		{
		}
	}

	private async Task Dismiss()
	{
		_show = false;
		await Remember();
		await OnDecided.InvokeAsync(arg: false);
	}

	private Task OnKey(KeyboardEventArgs e)
	{
		if (!(e.Key == "Escape"))
		{
			return Task.CompletedTask;
		}
		return Dismiss();
	}

	private async Task Start()
	{
		if (_starting)
		{
			return;
		}
		_starting = true;
		_error = null;
		GameStateSnapshot state = await GameApi.CreateTutorialGameAsync("rhino");
		if (state == null || string.IsNullOrEmpty(state.GameId))
		{
			_error = "The tutorial didn't start. Try again in a moment.";
			_starting = false;
			return;
		}
		await Remember();
		Navigation.NavigateTo("/game/" + state.GameId);
		if (!Ui.IsV2)
		{
			await Ui.SwitchToAsync("v2");
		}
	}
}
