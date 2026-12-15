using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[Route("/replays/public")]
public class PublicReplays : ComponentBase
{
	private const int PageSize = 30;

	private List<ReplayMetadataDto> replays = new List<ReplayMetadataDto>();

	private int page = 1;

	private bool isLoading = true;

	private bool canLoadMore;

	private string? errorMessage;

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Ui.IsV2)
		{
			__builder.AddMarkupContent(0, "<p class=\"page\"><span class=\"page__inner t-prose t-ink-3\">Taking you to the replay library…</span></p>");
			return;
		}
		__builder.OpenElement(1, "div");
		__builder.AddAttribute(2, "class", "public-replays-container");
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "replay-header");
		__builder.AddMarkupContent(5, "<h1>\ud83c\udf10 Public Replays</h1>\n        ");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "header-actions");
		__builder.OpenElement(8, "button");
		__builder.AddAttribute(9, "class", "btn btn-secondary");
		__builder.AddAttribute(10, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Navigation.NavigateTo("/replays");
		}));
		__builder.AddMarkupContent(11, "<i class=\"fas fa-folder\"></i> My Replays\n            ");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(12, "\n\n    ");
		__builder.AddMarkupContent(13, "<p class=\"subtitle\">Games players have chosen to share. Anyone can watch these.</p>\n\n    ");
		__builder.OpenElement(14, "div");
		__builder.AddAttribute(15, "class", "replay-content");
		if (isLoading && replays.Count == 0)
		{
			__builder.AddMarkupContent(16, "<div class=\"empty-state\"><div class=\"spinner-border text-light\" role=\"status\"><span class=\"visually-hidden\">Loading...</span></div>\n                <h3>Loading Public Replays...</h3></div>");
		}
		else if (!string.IsNullOrEmpty(errorMessage))
		{
			__builder.OpenElement(17, "div");
			__builder.AddAttribute(18, "class", "empty-state");
			__builder.AddMarkupContent(19, "<i class=\"fas fa-exclamation-triangle fa-4x text-warning mb-3\"></i>\n                ");
			__builder.AddMarkupContent(20, "<h3>Error Loading Replays</h3>\n                ");
			__builder.OpenElement(21, "p");
			__builder.AddAttribute(22, "class", "text-danger");
			__builder.AddContent(23, errorMessage);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else if (replays.Count == 0)
		{
			__builder.AddMarkupContent(24, "<div class=\"empty-state\"><i class=\"fas fa-globe fa-4x text-muted mb-3\"></i>\n                <h3>No Public Replays Yet</h3>\n                <p class=\"text-muted\">When players share a replay, it will show up here.</p></div>");
		}
		else
		{
			__builder.OpenElement(25, "div");
			__builder.AddAttribute(26, "class", "replay-grid");
			foreach (ReplayMetadataDto replay in replays)
			{
				__builder.OpenElement(27, "div");
				__builder.AddAttribute(28, "class", "replay-card");
				__builder.OpenElement(29, "div");
				__builder.AddAttribute(30, "class", "replay-card-header");
				__builder.OpenElement(31, "h4");
				__builder.AddContent(32, replay.GameName);
				__builder.CloseElement();
				__builder.AddMarkupContent(33, "\n                            ");
				__builder.OpenElement(34, "span");
				__builder.AddAttribute(35, "class", "replay-date");
				__builder.AddContent(36, replay.RecordedAt.ToLocalTime().ToString("MMM dd, yyyy HH:mm"));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(37, "\n                        ");
				__builder.OpenElement(38, "div");
				__builder.AddAttribute(39, "class", "replay-card-body");
				__builder.OpenElement(40, "div");
				__builder.AddAttribute(41, "class", "replay-info");
				__builder.OpenElement(42, "div");
				__builder.AddAttribute(43, "class", "info-row");
				__builder.AddMarkupContent(44, "<i class=\"fas fa-user\"></i>\n                                    ");
				__builder.OpenElement(45, "span");
				__builder.AddContent(46, string.IsNullOrEmpty(replay.OwnerName) ? "Guest" : replay.OwnerName);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(47, "\n                                ");
				__builder.OpenElement(48, "div");
				__builder.AddAttribute(49, "class", "info-row");
				__builder.AddMarkupContent(50, "<i class=\"fas fa-users\"></i>\n                                    ");
				__builder.OpenElement(51, "span");
				__builder.AddContent(52, string.Join(", ", replay.Players));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(53, "\n                                ");
				__builder.OpenElement(54, "div");
				__builder.AddAttribute(55, "class", "info-row");
				__builder.AddMarkupContent(56, "<i class=\"fas fa-skull\"></i>\n                                    ");
				__builder.OpenElement(57, "span");
				__builder.AddContent(58, "vs ");
				__builder.AddContent(59, replay.Villain);
				__builder.CloseElement();
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(replay.Outcome))
				{
					__builder.OpenElement(60, "div");
					__builder.AddAttribute(61, "class", "info-row");
					__builder.AddMarkupContent(62, "<i class=\"fas fa-trophy\"></i>\n                                        ");
					__builder.OpenElement(63, "span");
					__builder.AddContent(64, replay.Outcome);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(65, "div");
				__builder.AddAttribute(66, "class", "info-row");
				__builder.AddMarkupContent(67, "<i class=\"fas fa-eye\"></i>\n                                    ");
				__builder.OpenElement(68, "span");
				__builder.AddContent(69, replay.ViewCount);
				__builder.AddContent(70, " views");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(71, "\n                        ");
				__builder.OpenElement(72, "div");
				__builder.AddAttribute(73, "class", "replay-card-footer");
				__builder.OpenElement(74, "button");
				__builder.AddAttribute(75, "class", "btn btn-sm btn-primary");
				__builder.AddAttribute(76, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					WatchReplay(replay);
				}));
				__builder.AddMarkupContent(77, "<i class=\"fas fa-play\"></i> Watch\n                            ");
				__builder.CloseElement();
				__builder.AddMarkupContent(78, "\n                            ");
				__builder.OpenElement(79, "button");
				__builder.AddAttribute(80, "class", "btn btn-sm btn-secondary");
				__builder.AddAttribute(81, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => CopyShareLink(replay)));
				__builder.AddMarkupContent(82, "<i class=\"fas fa-link\"></i> Copy link\n                            ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (canLoadMore)
			{
				__builder.OpenElement(83, "div");
				__builder.AddAttribute(84, "class", "load-more-row");
				__builder.OpenElement(85, "button");
				__builder.AddAttribute(86, "class", "btn btn-secondary");
				__builder.AddAttribute(87, "disabled", isLoading);
				__builder.AddAttribute(88, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LoadMore));
				if (isLoading)
				{
					__builder.AddMarkupContent(89, "<span>Loading...</span>");
				}
				else
				{
					__builder.AddMarkupContent(90, "<span><i class=\"fas fa-chevron-down\"></i> Load more</span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(91, "<style>\n    .public-replays-container {\n        min-height: 100vh;\n        background: linear-gradient(135deg, #1a1a2e 0%, #0f0f1e 100%);\n        padding: 2rem;\n    }\n\n    .replay-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 0.5rem;\n        padding-bottom: 1rem;\n        border-bottom: 1px solid rgba(255, 255, 255, 0.1);\n    }\n\n    .replay-header h1 {\n        color: white;\n        margin: 0;\n        font-size: 2rem;\n    }\n\n    .subtitle {\n        color: rgba(255, 255, 255, 0.6);\n        margin: 0 0 2rem 0;\n    }\n\n    .replay-content {\n        max-width: 1400px;\n        margin: 0 auto;\n    }\n\n    .empty-state {\n        text-align: center;\n        padding: 4rem 2rem;\n        color: white;\n    }\n\n    .replay-grid {\n        display: grid;\n        grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));\n        gap: 1.5rem;\n    }\n\n    .replay-card {\n        background: rgba(255, 255, 255, 0.05);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 12px;\n        overflow: hidden;\n        transition: all 0.3s ease;\n    }\n\n    .replay-card:hover {\n        background: rgba(255, 255, 255, 0.08);\n        border-color: rgba(255, 255, 255, 0.2);\n        transform: translateY(-4px);\n        box-shadow: 0 8px 24px rgba(0, 0, 0, 0.4);\n    }\n\n    .replay-card-header {\n        padding: 1rem 1.25rem;\n        background: rgba(255, 0, 0, 0.1);\n        border-bottom: 1px solid rgba(255, 255, 255, 0.1);\n    }\n\n    .replay-card-header h4 {\n        margin: 0;\n        color: white;\n        font-size: 1.1rem;\n    }\n\n    .replay-date {\n        color: rgba(255, 255, 255, 0.6);\n        font-size: 0.85rem;\n    }\n\n    .replay-card-body {\n        padding: 1.25rem;\n    }\n\n    .replay-info {\n        display: flex;\n        flex-direction: column;\n        gap: 0.75rem;\n    }\n\n    .info-row {\n        display: flex;\n        align-items: center;\n        gap: 0.75rem;\n        color: rgba(255, 255, 255, 0.8);\n        font-size: 0.9rem;\n    }\n\n    .info-row i {\n        width: 20px;\n        color: rgba(255, 255, 255, 0.5);\n    }\n\n    .replay-card-footer {\n        padding: 1rem 1.25rem;\n        background: rgba(0, 0, 0, 0.2);\n        display: flex;\n        gap: 0.5rem;\n        justify-content: center;\n    }\n\n    .load-more-row {\n        display: flex;\n        justify-content: center;\n        margin: 2rem 0;\n    }\n\n    .btn {\n        padding: 0.5rem 1rem;\n        border: none;\n        border-radius: 6px;\n        cursor: pointer;\n        font-weight: 500;\n        transition: all 0.2s ease;\n        color: white;\n    }\n\n    .btn-primary {\n        background: linear-gradient(135deg, #ff0000, #cc0000);\n    }\n\n    .btn-primary:hover {\n        background: linear-gradient(135deg, #ff3333, #ff0000);\n        transform: translateY(-2px);\n    }\n\n    .btn-secondary {\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid rgba(255, 255, 255, 0.2);\n    }\n\n    .btn-secondary:hover {\n        background: rgba(255, 255, 255, 0.15);\n    }\n\n    .btn-sm {\n        padding: 0.35rem 0.75rem;\n        font-size: 0.85rem;\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		if (Ui.IsV2)
		{
			Navigation.NavigateTo("/replays", forceLoad: false, replace: true);
		}
		else
		{
			await LoadPage();
		}
	}

	private async Task LoadPage()
	{
		isLoading = true;
		errorMessage = null;
		StateHasChanged();
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, $"api/replay/public?page={page}&pageSize={30}");
			httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
			HttpResponseMessage httpResponseMessage = await Http.SendAsync(httpRequestMessage);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				List<ReplayMetadataDto> list = (await httpResponseMessage.Content.ReadFromJsonAsync<List<ReplayMetadataDto>>()) ?? new List<ReplayMetadataDto>();
				replays.AddRange(list);
				canLoadMore = list.Count == 30;
			}
			else
			{
				errorMessage = "Could not load public replays.";
			}
		}
		catch (Exception ex)
		{
			errorMessage = "Failed to load public replays: " + ex.Message;
		}
		finally
		{
			isLoading = false;
			StateHasChanged();
		}
	}

	private async Task LoadMore()
	{
		page++;
		await LoadPage();
	}

	private void WatchReplay(ReplayMetadataDto replay)
	{
		Navigation.NavigateTo("/replay/" + replay.Id);
	}

	private async Task CopyShareLink(ReplayMetadataDto replay)
	{
		try
		{
			string text = Navigation.BaseUri.TrimEnd('/') + "/replay/" + replay.Id;
			await JSRuntime.InvokeVoidAsync("navigator.clipboard.writeText", text);
			ToastService.ShowSuccess("Share link copied to clipboard!");
		}
		catch
		{
			ToastService.ShowError("Failed to copy link");
		}
	}
}
