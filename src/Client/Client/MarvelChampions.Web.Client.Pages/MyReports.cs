using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/reports")]
public class MyReports : ComponentBase
{
	private sealed class Report
	{
		public Guid Id { get; set; }

		public string Category { get; set; } = "";

		public string Text { get; set; } = "";

		public string? HeroName { get; set; }

		public string? VillainName { get; set; }

		public string? Difficulty { get; set; }

		public int TurnNumber { get; set; }

		public string Status { get; set; } = "";

		public string? Reply { get; set; }

		public DateTime CreatedAt { get; set; }
	}

	private static readonly string[] Filters = new string[3] { "All", "Open", "Answered" };

	private bool loaded;

	private bool failed;

	private string filter = "All";

	private Guid? busy;

	private Guid? armed;

	private List<Report> reports = new List<Report>();

	[Inject]
	private IToastService Toast { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "My reports - Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner");
		__builder.AddMarkupContent(8, "<header class=\"page__head\"><h1 class=\"page__title\">My reports</h1>\n      <p class=\"t-prose t-ink-2\">\n        What you have reported with the flag, newest first. Bug reports posted in Discord are not\n        here, because they are not tied to your account.\n      </p></header>");
		if (!loaded)
		{
			__builder.AddMarkupContent(9, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (failed)
		{
			__builder.AddMarkupContent(10, "<p class=\"t-prose t-ink-3\">Your reports could not be loaded. Try again in a moment.</p>");
		}
		else if (reports.Count == 0)
		{
			__builder.AddMarkupContent(11, "<p class=\"t-prose t-ink-3\">You have not reported anything. The flag on the board and the Report button on other pages send one.</p>");
		}
		else
		{
			__builder.OpenElement(12, "div");
			__builder.AddAttribute(13, "class", "rep__filters");
			__builder.AddAttribute(14, "role", "group");
			__builder.AddAttribute(15, "aria-label", "Which reports");
			string[] filters = Filters;
			foreach (string text in filters)
			{
				string name = text;
				__builder.OpenComponent<Button>(16);
				__builder.AddComponentParameter(17, "Size", "sm");
				__builder.AddComponentParameter(18, "Weight", RuntimeHelpers.TypeCheck((filter == name) ? "primary" : "quiet"));
				__builder.AddComponentParameter(19, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					filter = name;
				})));
				__builder.AddAttribute(20, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(21, name);
					renderTreeBuilder.AddContent(22, " (");
					renderTreeBuilder.AddContent(23, reports.Count((Report r) => In(name, r)));
					renderTreeBuilder.AddContent(24, ")");
				}));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(25, "\n      ");
			__builder.OpenElement(26, "ul");
			__builder.AddAttribute(27, "class", "rep");
			foreach (Report item in reports.Where((Report r) => In(filter, r)))
			{
				Report report = item;
				__builder.OpenElement(28, "li");
				__builder.AddAttribute(29, "class", "rep__item");
				__builder.SetKey(report.Id);
				__builder.OpenElement(30, "div");
				__builder.AddAttribute(31, "class", "rep__head");
				__builder.OpenElement(32, "span");
				__builder.AddAttribute(33, "class", "rep__status rep__status--" + report.Status.ToLowerInvariant());
				__builder.AddAttribute(34, "title", StatusHelp(report));
				__builder.AddContent(35, StatusLabel(report));
				__builder.CloseElement();
				__builder.AddMarkupContent(36, "\n              ");
				__builder.OpenElement(37, "span");
				__builder.AddAttribute(38, "class", "t-small t-ink-3");
				__builder.AddContent(39, report.CreatedAt.ToLocalTime().ToString("d MMM yyyy"));
				__builder.AddMarkupContent(40, " · ");
				__builder.AddContent(41, CategoryLabel(report.Category));
				__builder.CloseElement();
				string text2 = Game(report);
				if (text2 != null)
				{
					__builder.OpenElement(42, "span");
					__builder.AddAttribute(43, "class", "t-small t-ink-3");
					__builder.AddContent(44, text2);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(45, "\n            ");
				__builder.OpenElement(46, "p");
				__builder.AddAttribute(47, "class", "rep__text");
				__builder.AddContent(48, report.Text);
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(report.Reply))
				{
					__builder.OpenElement(49, "p");
					__builder.AddAttribute(50, "class", "rep__reply");
					__builder.AddContent(51, report.Reply);
					__builder.CloseElement();
				}
				string status = report.Status;
				if ((status == "New" || status == "Seen") ? true : false)
				{
					__builder.OpenElement(52, "div");
					__builder.OpenComponent<Button>(53);
					__builder.AddComponentParameter(54, "Size", "sm");
					__builder.AddComponentParameter(55, "Weight", "quiet");
					__builder.AddComponentParameter(56, "Disabled", RuntimeHelpers.TypeCheck(busy == report.Id));
					__builder.AddComponentParameter(57, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Withdraw(report))));
					__builder.AddAttribute(58, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(59, (armed == report.Id) ? "Withdraw it? Press again" : "Withdraw");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static bool In(string filter, Report r)
	{
		string status;
		if (!(filter == "Open"))
		{
			if (filter == "Answered")
			{
				status = r.Status;
				bool flag = ((status == "Resolved" || status == "Closed") ? true : false);
				return flag || (!string.IsNullOrEmpty(r.Reply) && r.Status != "Withdrawn");
			}
			return true;
		}
		status = r.Status;
		return (status == "New" || status == "Seen") ? true : false;
	}

	private static string StatusLabel(Report r)
	{
		return r.Status switch
		{
			"New" => "Received",
			"Seen" => "Looking into it",
			"Resolved" => "Fixed",
			_ => r.Status,
		};
	}

	private static string StatusHelp(Report r)
	{
		return r.Status switch
		{
			"New" => "Nobody has worked on it yet, or it needs more to go on.",
			"Seen" => "Read and kept open.",
			"Resolved" => "Fixed.",
			"Closed" => "No change is coming from this one: it works as printed, was fixed already, or will not be done.",
			_ => "You took this back.",
		};
	}

	private static string CategoryLabel(string category)
	{
		return category switch
		{
			"rules" => "Rules bug",
			"ui" => "Something looks wrong",
			"suggestion" => "Suggestion",
			_ => "Other",
		};
	}

	private static string? Game(Report r)
	{
		if (string.IsNullOrEmpty(r.HeroName) && string.IsNullOrEmpty(r.VillainName))
		{
			return null;
		}
		string text = (string.IsNullOrEmpty(r.VillainName) ? r.HeroName : (r.HeroName + " vs " + r.VillainName));
		if (!string.IsNullOrEmpty(r.Difficulty))
		{
			text = text + ", " + r.Difficulty;
		}
		if (r.TurnNumber <= 0)
		{
			return text;
		}
		return $"{text}, turn {r.TurnNumber}";
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			HttpResponseMessage httpResponseMessage = await Send(HttpMethod.Get, "api/feedback/my");
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				reports = (await httpResponseMessage.Content.ReadFromJsonAsync<List<Report>>()) ?? new List<Report>();
			}
			else
			{
				failed = true;
			}
		}
		catch
		{
			failed = true;
		}
		loaded = true;
		if (!failed && reports.Any((Report r) => r.Status == "Resolved" || !string.IsNullOrEmpty(r.Reply)))
		{
			try
			{
				await Send(HttpMethod.Post, "api/feedback/my/resolved/ack");
			}
			catch
			{
			}
		}
	}

	private Task<HttpResponseMessage> Send(HttpMethod method, string url)
	{
		HttpRequestMessage httpRequestMessage = new HttpRequestMessage(method, url);
		httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
		return Http.SendAsync(httpRequestMessage);
	}

	private async Task Withdraw(Report report)
	{
		if (armed != report.Id)
		{
			armed = report.Id;
			return;
		}
		armed = null;
		busy = report.Id;
		try
		{
			if ((await Send(HttpMethod.Post, $"api/feedback/{report.Id}/withdraw")).IsSuccessStatusCode)
			{
				report.Status = "Withdrawn";
			}
			else
			{
				Toast.ShowError("That report has already been dealt with, or could not be withdrawn.");
			}
		}
		catch
		{
			Toast.ShowError("That report could not be withdrawn. Try again in a moment.");
		}
		finally
		{
			busy = null;
		}
	}
}
