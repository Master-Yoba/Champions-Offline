using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI;

public class CustomContentToggle : ComponentBase
{
	[Parameter]
	public EventCallback OnChanged { get; set; }

	[Parameter]
	public string? Class { get; set; }

	[Inject]
	private CustomContentFilter Custom { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "custom-foot " + Class);
		__builder.OpenElement(2, "label");
		__builder.AddAttribute(3, "class", "custom-foot__switch");
		__builder.OpenElement(4, "input");
		__builder.AddAttribute(5, "type", "checkbox");
		__builder.AddAttribute(6, "checked", Custom.ShowCustom);
		__builder.AddAttribute(7, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)Flip));
		__builder.CloseElement();
		__builder.AddMarkupContent(8, "\n        ");
		__builder.AddMarkupContent(9, "<span class=\"t-small\">Show custom content</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(10, "\n    ");
		__builder.OpenElement(11, "span");
		__builder.AddAttribute(12, "class", "t-tiny t-ink-3");
		__builder.AddContent(13, Custom.ShowCustom ? "Fan-made heroes, scenarios and sets, listed after the official ones." : "Fan-made heroes, scenarios and sets are hidden.");
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private async Task Flip(ChangeEventArgs e)
	{
		CustomContentFilter custom = Custom;
		object value = e.Value;
		await custom.SetAsync(value is bool && (bool)value);
		await OnChanged.InvokeAsync();
	}
}
