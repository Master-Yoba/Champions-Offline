using System;
using System.Net.Http;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components;

public class AuthMenu : ComponentBase
{
	private bool loading = true;

	private bool isAuthenticated;

	private bool isAdmin;

	private string displayName = "";

	private bool menuOpen;

	private bool signingOut;

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "auth-menu " + (menuOpen ? "open" : ""));
		if (loading)
		{
			__builder.AddMarkupContent(2, "<div class=\"auth-chip loading\">…</div>");
		}
		else if (isAuthenticated)
		{
			__builder.OpenElement(3, "button");
			__builder.AddAttribute(4, "class", "auth-chip user");
			__builder.AddAttribute(5, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleMenu));
			__builder.AddAttribute(6, "title", "Account menu");
			__builder.OpenElement(7, "span");
			__builder.AddAttribute(8, "class", "auth-avatar");
			__builder.AddContent(9, Initials(displayName));
			__builder.CloseElement();
			__builder.AddMarkupContent(10, "\n            ");
			__builder.OpenElement(11, "span");
			__builder.AddAttribute(12, "class", "auth-name");
			__builder.AddContent(13, displayName);
			__builder.CloseElement();
			__builder.AddMarkupContent(14, "\n            ");
			__builder.AddMarkupContent(15, "<span class=\"auth-caret\">▾</span>");
			__builder.CloseElement();
			if (menuOpen)
			{
				__builder.OpenElement(16, "div");
				__builder.AddAttribute(17, "class", "auth-backdrop");
				__builder.AddAttribute(18, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
				__builder.CloseElement();
				__builder.AddMarkupContent(19, "\n            ");
				__builder.OpenElement(20, "div");
				__builder.AddAttribute(21, "class", "auth-dropdown");
				__builder.AddEventStopPropagationAttribute(22, "onclick", value: true);
				__builder.OpenElement(23, "a");
				__builder.AddAttribute(24, "class", "auth-item");
				__builder.AddAttribute(25, "href", "/profile/edit");
				__builder.AddAttribute(26, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
				__builder.AddContent(27, "Profile");
				__builder.CloseElement();
				__builder.AddMarkupContent(28, "\n                ");
				__builder.OpenElement(29, "a");
				__builder.AddAttribute(30, "class", "auth-item");
				__builder.AddAttribute(31, "href", "/records");
				__builder.AddAttribute(32, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
				__builder.AddContent(33, "My records");
				__builder.CloseElement();
				__builder.AddMarkupContent(34, "\n                ");
				__builder.OpenElement(35, "a");
				__builder.AddAttribute(36, "class", "auth-item");
				__builder.AddAttribute(37, "href", "/reports");
				__builder.AddAttribute(38, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
				__builder.AddContent(39, "My reports");
				__builder.CloseElement();
				__builder.AddMarkupContent(40, "\n                ");
				__builder.OpenElement(41, "a");
				__builder.AddAttribute(42, "class", "auth-item");
				__builder.AddAttribute(43, "href", "/creators/mine");
				__builder.AddAttribute(44, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
				__builder.AddContent(45, "My submissions");
				__builder.CloseElement();
				if (isAdmin)
				{
					__builder.OpenElement(46, "a");
					__builder.AddAttribute(47, "class", "auth-item admin");
					__builder.AddAttribute(48, "href", "/playtest");
					__builder.AddAttribute(49, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
					__builder.AddContent(50, "Playtest");
					__builder.CloseElement();
					__builder.AddMarkupContent(51, "\n                    ");
					__builder.OpenElement(52, "a");
					__builder.AddAttribute(53, "class", "auth-item admin");
					__builder.AddAttribute(54, "href", "/admin/feedback");
					__builder.AddAttribute(55, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
					__builder.AddContent(56, "Feedback");
					__builder.CloseElement();
					__builder.AddMarkupContent(57, "\n                    ");
					__builder.OpenElement(58, "a");
					__builder.AddAttribute(59, "class", "auth-item admin");
					__builder.AddAttribute(60, "href", "/admin/rules");
					__builder.AddAttribute(61, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
					__builder.AddContent(62, "Rules coverage");
					__builder.CloseElement();
					__builder.AddMarkupContent(63, "\n                    ");
					__builder.OpenElement(64, "a");
					__builder.AddAttribute(65, "class", "auth-item admin");
					__builder.AddAttribute(66, "href", "/admin/leagues");
					__builder.AddAttribute(67, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
					__builder.AddContent(68, "Leagues");
					__builder.CloseElement();
					__builder.AddMarkupContent(69, "\n                    ");
					__builder.OpenElement(70, "a");
					__builder.AddAttribute(71, "class", "auth-item admin");
					__builder.AddAttribute(72, "href", "/admin/randomizer");
					__builder.AddAttribute(73, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
					__builder.AddContent(74, "Randomizer");
					__builder.CloseElement();
					__builder.AddMarkupContent(75, "\n                    ");
					__builder.OpenElement(76, "a");
					__builder.AddAttribute(77, "class", "auth-item admin");
					__builder.AddAttribute(78, "href", "/admin/precons");
					__builder.AddAttribute(79, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
					__builder.AddContent(80, "Precons");
					__builder.CloseElement();
					__builder.AddMarkupContent(81, "\n                    ");
					__builder.OpenElement(82, "a");
					__builder.AddAttribute(83, "class", "auth-item admin");
					__builder.AddAttribute(84, "href", "/admin/decks-by-date");
					__builder.AddAttribute(85, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
					__builder.AddContent(86, "Deck of the Day");
					__builder.CloseElement();
					__builder.AddMarkupContent(87, "\n                    ");
					__builder.OpenElement(88, "a");
					__builder.AddAttribute(89, "class", "auth-item admin");
					__builder.AddAttribute(90, "href", "/admin/users");
					__builder.AddAttribute(91, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
					__builder.AddContent(92, "Users");
					__builder.CloseElement();
					__builder.AddMarkupContent(93, "\n                    ");
					__builder.OpenElement(94, "a");
					__builder.AddAttribute(95, "class", "auth-item admin");
					__builder.AddAttribute(96, "href", "/admin/users/games");
					__builder.AddAttribute(97, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
					__builder.AddContent(98, "Games by user");
					__builder.CloseElement();
					__builder.AddMarkupContent(99, "\n                    ");
					__builder.OpenElement(100, "a");
					__builder.AddAttribute(101, "class", "auth-item admin");
					__builder.AddAttribute(102, "href", "/admin/submissions");
					__builder.AddAttribute(103, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
					__builder.AddContent(104, "Submissions");
					__builder.CloseElement();
					__builder.AddMarkupContent(105, "\n                    ");
					__builder.OpenElement(106, "a");
					__builder.AddAttribute(107, "class", "auth-item admin");
					__builder.AddAttribute(108, "href", "/admin/release-track");
					__builder.AddAttribute(109, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
					__builder.AddContent(110, "Release track");
					__builder.CloseElement();
					__builder.AddMarkupContent(111, "\n                    ");
					__builder.OpenElement(112, "a");
					__builder.AddAttribute(113, "class", "auth-item admin");
					__builder.AddAttribute(114, "href", "/admin/stats");
					__builder.AddAttribute(115, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
					__builder.AddContent(116, "Game stats");
					__builder.CloseElement();
					__builder.AddMarkupContent(117, "\n                    ");
					__builder.OpenElement(118, "a");
					__builder.AddAttribute(119, "class", "auth-item admin");
					__builder.AddAttribute(120, "href", "/admin/matchup");
					__builder.AddAttribute(121, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseMenu));
					__builder.AddContent(122, "Matchup image");
					__builder.CloseElement();
				}
				__builder.OpenElement(123, "button");
				__builder.AddAttribute(124, "class", "auth-item danger");
				__builder.AddAttribute(125, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)HandleSignOut));
				__builder.AddAttribute(126, "disabled", signingOut);
				__builder.AddContent(127, signingOut ? "Signing out…" : "Sign out");
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		else
		{
			__builder.AddMarkupContent(128, "<a class=\"auth-chip signin\" href=\"/login\">Sign in</a>");
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(129, "\n\n");
		__builder.AddMarkupContent(130, "<style>\n    .auth-menu { position: fixed; top: 0.85rem; right: 0.85rem; z-index: 200; font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', sans-serif; }\n\n    .auth-chip { display: inline-flex; align-items: center; gap: 0.5rem; padding: 0.4rem 0.75rem; background: rgba(20,20,20,0.85); backdrop-filter: blur(12px) saturate(180%); border: 1px solid rgba(255,255,255,0.12); border-radius: 100px; color: #f5f5f7; font-size: 0.85rem; font-weight: 600; cursor: pointer; text-decoration: none; transition: background 0.15s, border-color 0.15s; }\n    .auth-chip:hover { background: rgba(40,40,40,0.95); border-color: rgba(255,255,255,0.22); }\n    .auth-chip.signin { color: #60a5fa; }\n    .auth-chip.signin:hover { color: #93c5fd; }\n    .auth-chip.loading { color: #6b6b78; cursor: default; }\n    .auth-chip.user { padding: 0.3rem 0.5rem 0.3rem 0.3rem; }\n\n    .auth-avatar { width: 26px; height: 26px; border-radius: 50%; background: linear-gradient(135deg, #5865F2, #8b5cf6); display: inline-flex; align-items: center; justify-content: center; font-size: 0.7rem; font-weight: 800; color: #fff; flex-shrink: 0; }\n    .auth-name { max-width: 12ch; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }\n    .auth-caret { color: #86868b; font-size: 0.7rem; margin-left: 0.1rem; }\n\n    .auth-backdrop { position: fixed; top: 0; right: 0; bottom: 0; left: 0; z-index: 199; background: transparent; }\n    .auth-dropdown { position: absolute; top: calc(100% + 0.4rem); right: 0; z-index: 201; min-width: 180px; background: rgba(20,20,20,0.96); backdrop-filter: blur(16px) saturate(180%); border: 1px solid rgba(255,255,255,0.14); border-radius: 12px; padding: 0.4rem; box-shadow: 0 12px 40px rgba(0,0,0,0.5); }\n    .auth-item { display: block; width: 100%; box-sizing: border-box; padding: 0.55rem 0.85rem; background: transparent; border: none; color: #f5f5f7; font-size: 0.88rem; font-weight: 500; text-align: left; text-decoration: none; border-radius: 8px; cursor: pointer; font-family: inherit; }\n    .auth-item:hover { background: rgba(255,255,255,0.08); }\n    .auth-item.admin { color: #a78bfa; }\n    .auth-item.admin:hover { background: rgba(167,139,250,0.1); }\n    .auth-item.danger { color: #f87171; margin-top: 0.2rem; border-top: 1px solid rgba(255,255,255,0.06); padding-top: 0.65rem; border-radius: 0 0 8px 8px; }\n    .auth-item.danger:hover { background: rgba(248,113,113,0.1); }\n    .auth-item:disabled { opacity: 0.5; cursor: not-allowed; }\n\n    @media (max-width: 540px) {\n        .auth-menu { top: 0.6rem; right: 0.6rem; }\n        .auth-name { max-width: 8ch; }\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		AuthState.AuthenticationStateChanged += OnAuthChanged;
		await Refresh();
	}

	private async void OnAuthChanged(Task<AuthenticationState> task)
	{
		await Refresh();
		StateHasChanged();
	}

	private async Task Refresh()
	{
		try
		{
			AuthenticationState authenticationState = await AuthState.GetAuthenticationStateAsync();
			isAuthenticated = authenticationState.User?.Identity?.IsAuthenticated == true;
			displayName = authenticationState.User?.Identity?.Name ?? "";
			isAdmin = authenticationState.User?.IsInRole("Admin") ?? false;
		}
		catch
		{
			isAuthenticated = false;
			displayName = "";
			isAdmin = false;
		}
		finally
		{
			loading = false;
		}
	}

	private void ToggleMenu()
	{
		menuOpen = !menuOpen;
	}

	private void CloseMenu()
	{
		menuOpen = false;
	}

	private async Task HandleSignOut()
	{
		signingOut = true;
		try
		{
			await Http.PostAsync("api/auth/logout", null);
		}
		catch
		{
		}
		finally
		{
			signingOut = false;
			menuOpen = false;
			if (AuthState is CustomAuthStateProvider customAuthStateProvider)
			{
				customAuthStateProvider.NotifyAuthenticationStateChanged();
			}
			Navigation.NavigateTo("/test", forceLoad: true);
		}
	}

	private static string Initials(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return "?";
		}
		string[] array = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (array.Length == 1)
		{
			return array[0].Substring(0, Math.Min(2, array[0].Length)).ToUpperInvariant();
		}
		return $"{array[0][0]}{array[^1][0]}".ToUpperInvariant();
	}

	public void Dispose()
	{
		AuthState.AuthenticationStateChanged -= OnAuthChanged;
	}
}
