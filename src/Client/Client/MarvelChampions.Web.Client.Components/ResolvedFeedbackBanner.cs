using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace MarvelChampions.Web.Client.Components;

public class ResolvedFeedbackBanner : ComponentBase
{
	private class ResolvedItem
	{
		public Guid Id { get; set; }

		public string Text { get; set; } = "";

		public string? HeroName { get; set; }

		public string? VillainName { get; set; }

		public bool Fixed { get; set; }

		public string? Reply { get; set; }
	}

	private List<ResolvedItem> items = new List<ResolvedItem>();

	private bool AllFixed => items.All((ResolvedItem i) => i.Fixed);

	private string Heading
	{
		get
		{
			if (AllFixed)
			{
				if (items.Count != 1)
				{
					return $"{items.Count} things you reported are fixed";
				}
				return "Something you reported is fixed";
			}
			return "News on something you reported";
		}
	}

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (items.Count > 0)
		{
			if (Ui.IsV2)
			{
				__builder.OpenElement(0, "section");
				__builder.AddAttribute(1, "class", "fixed");
				__builder.OpenElement(2, "header");
				__builder.AddAttribute(3, "class", "fixed__head");
				__builder.OpenComponent<Glyph>(4);
				__builder.AddComponentParameter(5, "Name", "check");
				__builder.AddComponentParameter(6, "Size", RuntimeHelpers.TypeCheck(15));
				__builder.AddComponentParameter(7, "Class", "fixed__tick");
				__builder.CloseComponent();
				__builder.AddMarkupContent(8, "\n          ");
				__builder.OpenElement(9, "span");
				__builder.AddAttribute(10, "class", "t-label t-label--lg");
				__builder.AddContent(11, Heading);
				__builder.CloseElement();
				__builder.AddMarkupContent(12, "\n          ");
				__builder.OpenElement(13, "button");
				__builder.AddAttribute(14, "type", "button");
				__builder.AddAttribute(15, "class", "fixed__x");
				__builder.AddAttribute(16, "aria-label", "Dismiss");
				__builder.AddAttribute(17, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Dismiss));
				__builder.AddContent(18, "×");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(19, "\n        ");
				__builder.OpenElement(20, "ul");
				__builder.AddAttribute(21, "class", "fixed__list");
				foreach (ResolvedItem item in items.Take(5))
				{
					__builder.OpenElement(22, "li");
					__builder.AddAttribute(23, "title", item.Text);
					__builder.OpenElement(24, "span");
					__builder.AddAttribute(25, "class", "fixed__quote");
					__builder.AddContent(26, "“");
					__builder.AddContent(27, Truncate(item.Text, 90));
					__builder.AddContent(28, "”");
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(item.HeroName) || !string.IsNullOrEmpty(item.VillainName))
					{
						__builder.OpenElement(29, "span");
						__builder.AddAttribute(30, "class", "t-tiny t-ink-3");
						__builder.AddContent(31, item.HeroName);
						__builder.AddContent(32, " vs ");
						__builder.AddContent(33, item.VillainName);
						__builder.CloseElement();
					}
					if (!string.IsNullOrEmpty(item.Reply))
					{
						__builder.OpenElement(34, "span");
						__builder.AddAttribute(35, "class", "fixed__reply");
						__builder.AddContent(36, item.Fixed ? "Fixed. " : "");
						__builder.AddContent(37, item.Reply);
						__builder.CloseElement();
					}
					else if (!AllFixed)
					{
						__builder.AddMarkupContent(38, "<span class=\"fixed__reply\">Fixed.</span>");
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(39, "\n        ");
				__builder.AddMarkupContent(40, "<p class=\"t-small t-ink-3\"><a href=\"/reports\">See all your reports</a></p>");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(41, "div");
				__builder.AddAttribute(42, "class", "rfb-banner");
				__builder.OpenElement(43, "div");
				__builder.AddAttribute(44, "class", "rfb-head");
				__builder.AddMarkupContent(45, "<span class=\"rfb-icon\">✅</span>\n            ");
				__builder.OpenElement(46, "span");
				__builder.AddAttribute(47, "class", "rfb-title");
				__builder.AddContent(48, Heading);
				__builder.CloseElement();
				__builder.AddMarkupContent(49, "\n            ");
				__builder.OpenElement(50, "button");
				__builder.AddAttribute(51, "class", "rfb-dismiss");
				__builder.AddAttribute(52, "title", "Dismiss");
				__builder.AddAttribute(53, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Dismiss));
				__builder.AddMarkupContent(54, "×");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(55, "\n        ");
				__builder.OpenElement(56, "ul");
				__builder.AddAttribute(57, "class", "rfb-list");
				foreach (ResolvedItem item2 in items.Take(5))
				{
					__builder.OpenElement(58, "li");
					__builder.AddAttribute(59, "title", item2.Text);
					__builder.OpenElement(60, "span");
					__builder.AddAttribute(61, "class", "rfb-quote");
					__builder.AddMarkupContent(62, "“");
					__builder.AddContent(63, Truncate(item2.Text, 90));
					__builder.AddMarkupContent(64, "”");
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(item2.HeroName))
					{
						__builder.OpenElement(65, "span");
						__builder.AddAttribute(66, "class", "rfb-game");
						__builder.AddContent(67, "(");
						__builder.AddContent(68, item2.HeroName);
						__builder.AddContent(69, " vs ");
						__builder.AddContent(70, item2.VillainName);
						__builder.AddContent(71, ")");
						__builder.CloseElement();
					}
					if (!string.IsNullOrEmpty(item2.Reply))
					{
						__builder.OpenElement(72, "div");
						__builder.AddContent(73, item2.Fixed ? "Fixed. " : "");
						__builder.AddContent(74, item2.Reply);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if (items.Count > 5)
				{
					__builder.OpenElement(75, "li");
					__builder.AddAttribute(76, "class", "rfb-more");
					__builder.AddMarkupContent(77, "…and ");
					__builder.AddContent(78, items.Count - 5);
					__builder.AddContent(79, " more.");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(80, "\n        ");
				__builder.AddMarkupContent(81, "<div class=\"rfb-thanks\"><a href=\"/reports\">See all your reports</a></div>");
				__builder.CloseElement();
			}
		}
		__builder.AddMarkupContent(82, "<style>\n    .rfb-banner {\n        margin: 0 auto 1rem; max-width: 700px; padding: 0.8rem 1rem;\n        background: var(--color-success-bg, #1a3326); border: 1px solid rgba(48, 209, 88, 0.4);\n        border-radius: 12px; color: var(--text-primary, #f5f5f7); font-size: 0.9rem;\n    }\n    .rfb-head { display: flex; align-items: center; gap: 0.5rem; }\n    .rfb-title { font-weight: 700; color: var(--color-success, #30d158); }\n    .rfb-dismiss {\n        margin-left: auto; background: none; border: none; color: var(--text-secondary, #a1a1a6);\n        font-size: 1.2rem; cursor: pointer; line-height: 1; padding: 0 0.2rem;\n    }\n    .rfb-list { margin: 0.5rem 0 0.3rem; padding-left: 1.4rem; }\n    .rfb-list li { margin-bottom: 0.2rem; }\n    .rfb-quote { color: var(--text-secondary, #a1a1a6); font-style: italic; }\n    .rfb-game { color: var(--text-tertiary, #6e6e73); margin-left: 0.4rem; font-size: 0.8rem; }\n    .rfb-more { color: var(--text-tertiary, #6e6e73); list-style: none; }\n    .rfb-thanks { color: var(--text-secondary, #a1a1a6); font-size: 0.8rem; }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		_ = 1;
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "api/feedback/my/resolved");
			httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
			HttpResponseMessage httpResponseMessage = await Http.SendAsync(httpRequestMessage);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				items = (await httpResponseMessage.Content.ReadFromJsonAsync<List<ResolvedItem>>()) ?? new List<ResolvedItem>();
			}
		}
		catch
		{
		}
	}

	private async Task Dismiss()
	{
		items = new List<ResolvedItem>();
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, "api/feedback/my/resolved/ack");
			httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
			await Http.SendAsync(httpRequestMessage);
		}
		catch
		{
		}
	}

	private static string Truncate(string s, int max)
	{
		if (s.Length > max)
		{
			return s.Substring(0, max).TrimEnd() + "…";
		}
		return s;
	}
}
