using System.Collections.Generic;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class DeckNotesView : ComponentBase
{
	[Parameter]
	public string? Text { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "notes");
		foreach (DeckNotes.Block item in DeckNotes.Parse(Text))
		{
			switch (item.Kind)
			{
			case DeckNotes.BlockKind.Heading:
				__builder.OpenElement(2, "h3");
				__builder.AddAttribute(3, "class", "notes__h");
				__builder.AddContent(4, Line(item.Lines[0]));
				__builder.CloseElement();
				continue;
			case DeckNotes.BlockKind.List:
				__builder.OpenElement(5, "ul");
				__builder.AddAttribute(6, "class", "notes__list");
				foreach (List<DeckNotes.Run> line in item.Lines)
				{
					__builder.OpenElement(7, "li");
					__builder.AddContent(8, Line(line));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				continue;
			}
			__builder.OpenElement(9, "p");
			__builder.AddAttribute(10, "class", "notes__p");
			for (int i = 0; i < item.Lines.Count; i++)
			{
				if (i > 0)
				{
					__builder.AddMarkupContent(11, "<br>");
				}
				__builder.AddContent(12, Line(item.Lines[i]));
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}

	private static RenderFragment Line(List<DeckNotes.Run> runs)
	{
		return (RenderTreeBuilder builder) =>
		{
			foreach (DeckNotes.Run run in runs)
			{
				builder.OpenRegion(0);
				if (run.Bold)
				{
					builder.OpenElement(0, "strong");
				}
				if (run.Italic)
				{
					builder.OpenElement(1, "em");
				}
				if (run.Underline)
				{
					builder.OpenElement(2, "u");
				}
				builder.AddContent(3, run.Text);
				if (run.Underline)
				{
					builder.CloseElement();
				}
				if (run.Italic)
				{
					builder.CloseElement();
				}
				if (run.Bold)
				{
					builder.CloseElement();
				}
				builder.CloseRegion();
			}
		};
	}
}
