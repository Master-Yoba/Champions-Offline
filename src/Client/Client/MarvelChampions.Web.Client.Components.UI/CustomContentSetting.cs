using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI;

public class CustomContentSetting : ComponentBase
{
	private bool _show = true;

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private CustomContentFilter Custom { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Ui.IsV2)
		{
			__builder.OpenElement(0, "section");
			__builder.AddAttribute(1, "class", "set__group");
			__builder.AddMarkupContent(2, "<h3 class=\"t-label\">Custom content</h3>\n        ");
			__builder.OpenElement(3, "label");
			__builder.AddAttribute(4, "class", "set__row");
			__builder.OpenElement(5, "input");
			__builder.AddAttribute(6, "type", "checkbox");
			__builder.AddAttribute(7, "checked", _show);
			__builder.AddAttribute(8, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)Changed));
			__builder.CloseElement();
			__builder.AddMarkupContent(9, "\n            ");
			__builder.AddMarkupContent(10, "<span class=\"set__name\">\n                Show custom content\n                <span class=\"t-tiny t-ink-3\">Fan-made heroes, scenarios and modular sets. Turned on, each list shows them in their own section after the official ones. Turned off, they're left out of the hero, scenario, set, challenge and campaign lists. Games and decks you already have stay as they are. The same switch sits at the bottom of those lists.</span></span>");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(11, "div");
			__builder.AddAttribute(12, "class", "ep-card ep-card-secondary");
			__builder.AddMarkupContent(13, "<h2 class=\"ep-section-title\">Custom content</h2>\n        ");
			__builder.AddMarkupContent(14, "<p class=\"ep-section-sub\">Fan-made heroes, scenarios and modular sets. Turned off, they're left out of the hero, scenario, set, challenge and campaign lists.</p>\n        ");
			__builder.OpenElement(15, "label");
			__builder.OpenElement(16, "input");
			__builder.AddAttribute(17, "type", "checkbox");
			__builder.AddAttribute(18, "checked", _show);
			__builder.AddAttribute(19, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)Changed));
			__builder.CloseElement();
			__builder.AddMarkupContent(20, "\n            Show custom content\n        ");
			__builder.CloseElement();
			__builder.CloseElement();
		}
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			await Custom.LoadAsync();
			_show = Custom.ShowCustom;
			StateHasChanged();
		}
	}

	private async Task Changed(ChangeEventArgs e)
	{
		CustomContentSetting customContentSetting = this;
		object value = e.Value;
		customContentSetting._show = value is bool && (bool)value;
		await Custom.SetAsync(_show);
	}
}
