using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.UI;

public class CardLanguageSetting : ComponentBase
{
	private string _lang = "en";

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Ui.IsV2)
		{
			__builder.OpenElement(0, "section");
			__builder.AddAttribute(1, "class", "set__group");
			__builder.AddMarkupContent(2, "<h3 class=\"t-label\">Card language</h3>\n        ");
			__builder.AddMarkupContent(3, "<p class=\"t-small t-ink-2\">\n            Official cards in Italian, from the community scans DragnCards uses. A card without an\n            Italian scan stays in English. Saved on this device.\n        </p>\n        ");
			__builder.OpenElement(4, "select");
			__builder.AddAttribute(5, "class", "field__input");
			__builder.AddAttribute(6, "style", "max-width:12rem");
			__builder.AddAttribute(7, "value", _lang);
			__builder.AddAttribute(8, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)Changed));
			__builder.AddAttribute(9, "aria-label", "Card language");
			__builder.OpenElement(10, "option");
			__builder.AddAttribute(11, "value", "en");
			__builder.AddContent(12, "English");
			__builder.CloseElement();
			__builder.AddMarkupContent(13, "\n            ");
			__builder.OpenElement(14, "option");
			__builder.AddAttribute(15, "value", "it");
			__builder.AddContent(16, "Italiano");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(17, "div");
			__builder.AddAttribute(18, "class", "ep-card ep-card-secondary");
			__builder.AddMarkupContent(19, "<h2 class=\"ep-section-title\">Card language</h2>\n        ");
			__builder.AddMarkupContent(20, "<p class=\"ep-section-sub\">Official cards in Italian where a scan exists; the rest stay in English. Saved on this device.</p>\n        ");
			__builder.OpenElement(21, "select");
			__builder.AddAttribute(22, "class", "ep-input");
			__builder.AddAttribute(23, "value", _lang);
			__builder.AddAttribute(24, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)Changed));
			__builder.AddAttribute(25, "aria-label", "Card language");
			__builder.OpenElement(26, "option");
			__builder.AddAttribute(27, "value", "en");
			__builder.AddContent(28, "English");
			__builder.CloseElement();
			__builder.AddMarkupContent(29, "\n            ");
			__builder.OpenElement(30, "option");
			__builder.AddAttribute(31, "value", "it");
			__builder.AddContent(32, "Italiano");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (!firstRender)
		{
			return;
		}
		try
		{
			_lang = (await JSRuntimeExtensions.InvokeAsync<string>(JS, "mcCardLang.get", Array.Empty<object>())) ?? "en";
			StateHasChanged();
		}
		catch
		{
		}
	}

	private async Task Changed(ChangeEventArgs e)
	{
		_lang = e.Value?.ToString() ?? "en";
		try
		{
			await JS.InvokeVoidAsync("mcCardLang.set", _lang);
		}
		catch
		{
		}
	}
}
