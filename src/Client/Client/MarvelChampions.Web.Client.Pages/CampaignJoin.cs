using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[Route("/campaigns/join/{Code}")]
public class CampaignJoin : ComponentBase
{
	private bool loaded;

	private bool isAuthenticated;

	private bool busy;

	private int? pickedSeat;

	private string? error;

	private string? joinError;

	private CampaignInvitePreviewDto? preview;

	[Parameter]
	public string Code { get; set; } = string.Empty;

	private string LoginHref => "/login?returnUrl=" + Uri.EscapeDataString("/campaigns/join/" + Code);

	private string RunHref => $"/campaigns/run/{preview?.RunId}";

	private bool ChooseSeat
	{
		get
		{
			if (preview != null)
			{
				return preview.Seats.Any((CampaignInviteSeatDto s) => !string.IsNullOrEmpty(s.HeroName) && !s.Taken);
			}
			return false;
		}
	}

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "Join a campaign - Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cmp");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cmp__back t-label");
		__builder.AddAttribute(10, "href", "/campaigns");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cmp__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Campaigns");
		__builder.CloseElement();
		if (!loaded)
		{
			__builder.AddMarkupContent(16, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (!isAuthenticated)
		{
			__builder.AddMarkupContent(17, "<header class=\"cmp__head\"><div class=\"page__eyebrow\">Campaign invite</div>\n        <h1 class=\"page__title\">You're invited</h1></header>\n      ");
			__builder.AddMarkupContent(18, "<p class=\"t-prose\">A campaign run keeps your seat between chapters, so you need an account to join one.</p>\n      ");
			__builder.OpenElement(19, "div");
			__builder.AddAttribute(20, "style", "margin-top:var(--s-4)");
			__builder.OpenComponent<Button>(21);
			__builder.AddComponentParameter(22, "Href", RuntimeHelpers.TypeCheck(LoginHref));
			__builder.AddComponentParameter(23, "Weight", "primary");
			__builder.AddAttribute(24, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(25, "Sign in to join");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		else if (preview == null)
		{
			__builder.AddMarkupContent(26, "<header class=\"cmp__head\"><h1 class=\"page__title\">Invite not found</h1></header>\n      ");
			__builder.OpenElement(27, "p");
			__builder.AddAttribute(28, "class", "t-prose t-ink-3");
			__builder.AddContent(29, error ?? "No campaign run has that code. It may have been withdrawn; ask the host for a new one.");
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(30, "header");
			__builder.AddAttribute(31, "class", "cmp__head");
			__builder.AddMarkupContent(32, "<div class=\"page__eyebrow\">Campaign invite</div>\n        ");
			__builder.OpenElement(33, "h1");
			__builder.AddAttribute(34, "class", "page__title");
			__builder.AddContent(35, string.IsNullOrWhiteSpace(preview.RunName) ? preview.CampaignTitle : preview.RunName);
			__builder.CloseElement();
			__builder.AddMarkupContent(36, "\n        ");
			__builder.OpenElement(37, "p");
			__builder.AddAttribute(38, "class", "t-small t-ink-3");
			__builder.AddContent(39, preview.CampaignTitle);
			__builder.AddMarkupContent(40, " · hosted by ");
			__builder.AddContent(41, preview.HostName);
			__builder.AddMarkupContent(42, " ·\n          ");
			__builder.AddContent(43, (preview.Status == "Active") ? $"chapter {preview.ChapterIndex + 1} of {preview.ChapterCount} next" : preview.Status.ToLowerInvariant());
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenComponent<Panel>(44);
			__builder.AddComponentParameter(45, "Title", "Seats");
			__builder.AddComponentParameter(46, "Class", "cmp__begin");
			__builder.AddAttribute(47, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.OpenElement(48, "ul");
				renderTreeBuilder.AddAttribute(49, "class", "crun__joinseats");
				foreach (CampaignInviteSeatDto seat2 in preview.Seats)
				{
					CampaignInviteSeatDto seat = seat2;
					renderTreeBuilder.OpenElement(50, "li");
					if (ChooseSeat && !seat.Taken)
					{
						renderTreeBuilder.OpenElement(51, "label");
						renderTreeBuilder.AddAttribute(52, "class", "crun__mode");
						renderTreeBuilder.OpenElement(53, "input");
						renderTreeBuilder.AddAttribute(54, "type", "radio");
						renderTreeBuilder.AddAttribute(55, "name", "seat");
						renderTreeBuilder.AddAttribute(56, "checked", pickedSeat == seat.SeatNumber);
						renderTreeBuilder.AddAttribute(57, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () =>
						{
							pickedSeat = seat.SeatNumber;
						}));
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(58, "\n                  ");
						renderTreeBuilder.OpenElement(59, "span");
						renderTreeBuilder.OpenElement(60, "b");
						renderTreeBuilder.AddContent(61, "Player ");
						renderTreeBuilder.AddContent(62, seat.SeatNumber);
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(63, " · ");
						renderTreeBuilder.AddContent(64, seat.HeroName);
						renderTreeBuilder.AddContent(65, " ");
						renderTreeBuilder.AddMarkupContent(66, "<span class=\"t-small t-ink-3\">free</span>");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
					}
					else
					{
						renderTreeBuilder.OpenElement(67, "span");
						renderTreeBuilder.OpenElement(68, "b");
						renderTreeBuilder.AddContent(69, "Player ");
						renderTreeBuilder.AddContent(70, seat.SeatNumber);
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddContent(71, string.IsNullOrEmpty(seat.HeroName) ? "" : (" · " + seat.HeroName));
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(72, "\n                ");
						renderTreeBuilder.OpenElement(73, "span");
						renderTreeBuilder.AddAttribute(74, "class", "t-small t-ink-3");
						renderTreeBuilder.AddContent(75, seat.Taken ? seat.MemberName : "free");
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
				if (preview.YouAreMember)
				{
					renderTreeBuilder.AddMarkupContent(76, "<p class=\"t-prose\">You're already in this run.</p>\n          ");
					renderTreeBuilder.OpenElement(77, "div");
					renderTreeBuilder.AddAttribute(78, "class", "cmp__beginact");
					renderTreeBuilder.OpenComponent<Button>(79);
					renderTreeBuilder.AddComponentParameter(80, "Weight", "primary");
					renderTreeBuilder.AddComponentParameter(81, "Href", RuntimeHelpers.TypeCheck(RunHref));
					renderTreeBuilder.AddAttribute(82, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(83, "Open the run");
					}));
					renderTreeBuilder.CloseComponent();
					renderTreeBuilder.CloseElement();
				}
				else if (preview.CanJoin)
				{
					renderTreeBuilder.OpenElement(84, "p");
					renderTreeBuilder.AddAttribute(85, "class", "t-small t-ink-2");
					renderTreeBuilder.AddContent(86, ChooseSeat ? "Heroes are locked for the whole campaign: you take on the seat's hero, its deck changes and its part of the log." : "You take the next seat. Heroes are chosen when the first chapter is played, and stay for the whole campaign.");
					renderTreeBuilder.CloseElement();
					if (!string.IsNullOrEmpty(joinError))
					{
						renderTreeBuilder.OpenElement(87, "p");
						renderTreeBuilder.AddAttribute(88, "class", "chap__seaterr t-small");
						renderTreeBuilder.AddContent(89, joinError);
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.OpenElement(90, "div");
					renderTreeBuilder.AddAttribute(91, "class", "cmp__beginact");
					renderTreeBuilder.OpenComponent<Button>(92);
					renderTreeBuilder.AddComponentParameter(93, "Weight", "primary");
					renderTreeBuilder.AddComponentParameter(94, "Disabled", RuntimeHelpers.TypeCheck(busy || (ChooseSeat && !pickedSeat.HasValue)));
					renderTreeBuilder.AddComponentParameter(95, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Join)));
					renderTreeBuilder.AddAttribute(96, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(97, busy ? "Joining…" : "Join this run");
					}));
					renderTreeBuilder.CloseComponent();
					renderTreeBuilder.CloseElement();
				}
				else
				{
					renderTreeBuilder.OpenElement(98, "p");
					renderTreeBuilder.AddAttribute(99, "class", "t-prose t-ink-3");
					renderTreeBuilder.AddContent(100, preview.Reason ?? "This run can't be joined right now.");
					renderTreeBuilder.CloseElement();
				}
			}));
			__builder.CloseComponent();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		isAuthenticated = (await AuthState.GetAuthenticationStateAsync()).User.Identity?.IsAuthenticated ?? false;
		if (isAuthenticated)
		{
			try
			{
				HttpResponseMessage httpResponseMessage = await Http.GetAsync("api/campaigns/invites/" + Uri.EscapeDataString(Code.Trim()));
				if (httpResponseMessage.IsSuccessStatusCode)
				{
					preview = await httpResponseMessage.Content.ReadFromJsonAsync<CampaignInvitePreviewDto>();
					List<CampaignInviteSeatDto> list = preview?.Seats.Where((CampaignInviteSeatDto s) => !string.IsNullOrEmpty(s.HeroName) && !s.Taken).ToList();
					if (list != null && list.Count == 1)
					{
						pickedSeat = list[0].SeatNumber;
					}
				}
			}
			catch (Exception ex)
			{
				error = "The invite could not be loaded: " + ex.Message;
			}
		}
		loaded = true;
	}

	private async Task Join()
	{
		busy = true;
		joinError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/campaigns/invites/" + Uri.EscapeDataString(Code.Trim()) + "/join", new JoinCampaignRunRequest
			{
				SeatNumber = (ChooseSeat ? pickedSeat : ((int?)null))
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				joinError = await httpResponseMessage.Content.ReadAsStringAsync();
				return;
			}
			CampaignRunDto campaignRunDto = await httpResponseMessage.Content.ReadFromJsonAsync<CampaignRunDto>();
			Navigation.NavigateTo($"/campaigns/run/{campaignRunDto?.Id ?? preview.RunId}");
		}
		catch (Exception ex)
		{
			joinError = ex.Message;
		}
		finally
		{
			busy = false;
		}
	}
}
