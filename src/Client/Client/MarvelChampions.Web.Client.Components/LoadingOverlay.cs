using System;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components;

public class LoadingOverlay : ComponentBase, IDisposable
{
	[Parameter]
	public string? LoadingKey { get; set; }

	[Parameter]
	public bool ShowTimer { get; set; }

	private bool IsVisible => LoadingService.IsLoading;

	private LoadingContext? ActiveContext
	{
		get
		{
			if (LoadingKey == null)
			{
				return LoadingService.GetContext(LoadingService.GetContext("global")?.Key ?? "");
			}
			return LoadingService.GetContext(LoadingKey);
		}
	}

	[Inject]
	private LoadingService LoadingService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (IsVisible && ActiveContext != null)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "loading-overlay");
			__builder.OpenComponent<LoadingSpinner>(2);
			__builder.AddComponentParameter(3, "IsVisible", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(4, "Message", RuntimeHelpers.TypeCheck(ActiveContext.Message));
			__builder.AddComponentParameter(5, "Messages", RuntimeHelpers.TypeCheck(ActiveContext.StatusMessages));
			__builder.AddComponentParameter(6, "ShowProgress", RuntimeHelpers.TypeCheck(ActiveContext.Progress.HasValue));
			__builder.AddComponentParameter(7, "Progress", RuntimeHelpers.TypeCheck(ActiveContext.Progress));
			__builder.AddComponentParameter(8, "Theme", RuntimeHelpers.TypeCheck(ActiveContext.Theme));
			__builder.AddComponentParameter(9, "ShowLogo", RuntimeHelpers.TypeCheck(value: false));
			__builder.CloseComponent();
			if (ShowTimer && ActiveContext.Elapsed.TotalSeconds > 2.0)
			{
				__builder.OpenElement(10, "div");
				__builder.AddAttribute(11, "class", "loading-timer");
				__builder.AddContent(12, FormatElapsed(ActiveContext.Elapsed));
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(13, "<style>\n    .loading-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        width: 100%;\n        height: 100%;\n        background: rgba(0, 0, 0, 0.8);\n        backdrop-filter: blur(5px);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        z-index: 9000;\n        animation: fadeIn 0.3s ease;\n    }\n    \n    @keyframes fadeIn {\n        from { opacity: 0; }\n        to { opacity: 1; }\n    }\n    \n    .loading-timer {\n        position: absolute;\n        bottom: 20px;\n        right: 20px;\n        color: rgba(255, 215, 0, 0.6);\n        font-size: 0.9rem;\n        font-family: monospace;\n    }\n</style>");
	}

	protected override void OnInitialized()
	{
		LoadingService.OnStateChanged += HandleStateChanged;
	}

	private void HandleStateChanged()
	{
		InvokeAsync((Action)StateHasChanged);
	}

	private string FormatElapsed(TimeSpan elapsed)
	{
		if (!(elapsed.TotalMinutes >= 1.0))
		{
			return $"{(int)elapsed.TotalSeconds}s";
		}
		return $"{(int)elapsed.TotalMinutes}:{elapsed.Seconds:00}";
	}

	public void Dispose()
	{
		LoadingService.OnStateChanged -= HandleStateChanged;
	}
}
