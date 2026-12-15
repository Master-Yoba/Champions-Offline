using System.Collections.Generic;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class KeywordChip : ComponentBase
{
	[Parameter]
	public List<string>? Keywords { get; set; }

	[Parameter]
	public string? Class { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		List<string> keywords = Keywords;
		if (keywords == null || keywords.Count <= 0)
		{
			return;
		}
		__builder.OpenElement(0, "span");
		__builder.AddAttribute(1, "class", "keywords " + Class);
		foreach (string keyword in Keywords)
		{
			string text = keyword.ToLowerInvariant().Split(' ')[0];
			__builder.OpenElement(2, "span");
			__builder.AddAttribute(3, "class", "kw");
			__builder.AddAttribute(4, "title", Describe(keyword));
			if (IconSet.Has(text))
			{
				__builder.OpenComponent<Glyph>(5);
				__builder.AddComponentParameter(6, "Name", RuntimeHelpers.TypeCheck(text));
				__builder.AddComponentParameter(7, "Size", RuntimeHelpers.TypeCheck(12));
				__builder.CloseComponent();
			}
			__builder.AddContent(8, keyword);
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}

	public static string Describe(string kw)
	{
		return RulesGlossary.Describe(kw);
	}
}
