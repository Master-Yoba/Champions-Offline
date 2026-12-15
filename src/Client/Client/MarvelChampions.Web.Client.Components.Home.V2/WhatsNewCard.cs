using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class WhatsNewCard : ComponentBase
{
	private const string SeenKey = "changelog-seen";

	private ChangelogEntryDto? latest;

	private bool dismissed;

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (latest == null || dismissed)
		{
			return;
		}
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "whatsnew");
		__builder.AddAttribute(2, "aria-labelledby", "whatsnew-title");
		__builder.OpenElement(3, "header");
		__builder.AddAttribute(4, "class", "whatsnew__head");
		__builder.OpenElement(5, "h2");
		__builder.AddAttribute(6, "id", "whatsnew-title");
		__builder.AddAttribute(7, "class", "t-label t-label--lg");
		__builder.AddMarkupContent(8, "What's new · ");
		__builder.AddContent(9, latest.Date.ToString("d MMM"));
		__builder.CloseElement();
		__builder.AddMarkupContent(10, "\n            ");
		__builder.OpenElement(11, "span");
		__builder.AddAttribute(12, "class", "t-small t-ink-3");
		__builder.AddContent(13, Counts(latest));
		__builder.CloseElement();
		__builder.AddMarkupContent(14, "\n            ");
		__builder.OpenElement(15, "button");
		__builder.AddAttribute(16, "type", "button");
		__builder.AddAttribute(17, "class", "whatsnew__x");
		__builder.AddAttribute(18, "aria-label", "Close");
		__builder.AddAttribute(19, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Dismiss));
		__builder.AddContent(20, "×");
		__builder.CloseElement();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(latest.Summary))
		{
			__builder.OpenElement(21, "p");
			__builder.AddAttribute(22, "class", "t-small t-ink-2 whatsnew__summary");
			__builder.AddContent(23, latest.Summary);
			__builder.CloseElement();
		}
		__builder.OpenElement(24, "ul");
		__builder.AddAttribute(25, "class", "whatsnew__list");
		foreach (string item in Highlights(latest))
		{
			__builder.OpenElement(26, "li");
			__builder.AddContent(27, item);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(28, "\n        ");
		__builder.AddMarkupContent(29, "<a class=\"whatsnew__all t-small\" href=\"/changelog\">All changes</a>");
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			latest = (await Http.GetFromJsonAsync<List<ChangelogEntryDto>>("api/changelog?take=1"))?.FirstOrDefault();
		}
		catch
		{
			latest = null;
		}
		if (latest == null)
		{
			return;
		}
		try
		{
			dismissed = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "changelog-seen" }) == latest.Version;
		}
		catch
		{
		}
	}

	private async Task Dismiss()
	{
		dismissed = true;
		try
		{
			if (latest != null)
			{
				await JS.InvokeVoidAsync("localStorage.setItem", "changelog-seen", latest.Version);
			}
		}
		catch
		{
		}
	}

	private static string Counts(ChangelogEntryDto e)
	{
		List<string> list = new List<string>();
		foreach (ChangelogSectionDto section in e.Sections)
		{
			int count = section.Items.Count;
			List<string> list2 = list;
			list2.Add(section.Title.ToLowerInvariant() switch
			{
				"fixed" => (count == 1) ? "1 fix" : $"{count} fixes",
				"new" => $"{count} new",
				"changed" => $"{count} changed",
				_ => $"{count} {section.Title.ToLowerInvariant()}",
			});
		}
		return string.Join(" · ", list);
	}

	private static IEnumerable<string> Highlights(ChangelogEntryDto e)
	{
		return e.Sections.OrderBy((ChangelogSectionDto s) => (!s.Title.Equals("New", StringComparison.OrdinalIgnoreCase)) ? 1 : 0).SelectMany((ChangelogSectionDto s) => s.Items).Take(3);
	}
}
