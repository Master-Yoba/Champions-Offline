using System;
using System.Threading.Tasks;
using System.Web;
using MarvelChampions.Web.Client.Components.Game;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[Route("/replay-viewer")]
[Route("/replay/{ReplayId}")]
public class ReplayViewerPage : ComponentBase
{
	private bool isLoading;

	private string? errorMessage;

	[Parameter]
	public string? ReplayId { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private ReplayService ReplayService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Ui.IsV2)
		{
			if (isLoading)
			{
				__builder.AddMarkupContent(0, "<div class=\"page\"><div class=\"page__inner\"><div class=\"page__eyebrow\">Replay</div>\n      <h1 class=\"page__title\">Loading</h1></div></div>");
			}
			else if (!string.IsNullOrEmpty(errorMessage))
			{
				__builder.OpenElement(1, "div");
				__builder.AddAttribute(2, "class", "page");
				__builder.OpenElement(3, "div");
				__builder.AddAttribute(4, "class", "page__inner");
				__builder.AddMarkupContent(5, "<div class=\"page__eyebrow\">Replay</div>\n      ");
				__builder.AddMarkupContent(6, "<h1 class=\"page__title\">Could not load it</h1>\n      ");
				__builder.OpenElement(7, "p");
				__builder.AddAttribute(8, "class", "page__sub");
				__builder.AddContent(9, errorMessage);
				__builder.CloseElement();
				__builder.AddMarkupContent(10, "\n      ");
				__builder.OpenElement(11, "div");
				__builder.AddAttribute(12, "style", "margin-top:var(--s-4)");
				__builder.OpenComponent<Button>(13);
				__builder.AddComponentParameter(14, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)BackToLibrary)));
				__builder.AddAttribute(15, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(16, "Replay library");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenComponent<ReplayViewer>(17);
				__builder.CloseComponent();
			}
			return;
		}
		__builder.OpenElement(18, "div");
		__builder.AddAttribute(19, "class", "replay-viewer-page");
		if (isLoading)
		{
			__builder.AddMarkupContent(20, "<div class=\"loading-state\"><div class=\"spinner-border text-light\" role=\"status\"><span class=\"visually-hidden\">Loading...</span></div>\n            <h3>Loading Replay...</h3></div>");
		}
		else if (!string.IsNullOrEmpty(errorMessage))
		{
			__builder.OpenElement(21, "div");
			__builder.AddAttribute(22, "class", "no-replay");
			__builder.AddMarkupContent(23, "<i class=\"fas fa-exclamation-triangle fa-4x text-warning mb-3\"></i>\n            ");
			__builder.AddMarkupContent(24, "<h3>Failed to Load Replay</h3>\n            ");
			__builder.OpenElement(25, "p");
			__builder.AddAttribute(26, "class", "text-danger");
			__builder.AddContent(27, errorMessage);
			__builder.CloseElement();
			__builder.AddMarkupContent(28, "\n            ");
			__builder.OpenElement(29, "button");
			__builder.AddAttribute(30, "class", "btn btn-primary");
			__builder.AddAttribute(31, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)BackToLibrary));
			__builder.AddMarkupContent(32, "<i class=\"fas fa-arrow-left\"></i> Go to Library\n            ");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else if (ReplayService.HasReplay)
		{
			__builder.OpenElement(33, "div");
			__builder.AddAttribute(34, "class", "viewer-header");
			__builder.OpenElement(35, "button");
			__builder.AddAttribute(36, "class", "btn-back");
			__builder.AddAttribute(37, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)BackToLibrary));
			__builder.AddMarkupContent(38, "<i class=\"fas fa-arrow-left\"></i> Back to Library\n            ");
			__builder.CloseElement();
			__builder.AddMarkupContent(39, "\n            ");
			__builder.OpenElement(40, "div");
			__builder.AddAttribute(41, "class", "replay-title");
			__builder.OpenElement(42, "h2");
			__builder.AddContent(43, ReplayService.CurrentReplay?.Metadata.GameName);
			__builder.CloseElement();
			__builder.AddMarkupContent(44, "\n                ");
			__builder.OpenElement(45, "span");
			__builder.AddAttribute(46, "class", "replay-meta");
			__builder.AddContent(47, ReplayService.CurrentReplay?.Metadata.Players.Count);
			__builder.AddContent(48, " players vs ");
			__builder.AddContent(49, ReplayService.CurrentReplay?.Metadata.Villain);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenComponent<ReplayViewer>(50);
			__builder.CloseComponent();
		}
		else
		{
			__builder.OpenElement(51, "div");
			__builder.AddAttribute(52, "class", "no-replay");
			__builder.AddMarkupContent(53, "<i class=\"fas fa-film fa-4x text-muted mb-3\"></i>\n            ");
			__builder.AddMarkupContent(54, "<h3>No Replay Loaded</h3>\n            ");
			__builder.AddMarkupContent(55, "<p>Please select a replay from the library.</p>\n            ");
			__builder.OpenElement(56, "button");
			__builder.AddAttribute(57, "class", "btn btn-primary");
			__builder.AddAttribute(58, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)BackToLibrary));
			__builder.AddMarkupContent(59, "<i class=\"fas fa-arrow-left\"></i> Go to Library\n            ");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(60, "<style>\n    .replay-viewer-page {\n        min-height: 100vh;\n        background: linear-gradient(135deg, #0a0a0a 0%, #1a1a1a 100%);\n        color: white;\n    }\n\n    .viewer-header {\n        display: flex;\n        align-items: center;\n        gap: 2rem;\n        padding: 1rem 2rem;\n        background: rgba(0, 0, 0, 0.5);\n        border-bottom: 1px solid rgba(255, 255, 255, 0.1);\n    }\n\n    .btn-back {\n        padding: 0.5rem 1rem;\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        border-radius: 6px;\n        color: white;\n        cursor: pointer;\n        transition: all 0.2s ease;\n        display: flex;\n        align-items: center;\n        gap: 0.5rem;\n    }\n\n    .btn-back:hover {\n        background: rgba(255, 255, 255, 0.15);\n        transform: translateX(-2px);\n    }\n\n    .replay-title h2 {\n        margin: 0;\n        font-size: 1.5rem;\n    }\n\n    .replay-meta {\n        color: rgba(255, 255, 255, 0.6);\n        font-size: 0.9rem;\n    }\n\n    .no-replay {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        justify-content: center;\n        min-height: 100vh;\n        text-align: center;\n        padding: 2rem;\n    }\n\n    .btn-primary {\n        padding: 0.75rem 1.5rem;\n        background: linear-gradient(135deg, #ff0000, #cc0000);\n        border: none;\n        border-radius: 8px;\n        color: white;\n        cursor: pointer;\n        font-weight: 500;\n        transition: all 0.2s ease;\n        display: flex;\n        align-items: center;\n        gap: 0.5rem;\n    }\n\n    .btn-primary:hover {\n        background: linear-gradient(135deg, #ff3333, #ff0000);\n        transform: translateY(-2px);\n    }\n\n    .loading-state {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        justify-content: center;\n        min-height: 100vh;\n        text-align: center;\n        padding: 2rem;\n        color: white;\n    }\n\n    .loading-state h3 {\n        margin-top: 1rem;\n        color: rgba(255, 255, 255, 0.8);\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		await LoadReplayIfNeeded();
	}

	protected override async Task OnParametersSetAsync()
	{
		await LoadReplayIfNeeded();
	}

	private async Task LoadReplayIfNeeded()
	{
		if (!string.IsNullOrEmpty(ReplayId))
		{
			if (ReplayService.HasReplay && (ReplayService.CurrentReplay?.Metadata.ServerId == ReplayId || ReplayService.CurrentReplay?.Metadata.GameId == ReplayId))
			{
				return;
			}
			isLoading = true;
			errorMessage = null;
			StateHasChanged();
			try
			{
				if (!(await ReplayService.LoadReplayFromServer(ReplayId)))
				{
					errorMessage = "Could not find the requested replay. It may have been deleted or the link may be invalid.";
				}
				else
				{
					await JumpToRequestedFrame();
				}
				return;
			}
			catch (Exception ex)
			{
				errorMessage = "Error loading replay: " + ex.Message;
				return;
			}
			finally
			{
				isLoading = false;
				StateHasChanged();
			}
		}
		if (!ReplayService.HasReplay)
		{
			Navigation.NavigateTo("/replays");
		}
	}

	private void BackToLibrary()
	{
		Navigation.NavigateTo("/replays");
	}

	private async Task JumpToRequestedFrame()
	{
		try
		{
			if (int.TryParse(HttpUtility.ParseQueryString(new Uri(Navigation.Uri).Query)["frame"], out var result) && result >= 0)
			{
				await ReplayService.JumpToFrame(result);
			}
		}
		catch
		{
		}
	}
}
