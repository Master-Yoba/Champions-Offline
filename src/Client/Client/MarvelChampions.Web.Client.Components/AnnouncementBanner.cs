using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components;

public class AnnouncementBanner : ComponentBase, IDisposable
{
	private AnnouncementDto? announcement;

	private bool dismissed;

	private string? dismissedId;

	private bool isNewVisitor;

	private Timer? timer;

	private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30L);

	private const string DismissedKey = "announcement-dismissed-id";

	private string LevelIcon
	{
		get
		{
			string text = announcement?.Level;
			if (!(text == "critical"))
			{
				if (text == "info")
				{
					return "ℹ";
				}
				return "⚠";
			}
			return "⚠";
		}
	}

	private string? Countdown
	{
		get
		{
			DateTime? dateTime = announcement?.ExpiresAt;
			if (dateTime.HasValue)
			{
				DateTime valueOrDefault = dateTime.GetValueOrDefault();
				TimeSpan timeSpan = valueOrDefault - DateTime.UtcNow;
				if (timeSpan <= TimeSpan.Zero)
				{
					return null;
				}
				if (!(timeSpan.TotalMinutes < 1.0))
				{
					return $"in {(int)Math.Ceiling(timeSpan.TotalMinutes)} min";
				}
				return "in under a minute";
			}
			return null;
		}
	}

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private GameHubService HubService { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (announcement != null && !dismissed && (announcement.Audience != "new" || isNewVisitor))
		{
			if (Ui.IsV2)
			{
				__builder.OpenElement(0, "div");
				__builder.AddAttribute(1, "class", "notice notice--" + announcement.Level);
				__builder.AddAttribute(2, "role", "status");
				__builder.OpenComponent<Glyph>(3);
				__builder.AddComponentParameter(4, "Name", RuntimeHelpers.TypeCheck((announcement.Level == "info") ? "info" : "warning"));
				__builder.AddComponentParameter(5, "Size", RuntimeHelpers.TypeCheck(15));
				__builder.AddComponentParameter(6, "Class", "notice__icon");
				__builder.CloseComponent();
				__builder.AddMarkupContent(7, "\n        ");
				__builder.OpenElement(8, "span");
				__builder.AddAttribute(9, "class", "notice__text");
				__builder.AddContent(10, announcement.Message);
				if (!string.IsNullOrEmpty(announcement.LinkUrl))
				{
					__builder.OpenElement(11, "a");
					__builder.AddAttribute(12, "class", "notice__link");
					__builder.AddAttribute(13, "href", announcement.LinkUrl);
					__builder.AddAttribute(14, "target", "_blank");
					__builder.AddAttribute(15, "rel", "noopener");
					__builder.AddContent(16, announcement.LinkText ?? announcement.LinkUrl);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				string countdown = Countdown;
				if (countdown != null)
				{
					__builder.OpenElement(17, "span");
					__builder.AddAttribute(18, "class", "notice__when t-label");
					__builder.AddContent(19, countdown);
					__builder.CloseElement();
				}
				__builder.OpenElement(20, "button");
				__builder.AddAttribute(21, "type", "button");
				__builder.AddAttribute(22, "class", "notice__x");
				__builder.AddAttribute(23, "aria-label", "Dismiss");
				__builder.AddAttribute(24, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Dismiss));
				__builder.AddContent(25, "×");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(26, "div");
				__builder.AddAttribute(27, "class", "announcement-banner level-" + announcement.Level);
				__builder.AddAttribute(28, "role", "status");
				__builder.OpenElement(29, "span");
				__builder.AddAttribute(30, "class", "announcement-icon");
				__builder.AddAttribute(31, "aria-hidden", "true");
				__builder.AddContent(32, LevelIcon);
				__builder.CloseElement();
				__builder.AddMarkupContent(33, "\n        ");
				__builder.OpenElement(34, "span");
				__builder.AddAttribute(35, "class", "announcement-text");
				__builder.AddContent(36, announcement.Message);
				__builder.CloseElement();
				string countdown2 = Countdown;
				if (countdown2 != null)
				{
					__builder.OpenElement(37, "span");
					__builder.AddAttribute(38, "class", "announcement-countdown");
					__builder.AddContent(39, countdown2);
					__builder.CloseElement();
				}
				__builder.OpenElement(40, "button");
				__builder.AddAttribute(41, "class", "announcement-dismiss");
				__builder.AddAttribute(42, "title", "Dismiss");
				__builder.AddAttribute(43, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Dismiss));
				__builder.AddMarkupContent(44, "×");
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		__builder.AddMarkupContent(45, "<style>\n    .announcement-banner {\n        position: sticky;\n        top: 0;\n        z-index: 2000;\n        display: flex;\n        align-items: center;\n        gap: 0.6rem;\n        padding: 0.55rem 1rem;\n        font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif;\n        font-size: 0.9rem;\n        line-height: 1.35;\n        border-bottom: 1px solid;\n    }\n\n    .announcement-banner.level-info {\n        background: #12304d;\n        border-bottom-color: #2b5f92;\n        color: #d6e8fb;\n    }\n\n    .announcement-banner.level-warning {\n        background: #4a3410;\n        border-bottom-color: #8a6520;\n        color: #ffeccc;\n    }\n\n    .announcement-banner.level-critical {\n        background: #521a1a;\n        border-bottom-color: #9a3535;\n        color: #ffdcdc;\n    }\n\n    .announcement-icon {\n        flex-shrink: 0;\n        font-size: 1rem;\n    }\n\n    .announcement-text {\n        flex: 1;\n        min-width: 0;\n        font-weight: 500;\n        overflow-wrap: anywhere;\n    }\n\n    .announcement-countdown {\n        flex-shrink: 0;\n        font-variant-numeric: tabular-nums;\n        opacity: 0.85;\n        white-space: nowrap;\n    }\n\n    .announcement-dismiss {\n        flex-shrink: 0;\n        background: none;\n        border: none;\n        color: inherit;\n        opacity: 0.65;\n        font-size: 1.25rem;\n        line-height: 1;\n        padding: 0 0.25rem;\n        cursor: pointer;\n    }\n\n    .announcement-dismiss:hover {\n        opacity: 1;\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		HubService.OnAnnouncement += OnPushed;
		try
		{
			dismissedId = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "announcement-dismissed-id" });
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
		await Refresh();
		timer = new Timer(async (object? _) =>
		{
			await InvokeAsync(async () =>
			{
				await Refresh();
				StateHasChanged();
			});
		}, null, PollInterval, PollInterval);
	}

	private async Task Refresh()
	{
		try
		{
			Apply(await Http.GetFromJsonAsync<List<AnnouncementDto>>("api/announcement"));
		}
		catch
		{
		}
	}

	public void Apply(List<AnnouncementDto>? all)
	{
		AnnouncementDto announcementDto = (announcement = all?.FirstOrDefault((AnnouncementDto a) => a.Placement == "bar" && !string.IsNullOrEmpty(a.Message)));
		dismissed = announcementDto != null && announcementDto.Id == dismissedId;
	}

	private async Task Dismiss()
	{
		dismissed = true;
		dismissedId = announcement?.Id;
		try
		{
			if (dismissedId != null)
			{
				await JS.InvokeVoidAsync("localStorage.setItem", "announcement-dismissed-id", dismissedId);
			}
		}
		catch
		{
		}
	}

	private void OnPushed(List<AnnouncementDto>? latest)
	{
		InvokeAsync(() =>
		{
			Apply(latest);
			StateHasChanged();
		});
	}

	public void Dispose()
	{
		HubService.OnAnnouncement -= OnPushed;
		timer?.Dispose();
	}
}
