using System;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components;

public class RedirectToLogin : ComponentBase
{
	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
	}

	protected override void OnInitialized()
	{
		string text = Uri.EscapeDataString(Navigation.ToBaseRelativePath(Navigation.Uri));
		Navigation.NavigateTo("/login?returnUrl=" + text);
	}
}
