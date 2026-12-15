using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Layout.V2;

public class V2Footer : ComponentBase
{
	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private SupportTracker Tracker { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "footer");
		__builder.AddAttribute(1, "class", "foot");
		__builder.AddMarkupContent(2, "<span>Marvel Champions: Offline Edition</span>\n    ");
		
		__builder.OpenElement(4, "a");
		__builder.AddAttribute(5, "href", "#");
		__builder.AddAttribute(501, "style", "display:none");
		__builder.AddAttribute(6, "target", "_blank");
		__builder.AddAttribute(7, "rel", "noopener");
		__builder.AddAttribute(8, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)TrackClick));
		__builder.AddContent(9, "Support development");
		__builder.CloseElement();
		__builder.AddMarkupContent(10, "\n    ");
		__builder.OpenComponent<Button>(11);
		__builder.AddComponentParameter(12, "Weight", "quiet");
		__builder.AddComponentParameter(13, "Size", "sm");
		__builder.AddComponentParameter(14, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)BackToOld)));
		__builder.AddAttribute(15, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(16, "Use the old design");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(17, "\n    <span class=\"row__spacer\"></span>\n    ");
		__builder.AddMarkupContent(18, "<span class=\"foot__note\">\n        A fan project. Marvel Champions is a trademark of Fantasy Flight Games and\n        Marvel Entertainment; this is not affiliated with either.\n    </span>");
		__builder.CloseElement();
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			await Tracker.TrackViewAsync("footer-v2");
		}
	}

	private Task TrackClick()
	{
		return Tracker.TrackClickAsync("footer-v2");
	}

	private Task BackToOld()
	{
		return Ui.SwitchToAsync("v1");
	}
}
