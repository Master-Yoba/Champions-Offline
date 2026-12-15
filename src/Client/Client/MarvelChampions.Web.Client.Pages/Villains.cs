using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/villains")]
public class Villains : ComponentBase
{
	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
	}

	protected override void OnInitialized()
	{
		Navigation.NavigateTo("/cards?tab=villains", forceLoad: false, replace: true);
	}
}
