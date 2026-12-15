using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Layout.V2;

public class V2Account : ComponentBase
{
	private bool _open;

	private bool _busy;

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private NavigationManager Nav { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<AuthorizeView>(0);
		__builder.AddAttribute(1, "Authorized", (RenderFragment<AuthenticationState>)((AuthenticationState context) => (RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.OpenElement(2, "div");
			renderTreeBuilder.AddAttribute(3, "class", "acct");
			renderTreeBuilder.OpenElement(4, "button");
			renderTreeBuilder.AddAttribute(5, "type", "button");
			renderTreeBuilder.AddAttribute(6, "class", "nav__account");
			renderTreeBuilder.AddAttribute(7, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				_open = !_open;
			}));
			renderTreeBuilder.AddAttribute(8, "aria-haspopup", "menu");
			renderTreeBuilder.AddAttribute(9, "aria-expanded", _open);
			renderTreeBuilder.OpenElement(10, "span");
			renderTreeBuilder.AddAttribute(11, "class", "acct__name");
			renderTreeBuilder.AddContent(12, context.User.Identity?.Name);
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(13, "\n                ");
			renderTreeBuilder.AddMarkupContent(14, "<span class=\"acct__caret\" aria-hidden=\"true\">▾</span>");
			renderTreeBuilder.CloseElement();
			if (_open)
			{
				renderTreeBuilder.OpenElement(15, "div");
				renderTreeBuilder.AddAttribute(16, "class", "acct__backdrop");
				renderTreeBuilder.AddAttribute(17, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					_open = false;
				}));
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(18, "\n                ");
				renderTreeBuilder.OpenElement(19, "div");
				renderTreeBuilder.AddAttribute(20, "class", "acct__menu");
				renderTreeBuilder.AddAttribute(21, "role", "menu");
				renderTreeBuilder.OpenElement(22, "a");
				renderTreeBuilder.AddAttribute(23, "class", "acct__item");
				renderTreeBuilder.AddAttribute(24, "role", "menuitem");
				renderTreeBuilder.AddAttribute(25, "href", "/profile/edit");
				renderTreeBuilder.AddAttribute(26, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					_open = false;
				}));
				renderTreeBuilder.AddContent(27, "Profile");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(28, "\n                    ");
				renderTreeBuilder.OpenElement(29, "a");
				renderTreeBuilder.AddAttribute(30, "class", "acct__item");
				renderTreeBuilder.AddAttribute(31, "role", "menuitem");
				renderTreeBuilder.AddAttribute(32, "href", "/records");
				renderTreeBuilder.AddAttribute(33, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					_open = false;
				}));
				renderTreeBuilder.AddContent(34, "My records");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(35, "\n                    ");
				renderTreeBuilder.OpenElement(36, "a");
				renderTreeBuilder.AddAttribute(37, "class", "acct__item");
				renderTreeBuilder.AddAttribute(38, "role", "menuitem");
				renderTreeBuilder.AddAttribute(39, "href", "/history");
				renderTreeBuilder.AddAttribute(40, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					_open = false;
				}));
				renderTreeBuilder.AddContent(41, "History");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(42, "\n                    ");
				renderTreeBuilder.OpenElement(43, "a");
				renderTreeBuilder.AddAttribute(44, "class", "acct__item");
				renderTreeBuilder.AddAttribute(45, "role", "menuitem");
				renderTreeBuilder.AddAttribute(46, "href", "/reports");
				renderTreeBuilder.AddAttribute(47, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					_open = false;
				}));
				renderTreeBuilder.AddContent(48, "My reports");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(49, "\n                    ");
				renderTreeBuilder.OpenElement(50, "a");
				renderTreeBuilder.AddAttribute(51, "class", "acct__item");
				renderTreeBuilder.AddAttribute(52, "role", "menuitem");
				renderTreeBuilder.AddAttribute(53, "href", "/creators/mine");
				renderTreeBuilder.AddAttribute(54, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					_open = false;
				}));
				renderTreeBuilder.AddContent(55, "My submissions");
				renderTreeBuilder.CloseElement();
				if (context.User.IsInRole("Admin"))
				{
					renderTreeBuilder.AddMarkupContent(56, "<span class=\"acct__group t-label\" aria-hidden=\"true\">Admin</span>\n                        ");
					renderTreeBuilder.OpenElement(57, "a");
					renderTreeBuilder.AddAttribute(58, "class", "acct__item");
					renderTreeBuilder.AddAttribute(59, "role", "menuitem");
					renderTreeBuilder.AddAttribute(60, "href", "/playtest");
					renderTreeBuilder.AddAttribute(61, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_open = false;
					}));
					renderTreeBuilder.AddContent(62, "Playtest");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(63, "\n                        ");
					renderTreeBuilder.OpenElement(64, "a");
					renderTreeBuilder.AddAttribute(65, "class", "acct__item");
					renderTreeBuilder.AddAttribute(66, "role", "menuitem");
					renderTreeBuilder.AddAttribute(67, "href", "/admin/feedback");
					renderTreeBuilder.AddAttribute(68, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_open = false;
					}));
					renderTreeBuilder.AddContent(69, "Feedback");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(70, "\n                        ");
					renderTreeBuilder.OpenElement(71, "a");
					renderTreeBuilder.AddAttribute(72, "class", "acct__item");
					renderTreeBuilder.AddAttribute(73, "role", "menuitem");
					renderTreeBuilder.AddAttribute(74, "href", "/admin/rules");
					renderTreeBuilder.AddAttribute(75, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_open = false;
					}));
					renderTreeBuilder.AddContent(76, "Rules coverage");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(77, "\n                        ");
					renderTreeBuilder.OpenElement(78, "a");
					renderTreeBuilder.AddAttribute(79, "class", "acct__item");
					renderTreeBuilder.AddAttribute(80, "role", "menuitem");
					renderTreeBuilder.AddAttribute(81, "href", "/admin/leagues");
					renderTreeBuilder.AddAttribute(82, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_open = false;
					}));
					renderTreeBuilder.AddContent(83, "Leagues");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(84, "\n                        ");
					renderTreeBuilder.OpenElement(85, "a");
					renderTreeBuilder.AddAttribute(86, "class", "acct__item");
					renderTreeBuilder.AddAttribute(87, "role", "menuitem");
					renderTreeBuilder.AddAttribute(88, "href", "/admin/randomizer");
					renderTreeBuilder.AddAttribute(89, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_open = false;
					}));
					renderTreeBuilder.AddContent(90, "Randomizer");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(91, "\n                        ");
					renderTreeBuilder.OpenElement(92, "a");
					renderTreeBuilder.AddAttribute(93, "class", "acct__item");
					renderTreeBuilder.AddAttribute(94, "role", "menuitem");
					renderTreeBuilder.AddAttribute(95, "href", "/admin/precons");
					renderTreeBuilder.AddAttribute(96, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_open = false;
					}));
					renderTreeBuilder.AddContent(97, "Precons");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(98, "\n                        ");
					renderTreeBuilder.OpenElement(99, "a");
					renderTreeBuilder.AddAttribute(100, "class", "acct__item");
					renderTreeBuilder.AddAttribute(101, "role", "menuitem");
					renderTreeBuilder.AddAttribute(102, "href", "/admin/decks-by-date");
					renderTreeBuilder.AddAttribute(103, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_open = false;
					}));
					renderTreeBuilder.AddContent(104, "Deck of the Day");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(105, "\n                        ");
					renderTreeBuilder.OpenElement(106, "a");
					renderTreeBuilder.AddAttribute(107, "class", "acct__item");
					renderTreeBuilder.AddAttribute(108, "role", "menuitem");
					renderTreeBuilder.AddAttribute(109, "href", "/admin/users");
					renderTreeBuilder.AddAttribute(110, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_open = false;
					}));
					renderTreeBuilder.AddContent(111, "Users");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(112, "\n                        ");
					renderTreeBuilder.OpenElement(113, "a");
					renderTreeBuilder.AddAttribute(114, "class", "acct__item");
					renderTreeBuilder.AddAttribute(115, "role", "menuitem");
					renderTreeBuilder.AddAttribute(116, "href", "/admin/users/games");
					renderTreeBuilder.AddAttribute(117, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_open = false;
					}));
					renderTreeBuilder.AddContent(118, "Games by user");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(119, "\n                        ");
					renderTreeBuilder.OpenElement(120, "a");
					renderTreeBuilder.AddAttribute(121, "class", "acct__item");
					renderTreeBuilder.AddAttribute(122, "role", "menuitem");
					renderTreeBuilder.AddAttribute(123, "href", "/admin/submissions");
					renderTreeBuilder.AddAttribute(124, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_open = false;
					}));
					renderTreeBuilder.AddContent(125, "Submissions");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(126, "\n                        ");
					renderTreeBuilder.OpenElement(127, "a");
					renderTreeBuilder.AddAttribute(128, "class", "acct__item");
					renderTreeBuilder.AddAttribute(129, "role", "menuitem");
					renderTreeBuilder.AddAttribute(130, "href", "/admin/release-track");
					renderTreeBuilder.AddAttribute(131, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_open = false;
					}));
					renderTreeBuilder.AddContent(132, "Release track");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(133, "\n                        ");
					renderTreeBuilder.OpenElement(134, "a");
					renderTreeBuilder.AddAttribute(135, "class", "acct__item");
					renderTreeBuilder.AddAttribute(136, "role", "menuitem");
					renderTreeBuilder.AddAttribute(137, "href", "/admin/stats");
					renderTreeBuilder.AddAttribute(138, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_open = false;
					}));
					renderTreeBuilder.AddContent(139, "Game stats");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(140, "\n                        ");
					renderTreeBuilder.OpenElement(141, "a");
					renderTreeBuilder.AddAttribute(142, "class", "acct__item");
					renderTreeBuilder.AddAttribute(143, "role", "menuitem");
					renderTreeBuilder.AddAttribute(144, "href", "/admin/matchup");
					renderTreeBuilder.AddAttribute(145, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_open = false;
					}));
					renderTreeBuilder.AddContent(146, "Matchup image");
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.OpenElement(147, "button");
				renderTreeBuilder.AddAttribute(148, "type", "button");
				renderTreeBuilder.AddAttribute(149, "class", "acct__item acct__item--out");
				renderTreeBuilder.AddAttribute(150, "role", "menuitem");
				renderTreeBuilder.AddAttribute(151, "disabled", _busy);
				renderTreeBuilder.AddAttribute(152, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SignOut));
				renderTreeBuilder.AddContent(153, _busy ? "Signing out…" : "Sign out");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
		}));
		__builder.AddAttribute(154, "NotAuthorized", (RenderFragment<AuthenticationState>)((AuthenticationState context) => (RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(155, "<a class=\"nav__account\" href=\"/login\">Sign in</a>");
		}));
		__builder.CloseComponent();
	}

	private async Task SignOut()
	{
		if (_busy)
		{
			return;
		}
		_busy = true;
		try
		{
			await Http.PostAsync("api/auth/logout", null);
		}
		catch
		{
		}
		finally
		{
			_busy = false;
			_open = false;
			Nav.NavigateTo("/", forceLoad: true);
		}
	}
}
