using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class Sheet : ComponentBase
{
	[Parameter]
	public bool Open { get; set; }

	[Parameter]
	public string Title { get; set; } = "";

	[Parameter]
	public RenderFragment? ChildContent { get; set; }

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Parameter]
	public string? Class { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Open)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "scrim");
			__builder.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
			__builder.CloseElement();
			__builder.AddMarkupContent(3, "\n    ");
			__builder.OpenElement(4, "div");
			__builder.AddAttribute(5, "class", "sheet m-sheet-up " + Class);
			__builder.AddAttribute(6, "role", "dialog");
			__builder.AddAttribute(7, "aria-modal", "true");
			__builder.AddAttribute(8, "aria-label", Title);
			__builder.AddAttribute(9, "onkeydown", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)HandleKey));
			__builder.AddAttribute(10, "tabindex", "-1");
			__builder.AddMarkupContent(11, "<div class=\"sheet__grip\" aria-hidden=\"true\"></div>\n        ");
			__builder.OpenElement(12, "header");
			__builder.AddAttribute(13, "class", "sheet__head");
			__builder.OpenElement(14, "h2");
			__builder.AddAttribute(15, "class", "t-label t-label--lg t-label--bright");
			__builder.AddContent(16, Title);
			__builder.CloseElement();
			__builder.AddMarkupContent(17, "\n            ");
			__builder.OpenComponent<Button>(18);
			__builder.AddComponentParameter(19, "Weight", "quiet");
			__builder.AddComponentParameter(20, "Icon", "close");
			__builder.AddComponentParameter(21, "Title", "Close");
			__builder.AddComponentParameter(22, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Close)));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.AddMarkupContent(23, "\n        ");
			__builder.OpenElement(24, "div");
			__builder.AddAttribute(25, "class", "sheet__body");
			__builder.AddContent(26, ChildContent);
			__builder.CloseElement();
			__builder.CloseElement();
		}
	}

	private Task Close()
	{
		return OnClose.InvokeAsync();
	}

	private async Task HandleKey(KeyboardEventArgs e)
	{
		if (e.Key == "Escape")
		{
			await Close();
		}
	}
}
