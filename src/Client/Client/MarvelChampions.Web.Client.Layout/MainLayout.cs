using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components;
using MarvelChampions.Web.Client.Layout.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Sections;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Layout;

public class MainLayout : LayoutComponentBase, IDisposable
{
	[Inject]
	private SupportTracker Tracker { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private NavigationManager NavigationManager { get; set; }

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Ui.IsV2)
		{
			__builder.OpenComponent<V2Layout>(0);
			__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(2, Body);
			}));
			__builder.CloseComponent();
			__builder.OpenComponent<SectionOutlet>(3);
			__builder.AddComponentParameter(4, "SectionName", RuntimeHelpers.TypeCheck("page-overlays"));
			__builder.CloseComponent();
			__builder.AddMarkupContent(5, "\n    ");
			__builder.OpenComponent<ToastContainer>(6);
			__builder.CloseComponent();
			__builder.AddMarkupContent(7, "\n    ");
			__builder.OpenComponent<LoadingOverlay>(8);
			__builder.CloseComponent();
			return;
		}
		__builder.OpenComponent<AnnouncementBanner>(9);
		__builder.CloseComponent();
		__builder.OpenComponent<AuthMenu>(10);
		__builder.CloseComponent();
		__builder.OpenElement(11, "div");
		__builder.AddAttribute(12, "class", "page");
		__builder.AddAttribute(13, "b-t26uhqgu5t");
		__builder.OpenElement(14, "main");
		__builder.AddAttribute(15, "class", "full-width");
		__builder.AddAttribute(16, "b-t26uhqgu5t");
		__builder.OpenElement(17, "article");
		__builder.AddAttribute(18, "class", "content");
		__builder.AddAttribute(19, "b-t26uhqgu5t");
		__builder.AddContent(20, Body);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.OpenElement(21, "footer");
		__builder.AddAttribute(22, "class", "footer mt-5 py-3 bg-light text-center");
		__builder.AddAttribute(23, "b-t26uhqgu5t");
		__builder.OpenElement(24, "div");
		__builder.AddAttribute(25, "class", "container");
		__builder.AddAttribute(26, "b-t26uhqgu5t");
		__builder.OpenElement(27, "span");
		__builder.AddAttribute(28, "class", "text-muted");
		__builder.AddAttribute(29, "b-t26uhqgu5t");
		__builder.AddMarkupContent(30, "\n                Marvel Champions: Offline Edition © ");
		__builder.AddContent(31, DateTime.Now.Year);
		__builder.AddMarkupContent(32, " |\n                ");
		__builder.AddMarkupContent(33, "<a href=\"https://discord.gg/FFjvK56mhx\" target=\"_blank\" b-t26uhqgu5t>Discord</a> |\n                ");
		__builder.OpenElement(34, "a");
		__builder.AddAttribute(35, "href", "#");
		__builder.AddAttribute(36, "target", "_blank");
		__builder.AddAttribute(37, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)TrackFooterClick));
		__builder.AddAttribute(38, "b-t26uhqgu5t");
		__builder.AddContent(39, "Support Us");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(40, "\n            <br b-t26uhqgu5t>\n            ");
		__builder.OpenElement(41, "button");
		__builder.AddAttribute(42, "type", "button");
		__builder.AddAttribute(43, "class", "btn btn-link btn-sm text-muted p-0 mt-1");
		__builder.AddAttribute(44, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)TryNewDesign));
		__builder.AddAttribute(45, "b-t26uhqgu5t");
		__builder.AddMarkupContent(46, "\n                Switch back to the new design\n            ");
		__builder.CloseElement();
		__builder.AddMarkupContent(47, "\n            <br b-t26uhqgu5t>\n            ");
		__builder.AddMarkupContent(48, "<small class=\"text-muted\" b-t26uhqgu5t>\n                Marvel Champions is a trademark of Fantasy Flight Games and Marvel Entertainment.\n                This is an unofficial fan project.\n            </small>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.OpenComponent<ToastContainer>(49);
		__builder.CloseComponent();
		__builder.AddMarkupContent(50, "\n    ");
		__builder.OpenComponent<LoadingOverlay>(51);
		__builder.CloseComponent();
	}

	protected override void OnInitialized()
	{
		Ui.Initialize();
		NavigationManager.LocationChanged += OnLocationChanged;
	}

	private async void OnLocationChanged(object? sender, LocationChangedEventArgs e)
	{
		_ = 1;
		try
		{
			await JSRuntime.InvokeVoidAsync("eval", "window.scrollTo(0, 0)");
			await JSRuntime.InvokeVoidAsync("updateKofiVisibility");
		}
		catch
		{
		}
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			await JSRuntime.InvokeVoidAsync("eval", "window.scrollTo(0, 0)");
			if (!Ui.IsV2)
			{
				await Tracker.TrackViewAsync("footer-v1");
			}
		}
	}

	private Task TrackFooterClick()
	{
		return Tracker.TrackClickAsync("footer-v1");
	}

	private Task TryNewDesign()
	{
		return Ui.SwitchToAsync("v2");
	}

	public void Dispose()
	{
		NavigationManager.LocationChanged -= OnLocationChanged;
	}
}
