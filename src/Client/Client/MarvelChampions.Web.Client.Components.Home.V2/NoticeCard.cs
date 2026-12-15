using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class NoticeCard : ComponentBase, IDisposable
{
	private const string DismissedKey = "announcement-dismissed-card";

	private AnnouncementDto? notice;

	private bool dismissed;

	private string? dismissedId;

	private bool isNewVisitor;

	private bool audienceOk
	{
		get
		{
			if (!(notice?.Audience != "new"))
			{
				return isNewVisitor;
			}
			return true;
		}
	}

	[Inject]
	private GameHubService HubService { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (notice != null && !dismissed && audienceOk)
		{
			__builder.OpenElement(0, "aside");
			__builder.AddAttribute(1, "class", "notice-card notice-card--" + notice.Level);
			__builder.AddAttribute(2, "role", "note");
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "notice-card__body");
			__builder.OpenElement(5, "p");
			__builder.AddAttribute(6, "class", "notice-card__text");
			__builder.AddContent(7, notice.Message);
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(notice.LinkUrl))
			{
				__builder.OpenElement(8, "a");
				__builder.AddAttribute(9, "class", "notice-card__link");
				__builder.AddAttribute(10, "href", notice.LinkUrl);
				__builder.AddAttribute(11, "target", "_blank");
				__builder.AddAttribute(12, "rel", "noopener");
				__builder.AddContent(13, notice.LinkText ?? notice.LinkUrl);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(14, "\n        ");
			__builder.OpenElement(15, "button");
			__builder.AddAttribute(16, "type", "button");
			__builder.AddAttribute(17, "class", "notice__x");
			__builder.AddAttribute(18, "aria-label", "Dismiss");
			__builder.AddAttribute(19, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Dismiss));
			__builder.AddContent(20, "×");
			__builder.CloseElement();
			__builder.CloseElement();
		}
	}

	protected override async Task OnInitializedAsync()
	{
		HubService.OnAnnouncement += OnPushed;
		try
		{
			dismissedId = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "announcement-dismissed-card" });
		}
		catch
		{
		}
		try
		{
			isNewVisitor = await JSRuntimeExtensions.InvokeAsync<bool>(JS, "mcVisit.isNew", Array.Empty<object>());
		}
		catch
		{
		}
		try
		{
			Apply(await Http.GetFromJsonAsync<List<AnnouncementDto>>("api/announcement"));
		}
		catch
		{
		}
	}

	private void Apply(List<AnnouncementDto>? all)
	{
		notice = all?.FirstOrDefault((AnnouncementDto a) => a.Placement == "card" && !string.IsNullOrEmpty(a.Message));
		dismissed = notice != null && notice.Id == dismissedId;
	}

	private async Task Dismiss()
	{
		dismissed = true;
		dismissedId = notice?.Id;
		try
		{
			if (dismissedId != null)
			{
				await JS.InvokeVoidAsync("localStorage.setItem", "announcement-dismissed-card", dismissedId);
			}
		}
		catch
		{
		}
	}

	private void OnPushed(List<AnnouncementDto>? all)
	{
		InvokeAsync(() =>
		{
			Apply(all);
			StateHasChanged();
		});
	}

	public void Dispose()
	{
		HubService.OnAnnouncement -= OnPushed;
	}
}
