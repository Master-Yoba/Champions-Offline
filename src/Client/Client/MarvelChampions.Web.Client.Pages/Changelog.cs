using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/changelog")]
public class Changelog : ComponentBase
{
	private List<ChangelogEntryDto>? entries;

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "What's new · Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner changelog");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Play");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"changelog__head\"><div class=\"page__eyebrow\">Every release</div>\n      <h1 class=\"page__title\">What's new</h1></header>");
		if (entries == null)
		{
			__builder.AddMarkupContent(18, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (entries.Count == 0)
		{
			__builder.AddMarkupContent(19, "<p class=\"t-prose t-ink-3\">No release notes yet.</p>");
		}
		else
		{
			foreach (ChangelogEntryDto entry in entries)
			{
				__builder.OpenElement(20, "article");
				__builder.AddAttribute(21, "class", "changelog__release");
				__builder.AddAttribute(22, "id", "v" + entry.Version);
				__builder.OpenElement(23, "h2");
				__builder.AddAttribute(24, "class", "changelog__date");
				__builder.AddContent(25, entry.Date.ToString("d MMMM yyyy"));
				__builder.AddContent(26, (entry.Version.Count((char c) => c == '.') > 2) ? (" (" + entry.Version.Split('.').Last() + ")") : "");
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(entry.Summary))
				{
					__builder.OpenElement(27, "p");
					__builder.AddAttribute(28, "class", "t-prose t-ink-2");
					__builder.AddContent(29, entry.Summary);
					__builder.CloseElement();
				}
				foreach (ChangelogSectionDto section in entry.Sections)
				{
					__builder.OpenElement(30, "h3");
					__builder.AddAttribute(31, "class", "t-label changelog__section");
					__builder.AddContent(32, section.Title);
					__builder.CloseElement();
					__builder.AddMarkupContent(33, "\n            ");
					__builder.OpenElement(34, "ul");
					__builder.AddAttribute(35, "class", "changelog__list");
					foreach (string item in section.Items)
					{
						__builder.OpenElement(36, "li");
						__builder.AddContent(37, item);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			entries = (await Http.GetFromJsonAsync<List<ChangelogEntryDto>>("api/changelog")) ?? new List<ChangelogEntryDto>();
		}
		catch
		{
			entries = new List<ChangelogEntryDto>();
		}
	}
}
