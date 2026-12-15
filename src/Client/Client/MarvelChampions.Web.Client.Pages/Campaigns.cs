using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[Route("/campaigns")]
public class Campaigns : ComponentBase
{
	private bool loaded;

	private bool isAuthenticated;

	private string? error;

	private string joinCode = "";

	private List<CampaignSummaryDto> campaigns = new List<CampaignSummaryDto>();

	private List<CampaignRunDto> runs = new List<CampaignRunDto>();

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private CustomContentFilter Custom { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "Campaigns - Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cmps");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cmps__back t-label");
		__builder.AddAttribute(10, "href", "/");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cmps__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Play");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"cmps__head\"><div class=\"page__eyebrow\">Play</div>\n      <h1 class=\"page__title\">Campaigns</h1>\n      <p class=\"t-prose t-ink-3 cmps__intro\">\n        A campaign is a set of scenarios played in order, where the result of one affects\n        the next. You keep the same hero throughout, and you can change your deck between\n        chapters. Play solo, multi-handed, or online with friends.\n      </p></header>");
		if (!loaded)
		{
			__builder.AddMarkupContent(18, "<p class=\"t-prose t-ink-3\">Loading campaigns…</p>");
		}
		else if (!isAuthenticated)
		{
			__builder.AddMarkupContent(19, "<p class=\"t-prose\">Campaigns save your progress, so you need an account to play one.</p>\n      ");
			__builder.OpenElement(20, "div");
			__builder.AddAttribute(21, "style", "margin-top:var(--s-4)");
			__builder.OpenComponent<Button>(22);
			__builder.AddComponentParameter(23, "Href", "/login?returnUrl=%2Fcampaigns");
			__builder.AddComponentParameter(24, "Weight", "primary");
			__builder.AddAttribute(25, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(26, "Sign in");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		else if (error != null)
		{
			__builder.OpenElement(27, "p");
			__builder.AddAttribute(28, "class", "t-prose t-ink-3");
			__builder.AddContent(29, error);
			__builder.CloseElement();
		}
		else
		{
			if (runs.Count > 0)
			{
				__builder.AddMarkupContent(30, "<h2 class=\"cmps__section t-label t-label--lg\">Your runs</h2>\n        ");
				__builder.OpenElement(31, "ul");
				__builder.AddAttribute(32, "class", "cmps__runs");
				foreach (CampaignRunDto item in runs.Where((CampaignRunDto r) => r.Status != "Abandoned"))
				{
					__builder.OpenElement(33, "li");
					__builder.AddContent(34, RunRow(item));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (runs.Any((CampaignRunDto r) => r.Status == "Abandoned"))
				{
					__builder.OpenElement(35, "details");
					__builder.AddAttribute(36, "class", "cmps__abandoned");
					__builder.OpenElement(37, "summary");
					__builder.AddAttribute(38, "class", "t-small t-ink-3");
					__builder.AddContent(39, "Abandoned runs (");
					__builder.AddContent(40, runs.Count((CampaignRunDto r) => r.Status == "Abandoned"));
					__builder.AddContent(41, ")");
					__builder.CloseElement();
					__builder.AddMarkupContent(42, "\n            ");
					__builder.OpenElement(43, "ul");
					__builder.AddAttribute(44, "class", "cmps__runs");
					foreach (CampaignRunDto item2 in runs.Where((CampaignRunDto r) => r.Status == "Abandoned"))
					{
						__builder.OpenElement(45, "li");
						__builder.AddContent(46, RunRow(item2));
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
			}
			__builder.OpenElement(47, "form");
			__builder.AddAttribute(48, "class", "cmps__join");
			__builder.AddAttribute(49, "onsubmit", EventCallback.Factory.Create<EventArgs>((object)this, (Action)JoinByCode));
			__builder.AddEventPreventDefaultAttribute(50, "onsubmit", value: true);
			__builder.OpenElement(51, "label");
			__builder.AddAttribute(52, "class", "field");
			__builder.AddMarkupContent(53, "<span class=\"t-label\">Invited to a run?</span>\n          ");
			__builder.OpenElement(54, "input");
			__builder.AddAttribute(55, "class", "field__input");
			__builder.AddAttribute(56, "type", "text");
			__builder.AddAttribute(57, "maxlength", "12");
			__builder.AddAttribute(58, "placeholder", "Invite code");
			__builder.AddAttribute(59, "value", BindConverter.FormatValue(joinCode));
			__builder.AddAttribute(60, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				joinCode = __value;
			}, joinCode));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(61, "\n        ");
			__builder.OpenComponent<Button>(62);
			__builder.AddComponentParameter(63, "Type", "submit");
			__builder.AddComponentParameter(64, "Size", "sm");
			__builder.AddComponentParameter(65, "Disabled", RuntimeHelpers.TypeCheck(string.IsNullOrWhiteSpace(joinCode)));
			__builder.AddAttribute(66, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(67, "Open");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
			if (campaigns.Count == 0)
			{
				__builder.AddMarkupContent(68, "<h2 class=\"cmps__section t-label t-label--lg\">Campaigns</h2>\n        ");
				__builder.AddMarkupContent(69, "<p class=\"t-prose t-ink-3\">No campaigns are available yet.</p>");
			}
			else
			{
				(string, List<CampaignSummaryDto>)[] array = new (string, List<CampaignSummaryDto>)[2]
				{
					("Official campaigns", campaigns.Where((CampaignSummaryDto x) => x.IsOfficial).ToList()),
					("Custom campaigns", Custom.ShowCustom ? campaigns.Where((CampaignSummaryDto x) => !x.IsOfficial).ToList() : new List<CampaignSummaryDto>())
				};
				for (int num = 0; num < array.Length; num++)
				{
					var (textContent, list) = array[num];
					if (list.Count == 0)
					{
						continue;
					}
					__builder.OpenElement(70, "h2");
					__builder.AddAttribute(71, "class", "cmps__section t-label t-label--lg");
					__builder.AddContent(72, textContent);
					__builder.CloseElement();
					__builder.AddMarkupContent(73, "\n          ");
					__builder.OpenElement(74, "ul");
					__builder.AddAttribute(75, "class", "cmps__list");
					foreach (CampaignSummaryDto c in list)
					{
						__builder.OpenElement(76, "li");
						__builder.AddAttribute(77, "class", "cmp-card");
						__builder.OpenElement(78, "a");
						__builder.AddAttribute(79, "class", "cmp-card__body");
						__builder.AddAttribute(80, "href", "/campaigns/" + c.Id);
						__builder.OpenElement(81, "h2");
						__builder.AddAttribute(82, "class", "cmp-card__title");
						__builder.AddContent(83, c.Title);
						__builder.CloseElement();
						__builder.AddMarkupContent(84, "\n                ");
						__builder.OpenElement(85, "p");
						__builder.AddAttribute(86, "class", "cmp-card__blurb t-prose t-ink-2");
						__builder.AddContent(87, c.Blurb);
						__builder.CloseElement();
						__builder.AddMarkupContent(88, "\n                ");
						__builder.OpenElement(89, "div");
						__builder.AddAttribute(90, "class", "cmp-card__meta t-small t-ink-3");
						__builder.OpenElement(91, "span");
						__builder.AddContent(92, c.ChapterCount);
						__builder.AddContent(93, " chapters");
						__builder.CloseElement();
						int num2 = runs.Count((CampaignRunDto r) => r.CampaignId == c.Id && r.Status != "Abandoned");
						if (num2 > 0)
						{
							__builder.AddMarkupContent(94, "<span class=\"cmp-card__dot\">·</span>\n                    ");
							__builder.OpenElement(95, "span");
							__builder.AddContent(96, num2);
							__builder.AddContent(97, " ");
							__builder.AddContent(98, (num2 == 1) ? "run" : "runs");
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.CloseElement();
						if (c.IsOfficial)
						{
							__builder.OpenElement(99, "p");
							__builder.AddAttribute(100, "class", "cmp-card__credit t-small t-ink-3");
							__builder.AddMarkupContent(101, "Official campaign · ");
							__builder.OpenElement(102, "b");
							__builder.AddContent(103, c.BoxName);
							__builder.CloseElement();
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(104, "p");
							__builder.AddAttribute(105, "class", "cmp-card__credit t-small t-ink-3");
							__builder.AddMarkupContent(106, "\n                  By ");
							__builder.OpenElement(107, "b");
							__builder.AddContent(108, c.Creator);
							__builder.CloseElement();
							__builder.AddMarkupContent(109, " —\n                  ");
							__builder.OpenElement(110, "a");
							__builder.AddAttribute(111, "href", c.OriginUrl);
							__builder.AddAttribute(112, "target", "_blank");
							__builder.AddAttribute(113, "rel", "noopener noreferrer");
							__builder.AddContent(114, c.Origin);
							__builder.CloseElement();
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		await Custom.LoadAsync();
		isAuthenticated = (await AuthState.GetAuthenticationStateAsync()).User.Identity?.IsAuthenticated ?? false;
		if (isAuthenticated)
		{
			try
			{
				campaigns = (await Http.GetFromJsonAsync<List<CampaignSummaryDto>>("api/campaigns")) ?? new List<CampaignSummaryDto>();
				runs = (await Http.GetFromJsonAsync<List<CampaignRunDto>>("api/campaigns/runs")) ?? new List<CampaignRunDto>();
			}
			catch (Exception ex)
			{
				error = "Campaigns could not be loaded: " + ex.Message;
			}
		}
		loaded = true;
	}

	private void JoinByCode()
	{
		string text = joinCode.Trim();
		if (text.Length > 0)
		{
			Navigation.NavigateTo("/campaigns/join/" + Uri.EscapeDataString(text));
		}
	}

	private int ChapterCount(string campaignId)
	{
		return campaigns.FirstOrDefault((CampaignSummaryDto c) => c.Id == campaignId)?.ChapterCount ?? 0;
	}

	private string Progress(CampaignRunDto r)
	{
		int num = ChapterCount(r.CampaignId);
		if (r.Status != "Active")
		{
			if (num <= 0)
			{
				return "";
			}
			return $"{Math.Min(r.ChapterIndex, num)} of {num} chapters";
		}
		if (num > 0)
		{
			return $"Chapter {r.ChapterIndex + 1} of {num}";
		}
		return $"Chapter {r.ChapterIndex + 1}";
	}

	private static string StatusLabel(string status)
	{
		if (!(status == "Active"))
		{
			return status;
		}
		return "In progress";
	}

	private static string Players(CampaignRunDto r)
	{
		List<string> list = (from s in r.Seats
			where s.HasMember || s.IsHost
			select (!s.IsYou) ? s.MemberName : "you" into n
			where !string.IsNullOrEmpty(n)
			select n).Distinct().ToList();
		if (list.Count == 0)
		{
			list.Add(r.IsHost ? "you" : (r.HostName ?? "host"));
		}
		string text = ((r.Identities.Count > 0) ? (" · " + string.Join(", ", r.Identities)) : "");
		return string.Join(", ", list) + text;
	}

	private RenderFragment RunRow(CampaignRunDto r)
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(115, "a");
			__builder2.AddAttribute(116, "class", "cmps__run");
			__builder2.AddAttribute(117, "href", $"/campaigns/run/{r.Id}");
			__builder2.OpenElement(118, "span");
			__builder2.AddAttribute(119, "class", "cmps__runname");
			__builder2.OpenElement(120, "b");
			__builder2.AddContent(121, string.IsNullOrWhiteSpace(r.Name) ? r.CampaignTitle : r.Name);
			__builder2.CloseElement();
			if (!string.IsNullOrWhiteSpace(r.Name))
			{
				__builder2.OpenElement(122, "span");
				__builder2.AddAttribute(123, "class", "t-small t-ink-3");
				__builder2.AddContent(124, r.CampaignTitle);
				__builder2.CloseElement();
			}
			__builder2.CloseElement();
			__builder2.AddMarkupContent(125, "\n            ");
			__builder2.OpenElement(126, "span");
			__builder2.AddAttribute(127, "class", "cmps__runmeta t-small t-ink-3");
			__builder2.OpenElement(128, "span");
			__builder2.AddAttribute(129, "class", "crun__status crun__status--" + r.Status.ToLowerInvariant());
			__builder2.AddContent(130, StatusLabel(r.Status));
			__builder2.CloseElement();
			__builder2.AddMarkupContent(131, "\n                ");
			__builder2.OpenElement(132, "span");
			__builder2.AddContent(133, Progress(r));
			__builder2.CloseElement();
			if (r.IsExpert)
			{
				__builder2.AddMarkupContent(134, "<span>Expert campaign</span>");
			}
			__builder2.OpenElement(135, "span");
			__builder2.AddContent(136, CampaignRun.DifficultyLabel(r.StandardTier, r.ExpertTier));
			__builder2.CloseElement();
			__builder2.AddMarkupContent(137, "\n                ");
			__builder2.OpenElement(138, "span");
			__builder2.AddContent(139, Players(r));
			__builder2.CloseElement();
			__builder2.CloseElement();
			__builder2.AddMarkupContent(140, "\n            ");
			__builder2.OpenComponent<Glyph>(141);
			__builder2.AddComponentParameter(142, "Name", "chevron-right");
			__builder2.AddComponentParameter(143, "Size", RuntimeHelpers.TypeCheck(16));
			__builder2.AddComponentParameter(144, "Class", "cmps__rungo");
			__builder2.CloseComponent();
			__builder2.CloseElement();
		};
	}
}
