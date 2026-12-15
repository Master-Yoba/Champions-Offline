using MarvelChampions.Web.Client.Components;
using MarvelChampions.Web.Client.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client;

public class App : ComponentBase
{
	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<CascadingAuthenticationState>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.OpenComponent<Router>(2);
			renderTreeBuilder.AddComponentParameter(3, "AppAssembly", RuntimeHelpers.TypeCheck(typeof(App).Assembly));
			renderTreeBuilder.AddAttribute(4, "Found", (RenderFragment<RouteData>)((RouteData routeData) => (RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.OpenComponent<AuthorizeRouteView>(5);
				renderTreeBuilder2.AddComponentParameter(6, "RouteData", RuntimeHelpers.TypeCheck(routeData));
				renderTreeBuilder2.AddComponentParameter(7, "DefaultLayout", RuntimeHelpers.TypeCheck(typeof(MainLayout)));
				renderTreeBuilder2.AddAttribute(8, "NotAuthorized", (RenderFragment<AuthenticationState>)((AuthenticationState context) => (RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.OpenComponent<RedirectToLogin>(9);
					renderTreeBuilder3.CloseComponent();
				}));
				renderTreeBuilder2.AddAttribute(10, "Authorizing", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddMarkupContent(11, "<div class=\"d-flex justify-content-center align-items-center\" style=\"min-height: 100vh; background: #1a1a2e;\"><div class=\"text-center text-light\"><div class=\"spinner-border text-danger mb-3\" role=\"status\"></div>\n                            <p>Checking authentication...</p></div></div>");
				}));
				renderTreeBuilder2.CloseComponent();
				renderTreeBuilder2.AddMarkupContent(12, "\n            ");
				renderTreeBuilder2.OpenComponent<FocusOnNavigate>(13);
				renderTreeBuilder2.AddComponentParameter(14, "RouteData", RuntimeHelpers.TypeCheck(routeData));
				renderTreeBuilder2.AddComponentParameter(15, "Selector", "h1");
				renderTreeBuilder2.CloseComponent();
			}));
			renderTreeBuilder.AddAttribute(16, "NotFound", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.OpenComponent<PageTitle>(17);
				renderTreeBuilder2.AddAttribute(18, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(19, "Not found");
				}));
				renderTreeBuilder2.CloseComponent();
				renderTreeBuilder2.AddMarkupContent(20, "\n            ");
				renderTreeBuilder2.OpenComponent<LayoutView>(21);
				renderTreeBuilder2.AddComponentParameter(22, "Layout", RuntimeHelpers.TypeCheck(typeof(MainLayout)));
				renderTreeBuilder2.AddAttribute(23, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddMarkupContent(24, "<p role=\"alert\">Sorry, there's nothing at this address.</p>");
				}));
				renderTreeBuilder2.CloseComponent();
			}));
			renderTreeBuilder.CloseComponent();
		}));
		__builder.CloseComponent();
	}
}
