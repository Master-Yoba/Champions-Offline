using System;
using MarvelChampions.Web.Client.Components;
using MarvelChampions.Web.Client.Components.Game.V2;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Layout.V2;

public class V2Layout : ComponentBase, IDisposable
{
	private bool _feedback;

	private bool Flush;

	[Parameter]
	public RenderFragment? ChildContent { get; set; }

	[Inject]
	private NavigationManager Nav { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.AddMarkupContent(0, "<a class=\"u-sr\" href=\"#main\">Skip to content</a>\n\n");
		__builder.OpenElement(1, "div");
		__builder.AddAttribute(2, "class", "app " + (Flush ? "app--flush" : ""));
		if (!Flush)
		{
			__builder.OpenComponent<V2Nav>(3);
			__builder.AddAttribute(4, "Account", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.OpenComponent<V2Account>(5);
				renderTreeBuilder.CloseComponent();
			}));
			__builder.CloseComponent();
		}
		__builder.OpenComponent<AnnouncementBanner>(6);
		__builder.CloseComponent();
		__builder.AddMarkupContent(7, "\n\n    ");
		__builder.OpenElement(8, "main");
		__builder.AddAttribute(9, "class", "app__main");
		__builder.AddAttribute(10, "id", "main");
		__builder.AddAttribute(11, "tabindex", "-1");
		__builder.AddContent(12, ChildContent);
		__builder.CloseElement();
		if (!Flush)
		{
			__builder.OpenComponent<V2Footer>(13);
			__builder.CloseComponent();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(14, "\n\n");
		__builder.OpenComponent<FeedbackSheet>(15);
		__builder.AddComponentParameter(16, "Open", RuntimeHelpers.TypeCheck(_feedback));
		__builder.AddComponentParameter(17, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
		{
			_feedback = false;
		})));
		__builder.CloseComponent();
		__builder.AddMarkupContent(18, "\n\n");
		__builder.OpenComponent<OpenTableNotice>(19);
		__builder.CloseComponent();
		if (!Flush)
		{
			__builder.OpenElement(20, "button");
			__builder.AddAttribute(21, "type", "button");
			__builder.AddAttribute(22, "class", "report");
			__builder.AddAttribute(23, "title", "Report something about this page");
			__builder.AddAttribute(24, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				_feedback = true;
			}));
			__builder.OpenComponent<Glyph>(25);
			__builder.AddComponentParameter(26, "Name", "flag");
			__builder.AddComponentParameter(27, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.CloseComponent();
			__builder.AddMarkupContent(28, " Report\n    ");
			__builder.CloseElement();
		}
	}

	protected override void OnInitialized()
	{
		Flush = IsBoard();
		Nav.LocationChanged += OnNav;
	}

	private void OnNav(object? s, LocationChangedEventArgs e)
	{
		bool flush = Flush;
		Flush = IsBoard();
		if (flush != Flush)
		{
			StateHasChanged();
		}
	}

	private bool IsBoard()
	{
		string text = Nav.ToBaseRelativePath(Nav.Uri);
		if (!text.StartsWith("game/", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("replay/", StringComparison.OrdinalIgnoreCase))
		{
			return text.StartsWith("replay-viewer", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public void Dispose()
	{
		Nav.LocationChanged -= OnNav;
	}
}
