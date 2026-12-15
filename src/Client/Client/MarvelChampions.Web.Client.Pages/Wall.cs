using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Components.Wall;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using __Blazor.MarvelChampions.Web.Client.Pages.Wall;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/wall")]
[Route("/wall/{OwnerId}")]
public class Wall : ComponentBase
{
	private AltArtWallDto? wall;

	private List<AltArtSquareDto>? moment;

	private bool loaded;

	private bool isAuthenticated;

	private string? userId;

	private string? loadError;

	private string filter = "all";

	private readonly CardPeek _peek = new CardPeek();

	private string? _loadedOwner;

	[Parameter]
	public string? OwnerId { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "The Wall - Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Play");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.OpenElement(17, "header");
		__builder.AddAttribute(18, "class", "cyc__head");
		__builder.OpenElement(19, "div");
		__builder.OpenElement(20, "div");
		__builder.AddAttribute(21, "class", "page__eyebrow");
		AltArtWallDto? altArtWallDto = wall;
		__builder.AddContent(22, (altArtWallDto != null && !altArtWallDto.IsOwn && wall.OwnerName != null) ? (wall.OwnerName + "'s wall") : "Alternate art");
		__builder.CloseElement();
		__builder.AddMarkupContent(23, "\n        ");
		__builder.AddMarkupContent(24, "<h1 class=\"page__title\">The Wall</h1>");
		__builder.CloseElement();
		if (wall != null)
		{
			__builder.OpenElement(25, "div");
			__builder.AddAttribute(26, "class", "cyc__score");
			__builder.OpenElement(27, "span");
			__builder.AddAttribute(28, "class", "t-num t-num--xl");
			__builder.AddContent(29, wall.UnlockedCount);
			__builder.CloseElement();
			__builder.AddMarkupContent(30, "\n          ");
			__builder.OpenElement(31, "span");
			__builder.AddAttribute(32, "class", "t-label");
			__builder.AddContent(33, "of ");
			__builder.AddContent(34, wall.TotalCount);
			__builder.AddMarkupContent(35, "<br>squares lit");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (!loaded)
		{
			__builder.AddMarkupContent(36, "<p class=\"t-prose t-ink-3\">Loading the wall…</p>");
		}
		else if (wall == null)
		{
			if (!isAuthenticated && string.IsNullOrEmpty(OwnerId))
			{
				__builder.AddMarkupContent(37, "<p class=\"t-prose\">The wall is kept on your account: every square you earn stays earned.</p>\n        ");
				__builder.OpenElement(38, "div");
				__builder.AddAttribute(39, "style", "margin-top:var(--s-4)");
				__builder.OpenComponent<Button>(40);
				__builder.AddComponentParameter(41, "Href", "/login");
				__builder.AddComponentParameter(42, "Weight", "primary");
				__builder.AddAttribute(43, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(44, "Sign in");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(45, "p");
				__builder.AddAttribute(46, "class", "t-prose t-danger");
				__builder.AddContent(47, loadError ?? "Could not load this wall.");
				__builder.CloseElement();
			}
		}
		else
		{
			__builder.AddMarkupContent(48, "<p class=\"t-prose t-ink-2 wall__lede\">\n        One alternate art for every hero and villain, plus the full-art aspect cards. Win on Expert while pulling off that card's feat, and the art is yours.\n        Switch it on or off per card, or all at once, any time.\n      </p>");
			__builder.OpenElement(49, "div");
			__builder.AddAttribute(50, "class", "wall__bar");
			__builder.OpenElement(51, "label");
			__builder.AddAttribute(52, "class", "wall__only t-small");
			__builder.AddMarkupContent(53, "\n          Show\n          ");
			__builder.OpenElement(54, "select");
			__builder.AddAttribute(55, "class", "wall__filter");
			__builder.AddAttribute(56, "value", BindConverter.FormatValue(filter));
			__builder.AddAttribute(57, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				filter = __value;
			}, filter));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(58, "option");
			__builder.AddAttribute(59, "value", "all");
			__builder.AddContent(60, "All squares");
			__builder.CloseElement();
			__builder.AddMarkupContent(61, "\n            ");
			__builder.OpenElement(62, "option");
			__builder.AddAttribute(63, "value", "earned");
			__builder.AddContent(64, "Earned");
			__builder.CloseElement();
			__builder.AddMarkupContent(65, "\n            ");
			__builder.OpenElement(66, "option");
			__builder.AddAttribute(67, "value", "recent");
			__builder.AddContent(68, "Recently earned");
			__builder.CloseElement();
			if (wall.IsOwn)
			{
				__builder.OpenElement(69, "option");
				__builder.AddAttribute(70, "value", "on");
				__builder.AddContent(71, "Earned, switched on");
				__builder.CloseElement();
				__builder.AddMarkupContent(72, "\n              ");
				__builder.OpenElement(73, "option");
				__builder.AddAttribute(74, "value", "off");
				__builder.AddContent(75, "Earned, switched off");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			if (wall.IsOwn && wall.Squares.Any((AltArtSquareDto s) => s.Unlocked))
			{
				bool anyOn = wall.Squares.Any((AltArtSquareDto s) => s.Unlocked && s.Enabled);
				__builder.OpenComponent<Button>(76);
				__builder.AddComponentParameter(77, "Weight", "quiet");
				__builder.AddComponentParameter(78, "Size", "sm");
				__builder.AddComponentParameter(79, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ToggleAll(!anyOn))));
				__builder.AddAttribute(80, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(81, anyOn ? "Switch all art off" : "Switch all art on");
				}));
				__builder.CloseComponent();
			}
			if (wall.IsOwn)
			{
				__builder.OpenComponent<Button>(82);
				__builder.AddComponentParameter(83, "Weight", "quiet");
				__builder.AddComponentParameter(84, "Size", "sm");
				__builder.AddComponentParameter(85, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ShareWall)));
				__builder.AddAttribute(86, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(87, "Share your wall");
				}));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			TypeInference.CreateCascadingValue_0(__builder, 88, 89, _peek, 90, __arg1: true, 91, (RenderTreeBuilder renderTreeBuilder) =>
			{
				if (filter == "recent")
				{
					List<AltArtSquareDto> list2 = (from altArtSquareDto in wall.Squares
						where altArtSquareDto.Unlocked
						orderby altArtSquareDto.UnlockedAt ?? DateTime.MinValue descending
						select altArtSquareDto).ToList();
					if (list2.Count > 0)
					{
						renderTreeBuilder.OpenElement(92, "h2");
						renderTreeBuilder.AddAttribute(93, "class", "wall__section");
						renderTreeBuilder.AddMarkupContent(94, "<span class=\"t-label\">Earned, newest first</span>\n              ");
						renderTreeBuilder.OpenElement(95, "span");
						renderTreeBuilder.AddAttribute(96, "class", "t-small t-ink-3");
						renderTreeBuilder.AddContent(97, list2.Count);
						renderTreeBuilder.AddContent(98, " of ");
						renderTreeBuilder.AddContent(99, wall.Squares.Count);
						renderTreeBuilder.AddContent(100, " lit");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(101, "\n            ");
						renderTreeBuilder.OpenElement(102, "div");
						renderTreeBuilder.AddAttribute(103, "class", "wall");
						foreach (AltArtSquareDto s in list2)
						{
							renderTreeBuilder.OpenComponent<WallTile>(104);
							renderTreeBuilder.AddComponentParameter(105, "Square", RuntimeHelpers.TypeCheck(s));
							renderTreeBuilder.AddComponentParameter(106, "CanToggle", RuntimeHelpers.TypeCheck(wall.IsOwn));
							renderTreeBuilder.AddComponentParameter(107, "OnToggle", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool on) => Toggle(s, on))));
							renderTreeBuilder.CloseComponent();
						}
						renderTreeBuilder.CloseElement();
					}
				}
				else
				{
					string[] array = new string[5] { "hero", "villain", "card", "encounter", "campaign" };
					foreach (string kind in array)
					{
						List<AltArtSquareDto> list3 = wall.Squares.Where((AltArtSquareDto altArtSquareDto) => altArtSquareDto.Kind == kind && Shown(altArtSquareDto)).ToList();
						if (list3.Count != 0)
						{
							renderTreeBuilder.OpenElement(108, "h2");
							renderTreeBuilder.AddAttribute(109, "class", "wall__section");
							renderTreeBuilder.OpenElement(110, "span");
							renderTreeBuilder.AddAttribute(111, "class", "t-label");
							renderTreeBuilder.AddContent(112, KindLabel(kind));
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(113, "\n            ");
							renderTreeBuilder.OpenElement(114, "span");
							renderTreeBuilder.AddAttribute(115, "class", "t-small t-ink-3");
							renderTreeBuilder.AddContent(116, Count(kind));
							renderTreeBuilder.AddContent(117, " of ");
							renderTreeBuilder.AddContent(118, Total(kind));
							renderTreeBuilder.AddContent(119, " lit");
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(120, "\n          ");
							renderTreeBuilder.OpenElement(121, "div");
							renderTreeBuilder.AddAttribute(122, "class", "wall");
							foreach (AltArtSquareDto s2 in list3)
							{
								renderTreeBuilder.OpenComponent<WallTile>(123);
								renderTreeBuilder.AddComponentParameter(124, "Square", RuntimeHelpers.TypeCheck(s2));
								renderTreeBuilder.AddComponentParameter(125, "CanToggle", RuntimeHelpers.TypeCheck(wall.IsOwn));
								renderTreeBuilder.AddComponentParameter(126, "OnToggle", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool on) => Toggle(s2, on))));
								renderTreeBuilder.CloseComponent();
							}
							renderTreeBuilder.CloseElement();
						}
					}
				}
			});
			if (!wall.Squares.Any(Shown))
			{
				__builder.OpenElement(127, "p");
				__builder.AddAttribute(128, "class", "t-prose t-ink-3");
				string text = filter;
				string textContent;
				if (text == "on")
				{
					textContent = "No art switched on yet.";
				}
				else
				{
					textContent = ((!(text == "off")) ? "No squares earned yet." : "Every earned art is switched on.");
				}
				__builder.AddContent(129, textContent);
				__builder.CloseElement();
			}
			__builder.OpenElement(130, "p");
			__builder.AddAttribute(131, "class", "t-small t-ink-3 wall__foot");
			__builder.AddMarkupContent(132, "\n        Rarity is the share of the ");
			__builder.AddContent(133, wall.PlayerBase);
			__builder.AddMarkupContent(134, " accounts with a completed game that hold the square.\n        ");
			__builder.AddContent(135, wall.Squares.Count((AltArtSquareDto s) => s.Hidden));
			__builder.AddMarkupContent(136, " squares are hidden until someone earns them.\n      ");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(137, "\n\n");
		__builder.OpenComponent<Peek>(138);
		__builder.AddComponentParameter(139, "State", RuntimeHelpers.TypeCheck(_peek));
		__builder.CloseComponent();
		AltArtWallDto? altArtWallDto2 = wall;
		if (altArtWallDto2 != null && altArtWallDto2.IsOwn)
		{
			List<AltArtSquareDto> list = moment;
			if (list != null && list.Count > 0)
			{
				__builder.OpenComponent<WallMoment>(140);
				__builder.AddComponentParameter(141, "Squares", RuntimeHelpers.TypeCheck(moment));
				__builder.AddComponentParameter(142, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)CloseMoment)));
				__builder.CloseComponent();
			}
		}
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			AuthenticationState authenticationState = await AuthState.GetAuthenticationStateAsync();
			Wall wall = this;
			ClaimsPrincipal user = authenticationState.User;
			wall.isAuthenticated = user != null && user.Identity?.IsAuthenticated == true;
			userId = authenticationState.User?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;
		}
		catch
		{
		}
		await LoadAsync();
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (!firstRender)
		{
			return;
		}
		try
		{
			CardPeek peek = _peek;
			peek.Viewport = await JSRuntimeExtensions.InvokeAsync<double>(JS, "mcUi.viewportWidth", Array.Empty<object>());
		}
		catch
		{
		}
	}

	protected override async Task OnParametersSetAsync()
	{
		if (loaded && _loadedOwner != OwnerId)
		{
			await LoadAsync();
		}
	}

	private async Task LoadAsync()
	{
		loaded = false;
		wall = null;
		loadError = null;
		_loadedOwner = OwnerId;
		try
		{
			if (!string.IsNullOrEmpty(OwnerId))
			{
				HttpResponseMessage httpResponseMessage = await Http.GetAsync("api/altart/wall/" + OwnerId);
				if (httpResponseMessage.IsSuccessStatusCode)
				{
					wall = await httpResponseMessage.Content.ReadFromJsonAsync<AltArtWallDto>();
				}
				else
				{
					loadError = ((httpResponseMessage.StatusCode == HttpStatusCode.NotFound) ? "This player's wall is not public." : "Could not load this wall.");
				}
			}
			else if (isAuthenticated)
			{
				wall = await Http.GetFromJsonAsync<AltArtWallDto>("api/altart/wall");
			}
			if ((wall?.IsOwn ?? false) && wall.Unseen.Count > 0)
			{
				moment = wall.Unseen.ToList();
			}
		}
		catch (Exception ex)
		{
			loadError = ex.Message;
		}
		loaded = true;
	}

	private static string KindLabel(string kind)
	{
		return kind switch
		{
			"hero" => "Heroes",
			"villain" => "Villains",
			"card" => "Aspect cards",
			"encounter" => "Encounter cards",
			_ => "Campaigns",
		};
	}

	private bool Shown(AltArtSquareDto s)
	{
		switch (filter)
		{
		case "earned":
		case "recent":
			return s.Unlocked;
		case "on":
			return s.Unlocked && s.Enabled;
		case "off":
			return s.Unlocked && !s.Enabled;
		default:
			return true;
		}
	}

	private int Count(string kind)
	{
		return wall?.Squares.Count((AltArtSquareDto s) => s.Kind == kind && s.Unlocked) ?? 0;
	}

	private int Total(string kind)
	{
		return wall?.Squares.Count((AltArtSquareDto s) => s.Kind == kind) ?? 0;
	}

	private async Task Toggle(AltArtSquareDto square, bool on)
	{
		square.Enabled = on;
		try
		{
			await Http.PostAsJsonAsync("api/altart/toggle", new AltArtToggleRequest
			{
				SquareId = square.Id,
				Enabled = on
			});
		}
		catch
		{
			square.Enabled = !on;
			ToastService.ShowWarning("That switch did not save. Try again.", "The Wall");
		}
	}

	private async Task ToggleAll(bool on)
	{
		if (wall == null)
		{
			return;
		}
		List<AltArtSquareDto> changed = wall.Squares.Where((AltArtSquareDto s) => s.Unlocked && s.Enabled != on).ToList();
		foreach (AltArtSquareDto item in changed)
		{
			item.Enabled = on;
		}
		try
		{
			(await Http.PostAsJsonAsync("api/altart/toggle-all", new AltArtToggleAllRequest
			{
				Enabled = on
			})).EnsureSuccessStatusCode();
		}
		catch
		{
			foreach (AltArtSquareDto item2 in changed)
			{
				item2.Enabled = !on;
			}
			ToastService.ShowWarning("That switch did not save. Try again.", "The Wall");
		}
	}

	private async Task CloseMoment()
	{
		List<string> value = moment?.Select((AltArtSquareDto s) => s.Id).ToList() ?? new List<string>();
		moment = null;
		try
		{
			await Http.PostAsJsonAsync("api/altart/seen", value);
		}
		catch
		{
		}
	}

	private async Task ShareWall()
	{
		if (string.IsNullOrEmpty(userId))
		{
			return;
		}
		string url = Navigation.ToAbsoluteUri("/wall/" + userId).ToString();
		try
		{
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", url);
			ToastService.ShowSuccess("Link copied. It opens for anyone while your profile is public.", "The Wall");
		}
		catch
		{
			ToastService.ShowInfo(url, "Your wall's link");
		}
	}
}
