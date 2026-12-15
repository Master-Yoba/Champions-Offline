using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI;

public class HeroRing : ComponentBase
{
	[Parameter]
	public int Tier { get; set; }

	[Parameter]
	public string? Hero { get; set; }

	[Parameter]
	public string? Class { get; set; }

	[Parameter]
	public string? Text { get; set; }

	private string Label
	{
		get
		{
			if (string.IsNullOrEmpty(Text))
			{
				if (!string.IsNullOrEmpty(Hero))
				{
					return NameplateTiers.Name(Tier) + " nameplate with " + Hero;
				}
				return NameplateTiers.Name(Tier) + " nameplate with this hero";
			}
			return Text;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Tier > 0)
		{
			__builder.OpenElement(0, "span");
			__builder.AddAttribute(1, "class", "np-ring np-tier--" + NameplateTiers.Css(Tier) + " " + Class);
			__builder.AddAttribute(2, "role", "img");
			__builder.AddAttribute(3, "aria-label", Label);
			__builder.AddAttribute(4, "title", Label);
			__builder.CloseElement();
		}
	}
}
