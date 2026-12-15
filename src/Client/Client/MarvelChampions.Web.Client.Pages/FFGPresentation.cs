using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/ffg-demo")]
public class FFGPresentation : ComponentBase
{
	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
	}

	protected override void OnInitialized()
	{
		Navigation.NavigateTo("/test", forceLoad: false, replace: true);
	}
}
