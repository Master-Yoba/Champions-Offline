using System.Collections.Generic;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class RulesText : ComponentBase
{
	[Parameter]
	public string? Text { get; set; }

	private IReadOnlyList<RulesSpan> Spans => RulesTextParser.Parse(Text);

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		foreach (RulesSpan span in Spans)
		{
			switch (span.Kind)
			{
			case RulesKind.Plain:
				__builder.AddContent(0, Lines(span.Text));
				break;
			case RulesKind.Trigger:
				__builder.OpenElement(1, "b");
				__builder.AddAttribute(2, "class", "rt-trig");
				__builder.AddContent(3, span.Text);
				__builder.CloseElement();
				break;
			case RulesKind.Trait:
				__builder.OpenElement(4, "span");
				__builder.AddAttribute(5, "class", "rt-trait");
				__builder.AddContent(6, span.Text);
				__builder.CloseElement();
				break;
			case RulesKind.Keyword:
				__builder.OpenElement(7, "span");
				__builder.AddAttribute(8, "class", "rt-kw");
				__builder.AddAttribute(9, "title", span.Data);
				__builder.AddContent(10, span.Text);
				__builder.CloseElement();
				break;
			case RulesKind.Status:
				__builder.OpenElement(11, "span");
				__builder.AddAttribute(12, "class", "rt-status rt-status--" + span.Data);
				__builder.AddContent(13, span.Text);
				__builder.CloseElement();
				break;
			case RulesKind.Resource:
				__builder.OpenElement(14, "span");
				__builder.AddAttribute(15, "class", "rt-res rt-res--" + span.Data);
				__builder.AddAttribute(16, "title", span.Data);
				__builder.OpenComponent<Glyph>(17);
				__builder.AddComponentParameter(18, "Name", RuntimeHelpers.TypeCheck("res-" + span.Data));
				__builder.AddComponentParameter(19, "Size", RuntimeHelpers.TypeCheck(12));
				__builder.AddComponentParameter(20, "Title", RuntimeHelpers.TypeCheck(span.Data));
				__builder.CloseComponent();
				__builder.CloseElement();
				break;
			case RulesKind.Icon:
				__builder.OpenElement(21, "span");
				__builder.AddAttribute(22, "class", "rt-icon");
				__builder.AddAttribute(23, "title", span.Data);
				__builder.OpenComponent<Glyph>(24);
				__builder.AddComponentParameter(25, "Name", RuntimeHelpers.TypeCheck(span.Data));
				__builder.AddComponentParameter(26, "Size", RuntimeHelpers.TypeCheck(12));
				__builder.AddComponentParameter(27, "Title", RuntimeHelpers.TypeCheck(span.Data));
				__builder.CloseComponent();
				__builder.CloseElement();
				break;
			case RulesKind.Stat:
				__builder.OpenElement(28, "span");
				__builder.AddAttribute(29, "class", "rt-stat rt-stat--" + span.Data);
				__builder.AddContent(30, span.Text);
				__builder.CloseElement();
				break;
			case RulesKind.Number:
				__builder.OpenElement(31, "span");
				__builder.AddAttribute(32, "class", "rt-num");
				__builder.AddContent(33, span.Text);
				__builder.CloseElement();
				break;
			}
		}
	}

	private static RenderFragment Lines(string text)
	{
		return (RenderTreeBuilder b) =>
		{
			string[] array = text.Split('\n');
			for (int i = 0; i < array.Length; i++)
			{
				if (i > 0)
				{
					b.OpenElement(0, "br");
					b.CloseElement();
				}
				b.AddContent(1, array[i]);
			}
		};
	}
}
