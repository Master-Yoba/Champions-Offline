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
[Route("/admin/release-track")]
public class AdminReleaseTrack : ComponentBase
{
	private List<ReleaseTrackItemDto>? rows;

	private bool showPublic;

	private string? open;

	private string draftStage = "Built";

	private string? draftNote;

	private string? draftAccount;

	private bool busy;

	private string? error;

	private IEnumerable<ReleaseTrackItemDto> Shown => from r in rows ?? new List<ReleaseTrackItemDto>()
		where showPublic || r.Stage != "Public"
		orderby OwnerRank(r.Stage), r.StageSince, r.Name
		select r;

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
		{
			renderTreeBuilder2.AddMarkupContent(2, "Admin · Release track");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/admin/submissions");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Submissions");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Admin</div>\n        <h1 class=\"page__title\">Release track</h1>\n        <p class=\"page__sub\">\n          Private heroes, scenarios, sets and card packs, with whose move it is. Designers move\n          their own items from testing to release approved on /creators/mine. Releasing is still /go-public.\n        </p></div></header>");
		List<ReleaseTrackItemDto> list = rows;
		if (list != null && list.Count > 0)
		{
			__builder.OpenElement(18, "div");
			__builder.AddAttribute(19, "class", "rtr__counts t-small");
			string[] all = ReleaseStage.All;
			foreach (string st in all)
			{
				int num2 = rows.Count((ReleaseTrackItemDto releaseTrackItemDto) => releaseTrackItemDto.Stage == st);
				if (num2 != 0)
				{
					__builder.OpenElement(20, "span");
					__builder.OpenElement(21, "b");
					__builder.AddContent(22, num2);
					__builder.CloseElement();
					__builder.AddContent(23, " ");
					__builder.AddContent(24, ReleaseStage.Label(st).ToLowerInvariant());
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
		__builder.AddAttribute(31, "class", "seg__btn " + ((!showPublic) ? "is-on" : ""));
		__builder.AddAttribute(32, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			showPublic = false;
		}));
		__builder.AddContent(33, "Private");
		__builder.CloseElement();
		__builder.AddMarkupContent(34, "\n      ");
		__builder.OpenElement(35, "button");
		__builder.AddAttribute(36, "type", "button");
		__builder.AddAttribute(37, "class", "seg__btn " + (showPublic ? "is-on" : ""));
		__builder.AddAttribute(38, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			showPublic = true;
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
			__builder.AddAttribute(46, "class", "rtr__wrap");
			__builder.OpenElement(47, "table");
			__builder.AddAttribute(48, "class", "rtr");
			__builder.AddMarkupContent(49, "<thead><tr><th>Item</th><th>Designer</th><th>Stage</th><th class=\"rtr__num\">Days</th><th>Move</th><th></th></tr></thead>\n          ");
			__builder.OpenElement(50, "tbody");
			foreach (ReleaseTrackItemDto r in Shown)
			{
				string text = ReleaseStage.Owner(r.Stage);
				__builder.OpenElement(51, "tr");
				__builder.AddAttribute(52, "class", (open == r.Name) ? "is-open" : "");
				__builder.SetKey(r.Name);
				__builder.OpenElement(53, "td");
				__builder.OpenElement(54, "div");
				__builder.AddAttribute(55, "class", "rtr__name");
				__builder.AddContent(56, r.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(57, "\n                  ");
				__builder.OpenElement(58, "div");
				__builder.AddAttribute(59, "class", "t-small t-ink-3");
				__builder.AddContent(60, r.Kind);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(61, "\n                ");
				__builder.OpenElement(62, "td");
				__builder.AddContent(63, r.Designer);
				if (r.DesignerAccount != null)
				{
					__builder.OpenElement(64, "div");
					__builder.AddAttribute(65, "class", "t-small t-ink-3");
					__builder.AddContent(66, r.DesignerAccount);
					__builder.CloseElement();
				}
				else if (r.Designer != "In-house" && !r.DesignerLinked)
				{
					__builder.AddMarkupContent(67, "<div class=\"t-small t-ink-3\">No account linked</div>");
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(68, "\n                ");
				__builder.OpenElement(69, "td");
				__builder.AddContent(70, ReleaseStage.Label(r.Stage));
				__builder.CloseElement();
				__builder.AddMarkupContent(71, "\n                ");
				__builder.OpenElement(72, "td");
				__builder.AddAttribute(73, "class", "rtr__num");
				__builder.AddContent(74, Days(r));
				__builder.CloseElement();
				__builder.AddMarkupContent(75, "\n                ");
				__builder.OpenElement(76, "td");
				__builder.OpenElement(77, "span");
				__builder.AddAttribute(78, "class", "rtr__owner rtr__owner--" + text.ToLowerInvariant());
				__builder.AddContent(79, OwnerLabel(r));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(80, "\n                ");
				__builder.OpenElement(81, "td");
				__builder.OpenComponent<Button>(82);
				__builder.AddComponentParameter(83, "Size", "sm");
				__builder.AddComponentParameter(84, "Weight", "quiet");
				__builder.AddComponentParameter(85, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					Toggle(r);
				})));
				__builder.AddAttribute(86, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(87, (open == r.Name) ? "Close" : "Edit");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
				if (!(open == r.Name))
				{
					continue;
				}
				__builder.OpenElement(88, "tr");
				__builder.AddAttribute(89, "class", "rtr__edit");
				__builder.OpenElement(90, "td");
				__builder.AddAttribute(91, "colspan", "6");
				__builder.OpenElement(92, "div");
				__builder.AddAttribute(93, "class", "rtr__editgrid");
				__builder.OpenElement(94, "label");
				__builder.AddAttribute(95, "class", "field");
				__builder.AddMarkupContent(96, "<span class=\"t-label\">Stage</span>\n                        ");
				__builder.OpenElement(97, "select");
				__builder.AddAttribute(98, "class", "field__input");
				__builder.AddAttribute(99, "value", BindConverter.FormatValue(draftStage));
				__builder.AddAttribute(100, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					draftStage = __value;
				}, draftStage));
				__builder.SetUpdatesAttributeName("value");
				string[] all = ReleaseStage.All;
				foreach (string text2 in all)
				{
					__builder.OpenElement(101, "option");
					__builder.AddAttribute(102, "value", text2);
					__builder.AddContent(103, ReleaseStage.Label(text2));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(104, "\n                      ");
				__builder.OpenElement(105, "label");
				__builder.AddAttribute(106, "class", "field");
				__builder.AddMarkupContent(107, "<span class=\"t-label\">Note</span>\n                        ");
				__builder.OpenElement(108, "input");
				__builder.AddAttribute(109, "class", "field__input");
				__builder.AddAttribute(110, "maxlength", "500");
				__builder.AddAttribute(111, "placeholder", r.Note ?? "What changed");
				__builder.AddAttribute(112, "value", BindConverter.FormatValue(draftNote));
				__builder.AddAttribute(113, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					draftNote = __value;
				}, draftNote));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(114, "\n                      ");
				__builder.OpenElement(115, "div");
				__builder.AddAttribute(116, "class", "row row--2");
				__builder.OpenComponent<Button>(117);
				__builder.AddComponentParameter(118, "Size", "sm");
				__builder.AddComponentParameter(119, "Weight", "primary");
				__builder.AddComponentParameter(120, "Disabled", RuntimeHelpers.TypeCheck(busy));
				__builder.AddComponentParameter(121, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Save(r))));
				__builder.AddAttribute(122, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(123, "Save");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
				if (r.Designer != "In-house")
				{
					__builder.OpenElement(124, "div");
					__builder.AddAttribute(125, "class", "rtr__editgrid rtr__editgrid--acct");
					__builder.OpenElement(126, "label");
					__builder.AddAttribute(127, "class", "field");
					__builder.AddMarkupContent(128, "<span class=\"t-label\">Designer's account email</span>\n                          ");
					__builder.OpenElement(129, "input");
					__builder.AddAttribute(130, "class", "field__input");
					__builder.AddAttribute(131, "type", "email");
					__builder.AddAttribute(132, "placeholder", r.DesignerAccount ?? ("Only needed without a submission under " + r.Designer));
					__builder.AddAttribute(133, "value", BindConverter.FormatValue(draftAccount));
					__builder.AddAttribute(134, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
					{
						draftAccount = __value;
					}, draftAccount));
					__builder.SetUpdatesAttributeName("value");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(135, "\n                        ");
					__builder.OpenElement(136, "div");
					__builder.AddAttribute(137, "class", "row row--2");
					__builder.OpenComponent<Button>(138);
					__builder.AddComponentParameter(139, "Size", "sm");
					__builder.AddComponentParameter(140, "Disabled", RuntimeHelpers.TypeCheck(busy));
					__builder.AddComponentParameter(141, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => SaveAccount(r))));
					__builder.AddAttribute(142, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(143, (string.IsNullOrWhiteSpace(draftAccount) && r.DesignerAccount != null) ? "Unlink" : "Link account");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(144, "ol");
				__builder.AddAttribute(145, "class", "rtr__hist t-small");
				foreach (ReleaseTrackEventDto item in r.History)
				{
					__builder.OpenElement(146, "li");
					__builder.OpenElement(147, "span");
					__builder.AddAttribute(148, "class", "t-ink-3");
					__builder.AddContent(149, item.At.ToLocalTime().ToString("MMM d"));
					__builder.CloseElement();
					__builder.AddMarkupContent(150, "\n                          ");
					RenderTreeBuilder renderTreeBuilder = __builder;
					string? textContent;
					if (item.FromStage == null)
					{
						textContent = "Started at";
					}
					else
					{
						textContent = ((item.FromStage == item.ToStage) ? "Note on" : (ReleaseStage.Label(item.FromStage) + " to"));
					}
					renderTreeBuilder.AddContent(151, textContent);
					__builder.AddMarkupContent(152, "\n                          ");
					__builder.AddContent(153, ReleaseStage.Label(item.ToStage));
					__builder.AddMarkupContent(154, "\n                          ");
					__builder.OpenElement(155, "span");
					__builder.AddAttribute(156, "class", "t-ink-3");
					__builder.AddContent(157, "(");
					__builder.AddContent(158, item.By.ToLowerInvariant());
					__builder.AddContent(159, ")");
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(item.Note))
					{
						__builder.OpenElement(160, "span");
						__builder.AddMarkupContent(161, "&nbsp;· ");
						__builder.AddContent(162, item.Note);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(163, "\n\n");
		__builder.AddMarkupContent(164, "<style>\n    .rtr__counts { display: flex; flex-wrap: wrap; gap: var(--s-2) var(--s-4); margin: var(--s-4) 0; color: var(--ink-2); }\n    .rtr__counts b { color: var(--ink-1); }\n    .rtr__wrap { margin-top: var(--s-5); overflow-x: auto; max-width: 1100px; }\n    .rtr { width: 100%; border-collapse: collapse; font-size: var(--fs-small); }\n    .rtr th { text-align: left; color: var(--ink-3); font-weight: var(--wt-strong); padding: var(--s-2) var(--s-3); border-bottom: 1px solid var(--line-1); white-space: nowrap; }\n    .rtr td { padding: var(--s-2) var(--s-3); border-bottom: 1px solid var(--line-1); color: var(--ink-2); vertical-align: top; }\n    .rtr tr.is-open td { background: var(--g-2); }\n    .rtr__name { color: var(--ink-1); font-weight: var(--wt-strong); }\n    .rtr__num { text-align: right; font-variant-numeric: tabular-nums; }\n    .rtr__owner { white-space: nowrap; }\n    .rtr__owner--admin, .rtr__owner--us { color: var(--hero-ink); font-weight: var(--wt-strong); }\n    .rtr__edit td { background: var(--g-2); }\n    .rtr__editgrid { display: grid; grid-template-columns: minmax(10rem, 14rem) 1fr auto; gap: var(--s-3); align-items: end; }\n    .rtr__editgrid--acct { grid-template-columns: 1fr auto; margin-top: var(--s-3); }\n    .rtr__hist { margin: var(--s-3) 0 0; padding-left: var(--s-4); display: grid; gap: var(--s-1); }\n    @media (max-width: 640px) {\n        .rtr th:nth-child(2), .rtr td:nth-child(2), .rtr th:nth-child(4), .rtr td:nth-child(4) { display: none; }\n        .rtr__editgrid { grid-template-columns: 1fr; }\n    }\n</style>");
	}

	private static int OwnerRank(string stage)
	{
		return ReleaseStage.Owner(stage) switch
		{
			"Admin" => 0,
			"Us" => 1,
			"Designer" => 2,
			_ => 3,
		};
	}

	private static int Days(ReleaseTrackItemDto r)
	{
		return Math.Max(0, (int)(DateTime.UtcNow - r.StageSince).TotalDays);
	}

	private static string OwnerLabel(ReleaseTrackItemDto r)
	{
		return ReleaseStage.Owner(r.Stage) switch
		{
			"Admin" => (r.Stage == "Built") ? "Admin: grant it" : "Admin: confirm release",
			"Us" => "Us: ship fixes",
			"Designer" => r.Designer,
			_ => "",
		};
	}

	protected override async Task OnInitializedAsync()
	{
		await Load();
	}

	private void Toggle(ReleaseTrackItemDto r)
	{
		if (open == r.Name)
		{
			open = null;
			return;
		}
		open = r.Name;
		draftStage = r.Stage;
		draftNote = null;
		draftAccount = r.DesignerAccount;
	}

	private async Task Load()
	{
		try
		{
			rows = (await Http.GetFromJsonAsync<List<ReleaseTrackItemDto>>("api/release-track")) ?? new List<ReleaseTrackItemDto>();
		}
		catch (Exception ex)
		{
			error = ex.Message;
			rows = new List<ReleaseTrackItemDto>();
		}
	}

	private async Task SaveAccount(ReleaseTrackItemDto r)
	{
		busy = true;
		error = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/release-track/designer", new ReleaseTrackDesignerDto
			{
				Name = r.Name,
				Email = draftAccount
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				error = await httpResponseMessage.Content.ReadAsStringAsync();
				return;
			}
			open = null;
			await Load();
		}
		finally
		{
			busy = false;
		}
	}

	private async Task Save(ReleaseTrackItemDto r)
	{
		busy = true;
		error = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/release-track/stage", new ReleaseTrackUpdateDto
			{
				Name = r.Name,
				Stage = draftStage,
				Note = draftNote
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				error = await httpResponseMessage.Content.ReadAsStringAsync();
			}
			open = null;
			await Load();
		}
		finally
		{
			busy = false;
		}
	}
}
