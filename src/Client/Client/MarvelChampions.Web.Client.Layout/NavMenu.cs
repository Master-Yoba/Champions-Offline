using System;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Layout;

public class NavMenu : ComponentBase
{
	private bool collapseNavMenu = true;

	private string? NavMenuCssClass
	{
		get
		{
			if (!collapseNavMenu)
			{
				return null;
			}
			return "collapse";
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "top-row ps-3 navbar navbar-dark");
		__builder.AddAttribute(2, "b-9mipahyigj");
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "container-fluid");
		__builder.AddAttribute(5, "b-9mipahyigj");
		__builder.AddMarkupContent(6, "<a class=\"navbar-brand\" href b-9mipahyigj>Marvel Champions</a>\n        ");
		__builder.OpenElement(7, "button");
		__builder.AddAttribute(8, "title", "Navigation menu");
		__builder.AddAttribute(9, "class", "navbar-toggler");
		__builder.AddAttribute(10, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleNavMenu));
		__builder.AddAttribute(11, "b-9mipahyigj");
		__builder.AddMarkupContent(12, "<span class=\"navbar-toggler-icon\" b-9mipahyigj></span>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(13, "\n\n");
		__builder.OpenElement(14, "div");
		__builder.AddAttribute(15, "class", NavMenuCssClass + " nav-scrollable");
		__builder.AddAttribute(16, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleNavMenu));
		__builder.AddAttribute(17, "b-9mipahyigj");
		__builder.OpenElement(18, "nav");
		__builder.AddAttribute(19, "class", "nav flex-column");
		__builder.AddAttribute(20, "b-9mipahyigj");
		__builder.OpenElement(21, "div");
		__builder.AddAttribute(22, "class", "nav-item px-3");
		__builder.AddAttribute(23, "b-9mipahyigj");
		__builder.OpenComponent<NavLink>(24);
		__builder.AddComponentParameter(25, "class", "nav-link");
		__builder.AddComponentParameter(26, "href", "");
		__builder.AddComponentParameter(27, "Match", RuntimeHelpers.TypeCheck(NavLinkMatch.All));
		__builder.AddAttribute(28, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(29, "<span class=\"bi bi-house-door-fill-nav-menu\" aria-hidden=\"true\" b-9mipahyigj></span> Lobby\n            ");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(30, "\n        ");
		__builder.OpenElement(31, "div");
		__builder.AddAttribute(32, "class", "nav-item px-3");
		__builder.AddAttribute(33, "b-9mipahyigj");
		__builder.OpenComponent<NavLink>(34);
		__builder.AddComponentParameter(35, "class", "nav-link");
		__builder.AddComponentParameter(36, "href", "decks");
		__builder.AddAttribute(37, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(38, "<span class=\"bi bi-collection-fill-nav-menu\" aria-hidden=\"true\" b-9mipahyigj></span> Deck Builder\n            ");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(39, "\n        ");
		__builder.OpenElement(40, "div");
		__builder.AddAttribute(41, "class", "nav-item px-3");
		__builder.AddAttribute(42, "b-9mipahyigj");
		__builder.OpenComponent<NavLink>(43);
		__builder.AddComponentParameter(44, "class", "nav-link");
		__builder.AddComponentParameter(45, "href", "heroes");
		__builder.AddAttribute(46, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(47, "<span class=\"bi bi-people-fill-nav-menu\" aria-hidden=\"true\" b-9mipahyigj></span> Heroes\n            ");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(48, "\n        ");
		__builder.OpenElement(49, "div");
		__builder.AddAttribute(50, "class", "nav-item px-3");
		__builder.AddAttribute(51, "b-9mipahyigj");
		__builder.OpenComponent<NavLink>(52);
		__builder.AddComponentParameter(53, "class", "nav-link");
		__builder.AddComponentParameter(54, "href", "villains");
		__builder.AddAttribute(55, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(56, "<span class=\"bi bi-shield-fill-exclamation-nav-menu\" aria-hidden=\"true\" b-9mipahyigj></span> Villains\n            ");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(57, "\n        ");
		__builder.OpenElement(58, "div");
		__builder.AddAttribute(59, "class", "nav-item px-3");
		__builder.AddAttribute(60, "b-9mipahyigj");
		__builder.OpenComponent<NavLink>(61);
		__builder.AddComponentParameter(62, "class", "nav-link");
		__builder.AddComponentParameter(63, "href", "replays");
		__builder.AddComponentParameter(64, "Match", RuntimeHelpers.TypeCheck(NavLinkMatch.All));
		__builder.AddAttribute(65, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(66, "<span class=\"bi bi-camera-video-fill-nav-menu\" aria-hidden=\"true\" b-9mipahyigj></span> Replays\n            ");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(67, "\n        ");
		__builder.OpenElement(68, "div");
		__builder.AddAttribute(69, "class", "nav-item px-3");
		__builder.AddAttribute(70, "b-9mipahyigj");
		__builder.OpenComponent<NavLink>(71);
		__builder.AddComponentParameter(72, "class", "nav-link");
		__builder.AddComponentParameter(73, "href", "replays/public");
		__builder.AddAttribute(74, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(75, "<span class=\"bi bi-globe\" aria-hidden=\"true\" b-9mipahyigj></span> Public Replays\n            ");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private void ToggleNavMenu()
	{
		collapseNavMenu = !collapseNavMenu;
	}
}
