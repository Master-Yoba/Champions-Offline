using System;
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

[Authorize(Roles = "Admin")]
[Route("/admin/submissions")]
public class AdminSubmissions : ComponentBase
{
	private sealed class NoteDraft
	{
		public string? Note { get; set; }
	}

	private List<ContentSubmissionDto>? rows;

	private readonly Dictionary<Guid, NoteDraft> drafts = new Dictionary<Guid, NoteDraft>();

	private bool openOnly = true;

	private Guid? busy;

	private string? error;

	private static readonly string[] Closed = new string[3] { "Ready", "Rejected", "Withdrawn" };

	private IEnumerable<ContentSubmissionDto> Shown => (rows ?? new List<ContentSubmissionDto>()).Where((ContentSubmissionDto s) => !openOnly || !Enumerable.Contains(Closed, s.Status));

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Admin · Submissions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/admin/users");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Users");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Admin</div>\n        <h1 class=\"page__title\">Submissions</h1>\n        <p class=\"page__sub\">\n          Custom content sent in from /creators/submit. Approved submissions are built one at a\n          time by the content-queue run on the dev machine, then granted to the sender.\n        </p></div></header>");
		List<ContentSubmissionDto> list = rows;
		if (list != null && list.Count > 0)
		{
			__builder.OpenElement(18, "div");
			__builder.AddAttribute(19, "class", "asub__counts t-small");
			foreach (string st in ContentSubmissionStatus.All.Where((string text) => text != "Withdrawn"))
			{
				int num = rows.Count((ContentSubmissionDto r) => r.Status == st);
				if (num != 0)
				{
					__builder.OpenElement(20, "span");
					__builder.OpenElement(21, "b");
					__builder.AddContent(22, num);
					__builder.CloseElement();
					__builder.AddContent(23, " ");
					__builder.AddContent(24, ContentSubmissionStatus.Label(st).ToLowerInvariant());
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
		}
		__builder.OpenElement(25, "div");
		__builder.AddAttribute(26, "class", "seg");
		__builder.AddAttribute(27, "role", "radiogroup");
		__builder.AddAttribute(28, "aria-label", "Show");
		__builder.OpenElement(29, "button");
		__builder.AddAttribute(30, "type", "button");
		__builder.AddAttribute(31, "class", "seg__btn " + (openOnly ? "is-on" : ""));
		__builder.AddAttribute(32, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			openOnly = true;
		}));
		__builder.AddContent(33, "Open");
		__builder.CloseElement();
		__builder.AddMarkupContent(34, "\n      ");
		__builder.OpenElement(35, "button");
		__builder.AddAttribute(36, "type", "button");
		__builder.AddAttribute(37, "class", "seg__btn " + ((!openOnly) ? "is-on" : ""));
		__builder.AddAttribute(38, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			openOnly = false;
		}));
		__builder.AddContent(39, "All");
		__builder.CloseElement();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(error))
		{
			__builder.OpenElement(40, "p");
			__builder.AddAttribute(41, "class", "t-small t-danger");
			__builder.AddContent(42, error);
			__builder.CloseElement();
		}
		if (rows == null)
		{
			__builder.AddMarkupContent(43, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (!Shown.Any())
		{
			__builder.AddMarkupContent(44, "<p class=\"t-prose t-ink-3\">Nothing here.</p>");
		}
		else
		{
			__builder.OpenElement(45, "div");
			__builder.AddAttribute(46, "class", "asub");
			foreach (ContentSubmissionDto s in Shown)
			{
				NoteDraft draft = Draft(s);
				__builder.OpenElement(47, "article");
				__builder.AddAttribute(48, "class", "asub__row");
				__builder.SetKey(s.Id);
				__builder.OpenElement(49, "div");
				__builder.AddAttribute(50, "class", "asub__head");
				__builder.OpenElement(51, "div");
				__builder.OpenElement(52, "div");
				__builder.AddAttribute(53, "class", "asub__names");
				__builder.AddContent(54, string.Join(", ", s.Items.Select((ContentSubmissionItemDto x) => x.Name)));
				__builder.CloseElement();
				__builder.AddMarkupContent(55, "\n                ");
				__builder.OpenElement(56, "div");
				__builder.AddAttribute(57, "class", "t-small t-ink-3");
				__builder.AddContent(58, s.CreatorName);
				__builder.AddMarkupContent(59, " · @");
				__builder.AddContent(60, s.DiscordHandle);
				__builder.AddMarkupContent(61, " · account ");
				__builder.AddContent(62, s.AccountName ?? s.UserId);
				__builder.AddMarkupContent(63, "\n                  · sent ");
				__builder.AddContent(64, s.CreatedAt.ToLocalTime().ToString("MMM d, h:mm tt"));
				__builder.AddMarkupContent(65, "\n                  · ");
				__builder.OpenElement(66, "a");
				__builder.AddAttribute(67, "href", s.DriveUrl);
				__builder.AddAttribute(68, "target", "_blank");
				__builder.AddAttribute(69, "rel", "noopener");
				__builder.AddContent(70, "Drive");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(71, "\n              ");
				__builder.OpenElement(72, "span");
				__builder.AddAttribute(73, "class", "asub__status");
				__builder.AddContent(74, ContentSubmissionStatus.Label(s.Status));
				__builder.AddMarkupContent(75, "\n                ");
				__builder.OpenElement(76, "span");
				__builder.AddAttribute(77, "class", "t-ink-3");
				__builder.AddMarkupContent(78, "· ");
				__builder.AddContent(79, s.UpdatedAt.ToLocalTime().ToString("MMM d, h:mm tt"));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				foreach (ContentSubmissionItemDto item in s.Items)
				{
					__builder.OpenElement(80, "details");
					__builder.AddAttribute(81, "class", "asub__item");
					__builder.OpenElement(82, "summary");
					__builder.OpenElement(83, "b");
					__builder.AddContent(84, item.Type);
					__builder.CloseElement();
					__builder.AddMarkupContent(85, " · ");
					__builder.AddContent(86, item.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(87, "\n                ");
					__builder.OpenElement(88, "p");
					__builder.AddAttribute(89, "class", "t-small");
					__builder.AddContent(90, item.HowItWorks);
					__builder.CloseElement();
					if (!string.IsNullOrWhiteSpace(item.WallSquareIdeas))
					{
						__builder.OpenElement(91, "p");
						__builder.AddAttribute(92, "class", "t-small");
						__builder.AddMarkupContent(93, "<b>Wall squares:</b> ");
						__builder.AddContent(94, item.WallSquareIdeas);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if (!string.IsNullOrEmpty(s.AdminNote))
				{
					__builder.OpenElement(95, "p");
					__builder.AddAttribute(96, "class", "t-small t-ink-3 asub__adminnote");
					__builder.AddContent(97, s.AdminNote);
					__builder.CloseElement();
				}
				__builder.OpenElement(98, "label");
				__builder.AddAttribute(99, "class", "field");
				__builder.AddMarkupContent(100, "<span class=\"t-label\">Note to sender</span>\n              ");
				__builder.OpenElement(101, "textarea");
				__builder.AddAttribute(102, "class", "field__input");
				__builder.AddAttribute(103, "rows", "2");
				__builder.AddAttribute(104, "value", BindConverter.FormatValue(draft.Note));
				__builder.AddAttribute(105, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					draft.Note = __value;
				}, draft.Note));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(106, "\n            ");
				__builder.OpenElement(107, "div");
				__builder.AddAttribute(108, "class", "row row--2 row--wrap");
				bool flag;
				switch (s.Status)
				{
				case "Pending":
				case "NeedsChanges":
				case "Rejected":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (flag)
				{
					__builder.OpenComponent<Button>(109);
					__builder.AddComponentParameter(110, "Size", "sm");
					__builder.AddComponentParameter(111, "Weight", "primary");
					__builder.AddComponentParameter(112, "Disabled", RuntimeHelpers.TypeCheck(busy == s.Id));
					__builder.AddComponentParameter(113, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Set(s, "Approved"))));
					__builder.AddAttribute(114, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(115, "Approve");
					}));
					__builder.CloseComponent();
				}
				string status = s.Status;
				if ((status == "Pending" || status == "Approved") ? true : false)
				{
					__builder.OpenComponent<Button>(116);
					__builder.AddComponentParameter(117, "Size", "sm");
					__builder.AddComponentParameter(118, "Disabled", RuntimeHelpers.TypeCheck(busy == s.Id));
					__builder.AddComponentParameter(119, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Set(s, "NeedsChanges"))));
					__builder.AddAttribute(120, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(121, "Needs changes");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(122, "\n                ");
					__builder.OpenComponent<Button>(123);
					__builder.AddComponentParameter(124, "Size", "sm");
					__builder.AddComponentParameter(125, "Weight", "danger");
					__builder.AddComponentParameter(126, "Disabled", RuntimeHelpers.TypeCheck(busy == s.Id));
					__builder.AddComponentParameter(127, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Set(s, "Rejected"))));
					__builder.AddAttribute(128, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(129, "Reject");
					}));
					__builder.CloseComponent();
				}
				if (s.Status == "Building")
				{
					__builder.OpenComponent<Button>(130);
					__builder.AddComponentParameter(131, "Size", "sm");
					__builder.AddComponentParameter(132, "Disabled", RuntimeHelpers.TypeCheck(busy == s.Id));
					__builder.AddComponentParameter(133, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Set(s, "Approved"))));
					__builder.AddAttribute(134, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(135, "Put back in queue");
					}));
					__builder.CloseComponent();
				}
				__builder.OpenComponent<Button>(136);
				__builder.AddComponentParameter(137, "Size", "sm");
				__builder.AddComponentParameter(138, "Weight", "quiet");
				__builder.AddComponentParameter(139, "Disabled", RuntimeHelpers.TypeCheck(busy == s.Id));
				__builder.AddComponentParameter(140, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Set(s, s.Status))));
				__builder.AddAttribute(141, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(142, "Save note");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(143, "\n\n");
		__builder.AddMarkupContent(144, "<style>\n    .asub { display: grid; gap: var(--s-4); margin-top: var(--s-5); max-width: 900px; }\n    .asub__row { padding: var(--s-4); border: 1px solid var(--line-1); background: var(--g-2); display: grid; gap: var(--s-3); }\n    .asub__head { display: flex; justify-content: space-between; gap: var(--s-3); align-items: start; }\n    .asub__names { font-weight: var(--wt-strong); color: var(--ink-1); }\n    .asub__counts { display: flex; flex-wrap: wrap; gap: var(--s-2) var(--s-4); margin: var(--s-4) 0; color: var(--ink-2); }\n    .asub__counts b { color: var(--ink-1); }\n    .asub__status { font-size: var(--fs-small); color: var(--ink-2); white-space: nowrap; }\n    .asub__item summary { cursor: pointer; color: var(--ink-2); }\n    .asub__item p { white-space: pre-line; margin: var(--s-2) 0 0; }\n    .asub__adminnote { white-space: pre-line; margin: 0; }\n    .asub a { color: var(--hero-ink); }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		await Load();
	}

	private NoteDraft Draft(ContentSubmissionDto s)
	{
		if (!drafts.TryGetValue(s.Id, out NoteDraft value))
		{
			Dictionary<Guid, NoteDraft> dictionary = drafts;
			Guid id = s.Id;
			NoteDraft noteDraft = new NoteDraft
			{
				Note = s.StatusNote
			};
			value = noteDraft;
			dictionary[id] = noteDraft;
		}
		return value;
	}

	private async Task Load()
	{
		try
		{
			rows = (await Http.GetFromJsonAsync<List<ContentSubmissionDto>>("api/submissions/all")) ?? new List<ContentSubmissionDto>();
			drafts.Clear();
		}
		catch (Exception ex)
		{
			error = ex.Message;
			rows = new List<ContentSubmissionDto>();
		}
	}

	private async Task Set(ContentSubmissionDto s, string status)
	{
		busy = s.Id;
		error = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync($"api/submissions/{s.Id}/status", new ContentSubmissionStatusUpdateDto
			{
				Status = status,
				StatusNote = (Draft(s).Note ?? "")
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
