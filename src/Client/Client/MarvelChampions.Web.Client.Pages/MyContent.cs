using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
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
[Route("/creators/mine")]
public class MyContent : ComponentBase
{
	private List<ReleaseTrackItemDto>? rows;

	private List<ContentSubmissionDto>? subs;

	private bool loading = true;

	private bool unauthorized;

	private string? busy;

	private string? error;

	private const int ReminderDays = 7;

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "My submissions - Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/creators");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Creators");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.OpenElement(17, "header");
		__builder.AddAttribute(18, "class", "cyc__head");
		__builder.AddMarkupContent(19, "<div><div class=\"page__eyebrow\">Custom content</div>\n        <h1 class=\"page__title\">My submissions</h1>\n        <p class=\"page__sub\">\n          What you've sent in and where each piece is on the way to release. Play your content\n          with your own account while it's in designer testing. When you're happy with it, press\n          Mark ready for release and we'll make it public for every player.\n        </p></div>");
		if (!loading && !unauthorized)
		{
			__builder.OpenComponent<Button>(20);
			__builder.AddComponentParameter(21, "Href", "/creators/submit");
			__builder.AddComponentParameter(22, "Weight", "primary");
			__builder.AddAttribute(23, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(24, "Send in content");
			}));
			__builder.CloseComponent();
		}
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(error))
		{
			__builder.OpenElement(25, "p");
			__builder.AddAttribute(26, "class", "t-small t-danger");
			__builder.AddContent(27, error);
			__builder.CloseElement();
		}
		if (loading)
		{
			__builder.AddMarkupContent(28, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (unauthorized)
		{
			__builder.AddMarkupContent(29, "<p class=\"t-prose\">Sign in to see the content you've sent in.</p>\n      ");
			__builder.OpenElement(30, "div");
			__builder.AddAttribute(31, "style", "margin-top:var(--s-4)");
			__builder.OpenComponent<Button>(32);
			__builder.AddComponentParameter(33, "Href", "/login?returnUrl=/creators/mine");
			__builder.AddComponentParameter(34, "Weight", "primary");
			__builder.AddAttribute(35, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(36, "Sign in");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		else
		{
			__builder.AddMarkupContent(37, "<h2 class=\"t-label mine__h\">Your content</h2>");
			List<ReleaseTrackItemDto> list = rows;
			if (list == null || list.Count <= 0)
			{
				__builder.AddMarkupContent(38, "<p class=\"t-prose t-ink-3 mine__empty\">\n          Nothing built under your name yet. Content you <a href=\"/creators/submit\">send in</a> shows up here once it's built,\n          with the button to mark it ready for release.\n        </p>");
			}
			else
			{
				__builder.OpenElement(39, "div");
				__builder.AddAttribute(40, "class", "mine");
				foreach (ReleaseTrackItemDto r in from releaseTrackItemDto in rows
					orderby releaseTrackItemDto.Stage == "Public", releaseTrackItemDto.Name
					select releaseTrackItemDto)
				{
					__builder.OpenElement(41, "article");
					__builder.AddAttribute(42, "class", "mine__row");
					__builder.SetKey(r.Name);
					__builder.OpenElement(43, "div");
					__builder.AddAttribute(44, "class", "mine__head");
					__builder.OpenElement(45, "div");
					__builder.OpenElement(46, "div");
					__builder.AddAttribute(47, "class", "mine__name");
					__builder.AddContent(48, r.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(49, "\n                ");
					__builder.OpenElement(50, "div");
					__builder.AddAttribute(51, "class", "t-small t-ink-3");
					__builder.AddContent(52, r.Kind);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(53, "\n              ");
					__builder.OpenElement(54, "div");
					__builder.AddAttribute(55, "class", "mine__stage");
					__builder.OpenElement(56, "b");
					__builder.AddContent(57, ReleaseStage.Label(r.Stage));
					__builder.CloseElement();
					__builder.AddMarkupContent(58, "\n                ");
					__builder.OpenElement(59, "div");
					__builder.AddAttribute(60, "class", "t-small t-ink-3");
					__builder.AddContent(61, StageHint(r.Stage));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					if (r.Stage == "DesignerTesting")
					{
						if (DaysInStage(r) >= 7)
						{
							__builder.OpenElement(62, "p");
							__builder.AddAttribute(63, "class", "t-small mine__nudge");
							__builder.AddMarkupContent(64, "\n                  In designer testing for ");
							__builder.AddContent(65, DaysInStage(r));
							__builder.AddMarkupContent(66, " days. Play a game with it, and press\n                  Mark ready for release when it plays the way you want. It stays private until you do.\n                ");
							__builder.CloseElement();
						}
						__builder.OpenElement(67, "div");
						__builder.AddAttribute(68, "class", "row row--2 row--wrap");
						__builder.OpenComponent<Button>(69);
						__builder.AddComponentParameter(70, "Size", "sm");
						__builder.AddComponentParameter(71, "Weight", "primary");
						__builder.AddComponentParameter(72, "Disabled", RuntimeHelpers.TypeCheck(busy == r.Name));
						__builder.AddComponentParameter(73, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Ready(r))));
						__builder.AddAttribute(74, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(75, "Mark ready for release");
						}));
						__builder.CloseComponent();
						__builder.CloseElement();
					}
					__builder.OpenElement(76, "details");
					__builder.AddAttribute(77, "class", "mine__hist");
					__builder.AddMarkupContent(78, "<summary class=\"t-small\">History</summary>\n              ");
					__builder.OpenElement(79, "ol");
					__builder.AddAttribute(80, "class", "t-small");
					foreach (ReleaseTrackEventDto item in r.History)
					{
						__builder.OpenElement(81, "li");
						__builder.OpenElement(82, "span");
						__builder.AddAttribute(83, "class", "t-ink-3");
						__builder.AddContent(84, item.At.ToLocalTime().ToString("MMM d"));
						__builder.CloseElement();
						__builder.AddMarkupContent(85, "\n                    ");
						__builder.AddContent(86, ReleaseStage.Label(item.ToStage));
						if (!string.IsNullOrEmpty(item.Note))
						{
							__builder.OpenElement(87, "span");
							__builder.AddAttribute(88, "class", "t-ink-3");
							__builder.AddMarkupContent(89, "&nbsp;· ");
							__builder.AddContent(90, item.Note);
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.AddMarkupContent(91, "<h2 class=\"t-label mine__h\">Sent in</h2>");
			List<ContentSubmissionDto> list2 = subs;
			if (list2 == null || list2.Count <= 0)
			{
				__builder.AddMarkupContent(92, "<p class=\"t-prose t-ink-3 mine__empty\">\n          You haven't sent anything in yet. <a href=\"/creators/submit\">Send in the card images</a> for a hero,\n          scenario, modular set or aspect and basic cards you designed.\n        </p>");
			}
			else
			{
				__builder.OpenElement(93, "div");
				__builder.AddAttribute(94, "class", "mine");
				foreach (ContentSubmissionDto s in subs)
				{
					__builder.OpenElement(95, "article");
					__builder.AddAttribute(96, "class", "mine__row");
					__builder.SetKey(s.Id);
					__builder.OpenElement(97, "div");
					__builder.AddAttribute(98, "class", "mine__head");
					__builder.OpenElement(99, "div");
					__builder.OpenElement(100, "div");
					__builder.AddAttribute(101, "class", "mine__name");
					__builder.AddContent(102, string.Join(", ", s.Items.Select((ContentSubmissionItemDto x) => x.Name)));
					__builder.CloseElement();
					__builder.AddMarkupContent(103, "\n                  ");
					__builder.OpenElement(104, "div");
					__builder.AddAttribute(105, "class", "t-small t-ink-3");
					__builder.AddContent(106, string.Join(", ", s.Items.Select((ContentSubmissionItemDto x) => x.Type).Distinct()));
					__builder.AddMarkupContent(107, " · Sent ");
					__builder.AddContent(108, s.CreatedAt.ToLocalTime().ToString("MMM d, yyyy"));
					__builder.AddMarkupContent(109, " ·\n                    ");
					__builder.OpenElement(110, "a");
					__builder.AddAttribute(111, "href", s.DriveUrl);
					__builder.AddAttribute(112, "target", "_blank");
					__builder.AddAttribute(113, "rel", "noopener");
					__builder.AddContent(114, "Drive link");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(115, "\n                ");
					__builder.OpenElement(116, "div");
					__builder.AddAttribute(117, "class", "mine__stage");
					__builder.OpenElement(118, "b");
					__builder.AddContent(119, ContentSubmissionStatus.Label(s.Status));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(s.StatusNote))
					{
						__builder.OpenElement(120, "p");
						__builder.AddAttribute(121, "class", "t-small mine__note");
						__builder.AddContent(122, s.StatusNote);
						__builder.CloseElement();
					}
					__builder.OpenElement(123, "details");
					__builder.AddAttribute(124, "class", "mine__sent");
					__builder.AddMarkupContent(125, "<summary class=\"t-small\">What you sent</summary>");
					foreach (ContentSubmissionItemDto item2 in s.Items)
					{
						__builder.OpenElement(126, "div");
						__builder.AddAttribute(127, "class", "t-small");
						__builder.OpenElement(128, "div");
						__builder.AddAttribute(129, "class", "t-ink-1");
						__builder.AddContent(130, item2.Name);
						__builder.AddContent(131, " ");
						__builder.OpenElement(132, "span");
						__builder.AddAttribute(133, "class", "t-ink-3");
						__builder.AddContent(134, "(");
						__builder.AddContent(135, item2.Type.ToLowerInvariant());
						__builder.AddContent(136, ")");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(137, "\n                    ");
						__builder.OpenElement(138, "p");
						__builder.AddAttribute(139, "class", "mine__sent-text");
						__builder.AddContent(140, item2.HowItWorks);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					bool flag;
					switch (s.Status)
					{
					case "Pending":
					case "Approved":
					case "NeedsChanges":
						flag = true;
						break;
					default:
						flag = false;
						break;
					}
					if (flag)
					{
						__builder.OpenElement(141, "div");
						__builder.OpenComponent<Button>(142);
						__builder.AddComponentParameter(143, "Size", "sm");
						__builder.AddComponentParameter(144, "Weight", "quiet");
						__builder.AddComponentParameter(145, "Disabled", RuntimeHelpers.TypeCheck(busy == s.Id.ToString()));
						__builder.AddComponentParameter(146, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Withdraw(s))));
						__builder.AddAttribute(147, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(148, "Withdraw");
						}));
						__builder.CloseComponent();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(149, "\n\n");
		__builder.AddMarkupContent(150, "<style>\n    .mine { display: grid; gap: var(--s-3); margin-top: var(--s-3); max-width: 760px; }\n    .mine__h { margin: var(--s-6) 0 0; color: var(--ink-2); }\n    .mine__empty { margin: var(--s-3) 0 0; max-width: 760px; }\n    .mine__empty a { color: var(--hero-ink); }\n    .mine__note { margin: 0; color: var(--ink-2); white-space: pre-line; }\n    .mine__row a { color: var(--hero-ink); }\n    .mine__row { padding: var(--s-4); border: 1px solid var(--line-1); background: var(--g-2); display: grid; gap: var(--s-3); }\n    .mine__head { display: flex; justify-content: space-between; gap: var(--s-3); align-items: start; }\n    .mine__name { font-weight: var(--wt-strong); color: var(--ink-1); }\n    .mine__stage { text-align: right; color: var(--ink-1); }\n    .mine__hist summary { cursor: pointer; color: var(--ink-2); }\n    .mine__nudge { margin: 0; padding: var(--s-2) var(--s-3); border-left: 2px solid var(--accent); color: var(--ink-2); }\n    .mine__sent summary { cursor: pointer; color: var(--ink-2); }\n    .mine__sent > div { margin-top: var(--s-2); }\n    .mine__sent-text { margin: var(--s-1) 0 0; color: var(--ink-2); white-space: pre-line; }\n    .mine__hist ol { margin: var(--s-2) 0 0; padding-left: var(--s-4); display: grid; gap: var(--s-1); }\n    .mine a { color: var(--hero-ink); }\n</style>");
	}

	private static int DaysInStage(ReleaseTrackItemDto r)
	{
		if (!(r.StageSince == default(DateTime)))
		{
			return Math.Max(0, (int)(DateTime.UtcNow - DateTime.SpecifyKind(r.StageSince, DateTimeKind.Utc)).TotalDays);
		}
		return 0;
	}

	private static string StageHint(string stage)
	{
		return stage switch
		{
			"Built" => "We'll share it with your account next.",
			"DesignerTesting" => "Your turn: play it and tell us what's off.",
			"Fixing" => "We're fixing what you reported.",
			"ReleaseApproved" => "You approved it. We'll release it next.",
			"Public" => "Every player can use it.",
			_ => "",
		};
	}

	protected override async Task OnInitializedAsync()
	{
		await Load();
	}

	private async Task Load()
	{
		_ = 3;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.GetAsync("api/release-track/mine");
			HttpStatusCode statusCode = httpResponseMessage.StatusCode;
			if ((statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden) ? true : false)
			{
				unauthorized = true;
				return;
			}
			httpResponseMessage.EnsureSuccessStatusCode();
			rows = (await httpResponseMessage.Content.ReadFromJsonAsync<List<ReleaseTrackItemDto>>()) ?? new List<ReleaseTrackItemDto>();
			HttpResponseMessage httpResponseMessage2 = await Http.GetAsync("api/submissions/mine");
			statusCode = httpResponseMessage2.StatusCode;
			if ((statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden) ? true : false)
			{
				unauthorized = true;
				return;
			}
			httpResponseMessage2.EnsureSuccessStatusCode();
			subs = (await httpResponseMessage2.Content.ReadFromJsonAsync<List<ContentSubmissionDto>>()) ?? new List<ContentSubmissionDto>();
		}
		catch (Exception value)
		{
			Console.WriteLine($"MyContent load failed: {value}");
			error = "Your submissions didn't load. Refresh the page, and report it if it keeps happening.";
		}
		finally
		{
			loading = false;
		}
	}

	private async Task Withdraw(ContentSubmissionDto s)
	{
		busy = s.Id.ToString();
		error = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsync($"api/submissions/{s.Id}/withdraw", null);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				error = (await httpResponseMessage.Content.ReadAsStringAsync()).Trim('"');
			}
			await Load();
		}
		finally
		{
			busy = null;
		}
	}

	private async Task Ready(ReleaseTrackItemDto r)
	{
		busy = r.Name;
		error = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/release-track/ready", new ReleaseTrackUpdateDto
			{
				Name = r.Name
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				error = await httpResponseMessage.Content.ReadAsStringAsync();
			}
			await Load();
		}
		finally
		{
			busy = null;
		}
	}
}
