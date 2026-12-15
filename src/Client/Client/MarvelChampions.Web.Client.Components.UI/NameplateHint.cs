using System.Linq;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI;

public class NameplateHint : ComponentBase
{
	[Parameter]
	public NameplateSubjectDto? Subject { get; set; }

	[Parameter]
	public bool Expert { get; set; }

	[Parameter]
	public string? Class { get; set; }

	private string? NextText
	{
		get
		{
			object obj;
			if (Subject != null)
			{
				if (Expert && Subject.NextOnExpert != null)
				{
					return Subject.NextOnExpert;
				}
				obj = Subject.Next;
				if (obj == null)
				{
					return Later(Subject.Goals.FirstOrDefault());
				}
			}
			else
			{
				obj = null;
			}
			return (string?)obj;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		NameplateSubjectDto subject = Subject;
		if (subject != null && (subject.Tier > 0 || NextText != null))
		{
			__builder.OpenElement(0, "p");
			__builder.AddAttribute(1, "class", "np-hint " + Class);
			if (subject.Tier > 0)
			{
				__builder.OpenElement(2, "span");
				__builder.AddAttribute(3, "class", "np-title np-tier--" + NameplateTiers.Css(subject.Tier));
				__builder.AddAttribute(4, "title", NameplateTiers.Name(subject.Tier) + " title");
				__builder.AddContent(5, subject.Title);
				__builder.CloseElement();
			}
			if (NextText != null)
			{
				__builder.OpenElement(6, "span");
				__builder.AddAttribute(7, "class", "np-hint__next");
				__builder.AddContent(8, (subject.Tier > 0) ? "Next: " : "");
				__builder.AddContent(9, NextText);
				__builder.CloseElement();
			}
			__builder.AddMarkupContent(10, "<a class=\"np-hint__link\" href=\"/nameplates\" target=\"_blank\" rel=\"noopener\">All goals</a>");
			__builder.CloseElement();
		}
	}

	private static string? Later(NameplateGoalDto? g)
	{
		if (g != null)
		{
			return $"{NameplateTiers.Name(g.Tier)}, {g.Title}: {g.Condition} (opens later; wins now still count)";
		}
		return null;
	}
}
