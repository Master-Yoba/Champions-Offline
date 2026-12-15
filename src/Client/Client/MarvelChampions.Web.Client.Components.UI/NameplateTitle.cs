using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI;

public class NameplateTitle : ComponentBase
{
	[Parameter]
	public NameplateDto? Title { get; set; }

	[Parameter]
	public string? Class { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		NameplateDto title = Title;
		if (title != null && (!string.IsNullOrEmpty(title.Title) || title.BadgeTier > 0))
		{
			__builder.OpenElement(0, "span");
			__builder.AddAttribute(1, "class", "np-plate " + Class);
			if (!string.IsNullOrEmpty(title.Title))
			{
				__builder.OpenElement(2, "span");
				__builder.AddAttribute(3, "class", "np-title np-tier--" + NameplateTiers.Css(title.Tier));
				__builder.AddAttribute(4, "title", title.Describe());
				__builder.AddContent(5, title.Title);
				__builder.CloseElement();
			}
			if (title.BadgeTier > 0)
			{
				__builder.OpenElement(6, "span");
				__builder.AddAttribute(7, "class", "np-badge np-tier--" + NameplateTiers.Css(title.BadgeTier));
				__builder.AddAttribute(8, "title", title.BadgeText);
				__builder.AddAttribute(9, "aria-label", title.BadgeText);
				__builder.AddMarkupContent(10, "<span class=\"np-badge__label\">EXP</span>");
				__builder.AddContent(11, title.BadgeCount);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
	}
}
